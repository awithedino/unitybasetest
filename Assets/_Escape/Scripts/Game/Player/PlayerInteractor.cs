using System;
using Escape.Config;
using Escape.Interaction;
using UnityEngine;

namespace Escape.Player
{
    /// <summary>
    /// Tracks the nearest in-range interactable and executes interaction on HUD click.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Player motor paused briefly during an Interact animation.")]
        [SerializeField] private PlayerMotor _motor;

        [Tooltip("Player animator view triggered on interact.")]
        [SerializeField] private PlayerAnimatorView _animatorView;

        [Tooltip("Height offset above player feet used for range checks.")]
        [Min(0f)]
        [SerializeField] private float _checkHeight = 1.0f;

        private IInteractable[] _interactables;
        private PlayerConfig _config;
        private IInteractable _currentTarget;
        private bool _enabledScanning = true;

        public event Action<IInteractable> TargetChanged;

        public IInteractable CurrentTarget => _currentTarget;

        private void Awake()
        {
            if (_motor == null)
            {
                throw new MissingReferenceException("PlayerInteractor: _motor is required on " + name);
            }
            if (_animatorView == null)
            {
                throw new MissingReferenceException("PlayerInteractor: _animatorView is required on " + name);
            }
        }

        public void Initialize(PlayerConfig config, IInteractable[] interactables)
        {
            _config = config;
            _interactables = interactables;
            _enabledScanning = true;
            SetCurrentTarget(null);
        }

        public void SetScanningEnabled(bool enabledScanning)
        {
            _enabledScanning = enabledScanning;
            if (!enabledScanning)
            {
                SetCurrentTarget(null);
            }
        }

        public bool TryInteractCurrent()
        {
            if (!_enabledScanning || _currentTarget == null || !_currentTarget.CanInteract || _config == null)
            {
                return false;
            }

            IInteractable target = _currentTarget;
            _motor.PauseForInteract(_config.InteractDuration);
            _animatorView.PlayInteract();
            target.Interact();
            RefreshTarget();
            return true;
        }

        private void Update()
        {
            if (!_enabledScanning || _config == null || _interactables == null)
            {
                return;
            }

            RefreshTarget();
        }

        private void RefreshTarget()
        {
            Vector3 origin = transform.position + Vector3.up * _checkHeight;
            float maxDistSq = _config.InteractionRange * _config.InteractionRange;
            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < _interactables.Length; i++)
            {
                IInteractable candidate = _interactables[i];
                if (candidate == null || !candidate.CanInteract)
                {
                    continue;
                }

                float distSq = (candidate.PromptWorldPosition - origin).sqrMagnitude;
                if (distSq <= maxDistSq && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            SetCurrentTarget(best);
        }

        private void SetCurrentTarget(IInteractable next)
        {
            if (_currentTarget == next)
            {
                return;
            }

            if (_currentTarget != null)
            {
                _currentTarget.SetHighlighted(false);
            }

            _currentTarget = next;

            if (_currentTarget != null)
            {
                _currentTarget.SetHighlighted(true);
            }

            if (TargetChanged != null)
            {
                TargetChanged.Invoke(_currentTarget);
            }
        }
    }
}
