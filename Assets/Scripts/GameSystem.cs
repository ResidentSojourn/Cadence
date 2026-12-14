using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.SceneManagement;
[AutoStaticsCleanup]

[RequireComponent(typeof(AudioSource))]
public partial class GameSystem : MonoBehaviour
{
    #region Syncopation
    [Header("Syncopation")]
    [SerializeField, Min(1f), Tooltip("The BPM at the very beginning of the level")]
    private float startBpm = 90f;
    [SerializeField, Min(1f), Tooltip("The BPM at the very end of the level")]
    private float maxBpm = 160f;

    [SerializeField, Tooltip("Syncopate to triplet divisions instead of quarter note divisions")]
    private bool threeTime = false;

    [Range(0.01f, 1f), Tooltip("The margin for firing a shot on-beat")]
    public float margin = 0.05f;

    public float CurrentBpm => (float) GetBpmAtGameTime(GetGameTimeSeconds());

    private int consecutiveHits = 0; // How many successful hits in a row have been executed

    /// <summary>
    /// Calculate the current BPM for a particular game time.
    /// </summary>
    /// <param name="time">The game time to find the BPM for.</param>
    /// <returns>The BPM at the given game time.</returns>
    private double GetBpmAtGameTime(double time)
    {
        double progress = Math.Max(
            0.0,
            Math.Min(1.0, time / K_FullTime)
        );

        return startBpm + (maxBpm - startBpm) * progress;
    }

    /// <summary>
    /// Get the amount of cumulative beats based on the game time.
    /// </summary>
    /// <param name="time">The game time to find the cumulative beats for.</param>
    /// <returns>The amount of beats cumulated for the given game time.</returns>
    private double GetBeatPosition(double time)
    {
        double t = Math.Max(0.0, time);
        double rampTime = Math.Min(t, K_FullTime);

        double bpmChange = maxBpm - startBpm;

        // Calculate beats
        double beats =
            (startBpm * rampTime +
            0.5 * bpmChange * rampTime * rampTime / K_FullTime) / 60.0;

        // After FULL_TIME, continue at maximum BPM.
        if (t > K_FullTime)
        {
            beats += maxBpm * (t - K_FullTime) / 60.0;
        }

        return beats;
    }

    /// <summary>
    /// Get a cumulative beat position back into game time.
    /// </summary>
    /// <param name="beatPosition">The position of the beats.</param>
    /// <returns>The game time for the given beat position.</returns>
    private double GetGameTimeAtBeat(double beatPosition)
    {
        double bpmChange = maxBpm - startBpm;

        double beatsAtEnd =
            (startBpm + maxBpm) * 0.5 * K_FullTime / 60.0;

        double target = beatPosition * 60.0;

        if (beatPosition >= beatsAtEnd)
        {
            return K_FullTime +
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
            2.0 * bpmChange * target / K_FullTime;

        double root = Math.Sqrt(Math.Max(0.0, discriminant));

        return (2.0 * target) / (startBpm + root);
    }

    /// <summary>
    /// Get the number of beats between successful shot opportunities.
    /// </summary>
    /// <returns>The number of beats between successful shot opportunities.</returns>
    private double GetBeatsPerHit()
    {
        return threeTime ? 2.0 / 3.0 : 1.0;
    }

    /// <summary>
    /// Determines whether a shot can currently be successfully made.
    /// </summary>
    /// <returns>Whether a shot can be successfully made based on current game time.</returns>
    public bool IsHitWindowOpen()
    {
        double time = GetGameTimeSeconds();

        double beatsPerHit = GetBeatsPerHit();

        // Current position in the sequence of shot opportunities
        double tickPosition =
            GetBeatPosition(time) / beatsPerHit;

        // Find the previous and next beat positions
        long previousTick = (long) Math.Floor(tickPosition);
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

    /// <summary>
    /// Attempt to hit beat, resetting consecutive hits to zero if missing or incrementing if successful.
    /// </summary>
    /// <returns>The amount of successful consecutive hits including this one.</returns>
    public int HitBeat()
    {
        if (IsHitWindowOpen())
            return ++consecutiveHits;

        return consecutiveHits = 0;
    }
    #endregion

    #region Metronome
    [Header("Metronome")]
    [SerializeField, Tooltip("The audio clip for the metronome's click - do not use audio with empty time at the beginning!")]
    private AudioClip metronomeClip;

    [SerializeField, Tooltip("Sound the metronome")]
    private bool metronomeSound = true;

    // DSP audio clock
    private double dspStartTime;
    private double pausedDspDuration = 0.0;
    private double pauseStartedAt;
    private bool dspClockPaused = false;

    // Scheduling
    private AudioSource metronomeAudio1, metronomeAudio2;
    private long nextMetronomeTickIndex = 0;

    private const double k_scheduleAheadSeconds = 0.2;

    /// <summary>
    /// Get the current game time in seconds based on the DSP clock.
    /// </summary>
    /// <returns>The current game time in seconds.</returns>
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

    /// <summary>
    /// Schedules the upcoming metronome ticks in the DSP clock.
    /// </summary>
    private void ScheduleMetronome()
    {
        if (!metronomeSound || metronomeClip == null)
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
            if (tickDspTime > now + k_scheduleAheadSeconds)
                break;

            // Don't play missed ticks late.
            if (tickDspTime > now + 0.005)
            {
                AudioSource source =
                    nextMetronomeTickIndex % 2 == 0
                        ? metronomeAudio1
                        : metronomeAudio2;

                source.clip = metronomeClip;

                source.PlayScheduled(tickDspTime);
            }

            nextMetronomeTickIndex++;
        }
    }
    #endregion

    #region Phasing
    [Header("Phasing")]
    [SerializeField, Min(1), Tooltip("The length of a phase in units of measures")]
    private int phaseLength = 4;

    private bool phaseB = false;

    /// <summary>
    /// Get if the current phase is phase B.
    /// </summary>
    /// <returns>True if the game is currently in phase B, false if in phase A.</returns>
    public bool IsPhaseB()
    {
        return phaseB;
    }
    

    /// <summary>
    /// Get the progress through the current phase, ranging from 0 to 1.
    /// </summary>
    /// <returns>The progress from 0 to 1 through the current phase.</returns>
    public double GetPhaseProgress()
    {
        double beatsPerPhase = 4.0 * phaseLength;

        if (beatsPerPhase <= 0)
            return 0.0;

        double beats = GetBeatPosition(GetGameTimeSeconds());

        return (beats % beatsPerPhase) / beatsPerPhase;
    }

    /// <summary>
    /// Change phases.
    /// </summary>
    /// <param name="phaseB">True to turn to phase B, false to turn to phase A.</param>
    private void ChangePhase(bool phaseB)
    {
        this.phaseB = phaseB;

        // Phase A enemies
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseA"))
        {
            
            if (obj.TryGetComponent<Enemy>(out var e))
                e.SetPhaseActive(!phaseB);

            obj.layer = LayerMask.NameToLayer(
                !phaseB ? "ActiveEnemy" : "InactiveEnemy"
            );
        }

        // Phase B enemies
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseB"))
        {
            
            if (obj.TryGetComponent<Enemy>(out var e))
                e.SetPhaseActive(phaseB);

            obj.layer = LayerMask.NameToLayer(
                phaseB ? "ActiveEnemy" : "InactiveEnemy"
            );
        }
    }
    #endregion

    #region Player
    private GameObject player;

    /// <summary>
    /// Get the player's GameObject.
    /// </summary>
    /// <returns>The GameObject for the player.</returns>
    public GameObject GetPlayer()
    {
        return player;
    }

    /// <summary>
    /// Set the player's GameObject.
    /// </summary>
    /// <param name="p">The player's GameObject.</param>
    public void SetPlayer(GameObject p)
    {
        player = p;
    }
    #endregion

    #region Win
    [Header("Scene")]
    [SerializeField, Tooltip("The win screen to be displayed on victory")]
    private GameObject winScreen;

    private bool gameWon = false;

    public bool IsGameOver => gameWon;

    /// <summary>
    /// Makes visible the win screen, pauses metronomes and game mechanics, kills enemies and stops spawners.
    /// </summary>
    private void Win()
    {
        if (gameWon) return;

        gameWon = true;

        winScreen.SetActive(true);

        Debug.Log("Player won");

        // Stop the metronome
        metronomeAudio1.Stop();
        metronomeAudio2.Stop();

        // Destroy all enemies
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("PhaseA"))
        {
            Destroy(enemy);
        }
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("PhaseB"))
        {
            Destroy(enemy);
        }

        metronomeSound = false;
    }
    #endregion

    public static GameSystem Instance { get; private set; } // Singleton implementation of script

    private double gameTime = 0; // Game time since the beginning of the round

    [SerializeField, Min(1f), Tooltip("The length of the level in seconds")]
    private float fullTimeSeconds = 300f;

    public double TimeInSeconds => GetGameTimeSeconds();

    public float K_FullTime => fullTimeSeconds;

    void Start()
    {
        ChangePhase(phaseB);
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
        metronomeAudio1 = GetComponent<AudioSource>();

        metronomeAudio1.playOnAwake = false;
        metronomeAudio1.loop = false;

        // Set up second audio source for alternating metronome clicks
        GameObject secondSource =
            new("Metronome Source B");

        secondSource.transform.SetParent(transform, false);

        metronomeAudio2 =
            secondSource.AddComponent<AudioSource>();

        metronomeAudio2.playOnAwake = false;
        metronomeAudio2.loop = false;

        metronomeAudio2.volume = metronomeAudio1.volume;
        metronomeAudio2.pitch = metronomeAudio1.pitch;
        metronomeAudio2.spatialBlend = metronomeAudio1.spatialBlend;
        metronomeAudio2.outputAudioMixerGroup =
            metronomeAudio1.outputAudioMixerGroup;

        // Start the game clock slightly in the future,
        // giving the audio system time to schedule the first click.
        dspStartTime = AudioSettings.dspTime + k_scheduleAheadSeconds;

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

                metronomeAudio1.Stop();
                metronomeAudio2.Stop();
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
        gameTime = GetGameTimeSeconds();

        // Phasing
        int phase = (int)Math.Floor(
            GetBeatPosition(gameTime) / (4.0 * phaseLength)
        );

        if (phaseB && phase % 2 == 0)
        {
            ChangePhase(false);
        }
        else if (!phaseB && phase % 2 == 1)
        {
            ChangePhase(true);
        }

        // Schedule metronome clicks
        ScheduleMetronome();

        // Update game time using the audio clock
        gameTime = GetGameTimeSeconds();

        if (gameTime >= K_FullTime)
        {
            Win();
            return;
        }
    }

    /// <summary>
    /// Restart the current scene
    /// </summary>
    public void Restart()
    {
        // Restore normal game speed
        Time.timeScale = 1f;

        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

}