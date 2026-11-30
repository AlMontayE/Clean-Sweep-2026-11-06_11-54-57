
using UnityEngine;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Status")]
    [SerializeField] private int enemiesRemaining;

    private EnemyHealth[] enemies;
    private PlayerHealth playerHealth;
    private bool missionComplete = false;

    void Start()
    {
        enemies = FindObjectsByType<EnemyHealth>(
            FindObjectsSortMode.None
        );

        playerHealth = FindFirstObjectByType<PlayerHealth>();

        enemiesRemaining = enemies.Length;

        if (enemiesRemaining == 0)
        {
            Debug.LogWarning("No enemies found in mission!");
        }
    }

    void Update()
    {
        if (missionComplete || enemies.Length == 0)
            return;

        // Do not complete the mission if the player died
        if (playerHealth == null || playerHealth.IsDead)
            return;

        int alive = 0;


        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy != null &&
                enemy.gameObject.activeInHierarchy &&
                !enemy.IsDead)
            {
                alive++;
            }
        }


        enemiesRemaining = alive;

        if (enemiesRemaining == 0)
        {
            CompleteMission();
        }
    }

    void CompleteMission()
    {
        missionComplete = true;
        Debug.Log("MISSION COMPLETE! All hostiles eliminated.");
    }
}

