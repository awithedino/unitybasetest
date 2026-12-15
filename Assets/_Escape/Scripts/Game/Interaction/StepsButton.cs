using System;
using DG.Tweening;
using Escape.Validation;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Wall button in Room 2 that extends and re-arms the retractable steps.
    /// </summary>
    public class StepsButton : MonoBehaviour, IInteractable
    {
        [Tooltip("Interactable ID reported to run rules.")]
        [SerializeField] private string _buttonId = "room2_button";

        [Tooltip("Prompt label shown on the interaction icon.")]
        [SerializeField] private string _promptLabel = "Extend Steps";

        [Tooltip("Visual transform depressed when activated.")]
        [RequiredField]
        [SerializeField] private Transform _buttonVisual;

        [Tooltip("Renderer switched from locked to active material when pressed.")]
        [SerializeField] private Renderer _buttonRenderer;

        [Tooltip("Material applied when the button is pressed.")]
        [SerializeField] private Material _activeMaterial;

        [Tooltip("Optional beacon point light switched to green on press.")]
        [SerializeField] private Light _beaconLight;

        [Tooltip("Beacon light color after pressing.")]
        [SerializeField] private Color _activeLightColor = new Color(0.22f, 0.95f, 0.45f, 1f);

        [Tooltip("World anchor where the floating UI prompt attaches.")]
        [SerializeField] private Transform _promptAnchor;

        [Tooltip("Target transform for the temporary camera glance when steps extend.")]
        [SerializeField] private Transform _cameraFocusTarget;

        [Tooltip("Retractable steps controller triggered by this button.")]
        [RequiredField]
        [SerializeField] private RetractableSteps _retractableSteps;

        [Tooltip("Local translation offset applied to depress the button.")]
        [SerializeField] private Vector3 _depressLocalOffset = new Vector3(0f, 0f, -0.08f);

        [Tooltip("Rim highlight color when in interaction range.")]
        [SerializeField] private Color _highlightRimColor = new Color(1f, 0.92f, 0.45f, 1f);

        private Vector3 _initialLocalPos;
        private Material _initialMaterial;
        private Color _initialLightColor;
        private bool _isPressed;
        private float _extendDuration = 0.45f;
        private float _extendStagger = 0.14f;
        private Tween _pressTween;
        private RimHighlighter _highlighter;

        public event Action<StepsButton> Pressed;

        public string Id => _buttonId;
        public string PromptLabel => _promptLabel;
        public Vector3 PromptWorldPosition => _promptAnchor != null ? _promptAnchor.position : transform.position;
        public bool CanInteract => !_isPressed;
        public Vector3 FocusTargetPosition => _cameraFocusTarget != null ? _cameraFocusTarget.position : transform.position;

        private void Awake()
        {
            RequiredRef.Validate(this);
            _initialLocalPos = _buttonVisual.localPosition;
            if (_buttonRenderer != null)
            {
                _initialMaterial = _buttonRenderer.sharedMaterial;
            }
            if (_beaconLight != null)
            {
                _initialLightColor = _beaconLight.color;
            }
            _highlighter = new RimHighlighter(_buttonRenderer, _highlightRimColor);
            ResetButton();
        }

        private void OnDisable()
        {
            TweenUtility.Kill(ref _pressTween);
        }

        public void Configure(float extendDuration, float extendStagger)
        {
            if (extendDuration > 0.05f)
            {
                _extendDuration = extendDuration;
            }
            if (extendStagger >= 0f)
            {
                _extendStagger = extendStagger;
            }
        }

        public void ResetButton()
        {
            TweenUtility.Kill(ref _pressTween);
            ApplyReadyState();
            _buttonVisual.localPosition = _initialLocalPos;
            _retractableSteps.ResetRetracted();
        }

        public void RetractAndReset()
        {
            TweenUtility.Kill(ref _pressTween);
            ApplyReadyState();
            _pressTween = _buttonVisual
                .DOLocalMove(_initialLocalPos, 0.2f)
                .SetEase(Ease.OutQuad);
            _retractableSteps.RetractAll(_extendDuration, _extendStagger);
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlighter?.SetHighlighted(highlighted);
        }

        public void Interact()
        {
            if (_isPressed)
            {
                return;
            }

            _isPressed = true;
            SetHighlighted(false);

            TweenUtility.Kill(ref _pressTween);
            _pressTween = _buttonVisual
                .DOLocalMove(_initialLocalPos + _depressLocalOffset, 0.16f)
                .SetEase(Ease.OutQuad);

            ApplyIndicatorState(_activeMaterial, _activeLightColor);
            _retractableSteps.ExtendAll(_extendDuration, _extendStagger);

            if (Pressed != null)
            {
                Pressed.Invoke(this);
            }
        }

        private void ApplyReadyState()
        {
            _isPressed = false;
            ApplyIndicatorState(_initialMaterial, _initialLightColor);
            SetHighlighted(false);
        }

        private void ApplyIndicatorState(Material mat, Color lightColor)
        {
            if (_buttonRenderer != null && mat != null)
            {
                _buttonRenderer.sharedMaterial = mat;
            }
            if (_beaconLight != null)
            {
                _beaconLight.color = lightColor;
            }
        }
    }
}
