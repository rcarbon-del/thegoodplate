using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [Header("Chase Settings")]
    public float detectionRange = 12f;    
    public float attackRange = 2f;        
    public float bgmRange = 15f;           

    [Header("References")]
    public Transform player;
    public Transform playerSpawnPoint;     
    private NavMeshAgent agent;
    private Vector3 originalPosition;

    [Header("Audio & Music")]
    public AudioSource mainBGM;
    public AudioSource enemyBGM;
    public AudioClip enemyDeathSound;

    private static int enemiesChasing = 0;
    private bool isCurrentlyChasing = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        originalPosition = transform.position; // Memorize starting spot

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        // 1. Handle Music Swapping
        HandleMusic(distance);

        // 2. Handle Chasing & Attacking
        if (distance <= detectionRange)
        {
            agent.SetDestination(player.position);

            if (distance <= attackRange)
            {
                KillPlayer();
            }
        }
        else
        {
            // If the player escapes, return to original position
            if (Vector3.Distance(transform.position, originalPosition) > 1f)
            {
                agent.SetDestination(originalPosition);
            }
        }
    }

    private void HandleMusic(float distance)
    {
        bool shouldChase = distance <= bgmRange;

        if (shouldChase && !isCurrentlyChasing)
        {
            isCurrentlyChasing = true;
            enemiesChasing++;
            UpdateBGM();
        }
        else if (!shouldChase && isCurrentlyChasing)
        {
            isCurrentlyChasing = false;
            enemiesChasing--;
            UpdateBGM();
        }
    }

    private void UpdateBGM()
    {
        if (mainBGM == null || enemyBGM == null) return;

        if (enemiesChasing > 0)
        {
            if (!enemyBGM.isPlaying) enemyBGM.Play();
            mainBGM.Pause();
        }
        else
        {
            if (!mainBGM.isPlaying) mainBGM.Play();
            enemyBGM.Pause();
        }
    }

    private void KillPlayer()
    {
        Debug.Log("Player was caught!");

        // Move the player to the spawn point
        if (playerSpawnPoint != null)
        {
            // Unity requires us to temporarily disable the CharacterController to teleport it
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            player.position = playerSpawnPoint.position;
            player.rotation = playerSpawnPoint.rotation;

            if (cc != null) cc.enabled = true;
        }

        // Drop enemy targeting and return to start
        agent.ResetPath();
        agent.SetDestination(originalPosition);
    }

    // ====================== COMBAT / TAKING DAMAGE ======================
    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object hitting us is Food
        if (collision.gameObject.CompareTag("Food"))
        {
            // Check if it hit us fast enough to be a "thrown" weapon instead of a gentle bump
            if (collision.relativeVelocity.magnitude > 5f)
            {
                Die();
            }
        }
    }

    private void Die()
    {
        // Play death sound independent of this object so it isn't cut off when destroyed
        if (enemyDeathSound != null)
        {
            AudioSource.PlayClipAtPoint(enemyDeathSound, transform.position, 1.0f);
        }

        // Clean up music logic before dying
        if (isCurrentlyChasing)
        {
            isCurrentlyChasing = false;
            enemiesChasing--;
            UpdateBGM();
        }

        Destroy(gameObject);
    }

    // Safety fallback in case the enemy is deleted in the editor while playing
    void OnDestroy()
    {
        if (isCurrentlyChasing)
        {
            enemiesChasing--;
            UpdateBGM();
        }
    }
}