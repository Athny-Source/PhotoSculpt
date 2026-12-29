namespace Garden.CharacterImageGen.Demo;

/// <summary>
/// Builds the demo's synthetic photo, landmarks and calibration baseline.
/// Proportions follow the same gains as LandmarkSolver so the round trip is checkable.
/// </summary>
internal static class DemoScene
{
    public const int PhotoWidth = 160;
    public const int PhotoHeight = 200;

    /// <summary>The "true" face the silhouette targets.</summary>
    public static FaceVector TargetVector() => new FaceVector()
        .Set(Tags.JawWidth, 0.50f)
        .Set(Tags.CheekboneWidth, 0.45f);

    /// <summary>What a landmark pass reports: 60% of the truth (landmarks give proportions, not widths).</summary>
    public static FaceVector PartialLandmarkVector() => new FaceVector()
        .Set(Tags.JawWidth, 0.30f)
        .Set(Tags.CheekboneWidth, 0.27f);

    public static CalibrationProfile Calibration()
    {
        var neutral = Landmarks(new FaceVector());
        return new CalibrationProfile
        {
            Variant = "demo-neutral",
            Ratios = LandmarkRatios.From(neutral),
            Silhouette = Silhouette.Measure(DemoShape.Mask(PhotoWidth, PhotoHeight, 0f, 0f, 0f, 0f), PhotoWidth, PhotoHeight),
        };
    }

    public static FaceLandmarks Landmarks(FaceVector v)
    {
        const float jawGain = 1.5f, cheekGain = 1.5f;
        float jawF = 1f + v.Get(Tags.JawWidth) / jawGain;
        float cheekF = 1f + v.Get(Tags.CheekboneWidth) / cheekGain;
        float chinF = 1f + v.Get(Tags.ChinLength) / 1.2f;
        float noseWF = 1f + v.Get(Tags.NoseWidth) / 1.5f;
        float noseLF = 1f + v.Get(Tags.NoseLength) / 1.2f;
        float eyeF = 1f + v.Get(Tags.EyeSize) / 1.2f;
        float browF = 1f + v.Get(Tags.BrowHeight) / 1.2f;
        float mouthF = 1f + v.Get(Tags.MouthWidth) / 1.2f;
        float lipF = 1f + v.Get(Tags.LipFullness) / 1.2f;

        var p = new Vec2[FaceLandmarks.PointCount];
        void Set(int i, float x, float y) => p[i] = new Vec2(x, y);

        // Eye line at y = 0, inter-ocular distance = 1 (iris centres at +-0.5).
        Set(468, -0.5f, 0f);
        Set(473, 0.5f, 0f);
        Set(33, -0.5f - 0.24f * eyeF, 0.03f);
        Set(133, -0.5f + 0.22f * eyeF, 0f);
        Set(362, 0.5f + 0.24f * eyeF, 0.03f);
        Set(263, 0.5f - 0.22f * eyeF, 0f);
        Set(172, -1.35f * jawF, 1.25f);
        Set(397, 1.35f * jawF, 1.25f);
        Set(152, 0f, 1.75f * chinF);
        Set(17, 0f, 1.27f + 0.16f * lipF);
        Set(129, -0.25f * noseWF, 0.75f);
        Set(358, 0.25f * noseWF, 0.75f);
        Set(168, 0f, 0.20f);
        Set(1, 0f, 0.75f * noseLF);
        Set(105, -0.55f, -0.30f * browF);
        Set(159, -0.55f, -0.10f);
        Set(61, -0.55f * mouthF, 1.10f);
        Set(291, 0.55f * mouthF, 1.10f);
        Set(0, 0f, 1.27f);
        Set(234, -1.0f * cheekF, 0.55f);
        Set(454, 1.0f * cheekF, 0.55f);
        return new FaceLandmarks(p, 0.98f);
    }

    public static (RgbImage Photo, PhotoAnalysis Analysis) BuildPhoto(
        FaceVector silhouetteTarget, FaceVector landmarkVector, bool withFace)
    {
        int w = PhotoWidth, h = PhotoHeight;
        var mask = DemoShape.Mask(w, h, silhouetteTarget.Get(Tags.JawWidth), silhouetteTarget.Get(Tags.CheekboneWidth), 0f, 0f);
        var image = new RgbImage(w, h);
        var backdrop = new Rgb(0.10f, 0.09f, 0.08f);
        var skin = new Rgb(0.78f, 0.61f, 0.50f);
        var hair = new Rgb(0.20f, 0.13f, 0.09f);
        var beard = new Rgb(0.30f, 0.22f, 0.16f);

        int minY = h, maxY = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (mask[y * w + x])
                {
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
        int rows = maxY - minY + 1;

        for (int y = 0; y < h; y++)
        {
            float t = rows > 0 ? (y - minY) / (float)rows : 0f;
            for (int x = 0; x < w; x++)
                image[x, y] = !mask[y * w + x] ? backdrop : t < 0.18f ? hair : t > 0.82f ? beard : skin;
        }

        var analysis = new PhotoAnalysis
        {
            Photo = image,
            Landmarks = withFace ? Landmarks(landmarkVector) : null,
            SilhouetteMask = mask,
            HumanLikeness = withFace ? 1.0f : 0.2f,
            YawRatio = withFace ? 1.0f : null,
        };
        return (image, analysis);
    }
}

/// <summary>Returns a prebuilt analysis. Real code calls the ONNX detectors here instead.</summary>
internal sealed class FixedAnalyzer : IFaceAnalyzer
{
    private readonly PhotoAnalysis _analysis;

    public FixedAnalyzer(PhotoAnalysis analysis) => _analysis = analysis;

    public PhotoAnalysis Analyze(RgbImage photo) => _analysis;
}
