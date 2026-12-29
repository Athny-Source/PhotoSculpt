namespace Garden.CharacterImageGen;

public enum SlotKind
{
    Range,
    Discrete,
    Colour,
}

/// <summary>One editable slot exposed by the host character creator.</summary>
public sealed class SlotDescriptor
{
    public required string Id { get; init; }
    public required string Label { get; init; }

    /// <summary>Semantic tag this slot fills. Null means the addon cannot fill it and leaves it alone.</summary>
    public string? Tag { get; init; }

    public SlotKind Kind { get; init; } = SlotKind.Range;

    public float Min { get; init; }
    public float Max { get; init; }

    /// <summary>Value that represents the neutral (unmodified) head for this slot.</summary>
    public float Neutral { get; init; }

    public float Default { get; init; }
}

/// <summary>
/// The entire surface the addon needs from the host character creator.
/// Implement this over whatever creator G.A.R.D.E.N ships: the slot list is the blank form,
/// the setter is how values land, and RenderPreviewAsync feeds the optional refine loop.
/// </summary>
public interface ICreatorHost
{
    IReadOnlyList<SlotDescriptor> Slots { get; }

    /// <summary>Stable name of the rig/backend the slots belong to. Stored in presets.</summary>
    string RigSignature { get; }

    float GetSlotValue(string slotId);

    void SetSlotValue(string slotId, float value);

    void SetSlotColour(string slotId, Rgb colour) =>
        throw new NotSupportedException($"Colour slots are not supported by {RigSignature}.");

    bool TryGetSlotColour(string slotId, out Rgb colour)
    {
        colour = default;
        return false;
    }

    /// <summary>Render a neutral, front-on preview of the current head at the requested size.</summary>
    Task<PreviewFrame> RenderPreviewAsync(int width, int height, CancellationToken ct = default);
}
