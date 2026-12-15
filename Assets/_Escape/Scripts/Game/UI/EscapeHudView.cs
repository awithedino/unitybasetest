using System;
using DG.Tweening;
using Escape.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Escape.UI
{
    /// <summary>
    /// HUD presenter handling objective text, timer/deaths, interact prompt, flash, death/win panels, and safe area.
    /// </summary>
    public class EscapeHudView : MonoBehaviour
    {
        private const string ObjectiveClimb = "Climb to the Room 1 vent";
        private const string ObjectiveButton = "Press the wall button to extend steps";
        private const string ObjectiveCross = "Cross Room 2 to the exit vent";
        private const string ObjectiveDone = "Escaped!";

        [Header("Safe Area")]
        [Tooltip("Stretched SafeArea child inside Canvas_Hud.")]
        [SerializeField] private RectTransform _safeArea;

        [Header("HUD Elements")]
        [Tooltip("Objective text label.")]
        [SerializeField] private TextMeshProUGUI _objectiveText;

        [Tooltip("Run timer and death count label.")]
        [SerializeField] private TextMeshProUGUI _statsText;

        [Tooltip("Top-right Reset button.")]
        [SerializeField] private Button _resetButton;

        [Header("Floating Interact Prompt")]
        [Tooltip("Root RectTransform moved to the screen position of the active interactable.")]
        [SerializeField] private RectTransform _interactPromptRoot;

        [Tooltip("Inner Visual RectTransform animated cleanly with DOTween.")]
        [SerializeField] private RectTransform _interactPromptVisual;

        [Tooltip("Button clicked by the user to trigger interaction.")]
        [SerializeField] private Button _interactPromptButton;

        [Tooltip("Action text on the floating interact prompt.")]
        [SerializeField] private TextMeshProUGUI _interactPromptLabel;

        [Header("Feedback & End Panels")]
        [Tooltip("Full-screen red flash image shown briefly on death.")]
        [SerializeField] private Image _damageFlashImage;

        [Tooltip("Death overlay CanvasGroup (saved inactive).")]
        [SerializeField] private CanvasGroup _deathPanel;

        [Tooltip("Death reason text on the Death panel.")]
        [SerializeField] private TextMeshProUGUI _deathReasonText;

        [Tooltip("Reset button on the Death panel.")]
        [SerializeField] private Button _deathResetButton;

        [Tooltip("Win overlay CanvasGroup (saved inactive).")]
        [SerializeField] private CanvasGroup _winPanel;

        [Tooltip("Summary text on the Win panel.")]
        [SerializeField] private TextMeshProUGUI _winSummaryText;

        [Tooltip("Reset button on the Win panel.")]
        [SerializeField] private Button _winResetButton;

        private Rect _lastSafeArea;
        private int _lastWholeSecond = -1;
        private int _lastDeathCount = -1;
        private bool _promptVisible;
        private Tween _promptTween;
        private Tween _flashTween;
        private Tween _panelTween;

        public event Action ResetRequested;
        public event Action InteractRequested;

        private void Awake()
        {
            ValidateFields();
            HideEndPanelsImmediate();
            HideInteractPromptImmediate();
            ApplySafeAreaIfChanged();
        }

        private void OnEnable()
        {
            _resetButton.onClick.AddListener(HandleResetClicked);
            _deathResetButton.onClick.AddListener(HandleResetClicked);
            _winResetButton.onClick.AddListener(HandleResetClicked);
            _interactPromptButton.onClick.AddListener(HandleInteractClicked);
        }

        private void OnDisable()
        {
            _resetButton.onClick.RemoveListener(HandleResetClicked);
            _deathResetButton.onClick.RemoveListener(HandleResetClicked);
            _winResetButton.onClick.RemoveListener(HandleResetClicked);
            _interactPromptButton.onClick.RemoveListener(HandleInteractClicked);
            KillTweens();
        }

        private void Update()
        {
            ApplySafeAreaIfChanged();
        }

        public void SetObjective(EscapeObjective objective)
        {
            switch (objective)
            {
                case EscapeObjective.ActivateRoom2Steps:
                    _objectiveText.text = ObjectiveButton;
                    break;
                case EscapeObjective.CrossRoom2ToExit:
                    _objectiveText.text = ObjectiveCross;
                    break;
                case EscapeObjective.Escaped:
                    _objectiveText.text = ObjectiveDone;
                    break;
                default:
                    _objectiveText.text = ObjectiveClimb;
                    break;
            }
        }

        public void SetStats(float elapsedSeconds, int deaths)
        {
            int wholeSeconds = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds));
            if (wholeSeconds == _lastWholeSecond && deaths == _lastDeathCount)
            {
                return;
            }

            _lastWholeSecond = wholeSeconds;
            _lastDeathCount = deaths;
            int mins = wholeSeconds / 60;
            int secs = wholeSeconds % 60;
            _statsText.text = string.Format("{0:00}:{1:00}   |   Deaths: {2}", mins, secs, deaths);
        }

        public void ShowInteractPrompt(string label, Vector3 worldPos, Camera worldCamera)
        {
            if (worldCamera == null)
            {
                HideInteractPromptImmediate();
                return;
            }

            Vector3 screenPos = worldCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f)
            {
                HideInteractPromptImmediate();
                return;
            }

            _interactPromptRoot.position = new Vector3(screenPos.x, screenPos.y, 0f);
            if (!string.IsNullOrEmpty(label) && _interactPromptLabel.text != label)
            {
                _interactPromptLabel.text = label;
            }

            if (!_promptVisible)
            {
                _promptVisible = true;
                _interactPromptRoot.gameObject.SetActive(true);
                if (_promptTween != null && _promptTween.IsActive())
                {
                    _promptTween.Kill();
                }
                _interactPromptVisual.localScale = new Vector3(0.75f, 0.75f, 1f);
                _promptTween = _interactPromptVisual
                    .DOScale(Vector3.one, 0.18f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true);
            }
        }

        public void HideInteractPromptImmediate()
        {
            _promptVisible = false;
            if (_promptTween != null && _promptTween.IsActive())
            {
                _promptTween.Kill();
            }
            if (_interactPromptRoot != null)
            {
                _interactPromptRoot.gameObject.SetActive(false);
            }
        }

        public void ShowDeath(DeathCause cause)
        {
            HideInteractPromptImmediate();
            TriggerDamageFlash();

            _deathReasonText.text = cause == DeathCause.Trap
                ? "Hit by spike trap in Room 2"
                : "Fell into the Room 2 abyss";

            ShowPanel(_deathPanel, delay: 0.45f);
        }

        public void ShowWin(float elapsedSeconds, int deaths)
        {
            HideInteractPromptImmediate();

            int whole = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds));
            int mins = whole / 60;
            int secs = whole % 60;
            _winSummaryText.text = string.Format("Time: {0:00}:{1:00}   |   Deaths: {2}", mins, secs, deaths);

            ShowPanel(_winPanel, delay: 0.1f);
        }

        private void TriggerDamageFlash()
        {
            if (_damageFlashImage == null)
            {
                return;
            }

            if (_flashTween != null && _flashTween.IsActive())
            {
                _flashTween.Kill();
            }

            Color c = _damageFlashImage.color;
            c.a = 0.52f;
            _damageFlashImage.color = c;
            Color targetColor = c;
            targetColor.a = 0f;
            _flashTween = DOTween
                .To(() => _damageFlashImage.color, col => _damageFlashImage.color = col, targetColor, 0.45f)
                .SetUpdate(true);
        }

        private void ShowPanel(CanvasGroup panel, float delay)
        {
            if (_panelTween != null && _panelTween.IsActive())
            {
                _panelTween.Kill();
            }

            panel.gameObject.SetActive(true);
            panel.alpha = 0f;
            panel.interactable = true;
            panel.blocksRaycasts = true;
            _panelTween = DOTween
                .To(() => panel.alpha, a => panel.alpha = a, 1f, 0.3f)
                .SetDelay(delay)
                .SetUpdate(true);
        }

        private void HideEndPanelsImmediate()
        {
            if (_deathPanel != null)
            {
                _deathPanel.alpha = 0f;
                _deathPanel.interactable = false;
                _deathPanel.blocksRaycasts = false;
                _deathPanel.gameObject.SetActive(false);
            }
            if (_winPanel != null)
            {
                _winPanel.alpha = 0f;
                _winPanel.interactable = false;
                _winPanel.blocksRaycasts = false;
                _winPanel.gameObject.SetActive(false);
            }
            if (_damageFlashImage != null)
            {
                Color c = _damageFlashImage.color;
                c.a = 0f;
                _damageFlashImage.color = c;
            }
        }

        private void ApplySafeAreaIfChanged()
        {
            if (_safeArea == null)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            if (safe == _lastSafeArea)
            {
                return;
            }

            _lastSafeArea = safe;
            float minX;
            float minY;
            float maxX;
            float maxY;
            SafeAreaMath.ComputeAnchors(
                safe.x, safe.y, safe.width, safe.height,
                Screen.width, Screen.height,
                out minX, out minY, out maxX, out maxY);
            _safeArea.anchorMin = new Vector2(minX, minY);
            _safeArea.anchorMax = new Vector2(maxX, maxY);
        }

        private void HandleResetClicked()
        {
            if (ResetRequested != null)
            {
                ResetRequested.Invoke();
            }
        }

        private void HandleInteractClicked()
        {
            if (InteractRequested != null)
            {
                InteractRequested.Invoke();
            }
        }

        private void KillTweens()
        {
            if (_promptTween != null && _promptTween.IsActive()) _promptTween.Kill();
            if (_flashTween != null && _flashTween.IsActive()) _flashTween.Kill();
            if (_panelTween != null && _panelTween.IsActive()) _panelTween.Kill();
        }

        private void ValidateFields()
        {
            if (_safeArea == null) throw new MissingReferenceException("EscapeHudView: _safeArea is required.");
            if (_objectiveText == null) throw new MissingReferenceException("EscapeHudView: _objectiveText is required.");
            if (_statsText == null) throw new MissingReferenceException("EscapeHudView: _statsText is required.");
            if (_resetButton == null) throw new MissingReferenceException("EscapeHudView: _resetButton is required.");
            if (_interactPromptRoot == null) throw new MissingReferenceException("EscapeHudView: _interactPromptRoot is required.");
            if (_interactPromptVisual == null) throw new MissingReferenceException("EscapeHudView: _interactPromptVisual is required.");
            if (_interactPromptButton == null) throw new MissingReferenceException("EscapeHudView: _interactPromptButton is required.");
            if (_interactPromptLabel == null) throw new MissingReferenceException("EscapeHudView: _interactPromptLabel is required.");
            if (_deathPanel == null) throw new MissingReferenceException("EscapeHudView: _deathPanel is required.");
            if (_deathReasonText == null) throw new MissingReferenceException("EscapeHudView: _deathReasonText is required.");
            if (_deathResetButton == null) throw new MissingReferenceException("EscapeHudView: _deathResetButton is required.");
            if (_winPanel == null) throw new MissingReferenceException("EscapeHudView: _winPanel is required.");
            if (_winSummaryText == null) throw new MissingReferenceException("EscapeHudView: _winSummaryText is required.");
            if (_winResetButton == null) throw new MissingReferenceException("EscapeHudView: _winResetButton is required.");
        }
    }
}
