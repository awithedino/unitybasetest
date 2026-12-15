namespace Escape.Core
{
    /// <summary>
    /// Pure normalized anchor computation for UI safe-area fitting.
    /// </summary>
    public static class SafeAreaMath
    {
        public static void ComputeAnchors(
            float x,
            float y,
            float width,
            float height,
            float screenWidth,
            float screenHeight,
            out float minX,
            out float minY,
            out float maxX,
            out float maxY)
        {
            if (screenWidth <= 0f || screenHeight <= 0f)
            {
                minX = 0f;
                minY = 0f;
                maxX = 1f;
                maxY = 1f;
                return;
            }

            minX = Clamp01(x / screenWidth);
            minY = Clamp01(y / screenHeight);
            maxX = Clamp01((x + width) / screenWidth);
            maxY = Clamp01((y + height) / screenHeight);

            if (maxX < minX)
            {
                maxX = minX;
            }
            if (maxY < minY)
            {
                maxY = minY;
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }
            if (value > 1f)
            {
                return 1f;
            }
            return value;
        }
    }
}
