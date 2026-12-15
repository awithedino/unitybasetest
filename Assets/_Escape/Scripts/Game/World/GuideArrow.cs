using Escape.Validation;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Stylized 3D directional guide arrow that pulses along its pointing forward axis.
    /// </summary>
    public class GuideArrow : MonoBehaviour
    {
        [Tooltip("Visual child transform animated along local +Z/+Y.")]
        [RequiredField]
        [SerializeField] private Transform _visualRoot;

        [Tooltip("Forward-back pointing oscillation amplitude in local Z units.")]
        [Min(0f)]
        [SerializeField] private float _pulseAmplitude = 0.05f;

        [Tooltip("Pointing oscillation speed in radians per second.")]
        [Min(0.1f)]
        [SerializeField] private float _pulseSpeed = 2.2f;

        [Tooltip("Subtle vertical float amplitude in local Y units.")]
        [Min(0f)]
        [SerializeField] private float _bobAmplitude = 0f;

        [Tooltip("Phase offset in radians so consecutive arrows stagger cleanly.")]
        [Min(0f)]
        [SerializeField] private float _phaseOffset;

        private Vector3 _baseLocalPosition;

        private void Awake()
        {
            RequiredRef.Validate(this);
            _baseLocalPosition = _visualRoot.localPosition;
        }

        private void Update()
        {
            float t = Time.time * _pulseSpeed + _phaseOffset;
            _visualRoot.localPosition = _baseLocalPosition + new Vector3(
                0f,
                Mathf.Sin(t * 0.7f) * _bobAmplitude,
                Mathf.Sin(t) * _pulseAmplitude);
        }
    }
}
