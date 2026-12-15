using UnityEngine;

namespace Escape.Player
{
    /// <summary>
    /// Drives Char9's Animator parameters and hides renderers if the camera pinches too close in vents.
    /// </summary>
    public class PlayerAnimatorView : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int InteractHash = Animator.StringToHash("Interact");
        private static readonly int DeathHash = Animator.StringToHash("Death");

        [Tooltip("Animator on Char9's Visual hierarchy.")]
        [SerializeField] private Animator _animator;

        [Tooltip("Character renderers hidden when the camera pinches below fade distance.")]
        [SerializeField] private Renderer[] _characterRenderers;

        private bool _renderersVisible = true;

        private void Awake()
        {
            if (_animator == null)
            {
                throw new MissingReferenceException("PlayerAnimatorView: _animator is required on " + name);
            }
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
