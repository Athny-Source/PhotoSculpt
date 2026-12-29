namespace Garden.CharacterImageGen;

/// <summary>
/// Scale-invariant face ratios, all normalised by the iris-to-iris distance (IOD).
/// Landmark indices follow the 478-point face landmark layout.
/// </summary>
public sealed class LandmarkRatios
{
    public float JawWidth { get; set; }
    public float ChinLength { get; set; }
    public float NoseWidth { get; set; }
    public float NoseLength { get; set; }
    public float EyeWidth { get; set; }
    public float EyeTiltRad { get; set; }
    public float BrowHeight { get; set; }
    public float MouthWidth { get; set; }
    public float LipFullness { get; set; }
    public float CheekboneWidth { get; set; }

    private const int LeftIris = 468;
    private const int RightIris = 473;
    private const int LeftJaw = 172;
    private const int RightJaw = 397;
    private const int ChinTip = 152;
    private const int LowerLip = 17;
    private const int LeftNostril = 129;
    private const int RightNostril = 358;
    private const int Bridge = 168;
    private const int NoseTip = 1;
    private const int LeftEyeOuter = 33;
    private const int LeftEyeInner = 133;
    private const int RightEyeOuter = 362;
    private const int RightEyeInner = 263;
    private const int LeftBrow = 105;
    private const int LeftUpperLid = 159;
    private const int LeftMouthCorner = 61;
    private const int RightMouthCorner = 291;
    private const int UpperLipTop = 0;
    private const int LeftCheek = 234;
    private const int RightCheek = 454;

    public static LandmarkRatios From(FaceLandmarks lm)
    {
        float iod = Vec2.Distance(lm[LeftIris], lm[RightIris]);
        if (iod < 1e-4f) throw new InvalidOperationException("Degenerate landmarks: iris distance is zero.");
        float Inv(float distance) => distance / iod;

        float leftTilt = MathF.Atan2(lm[LeftEyeInner].Y - lm[LeftEyeOuter].Y, lm[LeftEyeInner].X - lm[LeftEyeOuter].X);
        float rightTilt = MathF.Atan2(lm[RightEyeInner].Y - lm[RightEyeOuter].Y, lm[RightEyeInner].X - lm[RightEyeOuter].X);

        return new LandmarkRatios
        {
            JawWidth = Inv(Vec2.Distance(lm[LeftJaw], lm[RightJaw])),
            ChinLength = Inv(Vec2.Distance(lm[ChinTip], lm[LowerLip])),
            NoseWidth = Inv(Vec2.Distance(lm[LeftNostril], lm[RightNostril])),
            NoseLength = Inv(Vec2.Distance(lm[Bridge], lm[NoseTip])),
            EyeWidth = 0.5f * (Inv(Vec2.Distance(lm[LeftEyeOuter], lm[LeftEyeInner])) + Inv(Vec2.Distance(lm[RightEyeOuter], lm[RightEyeInner]))),
            EyeTiltRad = 0.5f * (leftTilt + rightTilt),
            BrowHeight = Inv(Vec2.Distance(lm[LeftBrow], lm[LeftUpperLid])),
            MouthWidth = Inv(Vec2.Distance(lm[LeftMouthCorner], lm[RightMouthCorner])),
            LipFullness = Inv(Vec2.Distance(lm[UpperLipTop], lm[LowerLip])),
            CheekboneWidth = Inv(Vec2.Distance(lm[LeftCheek], lm[RightCheek])),
        };
    }

    /// <summary>1.0 = straight on; below 0.75 or above 1.33 means the face is noticeably turned.</summary>
    public static float Yaw(FaceLandmarks lm)
    {
        float left = MathF.Abs(lm[NoseTip].X - lm[LeftCheek].X);
        float right = MathF.Abs(lm[RightCheek].X - lm[NoseTip].X);
        return left / MathF.Max(right, 1e-4f);
    }
}

/// <summary>
/// Baseline measurements of the neutral head, per variant (male / female / race).
/// Built once by rendering the neutral head in the host, running the real detector on that render,
/// and storing the resulting ratios.
/// </summary>
public sealed class CalibrationProfile
{
    public string Variant { get; set; } = "default";
    public LandmarkRatios? Ratios { get; set; }
    public SilhouetteMetrics? Silhouette { get; set; }
}

/// <summary>
/// Landmark ratios to semantic shape values.
/// Delta_R = (R_photo - R_base) / max(|R_base|, floor); value = clamp(Delta_R * gain, -1, 1).
/// Gain is per feature: semantic units per relative ratio change.
/// </summary>
public sealed class LandmarkSolver
{
    private sealed record Feature(string Tag, Func<LandmarkRatios, float> Pick, float Gain, float Floor);

    private static readonly Feature[] Features =
    {
        new(Tags.JawWidth, r => r.JawWidth, 1.5f, 0.10f),
        new(Tags.ChinLength, r => r.ChinLength, 1.2f, 0.10f),
        new(Tags.NoseWidth, r => r.NoseWidth, 1.5f, 0.10f),
        new(Tags.NoseLength, r => r.NoseLength, 1.2f, 0.10f),
        new(Tags.EyeSize, r => r.EyeWidth, 1.2f, 0.10f),
        new(Tags.EyeTilt, r => r.EyeTiltRad, 1.0f, 0.12f),
        new(Tags.BrowHeight, r => r.BrowHeight, 1.2f, 0.10f),
        new(Tags.MouthWidth, r => r.MouthWidth, 1.2f, 0.10f),
        new(Tags.LipFullness, r => r.LipFullness, 1.2f, 0.10f),
        new(Tags.CheekboneWidth, r => r.CheekboneWidth, 1.5f, 0.10f),
    };

    public FaceVector Solve(LandmarkRatios photo, CalibrationProfile calibration)
    {
        var baseline = calibration.Ratios ?? throw new InvalidOperationException("Calibration profile has no landmark ratios.");
        var vector = new FaceVector();
        foreach (var feature in Features)
        {
            float b = feature.Pick(baseline);
            float p = feature.Pick(photo);
            float delta = (p - b) / MathF.Max(MathF.Abs(b), feature.Floor);
            vector.Scalars[feature.Tag] = Math.Clamp(delta * feature.Gain, -1f, 1f);
        }
        return vector;
    }
}
