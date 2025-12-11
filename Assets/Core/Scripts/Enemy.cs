using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public class Enemy : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("El objetivo que este enemigo perseguirá. Asigna el jugador aquí.")]
    [SerializeField] private Transform playerTransform;

    [Header("Parámetros de Movimiento")]
    [Tooltip("La velocidad máxima del enemigo.")]
    [SerializeField] private float chaseSpeed = 3f;
    [Tooltip("La distancia a la que el enemigo se detendrá del jugador.")]
    [SerializeField] private float stoppingDistance = 1.5f;

    [Header("Detección")]
    [Tooltip("Radio de visión del enemigo.")]
    [SerializeField] private float detectionRadius = 5f;
    [Tooltip("Capas que bloquean la visión del enemigo (paredes, obstáculos).")]
    [SerializeField] private LayerMask obstacleMask;
    [Tooltip("Frecuencia de chequeo de visión en segundos (menor = más preciso pero más costoso).")]
    [SerializeField] private float detectionCheckDelay = 0.2f;

    // Referencias a componentes cacheadas.
    private Rigidbody2D rb;
    private Animator animator;

    // Variables de estado
    private Vector2 moveDirection;
    private Vector2 lastMoveDirection;
    private bool canSeePlayer;
    private Vector3? lastKnownPosition; // Nullable para saber si tenemos una posición válida
    private bool isSearching;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        if (playerTransform == null)
        {
            Debug.LogError("PlayerTransform no está asignado en el enemigo: " + gameObject.name + ". El script se desactivará.");
            enabled = false;
            return;
        }

        // Iniciamos la corrutina de detección optimizada
        StartCoroutine(CheckForPlayerRoutine());
    }

    // Corrutina para chequear visión periódicamente (Optimización)
    private IEnumerator CheckForPlayerRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(detectionCheckDelay);

        while (true)
        {
            CheckFieldOfView();
            yield return wait;
        }
    }

    private void CheckFieldOfView()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer < detectionRadius)
        {
            Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
            
            // Lanzamos un Raycast hacia el jugador
            // Usamos RaycastAll para poder filtrar nuestro propio collider si es necesario
            RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, directionToPlayer, distanceToPlayer, obstacleMask);

            bool obstacleFound = false;
            foreach (var hit in hits)
            {
                if (hit.collider != null && hit.collider.gameObject != gameObject)
                {
                    obstacleFound = true;
                    break;
                }
            }

            if (obstacleFound)
            {
                canSeePlayer = false;
            }
            else
            {
                canSeePlayer = true;
                lastKnownPosition = playerTransform.position;
                isSearching = false;
            }
        }
        else
        {
            canSeePlayer = false;
        }
    }

    // Update es para la lógica visual (animación).
    void Update()
    {
        UpdateAnimator();
    }

    // FixedUpdate es para la lógica de físicas (movimiento).
    void FixedUpdate()
    {
        if (PauseController.IsGamePaused)
        {
            StopMoving();
            return;
        }

        if (playerTransform == null)
        {
            StopMoving();
            return;
        }

        if (canSeePlayer)
        {
            // ESTADO: PERSECUCIÓN
            MoveTowards(playerTransform.position);
        }
        else if (lastKnownPosition.HasValue)
        {
            // ESTADO: BÚSQUEDA
            float distanceToTarget = Vector2.Distance(transform.position, lastKnownPosition.Value);

            if (distanceToTarget > 0.5f)
            {
                isSearching = true;
                MoveTowards(lastKnownPosition.Value);
            }
            else
            {
                lastKnownPosition = null;
                isSearching = false;
                StopMoving();
            }
        }
        else
        {
            // ESTADO: IDLE
            StopMoving();
        }
    }

    private void MoveTowards(Vector3 targetPos)
    {
        Vector2 direction = (targetPos - transform.position);
        float distance = direction.magnitude;

        float effectiveStoppingDistance = isSearching ? 0.1f : stoppingDistance;

        if (distance > effectiveStoppingDistance)
        {
            moveDirection = direction.normalized;
            rb.linearVelocity = moveDirection * chaseSpeed;
            lastMoveDirection = moveDirection;
        }
        else
        {
            StopMoving();
        }
    }

    private void StopMoving()
    {
        moveDirection = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
    }

    /// Actualiza el Animator basándose en la dirección de movimiento.
    private void UpdateAnimator()
    {
        bool isWalking = moveDirection.sqrMagnitude > 0.01f;
        animator.SetBool("IsWalking", isWalking);

        if (isWalking)
        {
            animator.SetFloat("InputX", moveDirection.x);
            animator.SetFloat("InputY", moveDirection.y);
            
            // Actualizamos también LastInput para mantener consistencia
            animator.SetFloat("LastInputX", moveDirection.x);
            animator.SetFloat("LastInputY", moveDirection.y);
        }
        else
        {
            animator.SetFloat("InputX", lastMoveDirection.x);
            animator.SetFloat("InputY", lastMoveDirection.y);
            animator.SetFloat("LastInputX", lastMoveDirection.x);
            animator.SetFloat("LastInputY", lastMoveDirection.y);
        }
    }

    // --- NUEVO: Iniciar batalla al colisionar con el jugador ---
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<PlayerHealth>() != null)
        {
            if (BattleManager.Instance != null)
            {
                Debug.Log("Player collided with enemy. Starting battle.");
                BattleManager.Instance.StartBattle(this);
            }
            else
            {
                Debug.LogError("BattleManager.Instance is not found in the scene!");
            }
        }
    }

    // Visualización del radio de detección en el Editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (lastKnownPosition.HasValue)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(lastKnownPosition.Value, 0.5f);
            Gizmos.DrawLine(transform.position, lastKnownPosition.Value);
        }
    }
}