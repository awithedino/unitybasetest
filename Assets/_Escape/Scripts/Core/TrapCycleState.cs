namespace Escape.Core
{
    /// <summary>
    /// Deterministic rhythmic trap timer controlling retracted, warning, and lethal extended windows.
    /// </summary>
    public sealed class TrapCycleState
    {
        private readonly float _cyclePeriod;
        private readonly float _warningDuration;
        private readonly float _activeDuration;
        private readonly float _retractedDuration;

        private float _elapsed;

        public TrapPhase Phase { get; private set; }
        public bool IsLethal => Phase == TrapPhase.Extended;
        public float Extension01 { get; private set; }

        public TrapCycleState(float cyclePeriod, float warningDuration, float activeDuration, float initialOffset = 0f)
        {
            _cyclePeriod = cyclePeriod > 0.1f ? cyclePeriod : 0.1f;
            _warningDuration = warningDuration >= 0f ? warningDuration : 0f;
            _activeDuration = activeDuration >= 0f ? activeDuration : 0f;
            float combined = _warningDuration + _activeDuration;
            if (combined > _cyclePeriod)
            {
                float scale = _cyclePeriod / combined;
                _warningDuration *= scale;
                _activeDuration *= scale;
            }

            _retractedDuration = _cyclePeriod - _warningDuration - _activeDuration;
            _elapsed = WrapTime(initialOffset);
            Evaluate();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            _elapsed = WrapTime(_elapsed + dt);
            Evaluate();
        }

        public void Reset(float initialOffset = 0f)
        {
            _elapsed = WrapTime(initialOffset);
            Evaluate();
        }

        private float WrapTime(float value)
        {
            float wrapped = value % _cyclePeriod;
            if (wrapped < 0f)
            {
                wrapped += _cyclePeriod;
            }
            return wrapped;
        }

        private void Evaluate()
        {
            if (_elapsed < _retractedDuration)
            {
                Phase = TrapPhase.Retracted;
                Extension01 = 0f;
            }
            else if (_elapsed < _retractedDuration + _warningDuration)
            {
                Phase = TrapPhase.Warning;
                Extension01 = 0.25f;
            }
            else
            {
                Phase = TrapPhase.Extended;
                Extension01 = 1f;
            }
        }
    }
}
