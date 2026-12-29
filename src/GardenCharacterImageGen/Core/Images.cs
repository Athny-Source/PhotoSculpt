namespace Garden.CharacterImageGen;

/// <summary>sRGB colour, 0..1 per channel.</summary>
public readonly record struct Rgb(float R, float G, float B)
{
    public static Rgb FromHex(string hex)
    {
        var s = hex.TrimStart('#');
        if (s.Length != 6) throw new FormatException($"Bad colour '{hex}'.");
        return new Rgb(
            Convert.ToInt32(s.Substring(0, 2), 16) / 255f,
            Convert.ToInt32(s.Substring(2, 2), 16) / 255f,
            Convert.ToInt32(s.Substring(4, 2), 16) / 255f);
    }

    public string ToHex() => $"#{Byte(R):X2}{Byte(G):X2}{Byte(B):X2}";

    private static int Byte(float v) => (int)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f);

    public static Rgb Lerp(Rgb a, Rgb b, float t) =>
        new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

    public float DistanceTo(Rgb other)
    {
        float dr = R - other.R, dg = G - other.G, db = B - other.B;
        return MathF.Sqrt(dr * dr + dg * dg + db * db);
    }
}

public readonly record struct Vec2(float X, float Y)
{
    public static float Distance(Vec2 a, Vec2 b)
    {
        float dx = a.X - b.X, dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>Row-major RGB image used by the concept pipeline. Any engine image can be copied into this.</summary>
public sealed class RgbImage
{
    public int Width { get; }
    public int Height { get; }
    public Rgb[] Pixels { get; }

    public RgbImage(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        Width = width;
        Height = height;
        Pixels = new Rgb[width * height];
    }

    public Rgb this[int x, int y]
    {
        get => Pixels[y * Width + x];
        set => Pixels[y * Width + x] = value;
    }
}

/// <summary>A rendered preview: colour image plus a per-pixel head coverage value (0 = background, 1 = head).</summary>
public sealed class PreviewFrame
{
    public required RgbImage Colour { get; init; }
    public required float[] Alpha { get; init; }

    public int Width => Colour.Width;
    public int Height => Colour.Height;
}
