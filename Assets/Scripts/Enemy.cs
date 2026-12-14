using UnityEngine;
using UnityEngine.AI;
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class Enemy : MonoBehaviour
{
    private Transform target;
    private NavMeshAgent navAgent;
    private Rigidbody2D rigidbody;

    private void Awake()
    {
        // Navigation
        navAgent = GetComponent<NavMeshAgent>();
        navAgent.updatePosition = false;
        navAgent.updateRotation = false;
        navAgent.updateUpAxis = false;

        rigidbody = GetComponent<Rigidbody2D>();

        // Set up fading for phasing
        spriteRenderer = GetComponent<SpriteRenderer>();

        originalAlpha = spriteRenderer.color.a;
    }

    void Update()
    {
        // Set target for navigation
        if (target == null)
        {
            if (GameSystem.Instance.GetPlayer() != null)
            {
                target = GameSystem.Instance.GetPlayer().transform;
            }
        }

        if (target != null && navAgent.isOnNavMesh)
        {
            navAgent.SetDestination(target.position);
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
        // Reset velocity if lost
        if (!navAgent.isOnNavMesh || target == null)
        {
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        // Synchronize agent with the physics position
        navAgent.nextPosition = new Vector3(
            rigidbody.position.x,
            rigidbody.position.y,
            transform.position.z
        );

        // Move rigid body according to navigation agent
        Vector3 desiredVelocity = navAgent.desiredVelocity;

        rigidbody.linearVelocity = (Vector2) desiredVelocity;

        // Rotate towards player
        Vector2 direction = (Vector2) (target.position - transform.position);

        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            rigidbody.MoveRotation(angle);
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
    [Header("Phase Changes")]
    [SerializeField, Range(0f, 1f), Tooltip("The out-of-phase alpha value")]
    private float previewAlpha = 0.1f;

    [SerializeField, Range(0.1f, 10f), Tooltip("The speed at which the alpha value will change")]
    private float fadeSpeed = 4f;

    private SpriteRenderer spriteRenderer;

    private float originalAlpha;
    private float currentAlpha = 1f;
    private float targetAlpha = 1f;

    /// <summary>
    /// Set the phase for this enemy's collisions and fading.
    /// </summary>
    /// <param name="active">Whether this enemy is in an active phase or not</param>
    public void SetPhaseActive(bool active)
    {
        targetAlpha = active ? 1f : previewAlpha;
    }
    #endregion
}
