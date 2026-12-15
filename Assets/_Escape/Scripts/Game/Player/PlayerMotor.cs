using Escape.Config;
using Escape.Core;
using Escape.Validation;
using UnityEngine;

namespace Escape.Player
{
    /// <summary>
    /// Third-person CharacterController movement, jumping, and ground drop-shadow.
    /// </summary>
    public class PlayerMotor : MonoBehaviour
    {
        [Tooltip("CharacterController component on the Player root.")]
        [RequiredField]
        [SerializeField] private CharacterController _controller;

        [Tooltip("Visual root rotated smoothly toward movement direction.")]
        [RequiredField]
        [SerializeField] private Transform _visualRoot;

        [Tooltip("Optional circular drop-shadow quad projected below the player.")]
        [SerializeField] private Transform _dropShadow;

        [Tooltip("Layers considered walkable ground for the drop shadow.")]
        [SerializeField] private LayerMask _groundMask = ~0;

        [Tooltip("Maximum raycast distance for the ground drop shadow.")]
        [Min(1f)]
        [SerializeField] private float _shadowRayDistance = 12f;

        private PlayerConfig _config;
        private Transform _cameraTransform;
        private JumpTimingState _jumpTiming;
        private float _verticalVelocity;
        private float _interactPauseTimer;
        private bool _isInputLocked;
        private Vector3 _initialShadowScale;
        private bool _hasInitialShadowScale;

        public float HorizontalSpeedNormalized { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsInputLocked => _isInputLocked;

        private void Awake()
        {
            RequiredRef.Validate(this);

            if (_dropShadow != null)
            {
                _initialShadowScale = _dropShadow.localScale;
                _hasInitialShadowScale = true;
            }
        }

        public void Initialize(PlayerConfig config, Transform cameraTransform)
        {
            _config = config;
            _cameraTransform = cameraTransform;
            _jumpTiming = new JumpTimingState(config.CoyoteTime, config.JumpBufferTime);
            _verticalVelocity = -2f;
            _interactPauseTimer = 0f;
            _isInputLocked = false;
        }

        public void SetInputLocked(bool locked)
        {
            _isInputLocked = locked;
            if (locked)
            {
                HorizontalSpeedNormalized = 0f;
            }
        }

        public void PauseForInteract(float duration)
        {
            if (duration > _interactPauseTimer)
            {
                _interactPauseTimer = duration;
            }
            HorizontalSpeedNormalized = 0f;
        }

        public void TeleportTo(Vector3 worldPosition, Quaternion worldRotation)
        {
            if (_controller == null)
            {
                return;
            }

            _controller.enabled = false;
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            _verticalVelocity = -2f;
            _interactPauseTimer = 0f;
            HorizontalSpeedNormalized = 0f;
            _isInputLocked = false;
            _jumpTiming = _config != null ? new JumpTimingState(_config.CoyoteTime, _config.JumpBufferTime) : null;
            _controller.enabled = true;
            Physics.SyncTransforms();
            UpdateDropShadow();
        }

        private void Update()
        {
            if (_config == null || _cameraTransform == null)
            {
                return;
            }

            float rawDt = Time.deltaTime;
            if (rawDt <= 0f)
            {
                return;
            }
            float dt = Mathf.Min(rawDt, 0.05f);

            if (_interactPauseTimer > 0f)
            {
                _interactPauseTimer -= dt;
            }

            IsGrounded = _controller.isGrounded;
            if (IsGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            bool canControl = !_isInputLocked && _interactPauseTimer <= 0f;
            Vector3 moveHorizontal = Vector3.zero;
            bool jumpPressed = false;

            if (canControl)
            {
                float h = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                float v = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);

                Vector3 camForward = _cameraTransform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.0001f)
                {
                    camForward.Normalize();
                }
                else
                {
                    camForward = Vector3.forward;
                }

                Vector3 camRight = _cameraTransform.right;
                camRight.y = 0f;
                camRight.Normalize();

                Vector3 inputDir = camForward * v + camRight * h;
                if (inputDir.sqrMagnitude > 1f)
                {
                    inputDir.Normalize();
                }

                float inputMag = Mathf.Clamp01(inputDir.magnitude);
                HorizontalSpeedNormalized = inputMag;
                moveHorizontal = inputDir * _config.MoveSpeed;

                if (inputMag > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(inputDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        1f - Mathf.Exp(-_config.TurnSpeed * dt));
                }

                jumpPressed = Input.GetKeyDown(KeyCode.Space);
            }
            else
            {
                HorizontalSpeedNormalized = 0f;
            }

            if (_jumpTiming != null && _jumpTiming.Update(dt, IsGrounded, jumpPressed))
            {
                _verticalVelocity = Mathf.Sqrt(2f * _config.Gravity * _config.JumpHeight);
                IsGrounded = false;
            }

            float gravityMultiplier = _verticalVelocity < 0f ? _config.FallGravityMultiplier : 1f;
            _verticalVelocity -= _config.Gravity * gravityMultiplier * dt;

            Vector3 velocity = moveHorizontal;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * dt);

            UpdateDropShadow();
        }

        private void UpdateDropShadow()
        {
            if (_dropShadow == null)
            {
                return;
            }

            Vector3 origin = transform.position + Vector3.up * 0.35f;
            RaycastHit hit;
            if (Physics.Raycast(origin, Vector3.down, out hit, _shadowRayDistance, _groundMask, QueryTriggerInteraction.Ignore))
            {
                if (!_dropShadow.gameObject.activeSelf)
                {
                    _dropShadow.gameObject.SetActive(true);
                }
                _dropShadow.position = hit.point + Vector3.up * 0.025f;
                if (_hasInitialShadowScale)
                {
                    float heightAbove = Mathf.Max(0f, transform.position.y - hit.point.y);
                    float scaleFactor = Mathf.Clamp(1f - heightAbove * 0.12f, 0.35f, 1f);
                    _dropShadow.localScale = _initialShadowScale * scaleFactor;
                }
            }
            else if (_dropShadow.gameObject.activeSelf)
            {
                _dropShadow.gameObject.SetActive(false);
            }
        }
    }
}
