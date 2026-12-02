namespace ImageClassifier.Models;

/// <summary>Eğitim verisindeki tek bir görüntüyü (dosya yolu + kategori etiketi) temsil eder.</summary>
public class ImageData
{
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}
