using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // REFERENCES

    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;


    // PLAYER INPUT

    private float moveInput;
    private bool jumpRequested;
    private bool grounded;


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


    // SETUP

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();

        jumpAction.action.performed += OnJump;
    }

    private void OnDisable()
    {
        jumpAction.action.performed -= OnJump;

        moveAction.action.Disable();
        jumpAction.action.Disable();
    }


    // INPUT

    private void Update()
    {
        moveInput = moveAction.action.ReadValue<Vector2>().x;
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        jumpRequested = true;
    }


    // PHYSICS

    private void FixedUpdate()
    {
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

    private void HandleJump()
    {
        if (jumpRequested && grounded)
        {
            rb.AddForce(
                Vector2.up * jumpForce,
                ForceMode2D.Impulse
            );
        }

        jumpRequested = false;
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
}