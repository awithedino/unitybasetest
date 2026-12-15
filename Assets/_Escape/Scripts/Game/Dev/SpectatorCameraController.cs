using UnityEngine;
using UnityEngine.EventSystems;

namespace Escape.Dev
{
    /// <summary>
    /// Minecraft-style no-clip first-person spectator camera for inspecting level geometry and lighting.
    /// </summary>
    public class SpectatorCameraController : MonoBehaviour
    {
        private const string FirstPersonHintPrefix = "SPECTATOR (1st Person)  |  Speed: ";
        private const string ThirdPersonHintText = "3RD-PERSON PREVIEW  |  V: First-Person Spectator  |  H: Toggle HUD/Help";
        private const string FirstPersonControlsSuffix =
            "  |  WASD Fly  |  Space/Shift Up/Down  |  Ctrl Boost  |  Scroll Speed  |  V 3P  |  R Eye  |  H UI  |  F1 Game";

        [Header("References")]
        [Tooltip("Camera transform driven by spectator movement and mouse look.")]
        [SerializeField] private Transform _cameraTransform;

        [Tooltip("Optional player transform used as an eye-height snap target (R key).")]
        [SerializeField] private Transform _eyeReference;

        [Tooltip("Optional HUD canvas toggled with the H key.")]
        [SerializeField] private Canvas _hudCanvas;

        [Header("Mode")]
        [Tooltip("Start directly in first-person no-clip spectator mode on enable.")]
        [SerializeField] private bool _startInFirstPerson = true;

        [Tooltip("Show the compact on-screen spectator control hint bar.")]
        [SerializeField] private bool _showControlsOverlay = true;

        [Header("Flight")]
        [Tooltip("Base horizontal and vertical flight speed in units per second.")]
        [Min(0.5f)]
        [SerializeField] private float _moveSpeed = 8f;

        [Tooltip("Minimum scroll-adjusted flight speed.")]
        [Min(0.5f)]
        [SerializeField] private float _minMoveSpeed = 2f;

        [Tooltip("Maximum scroll-adjusted flight speed.")]
        [Min(1f)]
        [SerializeField] private float _maxMoveSpeed = 30f;

        [Tooltip("Speed delta per mouse wheel tick.")]
        [Min(0.25f)]
        [SerializeField] private float _speedScrollStep = 2f;

        [Tooltip("Speed multiplier while holding Left Control.")]
        [Min(1f)]
        [SerializeField] private float _boostMultiplier = 2.2f;

        [Tooltip("Velocity smoothing responsiveness (higher feels snappier).")]
        [Min(1f)]
        [SerializeField] private float _smoothing = 14f;

        [Header("Look & Snap")]
        [Tooltip("Mouse look sensitivity in degrees per raw mouse unit.")]
        [Min(0.1f)]
        [SerializeField] private float _mouseSensitivity = 2.2f;

        [Tooltip("Minimum camera pitch angle in degrees.")]
        [Range(-89f, 0f)]
        [SerializeField] private float _minPitch = -89f;

        [Tooltip("Maximum camera pitch angle in degrees.")]
        [Range(0f, 89f)]
        [SerializeField] private float _maxPitch = 89f;

        [Tooltip("Vertical offset above Eye Reference when snapping to player eye height (R key).")]
        [Min(0f)]
        [SerializeField] private float _eyeHeightOffset = 1.65f;

        private Vector3 _savedLocalPosition;
        private Quaternion _savedLocalRotation;
        private Vector3 _lastSpectatorPosition;
        private Quaternion _lastSpectatorRotation;
        private Vector3 _velocity;
        private float _yaw;
        private float _pitch;
        private bool _isFirstPerson;
        private float _cachedDisplayedSpeed = -1f;

        private GUIStyle _overlayStyle;
        private Texture2D _overlayBackground;
        private readonly GUIContent _overlayContent = new GUIContent();

        private void Awake()
        {
            if (_cameraTransform == null)
            {
                throw new MissingReferenceException("SpectatorCameraController: _cameraTransform is required.");
            }

            _savedLocalPosition = _cameraTransform.localPosition;
            _savedLocalRotation = _cameraTransform.localRotation;
            _lastSpectatorPosition = _cameraTransform.position;
            _lastSpectatorRotation = _cameraTransform.rotation;
            SyncAnglesFromRotation(_cameraTransform.eulerAngles);
        }

        private void OnEnable()
        {
            _isFirstPerson = _startInFirstPerson;
            _velocity = Vector3.zero;
            SetCursorLocked(_isFirstPerson);
            RefreshOverlayContent();
        }

        private void OnDisable()
        {
            SetCursorLocked(false);
        }

        private void OnDestroy()
        {
            if (_overlayBackground != null)
            {
                Destroy(_overlayBackground);
                _overlayBackground = null;
            }
        }

        private void Update()
        {
            HandleShortcuts();

            if (!_isFirstPerson)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            HandleCursorLock();
            UpdateLook();
            UpdateScrollSpeed();
            UpdateFlight(dt);
        }

        private void OnGUI()
        {
            if (!_showControlsOverlay)
            {
                return;
            }

            EnsureOverlayStyle();
            float width = Mathf.Min(960f, Screen.width - 32f);
            Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height - 84f, width, 28f);
            GUI.Label(rect, _overlayContent, _overlayStyle);
        }

        private void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                TogglePerspective();
            }

            if (Input.GetKeyDown(KeyCode.R) && _eyeReference != null)
            {
                SnapToEyeReference();
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                _showControlsOverlay = !_showControlsOverlay;
                if (_hudCanvas != null)
                {
                    _hudCanvas.enabled = _showControlsOverlay;
                }
            }
        }

        private void TogglePerspective()
        {
            if (_isFirstPerson)
            {
                _lastSpectatorPosition = _cameraTransform.position;
                _lastSpectatorRotation = _cameraTransform.rotation;
                _cameraTransform.localPosition = _savedLocalPosition;
                _cameraTransform.localRotation = _savedLocalRotation;
                _velocity = Vector3.zero;
                _isFirstPerson = false;
                SetCursorLocked(false);
            }
            else
            {
                _cameraTransform.SetPositionAndRotation(_lastSpectatorPosition, _lastSpectatorRotation);
                SyncAnglesFromRotation(_lastSpectatorRotation.eulerAngles);
                _velocity = Vector3.zero;
                _isFirstPerson = true;
                SetCursorLocked(true);
            }

            RefreshOverlayContent();
        }

        private void SnapToEyeReference()
        {
            if (!_isFirstPerson)
            {
                _isFirstPerson = true;
                SetCursorLocked(true);
            }

            Vector3 eyePos = _eyeReference.position + Vector3.up * _eyeHeightOffset;
            Quaternion eyeRot = Quaternion.LookRotation(_eyeReference.forward, Vector3.up);
            _cameraTransform.SetPositionAndRotation(eyePos, eyeRot);
            _lastSpectatorPosition = eyePos;
            _lastSpectatorRotation = eyeRot;
            _velocity = Vector3.zero;
            SyncAnglesFromRotation(eyeRot.eulerAngles);
            RefreshOverlayContent();
        }

        private void HandleCursorLock()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLocked(false);
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi)
                {
                    SetCursorLocked(true);
                }
            }
        }

        private void UpdateLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked && !Input.GetMouseButton(1))
            {
                return;
            }

            float mouseX = Input.GetAxisRaw("Mouse X") * _mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * _mouseSensitivity;

            _yaw += mouseX;
            _pitch = Mathf.Clamp(_pitch - mouseY, _minPitch, _maxPitch);
            _cameraTransform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void UpdateScrollSpeed()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Approximately(scroll, 0f))
            {
                return;
            }

            _moveSpeed = Mathf.Clamp(_moveSpeed + scroll * _speedScrollStep, _minMoveSpeed, _maxMoveSpeed);
            RefreshOverlayContent();
        }

        private void UpdateFlight(float dt)
        {
            float forward = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            float strafe = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float vertical = (Input.GetKey(KeyCode.Space) ? 1f : 0f)
                - ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 1f : 0f);

            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 planar = (yawRotation * Vector3.forward) * forward + (yawRotation * Vector3.right) * strafe;
            if (planar.sqrMagnitude > 1f)
            {
                planar.Normalize();
            }

            Vector3 moveDir = planar + Vector3.up * vertical;
            float speed = _moveSpeed * (Input.GetKey(KeyCode.LeftControl) ? _boostMultiplier : 1f);
            Vector3 targetVelocity = moveDir * speed;

            float blend = 1f - Mathf.Exp(-_smoothing * dt);
            _velocity = Vector3.Lerp(_velocity, targetVelocity, blend);
            _cameraTransform.position += _velocity * dt;
        }

        private void SyncAnglesFromRotation(Vector3 euler)
        {
            _yaw = euler.y;
            float p = euler.x;
            if (p > 180f)
            {
                p -= 360f;
            }
            _pitch = Mathf.Clamp(p, _minPitch, _maxPitch);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void RefreshOverlayContent()
        {
            if (!_isFirstPerson)
            {
                _overlayContent.text = ThirdPersonHintText;
                return;
            }

            if (!Mathf.Approximately(_cachedDisplayedSpeed, _moveSpeed))
            {
                _cachedDisplayedSpeed = _moveSpeed;
            }

            _overlayContent.text = FirstPersonHintPrefix + Mathf.RoundToInt(_moveSpeed) + FirstPersonControlsSuffix;
        }

        private void EnsureOverlayStyle()
        {
            if (_overlayStyle != null)
            {
                return;
            }

            _overlayBackground = new Texture2D(1, 1);
            _overlayBackground.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.11f, 0.80f));
            _overlayBackground.Apply();

            _overlayStyle = new GUIStyle(GUI.skin.box);
            _overlayStyle.normal.background = _overlayBackground;
            _overlayStyle.normal.textColor = new Color(0.92f, 0.95f, 1f, 1f);
            _overlayStyle.fontSize = 13;
            _overlayStyle.alignment = TextAnchor.MiddleCenter;
            _overlayStyle.padding = new RectOffset(10, 10, 4, 4);
        }
    }
}
