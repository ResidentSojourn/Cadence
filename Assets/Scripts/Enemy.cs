using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{

    private Transform target;
    private NavMeshAgent nav_agent;

    void Start()
    {
        nav_agent = GetComponent<NavMeshAgent>();
        nav_agent.updateRotation = false;
        nav_agent.updateUpAxis = false;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        originalAlpha = spriteRenderer.color.a;
    }

    void Update()
    {
        // Set target and rotation for navigation
        if (target != null)
        {
            nav_agent.SetDestination(target.position);

            // Rotate towards player
            Vector2 direction = target.position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            transform.rotation = Quaternion.Euler(0, 0, angle);
        } else
        {
            target = GameSystem.Instance.getPlayer().transform;
        }

        // Set fade based on phase
        currentAlpha = Mathf.MoveTowards(
            currentAlpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );

        Color color = spriteRenderer.color;

        // Preserve the original alpha and RGB tint.
        color.a = originalAlpha * currentAlpha;

        spriteRenderer.color = color;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Projectile"))
        {
            Destroy(other);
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
