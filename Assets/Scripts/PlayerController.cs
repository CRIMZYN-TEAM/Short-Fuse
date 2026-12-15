using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class PlayerController : MonoBehaviour
{
    // INPUT REFERENCES
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference bombAction;
    [SerializeField] private InputActionReference detonateAction;

    // PLAYER REFERENCES
    [SerializeField] private ShortstuffRagdoll ragdollPrefab;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private Transform bombSpawnPoint;
    [SerializeField] private TMP_Text bombCounterText;

    // CHARACTER ARTWORK
    [SerializeField] private SpriteRenderer characterSprite;
    [SerializeField] private bool spriteFacesRight = true;

    // PHYSICS
    private Rigidbody2D rb;
    private Vector2 standingColliderSize;
    private Vector2 standingColliderOffset;
    private Collider2D[] playerColliders;

    // PLAYER STATE
    private float moveInput;
    private bool jumpRequested;
    private bool grounded;
    private bool stunned;
    private ShortstuffRagdoll activeRagdoll;
    private Coroutine recoveryRoutine;

    public int FacingDirection { get; private set; } = 1;

    // STUN SETTINGS
    [SerializeField] private float minimumStunTime = 1.5f;
    [SerializeField] private float maximumStunTime = 4f;
    [SerializeField] private float recoveryCheckRadius = 0.22f;
    [SerializeField] private float recoveryHeight = 0.15f;

    // MOVEMENT SETTINGS
    [Range(1f, 12f)]
    [SerializeField] private float moveSpeed = 6f;

    [Range(1f, 100f)]
    [SerializeField] private float acceleration = 40f;

    [Range(1f, 20f)]
    [SerializeField] private float jumpForce = 10f;

    [Range(0f, 1f)]
    [SerializeField] private float airControl = 0.3f;

    [Range(0.05f, 0.5f)]
    [SerializeField] private float groundCheckRadius = 0.15f;

    private float currentSpeed;

    // BOMB SETTINGS
    [Range(1, 10)]
    [SerializeField] private int maxBombs = 3;

    [SerializeField] private float throwForce = 9f;

    [Range(0f, 90f)]
    [SerializeField] private float throwAngle = 40f;

    [SerializeField] private float throwSpin = 360f;

    private int currentBombs;
    private Bomb activeBomb;

    // SETUP
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerColliders = GetComponentsInChildren<Collider2D>();

        if (characterSprite == null)
        {
            characterSprite = GetComponentInChildren<SpriteRenderer>();
        }

        currentBombs = maxBombs;

        Collider2D mainCollider = GetComponent<Collider2D>();

        if (mainCollider != null)
        {
            standingColliderSize = mainCollider.bounds.size;
            standingColliderOffset =
                (Vector2)(mainCollider.bounds.center - transform.position);
        }
    }

    private void Start()
    {
        UpdateBombUI();
        UpdateSpriteDirection();
    }

    // INPUT ENABLE / DISABLE
    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
        bombAction.action.Enable();

        jumpAction.action.performed += OnJump;
        bombAction.action.performed += OnBomb;

        if (detonateAction != null)
        {
            detonateAction.action.Enable();
            detonateAction.action.performed += OnDetonate;
        }
    }

    private void OnDisable()
    {
        jumpAction.action.performed -= OnJump;
        bombAction.action.performed -= OnBomb;

        moveAction.action.Disable();
        jumpAction.action.Disable();
        bombAction.action.Disable();

        if (detonateAction != null)
        {
            detonateAction.action.performed -= OnDetonate;
            detonateAction.action.Disable();
        }

        if (activeBomb != null)
        {
            activeBomb.Exploded -= OnBombExploded;
        }
    }

    // INPUT
    private void Update()
    {
        if (stunned) return;

        moveInput = moveAction.action.ReadValue<Vector2>().x;

        if (moveInput > 0.1f)
        {
            FacingDirection = 1;
        }
        else if (moveInput < -0.1f)
        {
            FacingDirection = -1;
        }

        UpdateSpriteDirection();
    }

    private void UpdateSpriteDirection()
    {
        if (characterSprite != null)
        {
            characterSprite.flipX = spriteFacesRight
                ? FacingDirection < 0
                : FacingDirection > 0;
        }
    }

    // PHYSICS
    private void FixedUpdate()
    {
        if (stunned) return;

        CheckGround();
        HandleAcceleration();
        HandleMovement();
        HandleJump();
    }

    private void CheckGround()
    {
        grounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        ) != null;
    }

    // MOVEMENT
    private float CalculateAcceleration()
    {
        if (grounded)
        {
            return acceleration;
        }

        return acceleration * airControl;
    }

    private void HandleAcceleration()
    {
        float targetSpeed = moveInput * moveSpeed;
        float currentAcceleration = CalculateAcceleration();

        currentSpeed = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetSpeed,
            currentAcceleration * Time.fixedDeltaTime
        );
    }

    private void HandleMovement()
    {
        rb.linearVelocity = new Vector2(
            currentSpeed,
            rb.linearVelocity.y
        );
    }

    // JUMPING
    private void OnJump(InputAction.CallbackContext context)
    {
        if (stunned) return;

        jumpRequested = true;
    }

    private void HandleJump()
    {
        if (jumpRequested)
        {
            rb.AddForce(
                Vector2.up * jumpForce,
                ForceMode2D.Impulse
            );
        }

        jumpRequested = false;
    }

    // BOMB INPUT
    private void OnBomb(InputAction.CallbackContext context)
    {
        if (stunned) return;

        ThrowBomb();
    }

    private void OnDetonate(InputAction.CallbackContext context)
    {
        if (stunned) return;

        if (activeBomb != null)
        {
            activeBomb.Detonate();
        }
    }

    // THROWING BOMBS
    private void ThrowBomb()
    {
        if (activeBomb != null) return;
        if (currentBombs <= 0) return;

        float radians = throwAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            FacingDirection * Mathf.Cos(radians),
            Mathf.Sin(radians)
        );

        GameObject instance = Instantiate(
            bombPrefab,
            bombSpawnPoint.position,
            Quaternion.identity
        );

        Bomb bomb = instance.GetComponent<Bomb>();

        if (bomb == null)
        {
            Debug.LogError("The Bomb prefab is missing its Bomb script.");
            Destroy(instance);
            return;
        }

        activeBomb = bomb;
        activeBomb.Exploded += OnBombExploded;

        bomb.Launch(
            direction * throwForce,
            -FacingDirection * throwSpin
        );

        currentBombs--;
        UpdateBombUI();
    }

    // ACTIVE BOMB EVENT
    private void OnBombExploded(Bomb bomb)
    {
        if (activeBomb == bomb)
        {
            activeBomb.Exploded -= OnBombExploded;
            activeBomb = null;
        }
    }

    // BOMB INVENTORY
    public void RefillBombs()
    {
        currentBombs = maxBombs;
        UpdateBombUI();
    }

    private void UpdateBombUI()
    {
        if (bombCounterText != null)
        {
            bombCounterText.text = "BOMBS: " + currentBombs;
        }
    }

    // RAGDOLL ACTIVATION
    public void ReceiveExplosion(Vector2 explosionOrigin, Vector2 impulse)
    {
        if (stunned) return;

        stunned = true;

        Vector2 previousVelocity = rb.linearVelocity;

        activeRagdoll = Instantiate(
            ragdollPrefab,
            transform.position,
            Quaternion.identity
        );

        activeRagdoll.Activate(
            previousVelocity,
            impulse,
            explosionOrigin
        );

        if (characterSprite != null)
        {
            characterSprite.enabled = false;
        }

        foreach (Collider2D col in playerColliders)
        {
            col.enabled = false;
        }

        rb.simulated = false;

        moveInput = 0f;
        jumpRequested = false;

        recoveryRoutine = StartCoroutine(RecoverWhenReady());
    }

    // RAGDOLL RECOVERY
    
    private IEnumerator RecoverWhenReady()
    {
        yield return new WaitForSeconds(minimumStunTime);

        float elapsed = minimumStunTime;

        while (activeRagdoll != null)
        {
            Vector2 torsoPosition = activeRagdoll.TorsoPosition;

            bool nearGround = Physics2D.OverlapCircle(
                torsoPosition + Vector2.down * 0.55f,
                recoveryCheckRadius,
                groundLayer
            ) != null;

            bool slowEnough = activeRagdoll.TorsoSpeed < 2f;

            if (nearGround && (slowEnough || elapsed >= maximumStunTime))
            {
                Vector2 candidate =
                    torsoPosition + Vector2.up * recoveryHeight;

                Collider2D[] overlaps = Physics2D.OverlapBoxAll(
                    candidate + standingColliderOffset,
                    standingColliderSize,
                    0f
                );

                bool blocked = false;

                foreach (Collider2D col in overlaps)
                {
                    if (col.transform == activeRagdoll.transform ||
                        col.transform.IsChildOf(activeRagdoll.transform))
                    {
                        continue;
                    }

                    if ((groundLayer.value & (1 << col.gameObject.layer)) != 0)
                    {
                        continue;
                    }

                    if (col.isTrigger) continue;

                    blocked = true;
                    break;
                }

                if (!blocked)
                {
                    FinishRecovery(candidate);
                    yield break;
                }
            }

            elapsed += 0.1f;
            yield return new WaitForSeconds(0.1f);
        }
    }


    private void FinishRecovery(Vector2 position)
    {
        Destroy(activeRagdoll.gameObject);
        activeRagdoll = null;

        transform.position = position;

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        foreach (Collider2D col in playerColliders)
        {
            col.enabled = true;
        }

        if (characterSprite != null)
        {
            characterSprite.enabled = true;
        }

        currentSpeed = 0f;
        moveInput = 0f;
        jumpRequested = false;
        recoveryRoutine = null;
        stunned = false;
    }

    // GIZMOS
    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }

    public void Respawn(Vector2 position)
    {
        // Stop ragdoll recovery.
        if (recoveryRoutine != null)
        {
            StopCoroutine(recoveryRoutine);
        }

        recoveryRoutine = null;

        // Remove the ragdoll.
        if (activeRagdoll != null)
        {
            activeRagdoll.gameObject.SetActive(false);
            Destroy(activeRagdoll.gameObject);
        }

        activeRagdoll = null;

        // Remove the active bomb.
        if (activeBomb != null)
        {
            activeBomb.Exploded -= OnBombExploded;
            activeBomb.gameObject.SetActive(false);
            Destroy(activeBomb.gameObject);
        }

        activeBomb = null;

        // Reset movement.
        moveInput = 0f;
        currentSpeed = 0f;
        jumpRequested = false;
        grounded = false;
        stunned = false;

        // Reset position and physics.
        rb.simulated = false;

        transform.position = new Vector3(
            position.x, position.y, transform.position.z);

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // Restore the player.
        foreach (Collider2D col in playerColliders)
        {
            col.enabled = true;
        }

        if (characterSprite != null)
        {
            characterSprite.enabled = true;
        }

        RefillBombs();
    }
}