using UnityEngine;

namespace Escape.Config
{
    /// <summary>
    /// Read-only tuning for the third-person orbit and collision camera.
    /// </summary>
    [CreateAssetMenu(menuName = "Escape/Config/Camera Config", fileName = "CameraConfig")]
    public class CameraConfig : ScriptableObject
    {
        [Header("Framing")]
        [Tooltip("Desired follow distance behind the player in open rooms.")]
        [Min(1f)]
        [SerializeField] private float _distance = 5.2f;

        [Tooltip("Closest allowed distance during collision pinch.")]
        [Min(0.3f)]
        [SerializeField] private float _minDistance = 0.9f;

        [Tooltip("Maximum camera distance when inside a low-ceiling vent.")]
        [Min(0.8f)]
        [SerializeField] private float _ventMaxDistance = 2.3f;

        [Tooltip("Pivot height above player feet in open rooms.")]
        [Min(0.2f)]
        [SerializeField] private float _pivotHeight = 1.45f;

        [Tooltip("Pivot height above player feet when inside a low-ceiling vent.")]
        [Min(0.2f)]
        [SerializeField] private float _ventPivotHeight = 1.15f;

        [Tooltip("Position smoothing speed for camera pivot follow.")]
        [Min(1f)]
        [SerializeField] private float _followSmoothing = 14f;

        [Header("Orbit & Collision")]
        [Tooltip("Orbit sensitivity while dragging with the left mouse button.")]
        [Min(0.1f)]
        [SerializeField] private float _orbitSensitivity = 3.2f;

        [Tooltip("Minimum vertical pitch angle in degrees.")]
        [Range(-80f, 0f)]
        [SerializeField] private float _minPitch = -35f;

        [Tooltip("Maximum vertical pitch angle in degrees.")]
        [Range(0f, 85f)]
        [SerializeField] private float _maxPitch = 65f;

        [Tooltip("SphereCast radius used to prevent clipping through walls.")]
        [Range(0.05f, 0.8f)]
        [SerializeField] private float _collisionRadius = 0.25f;

        [Tooltip("Overhead raycast height to detect low vent ceilings.")]
        [Min(1f)]
        [SerializeField] private float _ventCeilingCheckHeight = 2.5f;

        [Header("Cues & Comfort")]
        [Tooltip("Duration of temporary focus glance when Room 2 steps extend (seconds).")]
        [Min(0.1f)]
        [SerializeField] private float _glanceDuration = 1.1f;

        [Tooltip("Distance below which character renderers hide inside tight vents to avoid clipping.")]
        [Min(0.1f)]
        [SerializeField] private float _fadeCharacterDistance = 1.25f;

        public float Distance => _distance;
        public float MinDistance => _minDistance;
        public float VentMaxDistance => _ventMaxDistance;
        public float PivotHeight => _pivotHeight;
        public float VentPivotHeight => _ventPivotHeight;
        public float FollowSmoothing => _followSmoothing;
        public float OrbitSensitivity => _orbitSensitivity;
        public float MinPitch => _minPitch;
        public float MaxPitch => _maxPitch;
        public float CollisionRadius => _collisionRadius;
        public float VentCeilingCheckHeight => _ventCeilingCheckHeight;
        public float GlanceDuration => _glanceDuration;
        public float FadeCharacterDistance => _fadeCharacterDistance;

        public bool IsValid()
        {
            return float.IsFinite(_distance) && _distance >= _minDistance
                && float.IsFinite(_minDistance) && _minDistance > 0f
                && float.IsFinite(_ventMaxDistance) && _ventMaxDistance >= _minDistance
                && float.IsFinite(_pivotHeight) && _pivotHeight > 0f
                && float.IsFinite(_ventPivotHeight) && _ventPivotHeight > 0f
                && float.IsFinite(_followSmoothing) && _followSmoothing > 0f
                && float.IsFinite(_orbitSensitivity) && _orbitSensitivity > 0f
                && float.IsFinite(_minPitch) && float.IsFinite(_maxPitch) && _minPitch < _maxPitch
                && float.IsFinite(_collisionRadius) && _collisionRadius > 0f
                && float.IsFinite(_ventCeilingCheckHeight) && _ventCeilingCheckHeight > 0f
                && float.IsFinite(_glanceDuration) && _glanceDuration > 0f
                && float.IsFinite(_fadeCharacterDistance) && _fadeCharacterDistance >= 0f;
        }

        private void OnValidate()
        {
            if (!IsValid())
            {
                Debug.LogWarning("CameraConfig has invalid or out-of-range values.", this);
            }
        }
    }
}
