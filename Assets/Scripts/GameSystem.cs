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

    [Header("Tempo")]
    [SerializeField, Min(1f)]
    private float startBpm = 90f;

    [SerializeField, Min(1f)]
    private float maxBpm = 160f;

    public float CurrentBpm => (float) GetBpmAtGameTime(GetGameTimeSeconds());
    [SerializeField] private bool three_time = false; // Use 6ths instead of 16ths if true
    [SerializeField] private bool metronome = true;

    // Variables
    private int consecutive_hits = 0; // How many successful hits in a row have been executed

    // Calculate the BPM at a particular game time
    private double GetBpmAtGameTime(double time)
    {
        double progress = Math.Max(
            0.0,
            Math.Min(1.0, time / FULL_TIME)
        );

        return startBpm + (maxBpm - startBpm) * progress;
    }

    // Convert game time into cumulative quarter-note beats
    private double GetBeatPosition(double time)
    {
        double t = Math.Max(0.0, time);
        double rampTime = Math.Min(t, FULL_TIME);

        double bpmChange = maxBpm - startBpm;

        // Calculate beats
        double beats =
            (startBpm * rampTime +
            0.5 * bpmChange * rampTime * rampTime / FULL_TIME) / 60.0;

        // After FULL_TIME, continue at maximum BPM.
        if (t > FULL_TIME)
        {
            beats += maxBpm * (t - FULL_TIME) / 60.0;
        }

        return beats;
    }

    // Convert a cumulative beat position back into game time
    private double GetGameTimeAtBeat(double beatPosition)
    {
        double bpmChange = maxBpm - startBpm;

        double beatsAtEnd =
            (startBpm + maxBpm) * 0.5 * FULL_TIME / 60.0;

        double target = beatPosition * 60.0;

        if (beatPosition >= beatsAtEnd)
        {
            return FULL_TIME +
                (beatPosition - beatsAtEnd) * 60.0 / maxBpm;
        }

        // If constant BPM
        if (Math.Abs(bpmChange) < 0.000001)
        {
            return target / startBpm;
        }

        // Invert the integrated linear BPM curve
        double discriminant =
            startBpm * startBpm +
            2.0 * bpmChange * target / FULL_TIME;

        double root = Math.Sqrt(Math.Max(0.0, discriminant));

        return (2.0 * target) / (startBpm + root);
    }

    // Number of quarter-note beats between successful shot opportunities.
    private double GetBeatsPerHit()
    {
        return three_time ? 2.0 / 3.0 : 1.0;
    }

    // Returns whether a shot can currently be successfully made
    public bool IsHitWindowOpen()
    {
        double time = GetGameTimeSeconds();

        double beatsPerHit = GetBeatsPerHit();

        // Current position in the sequence of shot opportunities
        double tickPosition =
            GetBeatPosition(time) / beatsPerHit;

        // Find the previous and next beat positions
        long previousTick = (long)Math.Floor(tickPosition);
        long nextTick = previousTick + 1;

        // Convert those beat positions into game times.
        double previousTime = GetGameTimeAtBeat(
            previousTick * beatsPerHit
        );

        double nextTime = GetGameTimeAtBeat(
            nextTick * beatsPerHit
        );

        // Calculate distance to the nearest opportunity.
        double distance = Math.Min(
            time - previousTime,
            nextTime - time
        );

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

        double beatsPerHit = GetBeatsPerHit();

        double now = AudioSettings.dspTime;

        while (true)
        {
            // Find the next beat in musical time
            double tickBeat =
                nextMetronomeTickIndex * beatsPerHit;

            // Convert musical time into game time
            double tickGameTime =
                GetGameTimeAtBeat(tickBeat);

            // Convert game time into DSP time
            double tickDspTime =
                dspStartTime +
                pausedDspDuration +
                tickGameTime;

            // Only schedule within our lookahead window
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
    private const int FOUR_BEAT_DIVISION = 4;
    private const int THREE_BEAT_DIVISION = 6;
    [SerializeField] private int phase_length = 4; // Measured in measures

    // Returns progress through the current phase (0 to 1)
    public double GetPhaseProgress()
    {
        double beatsPerPhase = 4.0 * phase_length;

        if (beatsPerPhase <= 0)
            return 0.0;

        double beats = GetBeatPosition(GetGameTimeSeconds());

        return (beats % beatsPerPhase) / beatsPerPhase;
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

    #region Win
    [SerializeField] private GameObject winScreen;

    private bool gameWon = false;

    public bool IsGameOver => gameWon;

    private void Win()
    {
        if (gameWon) return;

        gameWon = true;

        winScreen.SetActive(true);

        Debug.Log("Player won");

        // Stop the metronome
        metronome_audio_1.Stop();
        metronome_audio_2.Stop();

        // Destroy all enemies
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("PhaseA"))
        {
            Destroy(enemy);
        }
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("PhaseB"))
        {
            Destroy(enemy);
        }

        metronome = false;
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

        // Start the game clock slightly in the future,
        // giving the audio system time to schedule the first click.
        dspStartTime = AudioSettings.dspTime + scheduleAheadSeconds;

        // Set up the winScreen
        winScreen.SetActive(false);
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
                (long) Math.Floor(
                    GetBeatPosition(GetGameTimeSeconds()) /
                    GetBeatsPerHit()
                ) + 1;
        }

        // Update game time using the audio clock
        game_time = GetGameTimeSeconds();

        // Phasing
        int phase = (int)Math.Floor(
            GetBeatPosition(game_time) / (4.0 * phase_length)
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

        // Update game time using the audio clock
        game_time = GetGameTimeSeconds();

        if (game_time >= FULL_TIME)
        {
            Win();
            return;
        }
    }

    public void Restart()
    {
        // Restore normal game speed
        Time.timeScale = 1f;

        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

}