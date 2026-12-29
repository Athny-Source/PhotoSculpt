using Garden.CharacterImageGen;
using Garden.CharacterImageGen.Demo;

int failures = 0;

void Check(string name, bool ok)
{
    Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {name}");
    if (!ok) failures++;
}

void PrintReport(string title, FillReport report)
{
    Console.WriteLine($"--- {title} ({report.Elapsed.TotalMilliseconds:F1} ms) ---");
    Console.WriteLine($"landmarks={report.UsedLandmarks} humanLikeness={report.HumanLikeness:F2} " +
                      $"refineEvals={report.RefineEvaluations} loss {report.InitialLoss:F4} -> {report.FinalLoss:F4}");
    foreach (var note in report.Notes) Console.WriteLine($"note: {note}");
    foreach (var slot in report.Slots)
    {
        string shown = slot.Colour is { } c ? c.ToHex() : slot.Value?.ToString("F2") ?? "";
        Console.WriteLine($"  {slot.Label,-14} {shown}");
    }
}

var calibration = DemoScene.Calibration();
var target = DemoScene.TargetVector();
var (photo, analysis) = DemoScene.BuildPhoto(target, DemoScene.PartialLandmarkVector(), withFace: true);
var host = new DemoCreatorHost();
AutoFillService ServiceFor(PhotoAnalysis a) => new(new FixedAnalyzer(a), calibration);
var service = ServiceFor(analysis);

// Stage 1: landmarks only, no refine.
var stage1 = await service.FillAsync(photo, host, new AutoFillOptions
{
    Conform = new ConformSettings { Strength = 1f },
    Refine = false,
});
PrintReport("Stage 1 (landmarks only)", stage1);
float jawStage1 = stage1.Vector.Get(Tags.JawWidth);
float cheekStage1 = stage1.Vector.Get(Tags.CheekboneWidth);
Check("Stage 1 fills jaw width from landmarks", MathF.Abs(jawStage1 - 0.30f) < 0.01f);
Check("Stage 1 fills cheekbone width from landmarks", MathF.Abs(cheekStage1 - 0.27f) < 0.01f);
Check("Stage 1 picks skin colour from photo", stage1.Vector.Colours.TryGetValue(Tags.SkinTone, out var skin) && skin.ToHex() == "#C79C80");
Check("Stage 1 wrote hair colour slot", host.TryGetSlotColour("colour.hair", out var hairSlot) && hairSlot.ToHex() == "#332117");

// Stage 2: refine against the host preview.
host.Reset();
var full = await service.FillAsync(photo, host, new AutoFillOptions
{
    Conform = new ConformSettings { Strength = 1f },
    Refine = true,
    RefineOptions = new RefineOptions { Rounds = 8, Step = 0.15f, MinStep = 0.02f, PreviewWidth = 64, PreviewHeight = 80 },
});
PrintReport("Stage 1 + Stage 2 refine", full);
float jawFinal = full.Vector.Get(Tags.JawWidth);
float cheekFinal = full.Vector.Get(Tags.CheekboneWidth);
Check("Refine lowers silhouette loss", full.FinalLoss < full.InitialLoss);
Check("Refine moves jaw toward the target silhouette", jawFinal > jawStage1 + 0.05f);
Check("Refine moves cheekbones toward the target silhouette", cheekFinal > cheekStage1 + 0.05f);
Check("Final vector stays within adaptive safe bounds", jawFinal <= 0.60f + 1e-4f && cheekFinal <= 0.55f + 1e-4f);

// Slot read-back equals the semantic vector we applied.
var captured = SlotBinder.Capture(host);
Check("Slot read-back matches applied jaw value", MathF.Abs(captured.Get(Tags.JawWidth) - jawFinal) < 0.01f);

// Preset round trip.
var doc = PresetDocument.From(full.Vector, host.RigSignature);
var json = doc.ToJson();
var restored = PresetDocument.FromJson(json).ToVector();
bool roundTrip = restored.Scalars.Count == full.Vector.Scalars.Count
                 && restored.Scalars.All(kv => MathF.Abs(kv.Value - full.Vector.Scalars[kv.Key]) < 1e-5f)
                 && restored.Colours.Count == full.Vector.Colours.Count
                 && restored.Colours.All(kv => kv.Value.ToHex() == full.Vector.Colours[kv.Key].ToHex());
Check("Preset JSON round trip preserves scalars and colours", roundTrip);
Check("Preset JSON carries no image payload", !json.Contains("base64", StringComparison.OrdinalIgnoreCase) && !json.Contains("data:image", StringComparison.OrdinalIgnoreCase));

// Contour fallback: no human face, silhouette only.
host.Reset();
var (_, noFace) = DemoScene.BuildPhoto(target, new FaceVector(), withFace: false);
var contour = await ServiceFor(noFace).FillAsync(noFace.Photo, host, new AutoFillOptions
{
    Conform = new ConformSettings { Strength = 1f },
    Refine = false,
});
PrintReport("Contour fallback (no face)", contour);
Check("Contour fallback used silhouette, not landmarks", !contour.UsedLandmarks);
Check("Contour fallback widens the jaw", contour.Vector.Get(Tags.JawWidth) > 0.05f);
Check("Contour fallback notes contour-only fit", contour.Notes.Count > 0);

Console.WriteLine(failures == 0 ? "ALL CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
return failures == 0 ? 0 : 1;
