namespace Garden.CharacterImageGen;

/// <summary>478-point face landmarks (2D image space). Human faces only; used when detection is reliable.</summary>
public sealed class FaceLandmarks
{
    public const int PointCount = 478;

    public Vec2[] Points { get; }
    public float Confidence { get; }

    public FaceLandmarks(Vec2[] points, float confidence)
    {
        if (points.Length != PointCount) throw new ArgumentException($"Expected {PointCount} landmarks.", nameof(points));
        Points = points;
        Confidence = confidence;
    }

    public Vec2 this[int index] => Points[index];
}

/// <summary>Everything the pipeline learns from one photo.</summary>
public sealed class PhotoAnalysis
{
    public required RgbImage Photo { get; init; }

    /// <summary>Set when a human face was detected; null otherwise.</summary>
    public FaceLandmarks? Landmarks { get; init; }

    /// <summary>Foreground head mask in photo space (length Photo.Width * Photo.Height); null if unavailable.</summary>
    public bool[]? SilhouetteMask { get; init; }

    /// <summary>0 = no human face in view, 1 = clearly a human portrait. Drives adaptive conform bounds.</summary>
    public float HumanLikeness { get; init; }

    /// <summary>Nose-to-cheek horizontal ratio; far from 1 means the face is turned.</summary>
    public float? YawRatio { get; init; }

    public bool HasReliableFace => Landmarks is { Confidence: >= 0.70f };
}

/// <summary>
/// Photo to measurements.
/// Real implementation in G.A.R.D.E.N: a face detector (BlazeFace-class) to a 1.5x rolled ROI crop,
/// a 478-point landmark model, and a foreground silhouette mask; all CPU, all local.
/// </summary>
public interface IFaceAnalyzer
{
    PhotoAnalysis Analyze(RgbImage photo);
}
