namespace Garden.CharacterImageGen;

/// <summary>A loss between a rendered preview and the source photo. 0 = perfect match, higher = worse.</summary>
public interface IRenderLoss
{
    double Score(PreviewFrame render, PhotoAnalysis photo);
}

/// <summary>1 minus silhouette intersection-over-union against the photo's head mask.</summary>
public sealed class SilhouetteLoss : IRenderLoss
{
    public double Score(PreviewFrame render, PhotoAnalysis photo)
    {
        var target = photo.SilhouetteMask ?? throw new InvalidOperationException("PhotoAnalysis has no silhouette mask.");
        int sw = photo.Photo.Width, sh = photo.Photo.Height;
        int dw = render.Width, dh = render.Height;

        int intersection = 0, union = 0;
        for (int y = 0; y < dh; y++)
        {
            int sy = Math.Clamp(y * sh / dh, 0, sh - 1);
            for (int x = 0; x < dw; x++)
            {
                int sx = Math.Clamp(x * sw / dw, 0, sw - 1);
                bool a = render.Alpha[y * dw + x] >= 0.5f;
                bool b = target[sy * sw + sx];
                if (a || b) union++;
                if (a && b) intersection++;
            }
        }
        if (union == 0) return 0;
        return 1.0 - intersection / (double)union;
    }
}

/// <summary>Pretrained face-embedding model (identity vector) for human likeness loss.</summary>
public interface IFaceEmbedding
{
    float[] Embed(RgbImage image);
}

/// <summary>1 minus cosine similarity between the photo's embedding and the render's embedding.</summary>
public sealed class EmbeddingLoss : IRenderLoss
{
    private readonly IFaceEmbedding _embedding;

    public EmbeddingLoss(IFaceEmbedding embedding) => _embedding = embedding;

    public double Score(PreviewFrame render, PhotoAnalysis photo)
    {
        var a = _embedding.Embed(photo.Photo);
        var b = _embedding.Embed(render.Colour);
        if (a.Length != b.Length) throw new ArgumentException("Embedding dimensions differ.");
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }
        double cosine = dot / (Math.Sqrt(na * nb) + 1e-12);
        return 1.0 - cosine;
    }
}

/// <summary>Weighted sum of several losses.</summary>
public sealed class CompositeLoss : IRenderLoss
{
    private readonly (IRenderLoss Loss, double Weight)[] _parts;

    public CompositeLoss(params (IRenderLoss Loss, double Weight)[] parts) => _parts = parts;

    public double Score(PreviewFrame render, PhotoAnalysis photo)
    {
        double total = 0;
        foreach (var (loss, weight) in _parts) total += weight * loss.Score(render, photo);
        return total;
    }
}

public sealed class RefineOptions
{
    public int Rounds { get; set; } = 4;
    public float Step { get; set; } = 0.30f;
    public float MinStep { get; set; } = 0.03f;
    public int PreviewWidth { get; set; } = 96;
    public int PreviewHeight { get; set; } = 120;
}

public sealed class RefineResult
{
    public required FaceVector Vector { get; init; }
    public double InitialLoss { get; init; }
    public double FinalLoss { get; init; }
    public int Evaluations { get; init; }
    public int RoundsRun { get; init; }
}

/// <summary>
/// Stage 2 refine: coordinate descent over semantic dimensions, scoring each candidate by
/// asking the host to render its own preview. No dataset, no training, works against any rig.
/// </summary>
public sealed class CoordinateDescentRefiner
{
    public async Task<RefineResult> RefineAsync(
        FaceVector start,
        ICreatorHost host,
        PhotoAnalysis photo,
        IRenderLoss loss,
        IReadOnlyList<string> dims,
        IReadOnlyDictionary<string, float> bounds,
        RefineOptions options,
        CancellationToken ct = default)
    {
        var best = start.Clone();
        int evaluations = 0;

        async Task<double> Evaluate(FaceVector candidate)
        {
            SlotBinder.Apply(host, candidate);
            var frame = await host.RenderPreviewAsync(options.PreviewWidth, options.PreviewHeight, ct).ConfigureAwait(false);
            evaluations++;
            return loss.Score(frame, photo);
        }

        double bestLoss = await Evaluate(best).ConfigureAwait(false);
        double initialLoss = bestLoss;
        float step = options.Step;
        int rounds = 0;

        for (; rounds < options.Rounds && step >= options.MinStep; rounds++)
        {
            bool improved = false;
            foreach (var dim in dims)
            {
                float bound = bounds.TryGetValue(dim, out var b) ? b : 1f;
                foreach (var sign in new[] { 1f, -1f })
                {
                    var candidate = best.Clone();
                    float value = Math.Clamp(candidate.Get(dim) + sign * step, -bound, bound);
                    if (MathF.Abs(value - candidate.Get(dim)) < 1e-5f) continue;
                    candidate.Scalars[dim] = value;
                    double candidateLoss = await Evaluate(candidate).ConfigureAwait(false);
                    if (candidateLoss < bestLoss - 1e-6)
                    {
                        best = candidate;
                        bestLoss = candidateLoss;
                        improved = true;
                        break;
                    }
                }
            }
            if (!improved) step *= 0.5f;
        }

        SlotBinder.Apply(host, best);
        return new RefineResult
        {
            Vector = best,
            InitialLoss = initialLoss,
            FinalLoss = bestLoss,
            Evaluations = evaluations,
            RoundsRun = rounds,
        };
    }
}
