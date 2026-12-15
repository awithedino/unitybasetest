using System;
using Escape.Core;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Rhythmic spike strip hazard driven by <see cref="TrapCycleState"/>.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        [Tooltip("Child transform holding the spike meshes moved vertically.")]
        [SerializeField] private Transform _spikesVisual;

        [Tooltip("Trigger collider enabled only while spikes are extended and lethal.")]
        [SerializeField] private Collider _hazardCollider;

        [Tooltip("Local Y offset when spikes are retracted inside the baseplate.")]
        [SerializeField] private float _retractedLocalY = -0.34f;

        [Tooltip("Local Y offset during the pre-strike warning peek.")]
        [SerializeField] private float _warningLocalY = -0.19f;

        [Tooltip("Local Y offset when spikes are fully extended.")]
        [SerializeField] private float _extendedLocalY = 0f;

        [Tooltip("Visual lerp responsiveness between phases.")]
        [Min(1f)]
        [SerializeField] private float _visualSpeed = 18f;

        [Tooltip("Initial cycle phase offset in seconds (staggers adjacent traps).")]
        [Min(0f)]
        [SerializeField] private float _phaseOffsetSeconds;

        private TrapCycleState _cycle;
        private float _currentLocalY;

        public event Action<DeathCause> Triggered;

        private void Awake()
        {
            if (_spikesVisual == null)
            {
                throw new MissingReferenceException("SpikeTrap: _spikesVisual is required on " + name);
            }
            if (_hazardCollider == null)
            {
                throw new MissingReferenceException("SpikeTrap: _hazardCollider is required on " + name);
            }

            _currentLocalY = _extendedLocalY;
        }

        public void Configure(float cyclePeriod, float warningDuration, float activeDuration)
        {
            _cycle = new TrapCycleState(cyclePeriod, warningDuration, activeDuration, _phaseOffsetSeconds);
            ApplyVisualImmediate();
        }

        private void Update()
        {
            if (_cycle == null)
            {
                return;
            }

            _cycle.Tick(Time.deltaTime);
            _hazardCollider.enabled = _cycle.IsLethal;

            float targetY = GetTargetLocalY(_cycle.Phase);
            _currentLocalY = Mathf.Lerp(_currentLocalY, targetY, 1f - Mathf.Exp(-_visualSpeed * Time.deltaTime));
            Vector3 pos = _spikesVisual.localPosition;
            pos.y = _currentLocalY;
            _spikesVisual.localPosition = pos;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cycle == null || !_cycle.IsLethal || other == null)
            {
                return;
            }

            if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
            {
                if (Triggered != null)
                {
                    Triggered.Invoke(DeathCause.Trap);
                }
            }
        }

        private void ApplyVisualImmediate()
        {
            _hazardCollider.enabled = _cycle.IsLethal;
            _currentLocalY = GetTargetLocalY(_cycle.Phase);
            Vector3 pos = _spikesVisual.localPosition;
            pos.y = _currentLocalY;
            _spikesVisual.localPosition = pos;
        }

        private float GetTargetLocalY(TrapPhase phase)
        {
            switch (phase)
            {
                case TrapPhase.Warning:
                    return _warningLocalY;
                case TrapPhase.Extended:
                    return _extendedLocalY;
                default:
                    return _retractedLocalY;
            }
        }
    }
}
