using Microsoft.ML.Data;

namespace ImageClassifier.Models;

/// <summary>Eğitilmiş modele verilen girdi: görüntünün ham baytları.</summary>
public class ModelInput
{
    [ColumnName("ImageBytes")]
    public byte[] ImageBytes { get; set; } = Array.Empty<byte>();
}
