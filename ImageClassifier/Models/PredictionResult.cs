namespace ImageClassifier.Models;

/// <summary>Arayüzde gösterilecek, yorumlanmış tahmin sonucu.</summary>
public class PredictionResult
{
    public string ImagePath { get; init; } = "";
    public string Label { get; init; } = "";
    public float Confidence { get; init; }
    public IReadOnlyList<(string Label, float Score)> AllScores { get; init; } = Array.Empty<(string, float)>();
    public string? Error { get; init; }

    public bool IsSuccess => Error is null;

    public static PredictionResult Failed(string path, string error) =>
        new() { ImagePath = path, Label = "HATA", Error = error };
}
