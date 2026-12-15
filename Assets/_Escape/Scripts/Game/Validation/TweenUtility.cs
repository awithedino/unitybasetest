using DG.Tweening;

namespace Escape.Validation
{
    /// <summary>
    /// Safely kills and clears active DOTween handles.
    /// </summary>
    public static class TweenUtility
    {
        public static void Kill(ref Tween tween)
        {
            if (tween != null && tween.IsActive())
            {
                tween.Kill();
            }
            tween = null;
        }

        public static void Kill(ref Sequence sequence)
        {
            if (sequence != null && sequence.IsActive())
            {
                sequence.Kill();
            }
            sequence = null;
        }
    }
}
