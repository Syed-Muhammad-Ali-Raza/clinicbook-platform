namespace ClinicBook.Application.Features.Attachments;

/// <summary>
/// Allow-list validation for attachment extensions, MIME types and magic bytes.
/// </summary>
public static class AllowedFileTypes
{
    private const string Pdf = ".pdf";
    private const string Png = ".png";
    private const string Jpg = ".jpg";
    private const string Jpeg = ".jpeg";
    private const string Docx = ".docx";

    private static readonly Dictionary<string, (string[] MimeTypes, byte[][] MagicPrefixes)> Rules =
        new Dictionary<string, (string[], byte[][])>(StringComparer.OrdinalIgnoreCase)
        {
            [Pdf] = (new[] { "application/pdf" }, new[] { new byte[] { 0x25, 0x50, 0x44, 0x46 } }),
            [Png] = (new[] { "image/png" }, new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } }),
            [Jpg] = (new[] { "image/jpeg", "image/jpg" }, new[] { new byte[] { 0xFF, 0xD8, 0xFF } }),
            [Jpeg] = (new[] { "image/jpeg", "image/jpg" }, new[] { new byte[] { 0xFF, 0xD8, 0xFF } }),
            [Docx] = (
                new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
                new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } })
        };

    /// <summary>
    /// Checks that the file name, declared content type and leading bytes agree with an allowed type.
    /// </summary>
    /// <param name="fileName">Original file name.</param>
    /// <param name="contentType">Declared MIME type.</param>
    /// <param name="content">File bytes.</param>
    /// <returns>True when the file passes every check.</returns>
    public static bool IsAllowed(string fileName, string contentType, byte[] content)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(contentType) || content is null || content.Length == 0)
        {
            return false;
        }

        if (fileName.Contains('/') || fileName.Contains('\\') || fileName.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        var extension = Path.GetExtension(fileName);
        if (!Rules.TryGetValue(extension, out var rule))
        {
            return false;
        }

        if (!Array.Exists(rule.MimeTypes, mime => string.Equals(
                mime,
                contentType.Trim(),
                StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        foreach (var prefix in rule.MagicPrefixes)
        {
            if (content.Length >= prefix.Length && content.AsSpan(0, prefix.Length).SequenceEqual(prefix))
            {
                return true;
            }
        }

        return false;
    }
}
