using System;
using DG.Tweening;
using Escape.Validation;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Hinged locker door that swings outward while staying solid.
    /// </summary>
    public class LockerDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("Unique identifier reported to run rules.")]
        [SerializeField] private string _doorId = "start_locker";

        [Tooltip("Prompt label shown on the interaction button.")]
        [SerializeField] private string _promptLabel = "Open Locker";

        [Tooltip("Hinge pivot transform rotated when opening.")]
        [RequiredField]
        [SerializeField] private Transform _doorPivot;

        [Tooltip("Optional renderer highlighted while in interaction range.")]
        [SerializeField] private Renderer _doorRenderer;

        [Tooltip("Solid door collider that rotates with the pivot and stays enabled when open.")]
        [RequiredField]
        [SerializeField] private Collider _blockingCollider;

        [Tooltip("World anchor where the floating UI prompt attaches.")]
        [SerializeField] private Transform _promptAnchor;

        [Tooltip("Local Euler angle offset applied when swinging open.")]
        [SerializeField] private Vector3 _openLocalEulerOffset = new Vector3(0f, 112f, 0f);

        [Tooltip("Duration of the swing-open tween (seconds).")]
        [Min(0.05f)]
        [SerializeField] private float _openDuration = 0.55f;

        [Tooltip("Rim highlight color applied while targeted.")]
        [SerializeField] private Color _highlightRimColor = new Color(1f, 0.92f, 0.45f, 1f);

        private Vector3 _closedLocalEuler;
        private bool _isOpen;
        private Tween _openTween;
        private RimHighlighter _highlighter;

        public event Action<LockerDoor> Opened;

        public string Id => _doorId;
        public string PromptLabel => _promptLabel;
        public Vector3 PromptWorldPosition => _promptAnchor != null ? _promptAnchor.position : transform.position;
        public bool CanInteract => !_isOpen;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            RequiredRef.Validate(this);
            _closedLocalEuler = _doorPivot.localEulerAngles;
            _highlighter = new RimHighlighter(_doorRenderer, _highlightRimColor);
            ResetClosed();
        }

        private void OnDisable()
        {
            TweenUtility.Kill(ref _openTween);
        }

        public void Configure(float openDuration)
        {
            if (openDuration > 0.05f)
            {
                _openDuration = openDuration;
            }
        }

        public void ResetClosed()
        {
            TweenUtility.Kill(ref _openTween);
            _isOpen = false;
            _doorPivot.localEulerAngles = _closedLocalEuler;
            _blockingCollider.enabled = true;
            SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlighter?.SetHighlighted(highlighted);
        }

        public void Interact()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            SetHighlighted(false);

            TweenUtility.Kill(ref _openTween);
            _openTween = _doorPivot
                .DOLocalRotate(_closedLocalEuler + _openLocalEulerOffset, _openDuration, RotateMode.Fast)
                .SetEase(Ease.OutBack, 1.4f);

            if (Opened != null)
            {
                Opened.Invoke(this);
            }
        }
    }
}
