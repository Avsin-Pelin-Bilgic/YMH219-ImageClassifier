using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Services;

/// <summary>Eğitilmiş modeli yükler ve tahmin (Predict) yapar.</summary>
public sealed class ImageClassifierService : IDisposable
{
    private readonly MLContext _ml = new(seed: 1);
    private PredictionEngine<ModelInput, ModelOutput>? _engine;
    private string[] _labels = Array.Empty<string>();

    public bool IsLoaded => _engine is not null;
    public IReadOnlyList<string> Labels => _labels;

    public void LoadModel(string modelPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException($"Model dosyası bulunamadı: {modelPath}", modelPath);

        try
        {
            ITransformer model = _ml.Model.Load(modelPath, out _);
            var engine = _ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);

            _engine?.Dispose();
            _engine = engine;
            _labels = ReadLabels(engine.OutputSchema);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Model yüklenemedi. Dosya bozuk veya bu uygulamayla uyumsuz olabilir.", ex);
        }
    }

    public PredictionResult Predict(string imagePath)
    {
        if (_engine is null)
            throw new InvalidOperationException("Önce bir model eğitin veya yükleyin.");
        if (!File.Exists(imagePath))
            throw new FileNotFoundException($"Görüntü dosyası bulunamadı: {imagePath}", imagePath);

        byte[] bytes = File.ReadAllBytes(imagePath);

        // Gerçekten geçerli bir görüntü mü?
        try
        {
            using var ms = new MemoryStream(bytes);
            using var _ = System.Drawing.Image.FromStream(ms);
        }
        catch (ArgumentException)
        {
            throw new InvalidDataException($"Dosya geçerli bir görüntü değil: {Path.GetFileName(imagePath)}");
        }

        ModelOutput output = _engine.Predict(new ModelInput { ImageBytes = bytes });
        float[] scores = NormalizeScores(output.Score);

        var all = scores
            .Select((s, i) => (Label: i < _labels.Length ? _labels[i] : $"Sınıf {i}", Score: s))
            .OrderByDescending(x => x.Score)
            .ToList();

        return new PredictionResult
        {
            ImagePath = imagePath,
            Label = output.PredictedLabel,
            Confidence = all.Count > 0 ? all[0].Score : 0f,
            AllScores = all
        };
    }

    private static string[] ReadLabels(DataViewSchema schema)
    {
        try
        {
            var col = schema.GetColumnOrNull("Score");
            if (col is null) return Array.Empty<string>();

            VBuffer<ReadOnlyMemory<char>> names = default;
            col.Value.Annotations.GetValue("SlotNames", ref names);
            return names.DenseValues().Select(v => v.ToString()).ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    // Skorlar olasılık değilse softmax uygular.
    private static float[] NormalizeScores(float[] raw)
    {
        if (raw.Length == 0) return raw;
        float sum = raw.Sum();
        if (raw.All(v => v >= 0f) && Math.Abs(sum - 1f) < 0.01f) return raw;

        float max = raw.Max();
        var exp = raw.Select(v => (float)Math.Exp(v - max)).ToArray();
        float total = exp.Sum();
        return exp.Select(v => v / total).ToArray();
    }

    public void Dispose() => _engine?.Dispose();
}
