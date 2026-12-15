namespace Escape.Core
{
    /// <summary>
    /// Evaluates personal-best completion times for escape runs.
    /// </summary>
    public static class BestTimeEvaluator
    {
        public static bool TryUpdateBestTime(float currentBestSeconds, float runSeconds, out float newBestSeconds)
        {
            bool hasValidCurrent = float.IsFinite(currentBestSeconds) && currentBestSeconds > 0f;
            float safeCurrent = hasValidCurrent ? currentBestSeconds : 0f;

            if (!float.IsFinite(runSeconds) || runSeconds < 0f)
            {
                newBestSeconds = safeCurrent;
                return false;
            }

            if (!hasValidCurrent || runSeconds < currentBestSeconds)
            {
                newBestSeconds = runSeconds;
                return true;
            }

            newBestSeconds = currentBestSeconds;
            return false;
        }
    }
}
