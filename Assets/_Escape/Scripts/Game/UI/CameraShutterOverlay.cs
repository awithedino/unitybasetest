using System;
using DG.Tweening;
using Escape.Validation;
using UnityEngine;
using UnityEngine.UI;

namespace Escape.UI
{
    /// <summary>
    /// Animates the full-screen mechanical camera shutter transition overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraShutterOverlay : MonoBehaviour
    {
        [Tooltip("Full-screen Image using M_UI_CameraShutter.")]
        [RequiredField]
        [SerializeField] private Image _shutterImage;

        [Tooltip("Seconds for shutter blades to close before scene reload.")]
        [Min(0.05f)]
        [SerializeField] private float _closeDuration = 0.42f;

        [Tooltip("Pause while fully closed before triggering scene reload.")]
        [Min(0f)]
        [SerializeField] private float _closedHoldDuration = 0.14f;

        [Tooltip("Hold closed after scene load before opening back up.")]
        [Min(0f)]
        [SerializeField] private float _openDelay = 0.10f;

        [Tooltip("Seconds for shutter blades to open after reload.")]
        [Min(0.05f)]
        [SerializeField] private float _openDuration = 0.46f;

        private Sequence _shutterSequence;
        private float _shutterProgress;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;
        public float Progress => _shutterProgress;

        private void Awake()
        {
            RequiredRef.Validate(this);
        }

        private void OnDisable()
        {
            TweenUtility.Kill(ref _shutterSequence);
            _isTransitioning = false;
        }

        public void HideImmediate()
        {
            TweenUtility.Kill(ref _shutterSequence);
            _isTransitioning = false;
            ApplyProgress(0f);

            if (_shutterImage != null)
            {
                _shutterImage.raycastTarget = false;
            }

            gameObject.SetActive(false);
        }

        public void PlayClose(Action onClosed)
        {
            TweenUtility.Kill(ref _shutterSequence);
            gameObject.SetActive(true);
            _isTransitioning = true;

            if (_shutterImage != null)
            {
                _shutterImage.raycastTarget = true;
            }

            ApplyProgress(0f);

            Sequence seq = DOTween.Sequence();
            seq.Append(DOTween.To(() => _shutterProgress, ApplyProgress, 1f, _closeDuration).SetEase(Ease.InOutCubic));
            if (_closedHoldDuration > 0f)
            {
                seq.AppendInterval(_closedHoldDuration);
            }

            seq.OnComplete(() =>
            {
                _isTransitioning = false;
                if (onClosed != null)
                {
                    onClosed.Invoke();
                }
            });
            seq.SetUpdate(true);
            _shutterSequence = seq;
        }

        public void PlayOpenFromClosed()
        {
            TweenUtility.Kill(ref _shutterSequence);
            gameObject.SetActive(true);
            _isTransitioning = true;

            if (_shutterImage != null)
            {
                _shutterImage.raycastTarget = true;
            }

            ApplyProgress(1f);

            Sequence seq = DOTween.Sequence();
            if (_openDelay > 0f)
            {
                seq.AppendInterval(_openDelay);
            }

            seq.AppendCallback(() =>
            {
                if (_shutterImage != null)
                {
                    _shutterImage.raycastTarget = false;
                }
            });
            seq.Append(DOTween.To(() => _shutterProgress, ApplyProgress, 0f, _openDuration).SetEase(Ease.OutCubic));
            seq.OnComplete(HideImmediate);
            seq.SetUpdate(true);
            _shutterSequence = seq;
        }

        private void ApplyProgress(float value)
        {
            _shutterProgress = Mathf.Clamp01(value);
            if (_shutterImage != null)
            {
                _shutterImage.color = new Color(1f, 1f, 1f, _shutterProgress);
            }
        }
    }
}
