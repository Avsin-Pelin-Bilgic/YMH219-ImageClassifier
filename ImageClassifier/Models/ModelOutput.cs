using Microsoft.ML.Data;

namespace ImageClassifier.Models;

/// <summary>Modelin çıktısı: tahmin edilen etiket ve her sınıf için skor.</summary>
public class ModelOutput
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = "";

    [ColumnName("Score")]
    public float[] Score { get; set; } = Array.Empty<float>();
}
