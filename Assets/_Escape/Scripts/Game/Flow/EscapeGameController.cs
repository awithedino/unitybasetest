using System.Collections.Generic;
using Escape.CameraRig;
using Escape.Config;
using Escape.Core;
using Escape.Interaction;
using Escape.Player;
using Escape.UI;
using Escape.Validation;
using Escape.World;
using UnityEngine;

namespace Escape.Flow
{
    /// <summary>
    /// Scene composition root wiring run rules to player, world, camera, and HUD.
    /// </summary>
    public class EscapeGameController : MonoBehaviour
    {
        private const string BestTimePrefsKey = "Escape_BestTimeSeconds";
        private const float RespawnHazardGraceSeconds = 0.25f;

        [Header("Config")]
        [Tooltip("Player movement, jump, interaction, and trap timing config.")]
        [RequiredField]
        [SerializeField] private PlayerConfig _playerConfig;

        [Tooltip("Camera follow, orbit, collision, and glance config.")]
        [RequiredField]
        [SerializeField] private CameraConfig _cameraConfig;

        [Header("Scene Actors")]
        [Tooltip("Player movement controller.")]
        [RequiredField]
        [SerializeField] private PlayerMotor _playerMotor;

        [Tooltip("Player animation presenter.")]
        [RequiredField]
        [SerializeField] private PlayerAnimatorView _playerAnimator;

        [Tooltip("Player interaction scanner.")]
        [RequiredField]
        [SerializeField] private PlayerInteractor _playerInteractor;

        [Tooltip("Third-person orbit camera rig.")]
        [RequiredField]
        [SerializeField] private OrbitCamera _orbitCamera;

        [Tooltip("HUD view presenter.")]
        [RequiredField]
        [SerializeField] private EscapeHudView _hudView;

        [Header("Level Interactables & Triggers")]
        [Tooltip("All four vent doors in Room 1 and Room 2.")]
        [SerializeField] private VentDoor[] _ventDoors;

        [Tooltip("Wall button in Room 2 that extends the steps.")]
        [SerializeField] private StepsButton _stepsButton;

        [Tooltip("Kill volumes (e.g., Room 2 abyss).")]
        [SerializeField] private KillVolume[] _killVolumes;

        [Tooltip("Rhythmic spike traps in Room 2.")]
        [SerializeField] private SpikeTrap[] _spikeTraps;

        [Tooltip("Exit trigger at the end of Room 2's vent.")]
        [SerializeField] private ExitVolume _exitVolume;

        [Tooltip("Ordered checkpoints in Room 2.")]
        [SerializeField] private CheckpointZone[] _checkpoints;

        [Tooltip("Starting locker door in Room 1 that the player opens to begin.")]
        [SerializeField] private LockerDoor _startLockerDoor;

        [Tooltip("Optional Room 1 camera viewpoint shown behind the Win screen.")]
        [SerializeField] private Transform _winCameraViewpoint;

        private EscapeRunState _runState;
        private readonly List<EscapeEvent> _eventBuffer = new List<EscapeEvent>(8);
        private IInteractable[] _allInteractables;
        private Camera _mainCamera;
        private bool _isRestarting;
        private float _respawnGraceRemaining;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            RequiredRef.Validate(this);

            if (!_playerConfig.IsValid())
            {
                Debug.LogError("EscapeGameController: PlayerConfig contains invalid values.", _playerConfig);
            }
            if (!_cameraConfig.IsValid())
            {
                Debug.LogError("EscapeGameController: CameraConfig contains invalid values.", _cameraConfig);
            }

            _mainCamera = _orbitCamera.CameraTransform.GetComponent<Camera>();
            if (_mainCamera == null)
            {
                throw new MissingReferenceException("EscapeGameController (" + name + "): OrbitCamera.CameraTransform requires a Camera component.");
            }

            bool startInLocker = _startLockerDoor != null;
            _runState = new EscapeRunState(0, _playerConfig.StepsHoldDuration, startInLocker);

            int doorCount = _ventDoors != null ? _ventDoors.Length : 0;
            int total = doorCount + (_stepsButton != null ? 1 : 0) + (_startLockerDoor != null ? 1 : 0);
            _allInteractables = new IInteractable[total];
            int idx = 0;

            for (int i = 0; i < doorCount; i++)
            {
                _allInteractables[idx++] = _ventDoors[i];
                if (_ventDoors[i] != null)
                {
                    _ventDoors[i].Configure(_playerConfig.DoorSlideDuration);
                }
            }
            if (_stepsButton != null)
            {
                _allInteractables[idx++] = _stepsButton;
                _stepsButton.Configure(_playerConfig.StepExtendDuration, _playerConfig.StepExtendStagger);
            }
            if (_startLockerDoor != null)
            {
                _allInteractables[idx] = _startLockerDoor;
                _startLockerDoor.Configure(_playerConfig.DoorSlideDuration);
            }
        }

        private void OnEnable()
        {
            BindEvents(true);
        }

        private void OnDisable()
        {
            BindEvents(false);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Start()
        {
            _orbitCamera.Initialize(_cameraConfig, _playerMotor.transform, _playerAnimator);
            _playerMotor.Initialize(_playerConfig, _orbitCamera.CameraTransform);
            _playerInteractor.Initialize(_playerConfig, _allInteractables);

            ResetLevelActors();

            _runState.Reset(keepDeathCount: false);
            DrainAndPresentEvents();
            _hudView.SetStats(_runState.ElapsedSeconds, _runState.DeathCount);
            _hudView.SetPauseButtonVisible(true);
            if (_startLockerDoor == null)
            {
                _hudView.ScheduleControlsHintFadeOut();
            }
        }

        private void Update()
        {
            if (_runState == null || _isRestarting)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) && !_orbitCamera.IsSpectatorActive)
            {
                TogglePause();
            }

            if (_runState.Phase != RunPhase.Paused)
            {
                if (_respawnGraceRemaining > 0f)
                {
                    _respawnGraceRemaining = Mathf.Max(0f, _respawnGraceRemaining - Mathf.Min(Time.deltaTime, 0.05f));
                }

                _runState.Tick(Time.deltaTime);
                _playerAnimator.SetLocomotion(_playerMotor.HorizontalSpeedNormalized, _playerMotor.IsGrounded);
                _hudView.SetStats(_runState.ElapsedSeconds, _runState.DeathCount);
                _hudView.SetStepsCountdown(_runState.StepsExtended && _runState.Phase == RunPhase.Playing, _runState.StepsRemainingSeconds);
                UpdateInteractPrompt();
            }

            DrainAndPresentEvents();
        }

        private void BindEvents(bool subscribe)
        {
            if (_hudView != null)
            {
                if (subscribe)
                {
                    _hudView.ResetRequested += HandleResetRequested;
                    _hudView.RespawnAtCheckpointRequested += HandleRespawnAtCheckpointRequested;
                    _hudView.InteractRequested += HandleInteractRequested;
                    _hudView.PauseRequested += HandlePauseRequested;
                    _hudView.ResumeRequested += HandleResumeRequested;
                    _hudView.ExitRequested += HandleExitRequested;
                }
                else
                {
                    _hudView.ResetRequested -= HandleResetRequested;
                    _hudView.RespawnAtCheckpointRequested -= HandleRespawnAtCheckpointRequested;
                    _hudView.InteractRequested -= HandleInteractRequested;
                    _hudView.PauseRequested -= HandlePauseRequested;
                    _hudView.ResumeRequested -= HandleResumeRequested;
                    _hudView.ExitRequested -= HandleExitRequested;
                }
            }

            if (_ventDoors != null)
            {
                for (int i = 0; i < _ventDoors.Length; i++)
                {
                    if (_ventDoors[i] == null) continue;
                    if (subscribe) _ventDoors[i].Opened += HandleDoorOpened;
                    else _ventDoors[i].Opened -= HandleDoorOpened;
                }
            }

            if (_stepsButton != null)
            {
                if (subscribe) _stepsButton.Pressed += HandleButtonPressed;
                else _stepsButton.Pressed -= HandleButtonPressed;
            }

            if (_startLockerDoor != null)
            {
                if (subscribe) _startLockerDoor.Opened += HandleLockerOpened;
                else _startLockerDoor.Opened -= HandleLockerOpened;
            }

            if (_killVolumes != null)
            {
                for (int i = 0; i < _killVolumes.Length; i++)
                {
                    if (_killVolumes[i] == null) continue;
                    if (subscribe) _killVolumes[i].Triggered += HandleKillTriggered;
                    else _killVolumes[i].Triggered -= HandleKillTriggered;
                }
            }

            if (_spikeTraps != null)
            {
                for (int i = 0; i < _spikeTraps.Length; i++)
                {
                    if (_spikeTraps[i] == null) continue;
                    if (subscribe) _spikeTraps[i].Triggered += HandleKillTriggered;
                    else _spikeTraps[i].Triggered -= HandleKillTriggered;
                }
            }

            if (_exitVolume != null)
            {
                if (subscribe) _exitVolume.Reached += HandleExitReached;
                else _exitVolume.Reached -= HandleExitReached;
            }

            if (_checkpoints != null)
            {
                for (int i = 0; i < _checkpoints.Length; i++)
                {
                    if (_checkpoints[i] == null) continue;
                    if (subscribe) _checkpoints[i].Reached += HandleCheckpointReached;
                    else _checkpoints[i].Reached -= HandleCheckpointReached;
                }
            }
        }

        private void ResetLevelActors()
        {
            if (_ventDoors != null)
            {
                for (int i = 0; i < _ventDoors.Length; i++)
                {
                    if (_ventDoors[i] != null) _ventDoors[i].ResetClosed();
                }
            }
            if (_stepsButton != null)
            {
                _stepsButton.ResetButton();
            }
            if (_startLockerDoor != null)
            {
                _startLockerDoor.ResetClosed();
            }
            if (_spikeTraps != null)
            {
                for (int i = 0; i < _spikeTraps.Length; i++)
                {
                    if (_spikeTraps[i] != null)
                    {
                        _spikeTraps[i].Configure(
                            _playerConfig.TrapCyclePeriod,
                            _playerConfig.TrapWarningDuration,
                            _playerConfig.TrapActiveDuration);
                    }
                }
            }
            if (_checkpoints != null)
            {
                for (int i = 0; i < _checkpoints.Length; i++)
                {
                    if (_checkpoints[i] != null) _checkpoints[i].ResetVisual();
                }
            }
        }

        private void UpdateInteractPrompt()
        {
            if (_runState.Phase == RunPhase.Playing)
            {
                IInteractable target = _playerInteractor.CurrentTarget;
                if (target != null && target.CanInteract)
                {
                    _hudView.ShowInteractPrompt(target.PromptLabel, target.PromptWorldPosition, _mainCamera);
                    return;
                }
            }

            _hudView.HideInteractPromptImmediate();
        }

        private void TogglePause()
        {
            if (_runState.Phase == RunPhase.Playing)
            {
                _runState.TryPause();
            }
            else if (_runState.Phase == RunPhase.Paused)
            {
                _runState.TryResume();
            }
        }

        private void HandlePauseRequested()
        {
            if (_runState != null && !_isRestarting)
            {
                TogglePause();
            }
        }

        private void HandleResumeRequested()
        {
            if (_runState != null && !_isRestarting)
            {
                _runState.TryResume();
            }
        }

        private void HandleInteractRequested()
        {
            if (_runState != null && !_isRestarting && _runState.Phase == RunPhase.Playing)
            {
                _playerInteractor.TryInteractCurrent();
            }
        }

        private void HandleDoorOpened(VentDoor door)
        {
            if (_runState != null && door != null && _runState.TryOpenDoor(door.Id))
            {
                _orbitCamera.TriggerShake(0.06f, 0.18f);
            }
        }

        private void HandleLockerOpened(LockerDoor locker)
        {
            if (_runState != null && locker != null && _runState.TryOpenDoor(locker.Id))
            {
                _orbitCamera.TriggerShake(0.06f, 0.2f);
                _hudView.ScheduleControlsHintFadeOut();
            }
        }

        private void HandleButtonPressed(StepsButton button)
        {
            if (_runState != null && button != null && _runState.TryPressStepsButton())
            {
                _orbitCamera.TriggerShake(0.08f, 0.25f);
                _orbitCamera.FocusTemporarily(button.FocusTargetPosition, _cameraConfig.GlanceDuration);
            }
        }

        private void HandleKillTriggered(DeathCause cause)
        {
            if (_runState != null && !_isRestarting && _respawnGraceRemaining <= 0f)
            {
                _runState.Kill(cause);
            }
        }

        private void HandleExitReached()
        {
            if (_runState != null && !_isRestarting)
            {
                _runState.ReachExit();
            }
        }

        private void HandleCheckpointReached(CheckpointZone checkpoint)
        {
            if (_runState != null && checkpoint != null)
            {
                _runState.TryActivateCheckpoint(checkpoint.Id, checkpoint.Order);
            }
        }

        private void HandleRespawnAtCheckpointRequested()
        {
            if (_runState != null && !_isRestarting && _runState.TryRespawnAtCheckpoint())
            {
                _respawnGraceRemaining = RespawnHazardGraceSeconds;
                DrainAndPresentEvents();
            }
        }

        private void HandleResetRequested()
        {
            if (_isRestarting)
            {
                return;
            }

            _isRestarting = true;
            _playerMotor.SetInputLocked(true);
            _playerInteractor.SetScanningEnabled(false);
            _orbitCamera.SetInputLocked(true);
            _hudView.HideInteractPromptImmediate();
            _hudView.PlayShutterClose(CompleteSceneReload);
        }

        private void HandleExitRequested()
        {
            if (_isRestarting)
            {
                return;
            }

            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CompleteSceneReload()
        {
            Time.timeScale = 1f;
            SceneReloader.MarkPendingShutterOpen();
            SceneReloader.ReloadActiveScene();
        }

        private void DrainAndPresentEvents()
        {
            _runState.DrainEvents(_eventBuffer);
            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                EscapeEvent evt = _eventBuffer[i];
                switch (evt.Type)
                {
                    case EscapeEventType.RunPaused:
                        SetGameplayPaused(true);
                        _hudView.ShowPause(_runState.HasCheckpoint);
                        break;
                    case EscapeEventType.RunResumed:
                        SetGameplayPaused(false);
                        _hudView.HidePauseImmediate();
                        break;
                    case EscapeEventType.StepsRetracted:
                        if (_stepsButton != null)
                        {
                            _stepsButton.RetractAndReset();
                        }
                        _hudView.SetStepsCountdown(false, 0f);
                        break;
                    case EscapeEventType.CheckpointReached:
                        ActivateCheckpointVisual(evt.TargetId);
                        break;
                    case EscapeEventType.PlayerDied:
                        PrepareEndOverlay();
                        _playerMotor.SetInputLocked(true);
                        _playerInteractor.SetScanningEnabled(false);
                        _playerAnimator.PlayDeath();
                        _orbitCamera.TriggerShake(0.22f, 0.35f);
                        _hudView.ShowDeath(evt.DeathCause, _runState.HasCheckpoint);
                        break;
                    case EscapeEventType.PlayerRespawned:
                        RespawnAtCheckpointVisual(evt.TargetId);
                        break;
                    case EscapeEventType.PlayerEscaped:
                        PrepareEndOverlay();
                        _playerMotor.SetInputLocked(true);
                        _playerInteractor.SetScanningEnabled(false);
                        PresentWin();
                        break;
                }
            }
        }

        private void SetGameplayPaused(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            _playerMotor.SetInputLocked(paused);
            _playerInteractor.SetScanningEnabled(!paused);
            _orbitCamera.SetInputLocked(paused);
        }

        private void PrepareEndOverlay()
        {
            Time.timeScale = 1f;
            _hudView.HidePauseImmediate();
            _hudView.SetPauseButtonVisible(false);
            _orbitCamera.SetInputLocked(false);
        }

        private void ActivateCheckpointVisual(string checkpointId)
        {
            CheckpointZone reachedCp = FindCheckpointById(checkpointId);
            if (reachedCp == null)
            {
                return;
            }

            if (_checkpoints != null)
            {
                for (int i = 0; i < _checkpoints.Length; i++)
                {
                    CheckpointZone other = _checkpoints[i];
                    if (other != null && other != reachedCp && other.IsCurrentRespawn)
                    {
                        other.SetCurrentRespawn(false);
                    }
                }
            }

            reachedCp.SetActivated(true, animate: true);
            _hudView.ShowCheckpointReached(reachedCp.DisplayName);
        }

        private void RespawnAtCheckpointVisual(string checkpointId)
        {
            CheckpointZone respawnCp = FindCheckpointById(checkpointId);
            if (respawnCp == null)
            {
                return;
            }

            Time.timeScale = 1f;
            _hudView.HidePauseImmediate();
            _hudView.HideDeathImmediate();
            _hudView.SetPauseButtonVisible(true);
            _orbitCamera.SetInputLocked(false);
            _playerMotor.TeleportTo(respawnCp.SpawnPosition, respawnCp.SpawnRotation);
            _playerAnimator.ResetToIdle();
            _orbitCamera.SnapBehindTarget();
            _playerInteractor.SetScanningEnabled(true);
            _hudView.SetStats(_runState.ElapsedSeconds, _runState.DeathCount);
        }

        private void PresentWin()
        {
            if (_winCameraViewpoint != null)
            {
                _orbitCamera.EnterShowcaseView(_winCameraViewpoint.position, _winCameraViewpoint.rotation);
            }

            float previousBest = PlayerPrefs.GetFloat(BestTimePrefsKey, 0f);
            bool isNewBest = BestTimeEvaluator.TryUpdateBestTime(previousBest, _runState.ElapsedSeconds, out float bestSeconds);
            if (isNewBest)
            {
                PlayerPrefs.SetFloat(BestTimePrefsKey, bestSeconds);
                PlayerPrefs.Save();
            }

            _hudView.ShowWin(_runState.ElapsedSeconds, _runState.DeathCount, bestSeconds, isNewBest);
        }

        private CheckpointZone FindCheckpointById(string checkpointId)
        {
            if (_checkpoints == null || string.IsNullOrEmpty(checkpointId))
            {
                return null;
            }

            for (int i = 0; i < _checkpoints.Length; i++)
            {
                if (_checkpoints[i] != null && _checkpoints[i].Id == checkpointId)
                {
                    return _checkpoints[i];
                }
            }

            return null;
        }
    }
}
