using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.SceneManagement;
[AutoStaticsCleanup]

[RequireComponent(typeof(AudioSource))]
public partial class GameSystem : MonoBehaviour
{
    #region Syncopation
    // Parameters
    public float margin = 0.05f;

    [SerializeField] private float bpm = 120f;
    [SerializeField] private bool three_time = false; // Use 6ths instead of 16ths if true
    [SerializeField] private bool metronome = true;

    // Constants (determined by bpm)
    private double measure_length;
    private double four_beat;
    private double three_beat;

    // Variables
    private int consecutive_hits = 0; // How many successful hits in a row have been executed

    // Interval between successful shot opportunities
    private double GetHitInterval()
    {
        return three_time ? three_beat : four_beat;
    }

    // Returns whether a shot can currently be successfully made.
    public bool IsHitWindowOpen()
    {
        double interval = GetHitInterval();

        if (interval <= 0)
            return false;

        double remainder = GetGameTimeSeconds() % interval;

        double distance = Math.Min(remainder, interval - remainder);

        return distance < margin;
    }

    // Returns how many consecutive hits have been made
    public int HitBeat()
    {
        if (IsHitWindowOpen())
            return ++consecutive_hits;

        return consecutive_hits = 0;
    }
    #endregion

    #region Metronome
    [SerializeField] private AudioClip metronome_sound;

    // DSP audio clock
    private double dspStartTime;
    private double pausedDspDuration = 0.0;
    private double pauseStartedAt;
    private bool dspClockPaused = false;

    // Scheduling
    private AudioSource metronome_audio_1, metronome_audio_2;
    private long nextMetronomeTickIndex = 0;

    private const double scheduleAheadSeconds = 0.2;

    private double GetGameTimeSeconds()
    {
        double now = dspClockPaused
            ? pauseStartedAt
            : AudioSettings.dspTime;

        return Math.Max(
            0.0,
            now - dspStartTime - pausedDspDuration
        );
    }

    private void ScheduleMetronome()
    {
        if (!metronome || metronome_sound == null)
            return;

        double interval = GetHitInterval();

        if (interval <= 0)
            return;

        double now = AudioSettings.dspTime;

        while (true)
        {
            double tickGameTime =
                nextMetronomeTickIndex * interval;

            double tickDspTime =
                dspStartTime +
                pausedDspDuration +
                tickGameTime;

            // Only schedule events within our lookahead window.
            if (tickDspTime > now + scheduleAheadSeconds)
                break;

            // Don't play missed ticks late.
            if (tickDspTime > now + 0.005)
            {
                AudioSource source =
                    nextMetronomeTickIndex % 2 == 0
                        ? metronome_audio_1
                        : metronome_audio_2;

                source.clip = metronome_sound;

                source.PlayScheduled(tickDspTime);
            }

            nextMetronomeTickIndex++;
        }
    }
    #endregion

    #region Player
    private GameObject player;

    public GameObject getPlayer()
    {
        return player;
    }

    public void setPlayer(GameObject p)
    {
        player = p;
    }
    #endregion

    #region Phasing
    // Variables
    private bool currentPhaseB = false; // false = A, true = B

    public bool IsPhaseB()
    {
        return currentPhaseB;
    }

    // Constants
    private const int FOUR_BEAT_DIVISION = 8;
    private const int THREE_BEAT_DIVISION = 6;
    [SerializeField] private int phase_length = 4; // Measured in measures

    // Returns progress through the current phase (0 to 1).
    public double GetPhaseProgress()
    {
        double phaseDuration = measure_length * phase_length;

        if (phaseDuration <= 0f)
            return 0f;

        return (game_time % phaseDuration) / phaseDuration;
    }

    // Changes phases according to the parameter
    private void ChangePhase(bool phaseB)
    {
        currentPhaseB = phaseB;

        // Phase A enemies
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseA"))
        {
            Enemy e =
                obj.GetComponent<Enemy>();

            if (e != null)
                e.SetPhaseActive(!phaseB);

            obj.layer = LayerMask.NameToLayer(
                !phaseB ? "ActiveEnemy" : "InactiveEnemy"
            );
        }

        // Phase B enemies
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseB"))
        {
            Enemy e =
                obj.GetComponent<Enemy>();

            if (e != null)
                e.SetPhaseActive(phaseB);

            obj.layer = LayerMask.NameToLayer(
                phaseB ? "ActiveEnemy" : "InactiveEnemy"
            );
        }
    }
    #endregion

    public static GameSystem Instance { get; private set; } // Singleton implementation

    private double game_time = 0; // Game timer since the beginning of the round

    [SerializeField, Min(1f)]
    private float fullTimeSeconds = 180f;

    public double time_in_seconds => GetGameTimeSeconds();

    public float FULL_TIME => fullTimeSeconds;

    void Start()
    {
        ChangePhase(currentPhaseB);
    }

    void Awake()
    {
        // Implement Singleton
        if (Instance != null)
        {
            Debug.LogError("There is more than one instance!");
            return;
        }
        Instance = this;

        // Set audio source
        metronome_audio_1 = GetComponent<AudioSource>();

        metronome_audio_1.playOnAwake = false;
        metronome_audio_1.loop = false;

        // Set up second audio source for alternating metronome clicks
        GameObject secondSource =
            new("Metronome Source B");

        secondSource.transform.SetParent(transform, false);

        metronome_audio_2 =
            secondSource.AddComponent<AudioSource>();

        metronome_audio_2.playOnAwake = false;
        metronome_audio_2.loop = false;

        metronome_audio_2.volume = metronome_audio_1.volume;
        metronome_audio_2.pitch = metronome_audio_1.pitch;
        metronome_audio_2.spatialBlend = metronome_audio_1.spatialBlend;
        metronome_audio_2.outputAudioMixerGroup =
            metronome_audio_1.outputAudioMixerGroup;

        // Calculate syncopations
        // quarter_note = 60f / bpm;
        // whole_note = quarter_note * 4;
        measure_length = 240.0 / bpm;

        four_beat = measure_length / FOUR_BEAT_DIVISION;
        three_beat = measure_length / THREE_BEAT_DIVISION;

        // Start the game clock slightly in the future,
        // giving the audio system time to schedule the first click.
        dspStartTime = AudioSettings.dspTime + scheduleAheadSeconds;
    }

    void Update()
    {
        // Handle pausing
        if (Time.timeScale <= 0f)
        {
            if (!dspClockPaused)
            {
                dspClockPaused = true;
                pauseStartedAt = AudioSettings.dspTime;

                metronome_audio_1.Stop();
                metronome_audio_2.Stop();
            }

            return;
        }

        // Handle resuming
        if (dspClockPaused)
        {
            pausedDspDuration +=
                AudioSettings.dspTime - pauseStartedAt;

            dspClockPaused = false;

            nextMetronomeTickIndex =
                (long)Math.Floor(
                    GetGameTimeSeconds() / GetHitInterval()
                ) + 1;
        }

        // Update game time using the audio clock
        game_time = GetGameTimeSeconds();

        // Phasing
        int phase = (int)Math.Floor(
            game_time / (measure_length * phase_length)
        );

        if (currentPhaseB && phase % 2 == 0)
        {
            ChangePhase(false);
        }
        else if (!currentPhaseB && phase % 2 == 1)
        {
            ChangePhase(true);
        }

        // Schedule metronome clicks
        ScheduleMetronome();
    }

    public void Restart()
    {
        // Restore normal game speed
        Time.timeScale = 1f;

        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

}