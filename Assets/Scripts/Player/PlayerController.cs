using UnityEngine;
using UnityEngine.InputSystem;

namespace NeuroVisitors.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float acceleration = 50f;
        [SerializeField] private float deceleration = 40f;
        [SerializeField] private float airAcceleration = 30f;

        [Header("Jump Settings")]
        [SerializeField] private float jumpForce = 14f;
        [SerializeField] private float jumpCutMultiplier = 0.4f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.15f;
        [SerializeField] private float fallMultiplier = 2.5f;
        [SerializeField] private float maxFallSpeed = 20f;

        [Header("Ground Detection")]
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.6f, 0.1f);
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, 0f);
        [SerializeField] private LayerMask groundLayer;

        [Header("Dash Settings")]
        [SerializeField] private float dashForce = 20f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private float dashCooldown = 1f;

        [Header("Visual Juice")]
        [SerializeField] private GameObject dashEffectPrefab;

        [Header("Dust Effects")]
        [SerializeField] private ParticleSystem dustParticles;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Animator _anim;

        // Input System
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _dashAction;

        // State
        private float _moveInput;
        private bool _isGrounded;
        private bool _wasGrounded;
        private float _coyoteTimeCounter;
        private float _jumpBufferCounter;
        private bool _isJumping;
        private bool _jumpReleased;
        private bool _isFacingRight = true;
        
        private bool _isDashing;
        private float _dashTimeCounter;
        private float _dashCooldownCounter;

        // Animation hashes
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimVerticalVelocity = Animator.StringToHash("VerticalVelocity");
        private static readonly int AnimJumpTrigger = Animator.StringToHash("Jump");
        private static readonly int AnimLandTrigger = Animator.StringToHash("Land");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            // Create input actions directly — no PlayerInput component needed
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _dashAction = new InputAction("Dash", InputActionType.Button);
            _dashAction.AddBinding("<Keyboard>/leftShift");
            _dashAction.AddBinding("<Gamepad>/buttonWest");

            _moveAction.Enable();
            _jumpAction.Enable();
            _dashAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
            _dashAction?.Disable();
            _moveAction?.Dispose();
            _jumpAction?.Dispose();
            _dashAction?.Dispose();
        }

        private void Start()
        {
            // Ensure Rigidbody2D is configured properly
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Update()
        {
            if (_isDashing) return;

            GatherInput();
            HandleCoyoteTime();
            HandleJumpBuffer();
            HandleJump();
            HandleJumpCut();
            HandleDash();
            UpdateAnimator();
            
            if (_dashCooldownCounter > 0) _dashCooldownCounter -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            if (_isDashing) return;

            CheckGrounded();
            ApplyMovement();
            ApplyBetterJumpPhysics();
            ClampFallSpeed();
        }

        #region Input

        private void GatherInput()
        {
            if (_moveAction != null)
            {
                Vector2 moveVector = _moveAction.ReadValue<Vector2>();
                _moveInput = moveVector.x;
            }

            if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                _jumpBufferCounter = jumpBufferTime;
                _jumpReleased = false;
            }

            if (_jumpAction != null && _jumpAction.WasReleasedThisFrame())
            {
                _jumpReleased = true;
            }
        }

        #endregion

        #region Ground Check

        private void CheckGrounded()
        {
            _wasGrounded = _isGrounded;

            Vector2 checkPos = (Vector2)transform.position + groundCheckOffset;
            _isGrounded = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer);

            // Just landed
            if (_isGrounded && !_wasGrounded)
            {
                OnLanded();
            }
        }

        private void OnLanded()
        {
            _isJumping = false;

            if (_anim != null)
            {
                _anim.SetTrigger(AnimLandTrigger);
            }

            // Spawn dust particles on landing
            if (dustParticles != null)
            {
                dustParticles.Play();
            }

        }

        #endregion

        #region Movement

        private void ApplyMovement()
        {
            float targetSpeed = _moveInput * moveSpeed;
            float currentSpeed = _rb.linearVelocity.x;
            float speedDiff = targetSpeed - currentSpeed;

            // Use different acceleration rates for ground vs air
            float accelRate;
            if (_isGrounded)
            {
                accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;
            }
            else
            {
                accelRate = airAcceleration;
            }

            float movement = speedDiff * accelRate * Time.fixedDeltaTime;
            _rb.linearVelocity = new Vector2(currentSpeed + movement, _rb.linearVelocity.y);

            // Handle sprite flipping
            if (_moveInput > 0.01f && !_isFacingRight)
            {
                Flip();
            }
            else if (_moveInput < -0.01f && _isFacingRight)
            {
                Flip();
            }
        }

        private void Flip()
        {
            _isFacingRight = !_isFacingRight;
            _sr.flipX = !_isFacingRight;
        }

        #endregion

        #region Jump

        private void HandleCoyoteTime()
        {
            if (_isGrounded)
            {
                _coyoteTimeCounter = coyoteTime;
            }
            else
            {
                _coyoteTimeCounter -= Time.deltaTime;
            }
        }

        private void HandleJumpBuffer()
        {
            if (_jumpBufferCounter > 0)
            {
                _jumpBufferCounter -= Time.deltaTime;
            }
        }

        private void HandleJump()
        {
            // Jump if we have buffer AND coyote time
            if (_jumpBufferCounter > 0 && _coyoteTimeCounter > 0 && !_isJumping)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                _isJumping = true;
                _jumpBufferCounter = 0;
                _coyoteTimeCounter = 0;

                if (_anim != null)
                {
                    _anim.SetTrigger(AnimJumpTrigger);
                }

                // Spawn dust on jump
                if (dustParticles != null)
                {
                    dustParticles.Play();
                }

            }
        }

        private void HandleJumpCut()
        {
            // If the player releases jump early, cut the jump short
            if (_jumpReleased && _rb.linearVelocity.y > 0 && _isJumping)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * jumpCutMultiplier);
                _jumpReleased = false;
            }
        }

        private void ApplyBetterJumpPhysics()
        {
            if (_rb.linearVelocity.y < 0)
            {
                // Falling — apply extra gravity for snappy feel
                _rb.linearVelocity += Vector2.up * (Physics2D.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime);
            }
        }

        private void ClampFallSpeed()
        {
            if (_rb.linearVelocity.y < -maxFallSpeed)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -maxFallSpeed);
            }
        }

        #endregion

        #region Dash

        private void HandleDash()
        {
            if (_dashAction.WasPressedThisFrame() && _dashCooldownCounter <= 0 && !_isDashing)
            {
                StartCoroutine(PerformDash());
            }
        }

        private System.Collections.IEnumerator PerformDash()
        {
            _isDashing = true;
            float originalGravity = _rb.gravityScale;
            _rb.gravityScale = 0f;
            
            float dashDir = _isFacingRight ? 1 : -1;
            if (Mathf.Abs(_moveInput) > 0.1f) dashDir = Mathf.Sign(_moveInput);
            
            _rb.linearVelocity = new Vector2(dashDir * dashForce, 0f);
            
            if (dashEffectPrefab != null) Instantiate(dashEffectPrefab, transform.position, Quaternion.identity);
            
            yield return new WaitForSeconds(dashDuration);
            
            _rb.gravityScale = originalGravity;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.5f, 0f);
            _isDashing = false;
            _dashCooldownCounter = dashCooldown;
        }

        #endregion


        #region Animation

        private void UpdateAnimator()
        {
            if (_anim == null) return;

            _anim.SetFloat(AnimSpeed, Mathf.Abs(_moveInput));
            _anim.SetBool(AnimIsGrounded, _isGrounded);
            _anim.SetFloat(AnimVerticalVelocity, _rb.linearVelocity.y);
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            Vector2 checkPos = (Vector2)transform.position + groundCheckOffset;

            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(checkPos, groundCheckSize);
        }

        #endregion
    }
}
