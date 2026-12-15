using Escape.Config;
using Escape.Dev;
using Escape.Player;
using Escape.Validation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Escape.CameraRig
{
    /// <summary>
    /// Third-person orbit camera with drag rotation and wall collision.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        [Tooltip("Main Camera transform driven by this rig.")]
        [RequiredField]
        [SerializeField] private Transform _cameraTransform;

        [Tooltip("Collision layers blocked by camera spherecast and vent ceiling raycast.")]
        [SerializeField] private LayerMask _collisionMask = ~0;

        [Tooltip("Optional dev spectator controller toggled with F1.")]
        [SerializeField] private SpectatorCameraController _spectatorController;

        private CameraConfig _config;
        private Transform _followTarget;
        private PlayerAnimatorView _playerAnimatorView;

        private float _yaw = 145f;
        private float _pitch = 18f;
        private Vector3 _smoothedPivot;
        private float _currentPivotHeight;
        private float _currentMaxDistance;
        private bool _dragArmed;
        private bool _hasInitialized;
        private bool _isInputLocked;

        private bool _isGlancing;
        private float _glanceTimer;
        private Vector3 _glanceTargetWorld;

        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;

        private bool _isShowcaseActive;
        private Vector3 _showcasePosition;
        private Quaternion _showcaseBaseRotation;
        private float _showcaseSwayDegrees;
        private float _showcaseSwaySpeed;
        private float _showcaseElapsed;

        public Transform CameraTransform => _cameraTransform;
        public bool IsSpectatorActive => _spectatorController != null && _spectatorController.enabled;

        public void SetInputLocked(bool locked)
        {
            _isInputLocked = locked;
            if (locked)
            {
                _dragArmed = false;
            }
        }

        private void Awake()
        {
            RequiredRef.Validate(this);
        }

        public void Initialize(CameraConfig config, Transform followTarget, PlayerAnimatorView animatorView)
        {
            _config = config;
            _followTarget = followTarget;
            _playerAnimatorView = animatorView;

            _currentPivotHeight = config.PivotHeight;
            _currentMaxDistance = config.Distance;
            _yaw = followTarget.eulerAngles.y;
            _pitch = 16f;
            _smoothedPivot = followTarget.position + Vector3.up * _currentPivotHeight;
            _dragArmed = false;
            _isInputLocked = false;
            _isGlancing = false;
            _shakeTimer = 0f;
            _isShowcaseActive = false;
            _showcaseElapsed = 0f;
            _hasInitialized = true;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_spectatorController != null && _spectatorController.enabled)
            {
                _spectatorController.enabled = false;
            }
        }

        public void FocusTemporarily(Vector3 worldPos, float duration)
        {
            if (_config == null || duration <= 0f)
            {
                return;
            }

            _isGlancing = true;
            _glanceTimer = duration;
            _glanceTargetWorld = worldPos;
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            _shakeIntensity = intensity;
            _shakeDuration = duration;
            _shakeTimer = duration;
        }

        public void EnterShowcaseView(Vector3 worldPosition, Quaternion baseRotation, float swayDegrees = 7f, float swaySpeed = 0.35f)
        {
            _isShowcaseActive = true;
            _showcasePosition = worldPosition;
            _showcaseBaseRotation = baseRotation;
            _showcaseSwayDegrees = swayDegrees;
            _showcaseSwaySpeed = swaySpeed;
            _showcaseElapsed = 0f;
            _isGlancing = false;
            _dragArmed = false;
            _shakeTimer = 0f;

            if (_cameraTransform != null)
            {
                _cameraTransform.SetPositionAndRotation(_showcasePosition, _showcaseBaseRotation);
            }
        }

        public void SnapBehindTarget()
        {
            if (!_hasInitialized || _config == null || _followTarget == null)
            {
                return;
            }

            _yaw = _followTarget.eulerAngles.y;
            _pitch = 16f;
            _currentPivotHeight = _config.PivotHeight;
            _currentMaxDistance = _config.Distance;
            _smoothedPivot = _followTarget.position + Vector3.up * _currentPivotHeight;
            _isGlancing = false;
            _shakeTimer = 0f;
            _dragArmed = false;

            UpdateCameraRig(1f);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1) && _spectatorController != null)
            {
                bool nextSpectator = !_spectatorController.enabled;
                _spectatorController.enabled = nextSpectator;
                if (!nextSpectator)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    if (_playerAnimatorView != null)
                    {
                        _playerAnimatorView.SetRenderersVisible(true);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!_hasInitialized || _config == null || _followTarget == null)
            {
                return;
            }

            if (_spectatorController != null && _spectatorController.enabled)
            {
                return;
            }

            if (_isShowcaseActive)
            {
                float showcaseDt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                _showcaseElapsed += showcaseDt;
                float yawOffset = Mathf.Sin(_showcaseElapsed * _showcaseSwaySpeed) * _showcaseSwayDegrees;
                if (_cameraTransform != null)
                {
                    _cameraTransform.SetPositionAndRotation(_showcasePosition, _showcaseBaseRotation * Quaternion.Euler(0f, yawOffset, 0f));
                }
                return;
            }

            if (_isInputLocked)
            {
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            HandleOrbitDrag();
            UpdateCameraRig(dt);
        }

        private void HandleOrbitDrag()
        {
            if (Input.GetMouseButtonDown(0))
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                _dragArmed = !overUi;
                if (_dragArmed)
                {
                    _isGlancing = false;
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                _dragArmed = false;
            }

            if (_dragArmed && Input.GetMouseButton(0))
            {
                float mx = Input.GetAxisRaw("Mouse X") * _config.OrbitSensitivity;
                float my = Input.GetAxisRaw("Mouse Y") * _config.OrbitSensitivity;
                _yaw += mx;
                _pitch = Mathf.Clamp(_pitch - my, _config.MinPitch, _config.MaxPitch);
            }
        }

        private void UpdateCameraRig(float dt)
        {
            if (_cameraTransform == null)
            {
                return;
            }

            // Pull pivot down and closer inside low vents.
            Vector3 ceilingOrigin = _followTarget.position + Vector3.up * 0.6f;
            bool inLowSpace = Physics.Raycast(
                ceilingOrigin,
                Vector3.up,
                _config.VentCeilingCheckHeight,
                _collisionMask,
                QueryTriggerInteraction.Ignore);

            float targetPivotHeight = inLowSpace ? _config.VentPivotHeight : _config.PivotHeight;
            float targetMaxDist = inLowSpace ? _config.VentMaxDistance : _config.Distance;

            float blend = 1f - Mathf.Exp(-_config.FollowSmoothing * dt);
            _currentPivotHeight = Mathf.Lerp(_currentPivotHeight, targetPivotHeight, blend);
            _currentMaxDistance = Mathf.Lerp(_currentMaxDistance, targetMaxDist, blend);

            Vector3 desiredPivot = _followTarget.position + Vector3.up * _currentPivotHeight;
            _smoothedPivot = Vector3.Lerp(_smoothedPivot, desiredPivot, blend);

            if (_isGlancing)
            {
                _glanceTimer -= dt;
                Vector3 toGlance = _glanceTargetWorld - _smoothedPivot;
                if (toGlance.sqrMagnitude > 0.01f)
                {
                    Quaternion glanceRot = Quaternion.LookRotation(toGlance.normalized, Vector3.up);
                    Vector3 euler = glanceRot.eulerAngles;
                    float gPitch = euler.x > 180f ? euler.x - 360f : euler.x;
                    _yaw = Mathf.LerpAngle(_yaw, euler.y, blend * 0.6f);
                    _pitch = Mathf.Lerp(_pitch, Mathf.Clamp(gPitch, _config.MinPitch, _config.MaxPitch), blend * 0.6f);
                }
                if (_glanceTimer <= 0f)
                {
                    _isGlancing = false;
                }
            }

            Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 backDir = orbitRot * Vector3.back;

            float resolvedDistance = _currentMaxDistance;
            RaycastHit hit;
            if (Physics.SphereCast(
                _smoothedPivot,
                _config.CollisionRadius,
                backDir,
                out hit,
                _currentMaxDistance,
                _collisionMask,
                QueryTriggerInteraction.Ignore))
            {
                resolvedDistance = Mathf.Clamp(hit.distance - 0.08f, _config.MinDistance, _currentMaxDistance);
            }

            Vector3 finalPosition = _smoothedPivot + backDir * resolvedDistance;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                float falloff = _shakeDuration > 0f ? Mathf.Clamp01(_shakeTimer / _shakeDuration) : 0f;
                finalPosition += Random.insideUnitSphere * (_shakeIntensity * falloff);
            }

            _cameraTransform.SetPositionAndRotation(finalPosition, orbitRot);

            if (_playerAnimatorView != null)
            {
                _playerAnimatorView.SetRenderersVisible(resolvedDistance >= _config.FadeCharacterDistance);
            }
        }
    }
}
