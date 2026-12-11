using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
[AutoStaticsCleanup]

[RequireComponent(typeof(AudioSource))]
public partial class GameSystem : MonoBehaviour
{
    public static GameSystem Instance { get; private set; } // Singleton implementation

    private AudioSource audio_source;

    private float game_time = 0f; // Game timer since the beginning of the round

    private GameObject player;

    public GameObject getPlayer()
    {
        return player;
    }

    public void setPlayer(GameObject p)
    {
        player = p;
    }

    // Syncopation Parameters
    public float margin = 0.055f;

    [SerializeField] private float bpm = 120f;
    [SerializeField] private bool three_time = false; // Use 6ths instead of 16ths if true
    [SerializeField] private bool metronome = true;

    // Syncopation Constants (determined by bpm)
    private float measure_length;
    private float four_beat;
    private float three_beat;

    // Syncopation Variables
    private int consecutive_hits = 0; // How many successful hits in a row have been executed

    // Phasing Variables
    private bool currentPhaseB = false; // false = A, true = B

    // Phasing Constants
    [SerializeField] private int phase_length = 4; // Measured in measures

    // Map Constants
    [SerializeField] private AudioClip metronome_sound;
    [SerializeField] private AudioClip music;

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
        audio_source = GetComponent<AudioSource>();

        // Calculate syncopations

        // quarter_note = 60f / bpm;
        // whole_note = quarter_note * 4;
        measure_length = 240f / bpm;

        four_beat = measure_length / 16f;

        three_beat = measure_length / 6f;
    }

    void Update()
    {
        game_time += Time.deltaTime;

        // Phasing
        int phase = (Mathf.FloorToInt(game_time / measure_length) / phase_length);
        if (currentPhaseB && phase % 2 == 0) // Even Phase
        {
            ChangePhase(false); // Change to Phase A
        } else if (!currentPhaseB && phase % 2 == 1) // Odd Phase
        {
            ChangePhase(true); // Change to Phase B
        }

        // Sound metronome
        if (metronome && (
                (!three_time && game_time % (measure_length / 4) <= 0.01)
                || (three_time && game_time % (measure_length / 3) <= 0.01)
            ))
        {
            audio_source.clip = metronome_sound;
            audio_source.Play();
        }
    }

    private void ChangePhase(bool phaseB)
    {
        currentPhaseB = phaseB;

        // Change Enemies
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseA"))
        {
            // Change visibility
            obj.GetComponent<Renderer>().enabled = !phaseB;

            // Change physics
            if (!phaseB)
                obj.layer = LayerMask.NameToLayer("ActiveEnemy");
            else
                obj.layer = LayerMask.NameToLayer("InactiveEnemy");

        }

        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("PhaseB"))
        {
            // Change visibility
            obj.GetComponent<Renderer>().enabled = phaseB;

            // Change physics
            if (phaseB)
                obj.layer = LayerMask.NameToLayer("ActiveEnemy");
            else
                obj.layer = LayerMask.NameToLayer("InactiveEnemy");
        }
    }

    public int HitBeat()
    {
        // Get distance from last and next beat
        float four_distance = Math.Min(game_time % four_beat, four_beat - (game_time % four_beat)),
            three_distance = Math.Min(game_time % three_beat, three_beat - (game_time % three_beat));

        // Check if distance from beat is within margin and if current beat is consistent with measure
        if ((!three_time && four_distance < margin) || (three_time && three_distance < margin))
        {
            Debug.Log("\tSuccess! " + four_distance + " away from target");
            return ++consecutive_hits;
        }

        Debug.Log("\tNot on beat");
        return (consecutive_hits = 0);
    }
}