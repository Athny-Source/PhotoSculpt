using System.Text.Json;

namespace Garden.CharacterImageGen;

/// <summary>
/// Semantic tag names. A tag describes an observable face property, never a rig concept
/// (no bone names, no blendshape names), so the same vector survives a backend change.
/// </summary>
public static class Tags
{
    // Shape tags: scalar values are normalised, 0 = neutral head, +-1 = against / with the named property.
    public const string FaceLength = "face.length";
    public const string JawWidth = "jaw.width";
    public const string ChinLength = "chin.length";
    public const string ChinWidth = "chin.width";
    public const string CheekboneWidth = "cheekbone.width";
    public const string NoseWidth = "nose.width";
    public const string NoseLength = "nose.length";
    public const string EyeSize = "eye.size";
    public const string EyeTilt = "eye.tilt";
    public const string BrowHeight = "brow.height";
    public const string MouthWidth = "mouth.width";
    public const string LipFullness = "lip.fullness";

    // Colour tags: values live in FaceVector.Colours as RGB.
    public const string SkinTone = "skin.tone";
    public const string HairColour = "hair.colour";
    public const string BeardColour = "beard.colour";

    public static readonly IReadOnlyList<string> Shape = new[]
    {
        FaceLength, JawWidth, ChinLength, ChinWidth, CheekboneWidth, NoseWidth, NoseLength,
        EyeSize, EyeTilt, BrowHeight, MouthWidth, LipFullness,
    };

    public static readonly IReadOnlyList<string> Colour = new[]
    {
        SkinTone, HairColour, BeardColour,
    };

    public static bool IsColour(string tag) => Colour.Contains(tag);
}

/// <summary>The semantic face vector: the only face representation the addon owns.</summary>
public sealed class FaceVector
{
    public Dictionary<string, float> Scalars { get; } = new();
    public Dictionary<string, Rgb> Colours { get; } = new();

    public float Get(string tag) => Scalars.TryGetValue(tag, out var v) ? v : 0f;

    public FaceVector Set(string tag, float value)
    {
        Scalars[tag] = value;
        return this;
    }

    public FaceVector SetColour(string tag, Rgb colour)
    {
        Colours[tag] = colour;
        return this;
    }

    public FaceVector Clone()
    {
        var copy = new FaceVector();
        foreach (var (tag, value) in Scalars) copy.Scalars[tag] = value;
        foreach (var (tag, colour) in Colours) copy.Colours[tag] = colour;
        return copy;
    }
}

/// <summary>
/// Preset file: the semantic vector plus the rig it was made on. No photo is ever stored.
/// A new rig reads the scalars it knows and ignores the rest.
/// </summary>
public sealed class PresetDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string RigSignature { get; set; } = "";
    public string Variant { get; set; } = "default";
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public Dictionary<string, float> Scalars { get; set; } = new();
    public Dictionary<string, string> Colours { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static PresetDocument From(FaceVector vector, string rigSignature, string variant = "default")
    {
        var doc = new PresetDocument { RigSignature = rigSignature, Variant = variant };
        foreach (var (tag, value) in vector.Scalars) doc.Scalars[tag] = value;
        foreach (var (tag, colour) in vector.Colours) doc.Colours[tag] = colour.ToHex();
        return doc;
    }

    public FaceVector ToVector()
    {
        var vector = new FaceVector();
        foreach (var (tag, value) in Scalars) vector.Scalars[tag] = value;
        foreach (var (tag, hex) in Colours) vector.Colours[tag] = Rgb.FromHex(hex);
        return vector;
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static PresetDocument FromJson(string json) =>
        JsonSerializer.Deserialize<PresetDocument>(json, JsonOptions)
        ?? throw new InvalidDataException("Empty preset document.");
}
