namespace Escape.Core
{
    /// <summary>
    /// Deterministic coyote-time and jump-buffering state.
    /// </summary>
    public sealed class JumpTimingState
    {
        private readonly float _coyoteDuration;
        private readonly float _bufferDuration;

        private float _coyoteTimer;
        private float _bufferTimer;

        public JumpTimingState(float coyoteDuration, float bufferDuration)
        {
            _coyoteDuration = coyoteDuration > 0f ? coyoteDuration : 0f;
            _bufferDuration = bufferDuration > 0f ? bufferDuration : 0f;
        }

        public bool Update(float dt, bool isGrounded, bool jumpPressed)
        {
            if (dt < 0f)
            {
                dt = 0f;
            }

            if (isGrounded)
            {
                _coyoteTimer = _coyoteDuration;
            }
            else if (_coyoteTimer > 0f)
            {
                _coyoteTimer -= dt;
                if (_coyoteTimer < 0f)
                {
                    _coyoteTimer = 0f;
                }
            }

            if (jumpPressed)
            {
                _bufferTimer = _bufferDuration;
            }
            else if (_bufferTimer > 0f)
            {
                _bufferTimer -= dt;
                if (_bufferTimer < 0f)
                {
                    _bufferTimer = 0f;
                }
            }

            bool canJump = isGrounded || _coyoteTimer > 0f;
            bool hasBufferedJump = jumpPressed || _bufferTimer > 0f;

            if (canJump && hasBufferedJump)
            {
                _coyoteTimer = 0f;
                _bufferTimer = 0f;
                return true;
            }

            return false;
        }

        public void Reset()
        {
            _coyoteTimer = 0f;
            _bufferTimer = 0f;
        }
    }
}
