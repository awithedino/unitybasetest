using DG.Tweening;
using Escape.Validation;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Controls Room 2's staggered retractable wall steps.
    /// </summary>
    public class RetractableSteps : MonoBehaviour
    {
        [Tooltip("Ordered step transforms in their authored extended positions.")]
        [RequiredField]
        [SerializeField] private Transform[] _steps;

        [Tooltip("Matching colliders enabled only once steps extend.")]
        [RequiredField]
        [SerializeField] private Collider[] _stepColliders;

        [Tooltip("Local offset from extended position to retracted position inside the wall.")]
        [SerializeField] private Vector3 _retractLocalOffset = new Vector3(0f, 0f, -1.95f);

        private Vector3[] _extendedLocalPositions;
        private Tween[] _activeTweens;
        private bool _capturedPositions;

        public bool IsExtended { get; private set; }

        private void Awake()
        {
            CaptureExtendedPositions();
            _activeTweens = new Tween[_steps.Length];
            ResetRetracted();
        }

        private void OnDisable()
        {
            KillTweens();
        }

        public void ResetRetracted()
        {
            CaptureExtendedPositions();
            KillTweens();
            IsExtended = false;

            for (int i = 0; i < _steps.Length; i++)
            {
                _steps[i].localPosition = _extendedLocalPositions[i] + _retractLocalOffset;
                _stepColliders[i].enabled = false;
            }
        }

        public void ExtendAll(float duration, float stagger)
        {
            if (IsExtended)
            {
                return;
            }

            CaptureExtendedPositions();
            KillTweens();
            IsExtended = true;

            for (int i = 0; i < _steps.Length; i++)
            {
                _stepColliders[i].enabled = true;
                _activeTweens[i] = _steps[i]
                    .DOLocalMove(_extendedLocalPositions[i], duration)
                    .SetDelay(i * stagger)
                    .SetEase(Ease.OutBack);
            }
        }

        public void RetractAll(float duration, float stagger)
        {
            if (!IsExtended)
            {
                return;
            }

            CaptureExtendedPositions();
            KillTweens();
            IsExtended = false;

            for (int i = 0; i < _steps.Length; i++)
            {
                int index = i;
                _activeTweens[i] = _steps[i]
                    .DOLocalMove(_extendedLocalPositions[i] + _retractLocalOffset, duration)
                    .SetDelay(i * stagger)
                    .SetEase(Ease.InBack)
                    .OnComplete(() =>
                    {
                        if (_stepColliders[index] != null)
                        {
                            _stepColliders[index].enabled = false;
                        }
                    });
            }
        }

        private void CaptureExtendedPositions()
        {
            if (_capturedPositions)
            {
                return;
            }

            RequiredRef.Validate(this);
            if (_stepColliders.Length != _steps.Length)
            {
                throw new MissingReferenceException("RetractableSteps: _stepColliders must match _steps length on " + name);
            }

            _extendedLocalPositions = new Vector3[_steps.Length];
            for (int i = 0; i < _steps.Length; i++)
            {
                _extendedLocalPositions[i] = _steps[i].localPosition;
            }
            _capturedPositions = true;
        }

        private void KillTweens()
        {
            if (_activeTweens == null)
            {
                return;
            }

            for (int i = 0; i < _activeTweens.Length; i++)
            {
                TweenUtility.Kill(ref _activeTweens[i]);
            }
        }
    }
}
