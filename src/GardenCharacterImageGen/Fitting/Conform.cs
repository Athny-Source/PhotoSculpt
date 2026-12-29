namespace Garden.CharacterImageGen;

/// <summary>
/// Adaptive conform: how far a shape value may travel from neutral.
/// Human-like photos are capped at vanilla-safe bounds; non-human images get the wide bound.
/// Strength is the user-facing "auto conform" slider and scales the produced value.
/// </summary>
public sealed class ConformSettings
{
    /// <summary>User "auto conform" slider, 0..1.</summary>
    public float Strength { get; set; } = 0.7f;

    /// <summary>Per-tag cap on |value| for a clear human portrait (vanilla-safe).</summary>
    public Dictionary<string, float> SafeBounds { get; } = new(new Dictionary<string, float>
    {
        [Tags.FaceLength] = 0.50f,
        [Tags.JawWidth] = 0.60f,
        [Tags.ChinLength] = 0.55f,
        [Tags.ChinWidth] = 0.45f,
        [Tags.CheekboneWidth] = 0.55f,
        [Tags.NoseWidth] = 0.50f,
        [Tags.NoseLength] = 0.50f,
        [Tags.EyeSize] = 0.45f,
        [Tags.EyeTilt] = 0.45f,
        [Tags.BrowHeight] = 0.45f,
        [Tags.MouthWidth] = 0.45f,
        [Tags.LipFullness] = 0.45f,
    });

    /// <summary>Cap for images that are not human faces (cartoon, animal, meme).</summary>
    public float WideBound { get; set; } = 1.0f;
}

public static class AdaptiveConform
{
    /// <summary>Per-tag magnitude cap for a given human-likeness (0..1). Does not apply Strength.</summary>
    public static Dictionary<string, float> Bounds(float humanLikeness, ConformSettings settings)
    {
        float like = Math.Clamp(humanLikeness, 0f, 1f);
        var bounds = new Dictionary<string, float>();
        foreach (var tag in Tags.Shape)
        {
            float safe = settings.SafeBounds.TryGetValue(tag, out var s) ? s : 0.5f;
            float wide = MathF.Max(settings.WideBound, safe);
            bounds[tag] = safe + (wide - safe) * (1f - like);
        }
        return bounds;
    }

    public static FaceVector Apply(FaceVector vector, float humanLikeness, ConformSettings settings)
    {
        var bounds = Bounds(humanLikeness, settings);
        float strength = Math.Clamp(settings.Strength, 0f, 1f);
        var conformed = new FaceVector();
        foreach (var (tag, value) in vector.Scalars)
        {
            float bound = bounds.TryGetValue(tag, out var b) ? b : 0.5f;
            conformed.Scalars[tag] = Math.Clamp(value * strength, -bound, bound);
        }
        foreach (var (tag, colour) in vector.Colours) conformed.Colours[tag] = colour;
        return conformed;
    }
}
