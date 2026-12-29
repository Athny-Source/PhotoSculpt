namespace Garden.CharacterImageGen.Demo;

/// <summary>
/// Test double only: a procedural head outline that stands in for the real engine renderer
/// and for a real photo silhouette in the concept demo. Not part of the pipeline.
/// </summary>
internal static class DemoShape
{
    public static bool[] Mask(int width, int height, float jaw, float cheek, float chin, float faceLength)
    {
        var mask = new bool[width * height];
        float top = height * 0.06f;
        float bottom = height * 0.94f;
        float cx = width * 0.5f;
        float baseHalf = width * 0.30f;
        float widthScale = 1f - 0.18f * faceLength;

        for (int y = 0; y < height; y++)
        {
            float t = (y - top) / (bottom - top);
            if (t < 0f || t > 1f) continue;

            float b = t < 0.45f
                ? Lerp(0.78f, 1.0f, Smooth(t / 0.45f))
                : Lerp(1.0f, 0.55f, Smooth((t - 0.45f) / 0.42f));
            if (t > 0.87f)
                b *= MathF.Sqrt(Math.Clamp(1f - MathF.Pow((t - 0.87f) / 0.13f, 2f), 0f, 1f));

            float bump = 1f
                + 0.38f * jaw * Bump(t, 0.80f, 0.10f)
                + 0.32f * cheek * Bump(t, 0.55f, 0.12f)
                + 0.22f * chin * Bump(t, 0.93f, 0.05f);

            float half = baseHalf * b * bump * widthScale;
            int x0 = (int)MathF.Ceiling(cx - half);
            int x1 = (int)MathF.Floor(cx + half);
            for (int x = Math.Max(0, x0); x <= Math.Min(width - 1, x1); x++)
                mask[y * width + x] = true;
        }
        return mask;
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Bump(float t, float center, float width)
    {
        float d = (t - center) / width;
        return MathF.Exp(-d * d);
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
