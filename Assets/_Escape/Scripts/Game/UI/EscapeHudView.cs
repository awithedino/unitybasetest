using System;
using DG.Tweening;
using Escape.Core;
using Escape.Flow;
using Escape.Validation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Escape.UI
{
    /// <summary>
    /// HUD presenter for timer, interact prompt, pause, death, and win UI.
    /// </summary>
    public class EscapeHudView : MonoBehaviour
    {
        private static readonly Color CountdownNormalColor = new Color(0.30f, 0.98f, 0.52f, 1f);
        private static readonly Color CountdownUrgentColor = new Color(1f, 0.36f, 0.28f, 1f);
        private static readonly Color NewBestColor = new Color(1f, 0.82f, 0.28f, 1f);
        private static readonly Color SavedBestColor = new Color(0.72f, 0.78f, 0.86f, 1f);

        [Header("Safe Area")]
        [Tooltip("Stretched SafeArea child inside Canvas_Hud.")]
        [RequiredField]
        [SerializeField] private RectTransform _safeArea;

        [Header("HUD Elements")]
        [Tooltip("Large top-center run timer label.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _timerText;

        [Tooltip("Death count label inside the top timer card.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _deathsText;

        [Tooltip("Top-right Pause button.")]
        [RequiredField]
        [SerializeField] private Button _pauseButton;

        [Tooltip("Top-right Restart button.")]
        [RequiredField]
        [SerializeField] private Button _hudResetButton;

        [Tooltip("Full-screen camera shutter transition overlay.")]
        [RequiredField]
        [SerializeField] private CameraShutterOverlay _shutterOverlay;

        [Tooltip("Optional top-center pill shown while Room 2 steps are counting down.")]
        [SerializeField] private GameObject _stepsCountdownRoot;

        [Tooltip("Text label displaying remaining seconds before steps retract.")]
        [SerializeField] private TextMeshProUGUI _stepsCountdownText;

        [Header("Floating Interact Prompt")]
        [Tooltip("Root RectTransform moved to the screen position of the active interactable.")]
        [RequiredField]
        [SerializeField] private RectTransform _interactPromptRoot;

        [Tooltip("Inner Visual RectTransform animated cleanly with DOTween.")]
        [RequiredField]
        [SerializeField] private RectTransform _interactPromptVisual;

        [Tooltip("Button clicked by the user to trigger interaction.")]
        [RequiredField]
        [SerializeField] private Button _interactPromptButton;

        [Tooltip("Action text on the floating interact prompt.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _interactPromptLabel;

        [Header("Pause Menu")]
        [Tooltip("Pause overlay CanvasGroup (saved inactive).")]
        [RequiredField]
        [SerializeField] private CanvasGroup _pausePanel;

        [Tooltip("Resume button on the Pause panel.")]
        [RequiredField]
        [SerializeField] private Button _pauseResumeButton;

        [Tooltip("Checkpoint respawn button on the Pause panel.")]
        [RequiredField]
        [SerializeField] private Button _pauseCheckpointButton;

        [Tooltip("Restart from start button on the Pause panel.")]
        [RequiredField]
        [SerializeField] private Button _pauseResetButton;

        [Tooltip("Exit game button on the Pause panel.")]
        [RequiredField]
        [SerializeField] private Button _pauseExitButton;

        [Header("Feedback & End Panels")]
        [Tooltip("Full-screen red flash image shown briefly on death.")]
        [SerializeField] private Image _damageFlashImage;

        [Tooltip("Death overlay CanvasGroup (saved inactive).")]
        [RequiredField]
        [SerializeField] private CanvasGroup _deathPanel;

        [Tooltip("Death reason text on the Death panel.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _deathReasonText;

        [Tooltip("Reset button on the Death panel.")]
        [RequiredField]
        [SerializeField] private Button _deathResetButton;

        [Tooltip("Return to last checkpoint button on the Death panel.")]
        [RequiredField]
        [SerializeField] private Button _deathCheckpointButton;

        [Tooltip("Optional top-center toast CanvasGroup shown when reaching a checkpoint.")]
        [SerializeField] private CanvasGroup _checkpointToast;

        [Tooltip("Text label inside the checkpoint toast.")]
        [SerializeField] private TextMeshProUGUI _checkpointToastText;

        [Tooltip("Win overlay CanvasGroup (saved inactive).")]
        [RequiredField]
        [SerializeField] private CanvasGroup _winPanel;

        [Tooltip("Summary text on the Win panel.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _winSummaryText;

        [Tooltip("Best time and new-record label on the Win panel.")]
        [RequiredField]
        [SerializeField] private TextMeshProUGUI _winBestTimeText;

        [Tooltip("Reset button on the Win panel.")]
        [RequiredField]
        [SerializeField] private Button _winResetButton;

        [Header("One-Time Controls Hint")]
        [Tooltip("Controls banner shown once at initial launch.")]
        [SerializeField] private CanvasGroup _controlsHintPanel;

        [Tooltip("Seconds to hold controls hint after starting locker opens before fading.")]
        [Min(0f)]
        [SerializeField] private float _controlsHintHoldDuration = 3.5f;

        [Tooltip("Seconds for the one-time controls hint fade-out.")]
        [Min(0.05f)]
        [SerializeField] private float _controlsHintFadeDuration = 0.5f;

        private static bool _controlsHintDismissed;

        private Rect _lastSafeArea;
        private int _lastWholeSecond = -1;
        private int _lastDeathCount = -1;
        private int _lastCountdownTenths = -1;
        private bool _promptVisible;
        private bool _countdownVisible;
        private Tween _promptTween;
        private Tween _flashTween;
        private Tween _panelTween;
        private Tween _toastTween;
        private Tween _controlsHintTween;

        public event Action ResetRequested;
        public event Action RespawnAtCheckpointRequested;
        public event Action InteractRequested;
        public event Action PauseRequested;
        public event Action ResumeRequested;
        public event Action ExitRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _controlsHintDismissed = false;
        }

        private void Awake()
        {
            RequiredRef.Validate(this);
            HideEndPanelsImmediate();
            HideInteractPromptImmediate();
            ApplySafeAreaIfChanged();
            InitializeControlsHint();

            if (SceneReloader.ConsumePendingShutterOpen())
            {
                _shutterOverlay.PlayOpenFromClosed();
            }
            else
            {
                _shutterOverlay.HideImmediate();
            }
        }

        private void OnEnable()
        {
            BindButtons(true);
        }

        private void OnDisable()
        {
            BindButtons(false);
            KillTweens();
        }

        private void Update()
        {
            ApplySafeAreaIfChanged();
        }

        public void SetStats(float elapsedSeconds, int deaths)
        {
            int wholeSeconds = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds));
            if (wholeSeconds != _lastWholeSecond)
            {
                _lastWholeSecond = wholeSeconds;
                int mins = wholeSeconds / 60;
                int secs = wholeSeconds % 60;
                _timerText.SetText("{0:00}:{1:00}", mins, secs);
            }

            if (deaths != _lastDeathCount)
            {
                _lastDeathCount = deaths;
                _deathsText.SetText("Deaths: {0}", deaths);
            }
        }

        public void SetStepsCountdown(bool active, float remainingSeconds)
        {
            if (_stepsCountdownRoot == null)
            {
                return;
            }

            if (!active)
            {
                if (_countdownVisible)
                {
                    _countdownVisible = false;
                    _lastCountdownTenths = -1;
                    _stepsCountdownRoot.SetActive(false);
                }
                return;
            }

            if (!_countdownVisible)
            {
                _countdownVisible = true;
                _stepsCountdownRoot.SetActive(true);
            }

            int tenths = Mathf.Clamp(Mathf.CeilToInt(remainingSeconds * 10f), 0, 999);
            if (tenths != _lastCountdownTenths)
            {
                _lastCountdownTenths = tenths;
                if (_stepsCountdownText != null)
                {
                    _stepsCountdownText.SetText("STEPS: {0}.{1}s", tenths / 10, tenths % 10);
                    _stepsCountdownText.color = remainingSeconds <= 2f ? CountdownUrgentColor : CountdownNormalColor;
                }
            }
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
                TweenUtility.Kill(ref _promptTween);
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
            TweenUtility.Kill(ref _promptTween);
            if (_interactPromptRoot != null)
            {
                _interactPromptRoot.gameObject.SetActive(false);
            }
        }

        public void ShowPause(bool hasCheckpoint)
        {
            HideInteractPromptImmediate();
            _pauseCheckpointButton.interactable = hasCheckpoint;
            ShowPanel(_pausePanel, delay: 0f, duration: 0.16f);
        }

        public void HidePauseImmediate()
        {
            TweenUtility.Kill(ref _panelTween);
            HideCanvasGroup(_pausePanel);
        }

        public void SetPauseButtonVisible(bool visible)
        {
            if (_pauseButton != null)
            {
                _pauseButton.gameObject.SetActive(visible);
            }
            if (_hudResetButton != null)
            {
                _hudResetButton.gameObject.SetActive(visible);
            }
        }

        public void ScheduleControlsHintFadeOut()
        {
            if (_controlsHintPanel == null || _controlsHintDismissed || !_controlsHintPanel.gameObject.activeSelf)
            {
                return;
            }

            _controlsHintDismissed = true;
            TweenUtility.Kill(ref _controlsHintTween);
            _controlsHintTween = DOTween
                .To(() => _controlsHintPanel.alpha, a => _controlsHintPanel.alpha = a, 0f, _controlsHintFadeDuration)
                .SetDelay(_controlsHintHoldDuration)
                .OnComplete(() => HideCanvasGroup(_controlsHintPanel));
        }

        public void PlayShutterClose(Action onClosed)
        {
            if (_shutterOverlay != null)
            {
                _shutterOverlay.PlayClose(onClosed);
                return;
            }

            if (onClosed != null)
            {
                onClosed.Invoke();
            }
        }

        public void ShowDeath(DeathCause cause, bool hasCheckpoint = false)
        {
            HideInteractPromptImmediate();
            HideControlsHintImmediate();
            TriggerDamageFlash();

            _deathReasonText.text = cause == DeathCause.Trap
                ? "Hit by spike trap in Room 2"
                : "Fell into the Room 2 abyss";

            _deathCheckpointButton.interactable = hasCheckpoint;
            ShowPanel(_deathPanel, delay: 0.45f, duration: 0.3f);
        }

        public void HideDeathImmediate()
        {
            TweenUtility.Kill(ref _panelTween);
            TweenUtility.Kill(ref _flashTween);
            HideCanvasGroup(_deathPanel);
            ClearDamageFlash();
        }

        public void ShowCheckpointReached(string checkpointName)
        {
            if (_checkpointToast == null)
            {
                return;
            }

            if (_checkpointToastText != null)
            {
                _checkpointToastText.text = string.IsNullOrEmpty(checkpointName)
                    ? "CHECKPOINT REACHED"
                    : "CHECKPOINT: " + checkpointName.ToUpperInvariant();
            }

            TweenUtility.Kill(ref _toastTween);

            _checkpointToast.gameObject.SetActive(true);
            _checkpointToast.alpha = 0f;
            _checkpointToast.interactable = false;
            _checkpointToast.blocksRaycasts = false;

            Sequence seq = DOTween.Sequence();
            seq.Append(DOTween.To(() => _checkpointToast.alpha, a => _checkpointToast.alpha = a, 1f, 0.2f));
            seq.AppendInterval(1.6f);
            seq.Append(DOTween.To(() => _checkpointToast.alpha, a => _checkpointToast.alpha = a, 0f, 0.35f));
            seq.OnComplete(() =>
            {
                if (_checkpointToast != null)
                {
                    _checkpointToast.gameObject.SetActive(false);
                }
            });
            seq.SetUpdate(true);
            _toastTween = seq;
        }

        public void ShowWin(float elapsedSeconds, int deaths, float bestSeconds, bool isNewBest)
        {
            HideInteractPromptImmediate();
            HideControlsHintImmediate();

            _winSummaryText.text = string.Format("Time: {0}   |   Deaths: {1}", FormatWinTime(elapsedSeconds), deaths);
            _winBestTimeText.text = isNewBest
                ? string.Format("Best: {0}   \u2022   NEW BEST!", FormatWinTime(bestSeconds))
                : string.Format("Best: {0}", FormatWinTime(bestSeconds));
            _winBestTimeText.color = isNewBest ? NewBestColor : SavedBestColor;

            ShowPanel(_winPanel, delay: 0.1f, duration: 0.3f);
        }

        private static string FormatWinTime(float seconds)
        {
            int totalTenths = Mathf.Max(0, Mathf.FloorToInt(seconds * 10f + 0.0001f));
            int mins = totalTenths / 600;
            int secs = (totalTenths % 600) / 10;
            int tenths = totalTenths % 10;
            return string.Format("{0:00}:{1:00}.{2}", mins, secs, tenths);
        }

        private void TriggerDamageFlash()
        {
            if (_damageFlashImage == null)
            {
                return;
            }

            TweenUtility.Kill(ref _flashTween);

            Color c = _damageFlashImage.color;
            c.a = 0.52f;
            _damageFlashImage.color = c;
            Color targetColor = c;
            targetColor.a = 0f;
            _flashTween = DOTween
                .To(() => _damageFlashImage.color, col => _damageFlashImage.color = col, targetColor, 0.45f)
                .SetUpdate(true);
        }

        private void ShowPanel(CanvasGroup panel, float delay, float duration)
        {
            TweenUtility.Kill(ref _panelTween);

            panel.gameObject.SetActive(true);
            panel.alpha = 0f;
            panel.interactable = true;
            panel.blocksRaycasts = true;
            _panelTween = DOTween
                .To(() => panel.alpha, a => panel.alpha = a, 1f, duration)
                .SetDelay(delay)
                .SetUpdate(true);
        }

        private void HideEndPanelsImmediate()
        {
            HideCanvasGroup(_pausePanel);
            HideCanvasGroup(_deathPanel);
            HideCanvasGroup(_winPanel);
            HideCanvasGroup(_checkpointToast);
            ClearDamageFlash();

            if (_stepsCountdownRoot != null)
            {
                _countdownVisible = false;
                _lastCountdownTenths = -1;
                _stepsCountdownRoot.SetActive(false);
            }
        }

        private void ClearDamageFlash()
        {
            if (_damageFlashImage != null)
            {
                Color c = _damageFlashImage.color;
                c.a = 0f;
                _damageFlashImage.color = c;
            }
        }

        private static void HideCanvasGroup(CanvasGroup group)
        {
            if (group == null)
            {
                return;
            }

            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            group.gameObject.SetActive(false);
        }

        private void BindButtons(bool subscribe)
        {
            BindButton(_pauseButton, HandlePauseClicked, subscribe);
            BindButton(_hudResetButton, HandleResetClicked, subscribe);
            BindButton(_pauseResumeButton, HandleResumeClicked, subscribe);
            BindButton(_pauseCheckpointButton, HandleCheckpointClicked, subscribe);
            BindButton(_pauseResetButton, HandleResetClicked, subscribe);
            BindButton(_pauseExitButton, HandleExitClicked, subscribe);
            BindButton(_deathResetButton, HandleResetClicked, subscribe);
            BindButton(_deathCheckpointButton, HandleCheckpointClicked, subscribe);
            BindButton(_winResetButton, HandleResetClicked, subscribe);
            BindButton(_interactPromptButton, HandleInteractClicked, subscribe);
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction handler, bool subscribe)
        {
            if (button == null)
            {
                return;
            }

            if (subscribe)
            {
                button.onClick.AddListener(handler);
            }
            else
            {
                button.onClick.RemoveListener(handler);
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

        private void HandlePauseClicked()
        {
            if (PauseRequested != null)
            {
                PauseRequested.Invoke();
            }
        }

        private void HandleResumeClicked()
        {
            if (ResumeRequested != null)
            {
                ResumeRequested.Invoke();
            }
        }

        private void HandleExitClicked()
        {
            if (ExitRequested != null)
            {
                ExitRequested.Invoke();
            }
        }

        private void HandleResetClicked()
        {
            if (ResetRequested != null)
            {
                ResetRequested.Invoke();
            }
        }

        private void HandleCheckpointClicked()
        {
            if (RespawnAtCheckpointRequested != null)
            {
                RespawnAtCheckpointRequested.Invoke();
            }
        }

        private void HandleInteractClicked()
        {
            if (InteractRequested != null)
            {
                InteractRequested.Invoke();
            }
        }

        private void InitializeControlsHint()
        {
            if (_controlsHintPanel == null)
            {
                return;
            }

            if (_controlsHintDismissed)
            {
                HideCanvasGroup(_controlsHintPanel);
                return;
            }

            _controlsHintPanel.gameObject.SetActive(true);
            _controlsHintPanel.alpha = 1f;
            _controlsHintPanel.interactable = false;
            _controlsHintPanel.blocksRaycasts = false;
        }

        private void HideControlsHintImmediate()
        {
            TweenUtility.Kill(ref _controlsHintTween);
            _controlsHintDismissed = true;
            HideCanvasGroup(_controlsHintPanel);
        }

        private void KillTweens()
        {
            TweenUtility.Kill(ref _promptTween);
            TweenUtility.Kill(ref _flashTween);
            TweenUtility.Kill(ref _panelTween);
            TweenUtility.Kill(ref _toastTween);
            TweenUtility.Kill(ref _controlsHintTween);
        }
    }
}
