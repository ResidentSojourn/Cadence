using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject enemyA;
    [SerializeField] private GameObject enemyB;

    [Header("Spawn Settings")]
    [SerializeField, Min(0.1f)]
    private float startingInterval = 5f;

    [SerializeField, Min(0.1f)]
    private float minimumInterval = 1f;

    private double nextSpawnTime;

    private bool spawnEnemyA = true;

    private void Start()
    {
        // Randomize the initial spawn delay.
        float initialDelay = Random.Range(
            minimumInterval,
            startingInterval
        );

        nextSpawnTime =
            GameSystem.Instance.time_in_seconds + initialDelay;
    }

    private void Update()
    {
        if (GameSystem.Instance.IsGameOver) return;

        double gameTime = GameSystem.Instance.time_in_seconds;

        // Calculate game progression (0 to 1).
        float progress = Mathf.Clamp01(
            (float)(gameTime / GameSystem.Instance.FULL_TIME)
        );

        // Calculate spawn interval based on game progression.
        float currentInterval = Mathf.Lerp(
            startingInterval,
            minimumInterval,
            progress
        );

        // Check whether it is time to spawn.
        if (gameTime >= nextSpawnTime)
        {
            if (SpawnEnemy())
            {
                nextSpawnTime = gameTime + currentInterval;
            }
        }
    }

    private bool SpawnEnemy()
    {
        GameObject prefab = spawnEnemyA ? enemyA : enemyB;

        bool isPhaseA = spawnEnemyA;

        GameObject enemy = Instantiate(
            prefab,
            transform.position,
            transform.rotation
        );

        bool phaseB = GameSystem.Instance.IsPhaseB();

        bool isActive = isPhaseA ? !phaseB : phaseB;

        string layerName = isActive
            ? "ActiveEnemy"
            : "InactiveEnemy";

        int layer = LayerMask.NameToLayer(layerName);

        Enemy enemyScript = enemy.GetComponent<Enemy>();

        enemyScript.SetPhaseActive(isActive);

        // Alternate enemy types.
        spawnEnemyA = !spawnEnemyA;

        return true;
    }
}