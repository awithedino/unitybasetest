using Escape.Validation;
using UnityEngine;

namespace Escape.Player
{
    /// <summary>
    /// Drives Char9 Animator parameters and hides renderers near walls.
    /// </summary>
    public class PlayerAnimatorView : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int InteractHash = Animator.StringToHash("Interact");
        private static readonly int DeathHash = Animator.StringToHash("Death");
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");

        [Tooltip("Animator on Char9's Visual hierarchy.")]
        [RequiredField]
        [SerializeField] private Animator _animator;

        [Tooltip("Character renderers hidden when the camera pinches below fade distance.")]
        [SerializeField] private Renderer[] _characterRenderers;

        private bool _renderersVisible = true;

        private void Awake()
        {
            RequiredRef.Validate(this);
        }

        public void SetLocomotion(float speedNormalized, bool isGrounded)
        {
            _animator.SetFloat(SpeedHash, speedNormalized);
            _animator.SetBool(IsGroundedHash, isGrounded);
        }

        public void PlayInteract()
        {
            _animator.SetTrigger(InteractHash);
        }

        public void PlayDeath()
        {
            _animator.SetFloat(SpeedHash, 0f);
            _animator.SetBool(IsGroundedHash, true);
            _animator.SetTrigger(DeathHash);
        }

        public void ResetToIdle()
        {
            _animator.ResetTrigger(DeathHash);
            _animator.ResetTrigger(InteractHash);
            _animator.SetFloat(SpeedHash, 0f);
            _animator.SetBool(IsGroundedHash, true);
            _animator.Play(IdleStateHash, 0, 0f);
            _animator.Update(0f);
            SetRenderersVisible(true);
        }

        public void SetRenderersVisible(bool visible)
        {
            if (_renderersVisible == visible || _characterRenderers == null)
            {
                return;
            }

            _renderersVisible = visible;
            for (int i = 0; i < _characterRenderers.Length; i++)
            {
                if (_characterRenderers[i] != null)
                {
                    _characterRenderers[i].enabled = visible;
                }
            }
        }
    }
}
