using System;
using DG.Tweening;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Vent door that starts closed and slides open via local translation when interacted with.
    /// </summary>
    public class VentDoor : MonoBehaviour, IInteractable
    {
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        [Tooltip("Unique identifier reported to run rules.")]
        [SerializeField] private string _doorId = "vent_door";

        [Tooltip("Prompt label shown on the interaction button.")]
        [SerializeField] private string _promptLabel = "Open Vent";

        [Tooltip("Visual transform translated when opening (keeps 2.fbx origin pivots safe).")]
        [SerializeField] private Transform _doorVisual;

        [Tooltip("Renderer highlighted when the player enters range.")]
        [SerializeField] private Renderer _doorRenderer;

        [Tooltip("Blocking collider disabled once the door opens.")]
        [SerializeField] private Collider _blockingCollider;

        [Tooltip("World anchor where the floating UI prompt attaches.")]
        [SerializeField] private Transform _promptAnchor;

        [Tooltip("Local translation offset applied when opening.")]
        [SerializeField] private Vector3 _slideLocalOffset = new Vector3(0f, 2.65f, 0f);

        [Tooltip("Duration of the slide-open tween (overridden by config when initialized).")]
        [Min(0.05f)]
        [SerializeField] private float _slideDuration = 0.55f;

        [Tooltip("Rim highlight color applied while targeted.")]
        [SerializeField] private Color _highlightRimColor = new Color(0.55f, 0.96f, 1f, 0.95f);

        private Vector3 _closedLocalPosition;
        private bool _isOpen;
        private bool _isHighlighted;
        private Tween _openTween;
        private MaterialPropertyBlock _propBlock;

        public event Action<VentDoor> Opened;

        public string Id => _doorId;
        public string PromptLabel => _promptLabel;
        public Vector3 PromptWorldPosition => _promptAnchor != null ? _promptAnchor.position : transform.position;
        public bool CanInteract => !_isOpen;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (_doorVisual == null)
            {
                throw new MissingReferenceException("VentDoor: _doorVisual is required on " + name);
            }
            if (_blockingCollider == null)
            {
                throw new MissingReferenceException("VentDoor: _blockingCollider is required on " + name);
            }

            _closedLocalPosition = _doorVisual.localPosition;
            _propBlock = new MaterialPropertyBlock();
            ResetClosed();
        }

        private void OnDisable()
        {
            if (_openTween != null && _openTween.IsActive())
            {
                _openTween.Kill();
            }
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
            if (_openTween != null && _openTween.IsActive())
            {
                _openTween.Kill();
            }

            _isOpen = false;
            _doorVisual.localPosition = _closedLocalPosition;
            _blockingCollider.enabled = true;
            SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted || _doorRenderer == null)
            {
                return;
            }

            _isHighlighted = highlighted;
            if (highlighted)
            {
                _doorRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(RimColorId, _highlightRimColor);
                _doorRenderer.SetPropertyBlock(_propBlock);
            }
            else
            {
                _propBlock.Clear();
                _doorRenderer.SetPropertyBlock(_propBlock);
            }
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

            if (_openTween != null && _openTween.IsActive())
            {
                _openTween.Kill();
            }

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
