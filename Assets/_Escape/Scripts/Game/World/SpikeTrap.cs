using System;
using Escape.Core;
using Escape.Validation;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Rhythmic spike strip hazard driven by <see cref="TrapCycleState"/>.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        [Tooltip("Child transform holding the spike meshes moved vertically.")]
        [RequiredField]
        [SerializeField] private Transform _spikesVisual;

        [Tooltip("Trigger collider covering the spike bed (kept enabled so Physics.OverlapBox works reliably).")]
        [RequiredField]
        [SerializeField] private Collider _hazardCollider;

        [Tooltip("Local Y offset when spikes are retracted inside the baseplate.")]
        [SerializeField] private float _retractedLocalY = -0.52f;

        [Tooltip("Local Y offset during the pre-strike warning peek.")]
        [SerializeField] private float _warningLocalY = -0.34f;

        [Tooltip("Local Y offset when spikes are fully extended.")]
        [SerializeField] private float _extendedLocalY = 0f;

        [Tooltip("Visual lerp responsiveness between phases.")]
        [Min(1f)]
        [SerializeField] private float _visualSpeed = 18f;

        [Tooltip("Initial cycle phase offset in seconds (staggers adjacent traps).")]
        [Min(0f)]
        [SerializeField] private float _phaseOffsetSeconds;

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private BoxCollider _hazardBox;
        private TrapCycleState _cycle;
        private float _currentLocalY;

        public event Action<DeathCause> Triggered;

        private void Awake()
        {
            RequiredRef.Validate(this);

            _hazardBox = _hazardCollider as BoxCollider;
            _hazardCollider.enabled = true;
            _hazardCollider.isTrigger = true;
            _currentLocalY = _extendedLocalY;
        }

        public void Configure(float cyclePeriod, float warningDuration, float activeDuration)
        {
            _cycle = new TrapCycleState(cyclePeriod, warningDuration, activeDuration, _phaseOffsetSeconds);
            ApplyVisualImmediate();
        }

        private void Update()
        {
            float rawDt = Time.deltaTime;
            if (_cycle == null || rawDt <= 0f)
            {
                return;
            }

            float dt = Mathf.Min(rawDt, 0.05f);
            _cycle.Tick(dt);

            float targetY = GetTargetLocalY(_cycle.Phase);
            _currentLocalY = Mathf.Lerp(_currentLocalY, targetY, 1f - Mathf.Exp(-_visualSpeed * dt));
            Vector3 pos = _spikesVisual.localPosition;
            pos.y = _currentLocalY;
            _spikesVisual.localPosition = pos;

            if (_cycle.IsLethal)
            {
                CheckLethalOverlap();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryTriggerForCollider(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryTriggerForCollider(other);
        }

        private void CheckLethalOverlap()
        {
            if (_hazardBox == null)
            {
                return;
            }

            Transform colTransform = _hazardBox.transform;
            Vector3 center = colTransform.TransformPoint(_hazardBox.center);
            Vector3 halfExtents = Vector3.Scale(_hazardBox.size * 0.5f, colTransform.lossyScale);
            int count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                _overlapBuffer,
                colTransform.rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (TryTriggerForCollider(_overlapBuffer[i]))
                {
                    break;
                }
            }
        }

        private bool TryTriggerForCollider(Collider other)
        {
            if (_cycle == null || !_cycle.IsLethal || !PlayerColliderUtility.IsPlayer(other))
            {
                return false;
            }

            if (Triggered != null)
            {
                Triggered.Invoke(DeathCause.Trap);
            }
            return true;
        }

        private void ApplyVisualImmediate()
        {
            _hazardCollider.enabled = true;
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
