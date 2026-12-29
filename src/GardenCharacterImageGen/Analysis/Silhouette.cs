namespace Garden.CharacterImageGen;

/// <summary>Head outline proportions measured from a foreground silhouette mask.</summary>
public sealed class SilhouetteMetrics
{
    /// <summary>Head height divided by head width.</summary>
    public float Aspect { get; set; }

    /// <summary>Width at the cheek line divided by the widest row.</summary>
    public float CheekWidthRatio { get; set; }

    /// <summary>Width at the jaw line divided by the widest row.</summary>
    public float JawWidthRatio { get; set; }

    /// <summary>Width near the chin divided by the jaw line width.</summary>
    public float ChinWidthRatio { get; set; }
}

public static class Silhouette
{
    public static SilhouetteMetrics Measure(bool[] mask, int width, int height)
    {
        if (mask.Length != width * height) throw new ArgumentException("Mask size does not match image.", nameof(mask));
        int minX = width, maxX = -1, minY = height, maxY = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!mask[y * width + x]) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }
        if (maxY < 0) return new SilhouetteMetrics();

        int rows = maxY - minY + 1;
        int cols = maxX - minX + 1;

        float WidthAt(float t)
        {
            int y = Math.Clamp(minY + (int)MathF.Round(t * (rows - 1)), minY, maxY);
            int lo = width, hi = -1;
            for (int x = 0; x < width; x++)
            {
                if (!mask[y * width + x]) continue;
                if (x < lo) lo = x;
                if (x > hi) hi = x;
            }
            return hi >= lo ? hi - lo + 1 : 0f;
        }

        float maxWidth = 1f;
        for (int y = minY; y <= maxY; y++)
        {
            int lo = width, hi = -1;
            for (int x = 0; x < width; x++)
            {
                if (!mask[y * width + x]) continue;
                if (x < lo) lo = x;
                if (x > hi) hi = x;
            }
            if (hi >= lo) maxWidth = MathF.Max(maxWidth, hi - lo + 1);
        }

        float cheek = WidthAt(0.55f);
        float jaw = WidthAt(0.78f);
        float chin = WidthAt(0.93f);
        return new SilhouetteMetrics
        {
            Aspect = rows / (float)cols,
            CheekWidthRatio = cheek / maxWidth,
            JawWidthRatio = jaw / maxWidth,
            ChinWidthRatio = chin / MathF.Max(jaw, 1f),
        };
    }
}

/// <summary>Silhouette metrics to semantic shape values, for images without a human face.</summary>
public sealed class ContourSolver
{
    public FaceVector Solve(SilhouetteMetrics photo, CalibrationProfile calibration)
    {
        var b = calibration.Silhouette ?? throw new InvalidOperationException("Calibration profile has no silhouette baseline.");
        var v = new FaceVector();
        v.Set(Tags.FaceLength, Clamp(Rel(photo.Aspect, b.Aspect, 0.8f) * 1.2f));
        v.Set(Tags.CheekboneWidth, Clamp(Rel(photo.CheekWidthRatio, b.CheekWidthRatio, 0.6f) * 1.4f));
        v.Set(Tags.JawWidth, Clamp(Rel(photo.JawWidthRatio, b.JawWidthRatio, 0.6f) * 1.4f));
        v.Set(Tags.ChinWidth, Clamp(Rel(photo.ChinWidthRatio, b.ChinWidthRatio, 0.4f) * 1.2f));
        return v;
    }

    private static float Rel(float p, float b, float floor) => (p - b) / MathF.Max(MathF.Abs(b), floor);
    private static float Clamp(float v) => Math.Clamp(v, -1f, 1f);
}
