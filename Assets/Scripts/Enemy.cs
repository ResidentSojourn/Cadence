using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    private Transform target;
    private NavMeshAgent nav_agent;
    private Rigidbody2D rb;

    private void Awake()
    {
        // Navigation
        nav_agent = GetComponent<NavMeshAgent>();
        nav_agent.updatePosition = false;
        nav_agent.updateRotation = false;
        nav_agent.updateUpAxis = false;

        rb = GetComponent<Rigidbody2D>();

        // Set up fading for phasing
        spriteRenderer = GetComponent<SpriteRenderer>();

        originalAlpha = spriteRenderer.color.a;
    }

    void Update()
    {
        // Set target for navigation
        if (target == null)
        {
            if (GameSystem.Instance.getPlayer() != null)
            {
                target = GameSystem.Instance.getPlayer().transform;
            }
        }

        if (target != null && nav_agent.isOnNavMesh)
        {
            nav_agent.SetDestination(target.position);
        }

        // Set fade based on phase
        currentAlpha = Mathf.MoveTowards(
            currentAlpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );

        Color color = spriteRenderer.color;

        color.a = originalAlpha * currentAlpha;

        spriteRenderer.color = color;
    }

    private void FixedUpdate()
    {
        if (!nav_agent.isOnNavMesh || target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Synchronize NavMeshAgent with the physics position
        nav_agent.nextPosition = new Vector3(
            rb.position.x,
            rb.position.y,
            transform.position.z
        );

        // Get the desired movement from the NavMeshAgent
        Vector3 desiredVelocity = nav_agent.desiredVelocity;

        // Set Rigidbody2D to handle movement and collision
        rb.linearVelocity = (Vector2) desiredVelocity;

        // Rotate towards player
        Vector2 direction = (Vector2) (target.position - transform.position);

        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            rb.MoveRotation(angle);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Collider2D collider = collision.collider;

        if (collider.CompareTag("Projectile"))
        {
            Destroy(collider.gameObject);
            Destroy(gameObject);
        }
    }

    #region Fading
    [Header("Appearance")]
    [SerializeField, Range(0f, 1f)]
    private float previewAlpha = 0.25f;

    [SerializeField]
    private float fadeSpeed = 4f;

    private SpriteRenderer spriteRenderer;

    private float originalAlpha;
    private float currentAlpha = 1f;
    private float targetAlpha = 1f;

    public void SetPhaseActive(bool active)
    {
        targetAlpha = active ? 1f : previewAlpha;
    }
    #endregion
}
