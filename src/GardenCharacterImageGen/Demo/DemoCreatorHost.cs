namespace Garden.CharacterImageGen.Demo;

/// <summary>
/// Test double host standing in for the G.A.R.D.E.N character creator.
/// Shows how small the ICreatorHost adapter has to be: a slot table, two dictionaries and a preview render.
/// The preview render here is the procedural DemoShape head, not the engine.
/// </summary>
internal sealed class DemoCreatorHost : ICreatorHost
{
    private static readonly SlotDescriptor[] SlotDefs =
    {
        new() { Id = "face.jaw_width", Label = "Jaw Width", Tag = Tags.JawWidth, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 7, Default = 7 },
        new() { Id = "face.cheekbones", Label = "Cheekbones", Tag = Tags.CheekboneWidth, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 7, Default = 7 },
        new() { Id = "face.chin_length", Label = "Chin Length", Tag = Tags.ChinLength, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 6, Default = 6 },
        new() { Id = "face.chin_width", Label = "Chin Width", Tag = Tags.ChinWidth, Kind = SlotKind.Discrete, Min = 0, Max = 12, Neutral = 6, Default = 6 },
        new() { Id = "face.length", Label = "Face Shape", Tag = Tags.FaceLength, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 7, Default = 7 },
        new() { Id = "face.nose_length", Label = "Nose Length", Tag = Tags.NoseLength, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 7, Default = 7 },
        new() { Id = "face.nose_width", Label = "Nose Width", Tag = Tags.NoseWidth, Kind = SlotKind.Discrete, Min = 0, Max = 14, Neutral = 7, Default = 7 },
        new() { Id = "face.eye_size", Label = "Eye Size", Tag = Tags.EyeSize, Kind = SlotKind.Discrete, Min = 0, Max = 12, Neutral = 6, Default = 6 },
        new() { Id = "face.eye_tilt", Label = "Eye Tilt", Tag = Tags.EyeTilt, Kind = SlotKind.Discrete, Min = 0, Max = 12, Neutral = 6, Default = 6 },
        new() { Id = "face.brow_height", Label = "Brow Height", Tag = Tags.BrowHeight, Kind = SlotKind.Discrete, Min = 0, Max = 10, Neutral = 5, Default = 5 },
        new() { Id = "face.mouth_width", Label = "Mouth Width", Tag = Tags.MouthWidth, Kind = SlotKind.Discrete, Min = 0, Max = 12, Neutral = 6, Default = 6 },
        new() { Id = "face.lip_fullness", Label = "Lip Fullness", Tag = Tags.LipFullness, Kind = SlotKind.Discrete, Min = 0, Max = 12, Neutral = 6, Default = 6 },
        new() { Id = "colour.skin", Label = "Skin Tone", Tag = Tags.SkinTone, Kind = SlotKind.Colour },
        new() { Id = "colour.hair", Label = "Hair", Tag = Tags.HairColour, Kind = SlotKind.Colour },
        new() { Id = "colour.beard", Label = "Beard", Tag = Tags.BeardColour, Kind = SlotKind.Colour },
    };

    private readonly Dictionary<string, float> _values = new();
    private readonly Dictionary<string, Rgb> _colours = new();

    public DemoCreatorHost() => Reset();

    public IReadOnlyList<SlotDescriptor> Slots => SlotDefs;

    public string RigSignature => "concept-demo-rig";

    public void Reset()
    {
        _values.Clear();
        _colours.Clear();
        foreach (var slot in SlotDefs)
        {
            if (slot.Kind == SlotKind.Colour) _colours[slot.Id] = new Rgb(0.78f, 0.61f, 0.50f);
            else _values[slot.Id] = slot.Default;
        }
    }

    public float GetSlotValue(string slotId) => _values[slotId];

    public void SetSlotValue(string slotId, float value) => _values[slotId] = value;

    public void SetSlotColour(string slotId, Rgb colour) => _colours[slotId] = colour;

    public bool TryGetSlotColour(string slotId, out Rgb colour) => _colours.TryGetValue(slotId, out colour);

    /// <summary>Semantic value currently shown by a slot (inverse of SlotBinder.MapToSlot).</summary>
    public float Semantic(string slotId)
    {
        var slot = SlotDefs.First(s => s.Id == slotId);
        float value = _values[slotId];
        float span = value >= slot.Neutral ? slot.Max - slot.Neutral : slot.Neutral - slot.Min;
        return (value - slot.Neutral) / MathF.Max(span, 1e-6f);
    }

    public Task<PreviewFrame> RenderPreviewAsync(int width, int height, CancellationToken ct = default)
    {
        float jaw = Semantic("face.jaw_width");
        float cheek = Semantic("face.cheekbones");
        var mask = DemoShape.Mask(width, height, jaw, cheek, 0f, 0f);
        var skin = _colours["colour.skin"];
        var backdrop = new Rgb(0.10f, 0.09f, 0.08f);
        var image = new RgbImage(width, height);
        var alpha = new float[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside = mask[y * width + x];
                image[x, y] = inside ? skin : backdrop;
                alpha[y * width + x] = inside ? 1f : 0f;
            }
        }
        return Task.FromResult(new PreviewFrame { Colour = image, Alpha = alpha });
    }
}
