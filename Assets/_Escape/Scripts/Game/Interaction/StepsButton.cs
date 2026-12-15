using System;
using DG.Tweening;
using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Room 2 wall button that flips red to green and extends the wall platform steps.
    /// </summary>
    public class StepsButton : MonoBehaviour, IInteractable
    {
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        [Tooltip("Interactable ID reported to run rules.")]
        [SerializeField] private string _buttonId = "room2_button";

        [Tooltip("Prompt label shown on the interaction icon.")]
        [SerializeField] private string _promptLabel = "Extend Steps";

        [Tooltip("Visual transform depressed when activated.")]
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
        [SerializeField] private RetractableSteps _retractableSteps;

        [Tooltip("Local translation offset applied to depress the button.")]
        [SerializeField] private Vector3 _depressLocalOffset = new Vector3(0f, 0f, -0.08f);

        [Tooltip("Rim highlight color when in interaction range.")]
        [SerializeField] private Color _highlightRimColor = new Color(1f, 0.92f, 0.45f, 1f);

        private Vector3 _initialLocalPos;
        private Material _initialMaterial;
        private Color _initialLightColor;
        private bool _isPressed;
        private bool _isHighlighted;
        private float _extendDuration = 0.45f;
        private float _extendStagger = 0.14f;
        private Tween _pressTween;
        private MaterialPropertyBlock _propBlock;

        public event Action<StepsButton> Pressed;

        public string Id => _buttonId;
        public string PromptLabel => _promptLabel;
        public Vector3 PromptWorldPosition => _promptAnchor != null ? _promptAnchor.position : transform.position;
        public bool CanInteract => !_isPressed;
        public Vector3 FocusTargetPosition => _cameraFocusTarget != null ? _cameraFocusTarget.position : transform.position;

        private void Awake()
        {
            if (_buttonVisual == null)
            {
                throw new MissingReferenceException("StepsButton: _buttonVisual is required on " + name);
            }
            if (_retractableSteps == null)
            {
                throw new MissingReferenceException("StepsButton: _retractableSteps is required on " + name);
            }

            _initialLocalPos = _buttonVisual.localPosition;
            if (_buttonRenderer != null)
            {
                _initialMaterial = _buttonRenderer.sharedMaterial;
            }
            if (_beaconLight != null)
            {
                _initialLightColor = _beaconLight.color;
            }
            _propBlock = new MaterialPropertyBlock();
            ResetButton();
        }

        private void OnDisable()
        {
            if (_pressTween != null && _pressTween.IsActive())
            {
                _pressTween.Kill();
            }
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
            if (_pressTween != null && _pressTween.IsActive())
            {
                _pressTween.Kill();
            }

            _isPressed = false;
            _buttonVisual.localPosition = _initialLocalPos;
            if (_buttonRenderer != null && _initialMaterial != null)
            {
                _buttonRenderer.sharedMaterial = _initialMaterial;
            }
            if (_beaconLight != null)
            {
                _beaconLight.color = _initialLightColor;
            }
            SetHighlighted(false);
            _retractableSteps.ResetRetracted();
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted || _buttonRenderer == null)
            {
                return;
            }

            _isHighlighted = highlighted;
            if (highlighted)
            {
                _buttonRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(RimColorId, _highlightRimColor);
                _buttonRenderer.SetPropertyBlock(_propBlock);
            }
            else
            {
                _propBlock.Clear();
                _buttonRenderer.SetPropertyBlock(_propBlock);
            }
        }

        public void Interact()
        {
            if (_isPressed)
            {
                return;
            }

            _isPressed = true;
            SetHighlighted(false);

            if (_pressTween != null && _pressTween.IsActive())
            {
                _pressTween.Kill();
            }

            _pressTween = _buttonVisual
                .DOLocalMove(_initialLocalPos + _depressLocalOffset, 0.16f)
                .SetEase(Ease.OutQuad);

            if (_buttonRenderer != null && _activeMaterial != null)
            {
                _buttonRenderer.sharedMaterial = _activeMaterial;
            }
            if (_beaconLight != null)
            {
                _beaconLight.color = _activeLightColor;
            }

            _retractableSteps.ExtendAll(_extendDuration, _extendStagger);

            if (Pressed != null)
            {
                Pressed.Invoke(this);
            }
        }
    }
}
