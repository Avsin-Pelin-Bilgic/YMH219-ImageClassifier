namespace ImageClassifier.Services;

public static class ImageFileHelper
{
    public static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

    public static bool IsSupported(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
