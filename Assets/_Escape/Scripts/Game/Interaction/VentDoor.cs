using System;
using DG.Tweening;
using Escape.Validation;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Sliding vent door opened by player interaction.
    /// </summary>
    public class VentDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("Unique identifier reported to run rules.")]
        [SerializeField] private string _doorId = "vent_door";

        [Tooltip("Prompt label shown on the interaction button.")]
        [SerializeField] private string _promptLabel = "Open Vent";

        [Tooltip("Visual transform translated when opening.")]
        [RequiredField]
        [SerializeField] private Transform _doorVisual;

        [Tooltip("Renderer highlighted when the player enters range.")]
        [SerializeField] private Renderer _doorRenderer;

        [Tooltip("Blocking collider disabled once the door opens.")]
        [RequiredField]
        [SerializeField] private Collider _blockingCollider;

        [Tooltip("World anchor where the floating UI prompt attaches.")]
        [SerializeField] private Transform _promptAnchor;

        [Tooltip("Local translation offset applied when opening.")]
        [SerializeField] private Vector3 _slideLocalOffset = new Vector3(0f, 2.65f, 0f);

        [Tooltip("Duration of the slide-open tween (seconds).")]
        [Min(0.05f)]
        [SerializeField] private float _slideDuration = 0.55f;

        [Tooltip("Rim highlight color applied while targeted.")]
        [SerializeField] private Color _highlightRimColor = new Color(0.55f, 0.96f, 1f, 0.95f);

        private Vector3 _closedLocalPosition;
        private bool _isOpen;
        private Tween _openTween;
        private RimHighlighter _highlighter;

        public event Action<VentDoor> Opened;

        public string Id => _doorId;
        public string PromptLabel => _promptLabel;
        public Vector3 PromptWorldPosition => _promptAnchor != null ? _promptAnchor.position : transform.position;
        public bool CanInteract => !_isOpen;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            RequiredRef.Validate(this);
            _closedLocalPosition = _doorVisual.localPosition;
            _highlighter = new RimHighlighter(_doorRenderer, _highlightRimColor);
            ResetClosed();
        }

        private void OnDisable()
        {
            TweenUtility.Kill(ref _openTween);
        }

        public void Configure(float slideDuration)
        {
            if (slideDuration > 0.05f)
            {
                _slideDuration = slideDuration;
            }
        }

        public void ResetClosed()
        {
            TweenUtility.Kill(ref _openTween);
            _isOpen = false;
            _doorVisual.localPosition = _closedLocalPosition;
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
            _blockingCollider.enabled = false;
            SetHighlighted(false);

            TweenUtility.Kill(ref _openTween);
            _openTween = _doorVisual
                .DOLocalMove(_closedLocalPosition + _slideLocalOffset, _slideDuration)
                .SetEase(Ease.OutBack);

            if (Opened != null)
            {
                Opened.Invoke(this);
            }
        }
    }
}
