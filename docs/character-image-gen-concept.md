# G.A.R.D.E.N: Character Image Gen Concept

Backend concept for PhotoSculpt / WastelandLens: the engine-agnostic core that turns a photo into values for whatever character creation system G.A.R.D.E.N ships. The reference implementation lives in `src/GardenCharacterImageGen/` and runs as a self-checking console demo.

This is concept code: it is written to be read, lifted and re-hosted, not shipped.

## Design rules

1. **The addon owns no rig.** It speaks a small semantic face vector and talks to the host creator only through `ICreatorHost` (slot list, setters, preview render). Nothing in the pipeline knows bone names, blendshape names or rig APIs.
2. **Engine-agnostic core.** Pure .NET, no Godot types, no image codecs, no ML runtime dependencies. A G.A.R.D.E.N adapter supplies decoded pixels (from a Godot `Image`) and an ONNX-backed analyzer; everything else is reusable as-is.
3. **Non-destructive.** Every value lands on the creator's own slots through its own setters, so the player can keep editing with the host's sliders and the host's clamps and preview behave identically.
4. **Rig-agnostic likeness.** Refine optimises against the host's own preview render, so a new blendshape system needs no retraining, only a new `ICreatorHost`.
5. **Local and photo-free outputs.** Presets store semantic values and colours only; the source photo is never embedded or uploaded.

## Architecture

| Layer | Files | Job |
| --- | --- | --- |
| Core types | `Core/Images.cs`, `Core/FaceVector.cs`, `Core/CreatorHost.cs` | Pixel image and preview frame, semantic tags, face vector, preset JSON, host contract |
| Analysis | `Analysis/Analysis.cs`, `Analysis/Landmarks.cs`, `Analysis/Silhouette.cs`, `Analysis/Colours.cs` | Photo to measurements: landmark ratios (human face), silhouette metrics (any image), band colours |
| Fitting | `Fitting/Conform.cs`, `Fitting/SlotBinder.cs`, `Fitting/Refiner.cs`, `Fitting/AutoFill.cs` | Adaptive conform bounds, semantic to slot mapping, Stage 2 coordinate-descent refine, orchestration |
| Test doubles | `Demo/DemoShape.cs`, `Demo/DemoScene.cs`, `Demo/DemoCreatorHost.cs` | Procedural head silhouette, synthetic photo and landmarks, in-memory host. Demo only |
| Entry | `Program.cs` | Runs the pipeline end to end and asserts the invariants |

## The host contract

`ICreatorHost` is the whole interface:

```csharp
public interface ICreatorHost
{
    IReadOnlyList<SlotDescriptor> Slots { get; }   // the blank form: id, label, tag, kind, min/max/neutral
    string RigSignature { get; }                    // stored in presets
    float GetSlotValue(string slotId);
    void SetSlotValue(string slotId, float value);
    void SetSlotColour(string slotId, Rgb colour);
    bool TryGetSlotColour(string slotId, out Rgb colour);
    Task<PreviewFrame> RenderPreviewAsync(int width, int height, CancellationToken ct = default);
}
```

`SlotDescriptor.Tag` is the semantic tag the slot fills (see `Tags`), or null if the addon cannot fill it. A slot set that already exists in G.A.R.D.E.N maps straight into this table; one that changes later only changes the table.

## Data model

**Semantic tags** (`Tags`): `jaw.width`, `face.length`, `chin.length`, `chin.width`, `cheekbone.width`, `nose.width`, `nose.length`, `eye.size`, `eye.tilt`, `brow.height`, `mouth.width`, `lip.fullness` (scalars, 0 = neutral, +-1 = with / against the named property), plus colour tags `skin.tone`, `hair.colour`, `beard.colour`.

**Slot mapping** (`SlotBinder`):

```
slotValue = clamp(Neutral + semantic * (semantic >= 0 ? Max - Neutral : Neutral - Min), Min, Max)
```

`Neutral` is the slot value that represents the unmodified head (the middle of a 0..14 slider is 7, not 0). `Capture(host)` is the inverse and produces a vector from the creator's current state.

**Preset** (`PresetDocument`): `schemaVersion`, `rigSignature`, `variant`, `createdUtc`, `scalars` (tag to float), `colours` (tag to `#RRGGBB`). A preset made on an old rig loads onto a new one by matching tags; unknown tags are ignored.

## Pipeline

```
photo (RgbImage)
  |
  +-> IFaceAnalyzer.Analyze ------------> PhotoAnalysis
  |     landmarks (478 pts, conf >= 0.70)   silhouette mask
  |     humanLikeness (0..1)                yawRatio
  |
  +-> Stage 1 solver
  |     reliable face:  landmark ratios -> CalibrationProfile baseline -> semantic shape values
  |     otherwise:      silhouette metrics vs baseline       -> semantic shape values
  |     colours:        band medians (hair / skin / beard)   -> semantic colours
  |
  +-> AdaptiveConform.Apply             clamp per tag by human-likeness, scale by Strength
  |
  +-> SlotBinder.Apply                  write through host setters
  |
  +-> (optional) Stage 2 refine         coordinate descent, host preview vs photo silhouette
  |
  +-> FillReport                        applied slots, notes, losses, timings
```

### Stage 1: landmark ratios (`LandmarkSolver`)

All ratios are normalised by the iris-to-iris distance (IOD = distance between landmarks 468 and 473), so distance and resolution cancel out. Each ratio is compared with the neutral head's ratio from `CalibrationProfile`:

```
Delta_R = (R_photo - R_base) / max(|R_base|, floor)
value   = clamp(Delta_R * gain, -1, +1)
```

| Feature | Landmarks | Ratio | Tag | Gain |
| --- | --- | --- | --- | --- |
| Jaw width | 172 - 397 | dist / IOD | `jaw.width` | 1.5 |
| Chin length | 152 - 17 | dist / IOD | `chin.length` | 1.2 |
| Nose width | 129 - 358 | dist / IOD | `nose.width` | 1.5 |
| Nose length | 168 - 1 | dist / IOD | `nose.length` | 1.2 |
| Eye width | 33-133, 362-263 | mean dist / IOD | `eye.size` | 1.2 |
| Eye tilt | 33-133, 362-263 | mean atan2 | `eye.tilt` | 1.0 (floor 0.12 rad) |
| Brow height | 105 - 159 | dist / IOD | `brow.height` | 1.2 |
| Mouth width | 61 - 291 | dist / IOD | `mouth.width` | 1.2 |
| Lip fullness | 0 - 17 | dist / IOD | `lip.fullness` | 1.2 |
| Cheekbone width | 234 - 454 | dist / IOD | `cheekbone.width` | 1.5 |

Yaw sanity check (`LandmarkRatios.Yaw`): `|x_nosetip - x_leftcheek| / |x_rightcheek - x_nosetip|`; outside 0.75 to 1.33 the service adds the "face looks turned" note.

### Stage 1 fallback: silhouette (`ContourSolver`)

When the face is unreliable or absent, `Silhouette.Measure` computes from the foreground mask: aspect (height / width), cheek width, jaw width, chin width, all relative to the widest row. Relative deltas against the neutral silhouette baseline map to `face.length`, `cheekbone.width`, `jaw.width`, `chin.width`. Known cross-talk: widening the jaw also changes aspect, so `face.length` moves slightly; the refine pass can correct that when it has silhouette signal.

### Colours (`ColourSampler`)

Median colour of masked pixels in three horizontal bands of the silhouette bounding box: top 0 to 18% hair, 45 to 60% skin, 82 to 95% beard. Medians resist highlights and shadows. The real product should re-sample by landmark region after fitting.

### Adaptive conform (`AdaptiveConform`)

```
bound(tag) = safe(tag) + (wide - safe(tag)) * (1 - humanLikeness)
value'     = clamp(value * Strength, -bound, +bound)
```

`SafeBounds` is the vanilla-safe cap per tag (0.45 to 0.60), `WideBound` is 1.0 for non-human images, `Strength` is the user-facing "auto conform" slider (0..1). No mode switch: a cartoon image simply scores low human-likeness and gets the wide bounds.

### Stage 2: refine (`CoordinateDescentRefiner`)

```
score(candidate) = loss(host.RenderPreviewAsync(previewSize), photo)
```

Each round tries +step and -step on every semantic dimension that maps to a host slot, keeps improvements, halves the step when a round improves nothing, stops at `Rounds` or `MinStep`. Losses implement `IRenderLoss`: `SilhouetteLoss` (1 minus IoU against the photo mask, nearest-resampled to preview size), `EmbeddingLoss` (1 minus cosine similarity, using an `IFaceEmbedding` identity model), `CompositeLoss` for a weighted sum. The demo uses silhouette only; the real product would combine silhouette and identity embedding.

Bounds are applied inside the refiner, so it cannot wander past the adaptive conform caps.

## Hosting this in G.A.R.D.E.N

The adapter to write against the real engine has four small pieces:

1. **Slot table** from the creator's own data: iterate its sliders or blendshapes, create `SlotDescriptor` entries with their ranges, neutral values, labels and semantic tags. Untagged slots are invisible to the addon.
2. **Setters** that call the same functions the creator's sliders call, plus colour setters for hair and beard tints.
3. **Preview render**: render the current head alone (no world) into a small offscreen viewport, read back colour and alpha into `RgbImage` and `float[]`.
4. **Analyzer**: `IFaceAnalyzer.Analyze` using the local ONNX models (detector, then 1.5x rolled ROI crop, then 478-point landmarks; silhouette either from the detector or a foreground segmentation). Decoded pixels come from a Godot `Image` copied into `RgbImage`.

Calibration is a one-time step per race and sex variant: render the neutral head in the host, run the real analyzer on that render, and store `LandmarkRatios.From(...)` and `Silhouette.Measure(...)` into a `CalibrationProfile` (the demo builds its profile the same way from its procedural neutral head).

## What is real and what is a test double

| Piece | Status |
| --- | --- |
| Semantic vector, tags, presets, host contract, slot binder, conform, refiner, auto-fill orchestration | Real concept code |
| Landmark ratio math and calibration formulas | Real concept code, exercisable with any 478-point output |
| Silhouette metrics and colour band sampler | Real heuristics, simple by design |
| `DemoShape`, `DemoScene`, `FixedAnalyzer`, `DemoCreatorHost` | Test doubles. Procedural head, synthetic landmarks, synthetic photo. Not to be ported |
| ONNX face detector and landmarker | Interface only; models plug in behind `IFaceAnalyzer` |
| Face embedding loss | Interface only; a pretrained embedding model plugs in behind `IFaceEmbedding` |

## Running the demo

```
cd src/GardenCharacterImageGen
dotnet run -c Release
```

It runs Stage 1 on a synthetic photo with 60% of the true proportions in its landmarks, then Stage 2 refining against the synthetic host preview (loss drops from about 0.030 to about 0.011), checks slot read-back, preset JSON round trip, and the contour-only fallback for a photo with no face. Every check prints PASS or FAIL.

## Extension points

| To change | Replace |
| --- | --- |
| Detector / landmark model | `IFaceAnalyzer` |
| Feature gains, bounds, floors | `LandmarkSolver.Features`, `ContourSolver`, `ConformSettings.SafeBounds` |
| Loss for refine | `IRenderLoss` implementation (`CompositeLoss` to mix) |
| Optimiser | `CoordinateDescentRefiner` (interface extraction is trivial: one async method) |
| Creator backend | `ICreatorHost` |
| New semantic property | Add a tag in `Tags`, a slot tag in the host, and a solver line |

## Limits

- Landmarks cannot see width; the refine pass is what locks silhouette. With only Stage 1, expect plausible proportions, not likeness.
- Silhouette metrics are a handful of heuristics; a mask that includes hair or shoulders reads as a wider head. The real analyzer should mask the face/head cleanly.
- Colour capture is a band median; it will pick backdrop when the silhouette is sloppy.
- Presets capture scalars and (when the host exposes a getter) colours; `Capture` ignores slots without tags and cannot invent values for slots the host does not expose.
- Everything here is deterministic, local and model-agnostic; nothing in this concept needs a network call.
