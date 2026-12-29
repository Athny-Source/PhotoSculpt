namespace Garden.CharacterImageGen;

/// <summary>
/// Heuristic colour pick-up from horizontal bands of the head silhouette.
/// Hair: top band. Skin: middle band. Beard: bottom band. Medians keep highlights and
/// shadows from skewing the pick; the real product should refine by region after fitting.
/// </summary>
public static class ColourSampler
{
    public static (Rgb? Hair, Rgb? Skin, Rgb? Beard) FromBands(RgbImage image, bool[] mask)
    {
        if (mask.Length != image.Width * image.Height) throw new ArgumentException("Mask size does not match image.", nameof(mask));
        int minY = image.Height, maxY = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (!mask[y * image.Width + x]) continue;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }
        if (maxY < 0) return (null, null, null);
        int rows = maxY - minY + 1;

        return (
            BandMedian(image, mask, minY, rows, 0.00f, 0.18f),
            BandMedian(image, mask, minY, rows, 0.45f, 0.60f),
            BandMedian(image, mask, minY, rows, 0.82f, 0.95f));
    }

    public static Rgb? BandMedian(RgbImage image, bool[] mask, int top, int rows, float t0, float t1)
    {
        int y0 = top + (int)MathF.Round(t0 * (rows - 1));
        int y1 = top + (int)MathF.Round(t1 * (rows - 1));
        var r = new List<float>();
        var g = new List<float>();
        var b = new List<float>();
        for (int y = y0; y <= y1; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (!mask[y * image.Width + x]) continue;
                var c = image[x, y];
                r.Add(c.R);
                g.Add(c.G);
                b.Add(c.B);
            }
        }
        if (r.Count == 0) return null;
        r.Sort();
        g.Sort();
        b.Sort();
        int mid = r.Count / 2;
        return new Rgb(r[mid], g[mid], b[mid]);
    }
}
