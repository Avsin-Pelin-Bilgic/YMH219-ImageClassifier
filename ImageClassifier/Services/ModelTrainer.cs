using System.Diagnostics;
using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Vision;

namespace ImageClassifier.Services;

public sealed class TrainingSummary
{
    public int CategoryCount { get; init; }
    public int ImageCount { get; init; }
    public string ModelPath { get; init; } = "";
    public TimeSpan Duration { get; init; }
    public IReadOnlyDictionary<string, int> PerCategory { get; init; } = new Dictionary<string, int>();
}

/// <summary>
/// ML.NET ile transfer öğrenme (MobileNetV2) kullanarak görüntü sınıflandırma modeli eğitir.
/// Veri seti klasör yapısı:  Veriseti/KategoriA/*.jpg, Veriseti/KategoriB/*.jpg ...
/// </summary>
public sealed class ModelTrainer
{
    public const int MinImagesPerCategory = 5;

    public TrainingSummary Train(string datasetDir, string modelPath, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(datasetDir) || !Directory.Exists(datasetDir))
            throw new DirectoryNotFoundException($"Veri seti klasörü bulunamadı: {datasetDir}");

        var images = LoadImages(datasetDir);
        var perCategory = images.GroupBy(i => i.Label).ToDictionary(g => g.Key, g => g.Count());

        if (perCategory.Count < 2)
            throw new InvalidOperationException(
                "En az iki kategori gerekli. Veri seti klasörünün içinde her kategori için bir alt klasör olmalı.");

        var tooSmall = perCategory.Where(kv => kv.Value < MinImagesPerCategory).Select(kv => kv.Key).ToList();
        if (tooSmall.Count > 0)
            throw new InvalidOperationException(
                $"Her kategoride en az {MinImagesPerCategory} görüntü olmalı. Yetersiz: {string.Join(", ", tooSmall)}");

        log($"Veri seti okundu: {perCategory.Count} kategori, {images.Count} görüntü.");
        foreach (var kv in perCategory) log($"  - {kv.Key}: {kv.Value} görüntü");

        var sw = Stopwatch.StartNew();
        var ml = new MLContext(seed: 1);

        // 1) Veriyi yükle, karıştır
        IDataView data = ml.Data.LoadFromEnumerable(images);
        IDataView shuffled = ml.Data.ShuffleRows(data);

        // 2) Ön işleme: etiket -> anahtar, dosya -> ham bayt
        var preprocessing = ml.Transforms.Conversion.MapValueToKey("LabelAsKey", "Label")
            .Append(ml.Transforms.LoadRawImageBytes("ImageBytes", null, "ImagePath"));
        IDataView processed = preprocessing.Fit(shuffled).Transform(shuffled);

        // 3) %80 eğitim / %20 doğrulama
        var split = ml.Data.TrainTestSplit(processed, testFraction: 0.2);

        // 4) Eğitici ayarları (MobileNetV2: küçük ve hızlı)
        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = "ImageBytes",
            LabelColumnName = "LabelAsKey",
            ValidationSet = split.TestSet,
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            Epoch = 20,
            BatchSize = 10,
            LearningRate = 0.01f,
            TestOnTrainSet = false,
            ReuseTrainSetBottleneckCachedValues = false,
            ReuseValidationSetBottleneckCachedValues = false,
            WorkspacePath = Path.Combine(Path.GetTempPath(), "YMH219-ImageClassifier-workspace"),
            MetricsCallback = m => log(m.ToString())
        };

        var pipeline = ml.MulticlassClassification.Trainers.ImageClassification(options)
            .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        log("Eğitim başlıyor (ilk çalıştırmada hazır MobileNetV2 modeli indirilir, internet gerekir)...");
        ITransformer model = pipeline.Fit(split.TrainSet);

        // 5) Kaydet
        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        ml.Model.Save(model, split.TrainSet.Schema, modelPath);
        sw.Stop();

        log($"Model kaydedildi: {modelPath}");
        return new TrainingSummary
        {
            CategoryCount = perCategory.Count,
            ImageCount = images.Count,
            ModelPath = modelPath,
            Duration = sw.Elapsed,
            PerCategory = perCategory
        };
    }

    private static List<ImageData> LoadImages(string datasetDir)
    {
        var list = new List<ImageData>();
        foreach (var dir in Directory.GetDirectories(datasetDir))
        {
            string label = Path.GetFileName(dir);
            foreach (var file in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
                                          .Where(ImageFileHelper.IsSupported))
            {
                list.Add(new ImageData { ImagePath = file, Label = label });
            }
        }
        return list;
    }
}
