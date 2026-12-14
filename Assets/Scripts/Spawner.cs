using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    [SerializeField, Tooltip("The enemy prefab for phase A")]
    private GameObject enemyA;
    [SerializeField, Tooltip("The enemy prefab for phase B")]
    private GameObject enemyB;

    [Header("Spawn Settings")]
    [SerializeField, Min(0.1f), Tooltip("The interval between spawning for the very beginning of the round")]
    private float startingInterval = 5f;

    [SerializeField, Min(0.1f), Tooltip("The interval between spawning at the very end of the round")]
    private float endingInterval = 1f;

    private double nextSpawnTime;

    private bool spawnEnemyA = true;

    /// <summary>
    /// Spawn an enemy in the current phase.
    /// </summary>
    /// <returns>Whether the enemy was successfully spawned</returns>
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

        Enemy enemyScript = enemy.GetComponent<Enemy>();

        enemyScript.SetPhaseActive(isActive);

        // Alternate enemy types
        spawnEnemyA = !spawnEnemyA;

        return true;
    }

    private void Start()
    {
        // Randomize the initial spawn delay
        float initialDelay = Random.Range(
            endingInterval,
            startingInterval
        );

        nextSpawnTime =
            GameSystem.Instance.TimeInSeconds + initialDelay;
    }

    private void Update()
    {
        if (GameSystem.Instance.IsGameOver) return;

        double gameTime = GameSystem.Instance.TimeInSeconds;

        // Calculate game progression (0 to 1)
        float progress = Mathf.Clamp01(
            (float) (gameTime / GameSystem.Instance.K_FullTime)
        );

        // Calculate spawn interval based on game progression
        float currentInterval = Mathf.Lerp(
            startingInterval,
            endingInterval,
            progress
        );

        // Check whether it is time to spawn
        if (gameTime >= nextSpawnTime)
        {
            if (SpawnEnemy())
                nextSpawnTime = gameTime + currentInterval;
        }
    }

}