using System.Collections.Generic;
using Escape.CameraRig;
using Escape.Config;
using Escape.Core;
using Escape.Interaction;
using Escape.Player;
using Escape.UI;
using Escape.World;
using UnityEngine;

namespace Escape.Flow
{
    /// <summary>
    /// Single scene composition root wiring pure-C# run rules to player, interactables, camera, and HUD.
    /// </summary>
    public class EscapeGameController : MonoBehaviour
    {
        private static int _sessionDeathCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _sessionDeathCount = 0;
        }

        [Header("Config")]
        [Tooltip("Player movement, jump, interaction, and trap timing config.")]
        [SerializeField] private PlayerConfig _playerConfig;

        [Tooltip("Camera follow, orbit, collision, and glance config.")]
        [SerializeField] private CameraConfig _cameraConfig;

        [Header("Scene Actors")]
        [Tooltip("Player movement controller.")]
        [SerializeField] private PlayerMotor _playerMotor;

        [Tooltip("Player animation presenter.")]
        [SerializeField] private PlayerAnimatorView _playerAnimator;

        [Tooltip("Player interaction scanner.")]
        [SerializeField] private PlayerInteractor _playerInteractor;

        [Tooltip("Third-person orbit camera rig.")]
        [SerializeField] private OrbitCamera _orbitCamera;

        [Tooltip("HUD view presenter.")]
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

        [Tooltip("Trigger at Room 2 entry desk advancing the objective.")]
        [SerializeField] private Room2EntryTrigger _room2EntryTrigger;

        [Tooltip("Exit trigger at the end of Room 2's vent.")]
        [SerializeField] private ExitVolume _exitVolume;

        private EscapeRunState _runState;
        private readonly List<EscapeEvent> _eventBuffer = new List<EscapeEvent>(8);
        private IInteractable[] _allInteractables;
        private Camera _mainCamera;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            ValidateReferences();

            _mainCamera = _orbitCamera.CameraTransform.GetComponent<Camera>();
            _runState = new EscapeRunState(_sessionDeathCount);

            int doorCount = _ventDoors != null ? _ventDoors.Length : 0;
            int total = doorCount + (_stepsButton != null ? 1 : 0);
            _allInteractables = new IInteractable[total];
            for (int i = 0; i < doorCount; i++)
            {
                _allInteractables[i] = _ventDoors[i];
                if (_ventDoors[i] != null)
                {
                    _ventDoors[i].Configure(_playerConfig.DoorSlideDuration);
                }
            }
            if (_stepsButton != null)
            {
                _allInteractables[doorCount] = _stepsButton;
                _stepsButton.Configure(_playerConfig.StepExtendDuration, _playerConfig.StepExtendStagger);
            }
        }

        private void OnEnable()
        {
            _hudView.ResetRequested += HandleResetRequested;
            _hudView.InteractRequested += HandleInteractRequested;

            if (_ventDoors != null)
            {
                for (int i = 0; i < _ventDoors.Length; i++)
                {
                    if (_ventDoors[i] != null) _ventDoors[i].Opened += HandleDoorOpened;
                }
            }
            if (_stepsButton != null) _stepsButton.Pressed += HandleButtonPressed;
            if (_killVolumes != null)
            {
                for (int i = 0; i < _killVolumes.Length; i++)
                {
                    if (_killVolumes[i] != null) _killVolumes[i].Triggered += HandleKillTriggered;
                }
            }
            if (_spikeTraps != null)
            {
                for (int i = 0; i < _spikeTraps.Length; i++)
                {
                    if (_spikeTraps[i] != null) _spikeTraps[i].Triggered += HandleKillTriggered;
                }
            }
            if (_room2EntryTrigger != null) _room2EntryTrigger.Entered += HandleEnteredRoom2;
            if (_exitVolume != null) _exitVolume.Reached += HandleExitReached;
        }

        private void OnDisable()
        {
            if (_hudView != null)
            {
                _hudView.ResetRequested -= HandleResetRequested;
                _hudView.InteractRequested -= HandleInteractRequested;
            }
            if (_ventDoors != null)
            {
                for (int i = 0; i < _ventDoors.Length; i++)
                {
                    if (_ventDoors[i] != null) _ventDoors[i].Opened -= HandleDoorOpened;
                }
            }
            if (_stepsButton != null) _stepsButton.Pressed -= HandleButtonPressed;
            if (_killVolumes != null)
            {
                for (int i = 0; i < _killVolumes.Length; i++)
                {
                    if (_killVolumes[i] != null) _killVolumes[i].Triggered -= HandleKillTriggered;
                }
            }
            if (_spikeTraps != null)
            {
                for (int i = 0; i < _spikeTraps.Length; i++)
                {
                    if (_spikeTraps[i] != null) _spikeTraps[i].Triggered -= HandleKillTriggered;
                }
            }
            if (_room2EntryTrigger != null) _room2EntryTrigger.Entered -= HandleEnteredRoom2;
            if (_exitVolume != null) _exitVolume.Reached -= HandleExitReached;
        }

        private void Start()
        {
            _orbitCamera.Initialize(_cameraConfig, _playerMotor.transform, _playerAnimator);
            _playerMotor.Initialize(_playerConfig, _orbitCamera.CameraTransform);
            _playerInteractor.Initialize(_playerConfig, _allInteractables);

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

            _runState.Reset(keepDeathCount: true);
            DrainAndPresentEvents();
            _hudView.SetObjective(_runState.CurrentObjective);
            _hudView.SetStats(_runState.ElapsedSeconds, _runState.DeathCount);
        }

        private void Update()
        {
            if (_runState == null)
            {
                return;
            }

            _runState.Tick(Time.deltaTime);
            _playerAnimator.SetLocomotion(_playerMotor.HorizontalSpeedNormalized, _playerMotor.IsGrounded);
            _hudView.SetStats(_runState.ElapsedSeconds, _runState.DeathCount);

            if (_runState.Phase == RunPhase.Playing)
            {
                IInteractable target = _playerInteractor.CurrentTarget;
                if (target != null && target.CanInteract)
                {
                    _hudView.ShowInteractPrompt(target.PromptLabel, target.PromptWorldPosition, _mainCamera);
                }
                else
                {
                    _hudView.HideInteractPromptImmediate();
                }
            }
            else
            {
                _hudView.HideInteractPromptImmediate();
            }

            DrainAndPresentEvents();
        }

        private void HandleInteractRequested()
        {
            if (_runState.Phase != RunPhase.Playing)
            {
                return;
            }

            _playerInteractor.TryInteractCurrent();
        }

        private void HandleDoorOpened(VentDoor door)
        {
            if (_runState.TryOpenDoor(door.Id))
            {
                _orbitCamera.TriggerShake(0.06f, 0.18f);
            }
        }

        private void HandleButtonPressed(StepsButton button)
        {
            if (_runState.TryPressStepsButton())
            {
                _orbitCamera.TriggerShake(0.08f, 0.25f);
                _orbitCamera.FocusTemporarily(button.FocusTargetPosition, _cameraConfig.GlanceDuration);
            }
        }

        private void HandleEnteredRoom2()
        {
            _runState.NotifyEnteredRoom2();
        }

        private void HandleKillTriggered(DeathCause cause)
        {
            if (_runState.Kill(cause))
            {
                _sessionDeathCount = _runState.DeathCount;
            }
        }

        private void HandleExitReached()
        {
            _runState.ReachExit();
        }

        private void HandleResetRequested()
        {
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
                    case EscapeEventType.ObjectiveChanged:
                        _hudView.SetObjective(evt.Objective);
                        break;
                    case EscapeEventType.PlayerDied:
                        _playerMotor.SetInputLocked(true);
                        _playerInteractor.SetScanningEnabled(false);
                        _playerAnimator.PlayDeath();
                        _orbitCamera.TriggerShake(0.22f, 0.35f);
                        _hudView.ShowDeath(evt.DeathCause);
                        break;
                    case EscapeEventType.PlayerEscaped:
                        _playerMotor.SetInputLocked(true);
                        _playerInteractor.SetScanningEnabled(false);
                        _hudView.SetObjective(EscapeObjective.Escaped);
                        _hudView.ShowWin(_runState.ElapsedSeconds, _runState.DeathCount);
                        break;
                }
            }
        }

        private void ValidateReferences()
        {
            if (_playerConfig == null) throw new MissingReferenceException("EscapeGameController: _playerConfig is required.");
            if (_cameraConfig == null) throw new MissingReferenceException("EscapeGameController: _cameraConfig is required.");
            if (_playerMotor == null) throw new MissingReferenceException("EscapeGameController: _playerMotor is required.");
            if (_playerAnimator == null) throw new MissingReferenceException("EscapeGameController: _playerAnimator is required.");
            if (_playerInteractor == null) throw new MissingReferenceException("EscapeGameController: _playerInteractor is required.");
            if (_orbitCamera == null) throw new MissingReferenceException("EscapeGameController: _orbitCamera is required.");
            if (_hudView == null) throw new MissingReferenceException("EscapeGameController: _hudView is required.");
        }
    }
}
