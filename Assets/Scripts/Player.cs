using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(AudioSource))]

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    private AudioSource audio_source;

    // Movement Parameters
    [SerializeField] private float move_speed = 5f;
    [SerializeField] private float rotation_speed = 700f;

    // Movement Constants
    private Rigidbody2D rb;
    private PlayerInputActions controls;
    private Camera camera;

    // Movement Variables
    private Vector2 moveInput;

    // Projectile Constants
    [SerializeField] private GameObject projectile_prefab;
    [SerializeField] private AudioClip fire_sound;

    // Projectile Variables
    private bool nextFireLeft = true;

    // Player death
    [SerializeField] private GameObject deathScreen;
    private bool isDead = false;

    private void Awake()
    {
        // Check prefabs
        if (projectile_prefab == null) Debug.LogError("Player does not have projectile prefab loaded!");
        if (deathScreen == null) Debug.LogError("Player does not have death screen prefab loaded!");

        // Set up death screen
        deathScreen.SetActive(false);

        // Set up movement constants
        rb = GetComponent<Rigidbody2D>();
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
        audio_source = GetComponent<AudioSource>();

        // Set time scale
        Time.timeScale = 1f;
    }

    private void Start()
    {
        // Set player in GameSystem
        GameSystem.Instance.setPlayer(gameObject);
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
            transform.rotation, targetRot, rotation_speed * Time.deltaTime
        );

        // Handle firing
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

        rb.linearVelocity = moveInput * move_speed;
    }

    private void Fire()
    {
        // Determine if on beat
        int multiplier = GameSystem.Instance.HitBeat();

        // Create projectile
        Vector3 mousePos = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mousePos.z = 0f;

        Vector2 dir = mousePos - transform.position;

        GameObject projectileGO = Instantiate(projectile_prefab, transform.position, Quaternion.identity);
        Projectile projectile = projectileGO.GetComponent<Projectile>();
        Rigidbody2D projectileRB = projectileGO.GetComponent<Rigidbody2D>();
        projectileRB.linearVelocity = Vector2.Normalize(dir) * projectile.speed;

        // Play fire
        audio_source.clip = fire_sound;
        audio_source.Play();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;

        Collider2D collider = collision.collider;

        if ((collider.CompareTag("PhaseA") && !GameSystem.Instance.IsPhaseB()) || (collider.CompareTag("PhaseB") && GameSystem.Instance.IsPhaseB()))
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;

        deathScreen.SetActive(true);

        Debug.Log("Player has died");

        Time.timeScale = 0f; // Freeze the game
    }

}