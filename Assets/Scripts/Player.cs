using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
[RequireComponent(typeof(AudioSource))]

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    #region Movement
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 700f;

    private Rigidbody2D rigidbody;
    private PlayerInputActions controls;
    private Camera camera;

    private Vector2 moveInput;
    #endregion

    #region Health
    [Header("Health")]
    [SerializeField, Min(1), Tooltip("Amount of failed shots it takes to kill the player")]
    private int life = 5;
    [SerializeField, Min(0.1f), Tooltip("Duration failed shots count against the player")]
    private double failDuration = 3.0;

    [Header("Damage Settings")]
    [SerializeField, Tooltip("The screen to flash when player damages themselves")]
    private GameObject damageScreen;
    [SerializeField, Tooltip("The color to set the damageScreen to")]
    private Color flashColor = new(1f, 0f, 0f, 0.4f);

    [SerializeField, Tooltip("The duration of the flash")]
    private float flashDuration = 0.2f;

    private Image image;
    private Coroutine flashCoroutine;

    [SerializeField, Tooltip("The screen to show when the player dies")]
    private GameObject deathScreen;

    private bool isDead = false;

    private readonly List<double> failedShotTimes = new(); // Timestamps of failed shots

    /// <summary>
    /// Register a failed shot with a timestamp of the current game time
    /// </summary>
    private void RegisterFailedShot()
    {
        double currentTime = GameSystem.Instance.TimeInSeconds;

        // Remove failures outside the time window
        failedShotTimes.RemoveAll(
            time => time < currentTime - failDuration
        );

        // Record this failure
        failedShotTimes.Add(currentTime);

        // Check whether the player has accumulated enough failures
        if (failedShotTimes.Count >= life)
        {
            Die();
        }
        
        // Restart the flash if another failure occurs
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    /// <summary>
    /// Flashes the damageScreen with the flashColor for the length of the flashDuration.
    /// </summary>
    /// <returns></returns>
    private IEnumerator FlashRoutine()
    {
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / flashDuration
            );

            Color color = flashColor;

            color.a = Mathf.Lerp(
                flashColor.a,
                0f,
                progress
            );

            image.color = color;

            yield return null;
        }

        SetDamageScreenAlpha(0f);
        flashCoroutine = null;
    }

    /// <summary>
    /// Set the current alpha value of the damageScreen.
    /// </summary>
    /// <param name="alpha">The alpha value for the color of the damageScreen.</param>
    private void SetDamageScreenAlpha(float alpha)
    {
        Color color = flashColor;
        color.a = alpha;
        image.color = color;
    }

    /// <summary>
    /// Kill the player, pausing the game and showing the deathScreen.
    /// </summary>
    private void Die()
    {
        if (isDead) return;

        isDead = true;

        deathScreen.SetActive(true);

        Debug.Log("Player has died");

        Time.timeScale = 0f;
    }
    #endregion

    #region Firing
    [Header("Firing")]
    [SerializeField, Tooltip("The prefab for the projectile")]
    private GameObject projectilePrefab;
    [SerializeField, Tooltip("The audio clip for when the player fires - do not use audio with empty time at the beginning!")]
    private AudioClip fireClip;

    private bool nextFireLeft = true;

    /// <summary>
    /// Fire a projectile, hitting the bit and playing the fire clip.
    /// </summary>
    private void Fire()
    {
        // Determine if on beat
        bool failedShot = GameSystem.Instance.HitBeat() == 0;

        // Create projectile
        Vector3 mousePos = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mousePos.z = 0f;

        Vector2 dir = mousePos - transform.position;

        GameObject projectileObject = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        Projectile projectile = projectileObject.GetComponent<Projectile>();
        Rigidbody2D projectileRigidbody = projectileObject.GetComponent<Rigidbody2D>();
        projectileRigidbody.linearVelocity = Vector2.Normalize(dir) * projectile.speed;

        // Play fire clip
        audioSource.clip = fireClip;
        audioSource.Play();

        // Register shot if failed
        if (failedShot)
            RegisterFailedShot();
    }
    #endregion

    private AudioSource audioSource;

    private void Awake()
    {
        // Check prefabs
        if (projectilePrefab == null) Debug.LogError("Player does not have projectile prefab loaded!");
        if (deathScreen == null) Debug.LogError("Player does not have death screen prefab loaded!");

        // Set up damage screen
        image = damageScreen.GetComponent<Image>();

        image.raycastTarget = false; // Prevents from interfering with clicks
        
        SetDamageScreenAlpha(0f);

        // Set up death screen
        deathScreen.SetActive(false);

        // Set up movement constants
        rigidbody = GetComponent<Rigidbody2D>();
        controls = new PlayerInputActions();
        camera = Camera.main;

        controls.Player.Move.performed += ctx =>
        {
            moveInput = ctx.ReadValue<Vector2>();
        };

        controls.Player.Move.canceled += ctx =>
        {
            moveInput = Vector2.zero;
        };

        // Set audio source
        audioSource = GetComponent<AudioSource>();

        // Set time scale
        Time.timeScale = 1f;
    }

    private void Start()
    {
        // Set player in GameSystem
        GameSystem.Instance.SetPlayer(gameObject);
    }

    private void OnEnable()
    {
        controls.Enable();
    }

    private void OnDisable()
    {
        controls.Disable();
    }

    private void Update()
    {
        // Check for restarting game
        if (isDead && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
        {
            GameSystem.Instance.Restart();

            return;
        } else if (isDead) return;

        Vector3 mousePos = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mousePos.z = 0f;

        Vector2 dir = mousePos - transform.position;
        
        // Rotate player
        Quaternion targetRot = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, targetRot, rotationSpeed * Time.deltaTime
        );

        // Handle firing alternating between left and right click
        if (Mouse.current.leftButton.wasPressedThisFrame && nextFireLeft)
        {
            Fire();

            nextFireLeft = false;
        } else if (Mouse.current.rightButton.wasPressedThisFrame && !nextFireLeft)
        {
            Fire();

            nextFireLeft = true;
        }
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        rigidbody.linearVelocity = moveInput * moveSpeed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;

        Collider2D collider = collision.collider;

        if ((collider.CompareTag("PhaseA") && !GameSystem.Instance.IsPhaseB()) || (collider.CompareTag("PhaseB") && GameSystem.Instance.IsPhaseB()))
            Die();
    }

}