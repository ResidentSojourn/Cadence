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

    // Update is called once per frame
    void Update()
    {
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
    }
}
