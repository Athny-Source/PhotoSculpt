namespace Garden.CharacterImageGen;

public sealed class AppliedSlot
{
    public required string SlotId { get; init; }
    public required string Label { get; init; }
    public string? Tag { get; init; }
    public float? Value { get; init; }
    public Rgb? Colour { get; init; }
}

/// <summary>
/// Writes a semantic vector onto the host creator through its own setters.
/// Every value is mapped from the semantic scale (0 = neutral, +-1 = slots at their extremes)
/// into the slot's own [Min..Max] around its Neutral value, and clamped to the slot range.
/// </summary>
public static class SlotBinder
{
    public static IReadOnlyList<AppliedSlot> Apply(ICreatorHost host, FaceVector vector)
    {
        var applied = new List<AppliedSlot>();
        foreach (var slot in host.Slots)
        {
            if (string.IsNullOrEmpty(slot.Tag)) continue;

            if (slot.Kind == SlotKind.Colour)
            {
                if (!vector.Colours.TryGetValue(slot.Tag, out var colour)) continue;
                host.SetSlotColour(slot.Id, colour);
                applied.Add(new AppliedSlot { SlotId = slot.Id, Label = slot.Label, Tag = slot.Tag, Colour = colour });
            }
            else
            {
                if (!vector.Scalars.TryGetValue(slot.Tag, out var semantic)) continue;
                float value = MapToSlot(semantic, slot);
                host.SetSlotValue(slot.Id, value);
                applied.Add(new AppliedSlot { SlotId = slot.Id, Label = slot.Label, Tag = slot.Tag, Value = value });
            }
        }
        return applied;
    }

    public static float MapToSlot(float semantic, SlotDescriptor slot)
    {
        float span = semantic >= 0f ? slot.Max - slot.Neutral : slot.Neutral - slot.Min;
        return Math.Clamp(slot.Neutral + semantic * span, slot.Min, slot.Max);
    }

    /// <summary>Read the creator's current values back into a semantic vector (for presets and undo).</summary>
    public static FaceVector Capture(ICreatorHost host)
    {
        var vector = new FaceVector();
        foreach (var slot in host.Slots)
        {
            if (string.IsNullOrEmpty(slot.Tag)) continue;
            if (slot.Kind == SlotKind.Colour)
            {
                if (host.TryGetSlotColour(slot.Id, out var colour)) vector.Colours[slot.Tag] = colour;
                continue;
            }
            float span = MathF.Max(MathF.Max(slot.Max - slot.Neutral, slot.Neutral - slot.Min), 1e-6f);
            vector.Scalars[slot.Tag] = (host.GetSlotValue(slot.Id) - slot.Neutral) / span;
        }
        return vector;
    }
}
