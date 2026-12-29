using System.Diagnostics;

namespace Garden.CharacterImageGen;

public sealed class AutoFillOptions
{
    public ConformSettings Conform { get; set; } = new();
    public bool Refine { get; set; }
    public RefineOptions RefineOptions { get; set; } = new();
    public string Variant { get; set; } = "default";
}

public sealed class FillReport
{
    public required FaceVector Vector { get; init; }
    public required IReadOnlyList<AppliedSlot> Slots { get; init; }
    public List<string> Notes { get; init; } = new();
    public bool UsedLandmarks { get; init; }
    public float HumanLikeness { get; init; }
    public double InitialLoss { get; init; }
    public double FinalLoss { get; init; }
    public int RefineEvaluations { get; init; }
    public TimeSpan Elapsed { get; init; }
}

/// <summary>
/// The addon in one object: photo analysis, landmark or contour solving, colour pick-up,
/// adaptive conform, slot binding and optional refine, against any ICreatorHost.
/// </summary>
public sealed class AutoFillService
{
    private readonly IFaceAnalyzer _analyzer;
    private readonly CalibrationProfile _calibration;
    private readonly LandmarkSolver _landmarkSolver = new();
    private readonly ContourSolver _contourSolver = new();
    private readonly CoordinateDescentRefiner _refiner = new();

    public AutoFillService(IFaceAnalyzer analyzer, CalibrationProfile calibration)
    {
        _analyzer = analyzer;
        _calibration = calibration;
    }

    public async Task<FillReport> FillAsync(
        RgbImage photo,
        ICreatorHost host,
        AutoFillOptions? options = null,
        CancellationToken ct = default)
    {
        var o = options ?? new AutoFillOptions();
        var stopwatch = Stopwatch.StartNew();
        var analysis = _analyzer.Analyze(photo);
        var notes = new List<string>();
        FaceVector vector;
        bool usedLandmarks;

        if (analysis.HasReliableFace && _calibration.Ratios != null)
        {
            vector = _landmarkSolver.Solve(LandmarkRatios.From(analysis.Landmarks!), _calibration);
            usedLandmarks = true;
            if (analysis.YawRatio is { } yaw && (yaw < 0.75f || yaw > 1.33f))
                notes.Add("Face looks turned; front-facing photos give the best sculpt.");
        }
        else if (analysis.SilhouetteMask != null && _calibration.Silhouette != null)
        {
            vector = _contourSolver.Solve(Silhouette.Measure(analysis.SilhouetteMask, photo.Width, photo.Height), _calibration);
            usedLandmarks = false;
            notes.Add("No reliable human face; contour fit only.");
        }
        else
        {
            throw new InvalidOperationException("Photo has neither usable landmarks nor a silhouette mask.");
        }

        if (analysis.SilhouetteMask != null)
        {
            var (hair, skin, beard) = ColourSampler.FromBands(photo, analysis.SilhouetteMask);
            if (skin is { } s) vector.Colours[Tags.SkinTone] = s;
            if (hair is { } h) vector.Colours[Tags.HairColour] = h;
            if (beard is { } b) vector.Colours[Tags.BeardColour] = b;
        }

        var conformed = AdaptiveConform.Apply(vector, analysis.HumanLikeness, o.Conform);
        var applied = SlotBinder.Apply(host, conformed);

        double initialLoss = 0, finalLoss = 0;
        int evaluations = 0;
        if (o.Refine && analysis.SilhouetteMask != null)
        {
            var bounds = AdaptiveConform.Bounds(analysis.HumanLikeness, o.Conform);
            var dims = host.Slots
                .Where(s => s.Kind != SlotKind.Colour && s.Tag != null && bounds.ContainsKey(s.Tag))
                .Select(s => s.Tag!)
                .Distinct()
                .ToList();
            var loss = new SilhouetteLoss();
            var result = await _refiner.RefineAsync(conformed, host, analysis, loss, dims, bounds, o.RefineOptions, ct).ConfigureAwait(false);
            initialLoss = result.InitialLoss;
            finalLoss = result.FinalLoss;
            evaluations = result.Evaluations;
            conformed = result.Vector;
            applied = SlotBinder.Apply(host, conformed);
        }

        stopwatch.Stop();
        return new FillReport
        {
            Vector = conformed,
            Slots = applied,
            Notes = notes,
            UsedLandmarks = usedLandmarks,
            HumanLikeness = analysis.HumanLikeness,
            InitialLoss = initialLoss,
            FinalLoss = finalLoss,
            RefineEvaluations = evaluations,
            Elapsed = stopwatch.Elapsed,
        };
    }
}
