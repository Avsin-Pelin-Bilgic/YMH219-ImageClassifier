using System.Text;
using ImageClassifier.Models;

namespace ImageClassifier.Services;

public static class ResultExporter
{
    /// <summary>Tahmin sonuçlarını CSV'ye yazar (Excel için ';' ayracı, UTF-8 BOM).</summary>
    public static void SaveCsv(string path, IEnumerable<PredictionResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Dosya;Tahmin;Guven(%);Durum");
        foreach (var r in results)
        {
            string conf = r.IsSuccess ? (r.Confidence * 100).ToString("F2") : "";
            sb.AppendLine($"{Escape(r.ImagePath)};{Escape(r.Label)};{conf};{Escape(r.Error ?? "OK")}");
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Escape(string s) =>
        s.Contains(';') || s.Contains('"') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
