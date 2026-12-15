using Escape.Core;
using UnityEngine;

namespace Escape.Config
{
    /// <summary>
    /// Read-only tuning for player locomotion, jumping, interaction, and trap/door timing.
    /// </summary>
    [CreateAssetMenu(menuName = "Escape/Config/Player Config", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Locomotion")]
        [Tooltip("Horizontal run speed in world units per second.")]
        [Min(0.5f)]
        [SerializeField] private float _moveSpeed = 8f;

        [Tooltip("Character rotation responsiveness toward movement direction.")]
        [Min(1f)]
        [SerializeField] private float _turnSpeed = 14f;

        [Header("Jumping & Gravity")]
        [Tooltip("Target apex jump height in world units.")]
        [Min(0.2f)]
        [SerializeField] private float _jumpHeight = 2.4f;

        [Tooltip("Downward gravity acceleration in world units per second squared.")]
        [Min(1f)]
        [SerializeField] private float _gravity = 26f;

        [Tooltip("Gravity multiplier applied while descending for snappier landings.")]
        [Range(1f, 3f)]
        [SerializeField] private float _fallGravityMultiplier = 1.55f;

        [Tooltip("Grace window after stepping off a ledge where jump still fires (seconds).")]
        [Range(0f, 0.4f)]
        [SerializeField] private float _coyoteTime = 0.1f;

        [Tooltip("Buffer window before landing where Space still triggers jump on touchdown (seconds).")]
        [Range(0f, 0.4f)]
        [SerializeField] private float _jumpBufferTime = 0.1f;

        [Header("Interaction")]
        [Tooltip("Maximum distance to interact with doors and buttons.")]
        [Min(0.5f)]
        [SerializeField] private float _interactionRange = 3.4f;

        [Tooltip("Duration movement pauses while playing the Interact animation (seconds).")]
        [Range(0f, 2f)]
        [SerializeField] private float _interactDuration = 0.45f;

        [Tooltip("Duration of a vent door slide-open tween (seconds).")]
        [Min(0.05f)]
        [SerializeField] private float _doorSlideDuration = 0.55f;

        [Tooltip("Duration of each Room 2 step extension tween (seconds).")]
        [Min(0.05f)]
        [SerializeField] private float _stepExtendDuration = 0.45f;

        [Tooltip("Delay between successive Room 2 step extensions (seconds).")]
        [Min(0f)]
        [SerializeField] private float _stepExtendStagger = 0.14f;

        [Tooltip("Seconds Room 2 steps remain extended before retracting (0 disables auto-retract).")]
        [Min(0f)]
        [SerializeField] private float _stepsHoldDuration = 5f;

        [Header("Traps")]
        [Tooltip("Full period of each rhythmic spike trap cycle (seconds).")]
        [Min(0.5f)]
        [SerializeField] private float _trapCyclePeriod = 3.2f;

        [Tooltip("Pre-extension warning window before spikes turn lethal (seconds).")]
        [Min(0.1f)]
        [SerializeField] private float _trapWarningDuration = 0.6f;

        [Tooltip("Duration spikes remain extended and lethal per cycle (seconds).")]
        [Min(0.1f)]
        [SerializeField] private float _trapActiveDuration = 1.1f;

        public float MoveSpeed => _moveSpeed;
        public float TurnSpeed => _turnSpeed;
        public float JumpHeight => _jumpHeight;
        public float Gravity => _gravity;
        public float FallGravityMultiplier => _fallGravityMultiplier;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;
        public float InteractionRange => _interactionRange;
        public float InteractDuration => _interactDuration;
        public float DoorSlideDuration => _doorSlideDuration;
        public float StepExtendDuration => _stepExtendDuration;
        public float StepExtendStagger => _stepExtendStagger;
        public float StepsHoldDuration => _stepsHoldDuration;
        public float TrapCyclePeriod => _trapCyclePeriod;
        public float TrapWarningDuration => _trapWarningDuration;
        public float TrapActiveDuration => _trapActiveDuration;

        public EscapeRunConfig ToCoreConfig()
        {
            return new EscapeRunConfig(
                _coyoteTime,
                _jumpBufferTime,
                _interactDuration,
                _trapCyclePeriod,
                _trapWarningDuration,
                _trapActiveDuration,
                _stepsHoldDuration);
        }

        public bool IsValid()
        {
            return IsFinitePositive(_moveSpeed)
                && IsFinitePositive(_turnSpeed)
                && IsFinitePositive(_jumpHeight)
                && IsFinitePositive(_gravity)
                && _fallGravityMultiplier >= 1f
                && float.IsFinite(_fallGravityMultiplier)
                && _coyoteTime >= 0f && float.IsFinite(_coyoteTime)
                && _jumpBufferTime >= 0f && float.IsFinite(_jumpBufferTime)
                && IsFinitePositive(_interactionRange)
                && _interactDuration >= 0f && float.IsFinite(_interactDuration)
                && IsFinitePositive(_doorSlideDuration)
                && IsFinitePositive(_stepExtendDuration)
                && _stepExtendStagger >= 0f && float.IsFinite(_stepExtendStagger)
                && _stepsHoldDuration >= 0f && float.IsFinite(_stepsHoldDuration)
                && IsFinitePositive(_trapCyclePeriod)
                && _trapWarningDuration >= 0f && float.IsFinite(_trapWarningDuration)
                && _trapActiveDuration >= 0f && float.IsFinite(_trapActiveDuration)
                && (_trapWarningDuration + _trapActiveDuration) <= _trapCyclePeriod;
        }

        private void OnValidate()
        {
            if (!IsValid())
            {
                Debug.LogWarning("PlayerConfig has invalid or out-of-range values.", this);
            }
        }

        private static bool IsFinitePositive(float v)
        {
            return float.IsFinite(v) && v > 0f;
        }
    }
}
