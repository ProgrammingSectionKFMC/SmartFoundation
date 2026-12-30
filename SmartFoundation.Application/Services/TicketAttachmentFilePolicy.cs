using System.IO.Compression;

namespace SmartFoundation.Application.Services
{
    /// <summary>
    /// Rules for files attached to tickets: allowed types, size limit and content verification.
    /// The browser-supplied content type is never trusted; it is derived from the verified extension.
    /// </summary>
    public static class TicketAttachmentFilePolicy
    {
        /// <summary>Largest accepted file.</summary>
        public const long MaxFileSizeBytes = 10L * 1024 * 1024;

        /// <summary>Largest accepted original file name; leaves room in the NVARCHAR(500) column.</summary>
        public const int MaxFileNameLength = 200;

        private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        /// <summary>Allowed extensions, formatted for the accept attribute of a file input.</summary>
        public static string AcceptAttribute { get; } = string.Join(",", ContentTypes.Keys);

        /// <summary>Returns the content type for an allowed extension, or null when it is not allowed.</summary>
        public static string? GetContentType(string fileName) =>
            ContentTypes.GetValueOrDefault(Path.GetExtension(fileName));

        /// <summary>True for types a browser can display safely without downloading.</summary>
        public static bool CanDisplayInline(string contentType) =>
            contentType is "application/pdf" or "image/jpeg" or "image/png";

        /// <summary>
        /// Reduces a client-supplied name to a plain file name without path, control or reserved characters.
        /// </summary>
        public static string CleanFileName(string? fileName)
        {
            var name = (fileName ?? "").Replace('\\', '/');
            name = name[(name.LastIndexOf('/') + 1)..];
            return new string(name.Where(c =>
                !char.IsControl(c) &&
                char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format &&
                !"<>:\"|?*".Contains(c)).ToArray()).Trim();
        }

        /// <summary>
        /// Validates the cleaned name, the size and the actual content of a file.
        /// </summary>
        /// <param name="fileName">Name returned by <see cref="CleanFileName"/>.</param>
        /// <param name="content">Seekable file content; its position is reset before returning.</param>
        /// <returns>A user-facing error message, or null when the file is accepted.</returns>
        public static string? Validate(string fileName, Stream content)
        {
            if (string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(fileName)))
                return "اسم الملف غير صالح.";

            if (fileName.Length > MaxFileNameLength)
                return $"اسم الملف طويل، الحد الأقصى {MaxFileNameLength} حرف.";

            if (GetContentType(fileName) is null)
                return "نوع الملف غير مسموح. الأنواع المسموحة: PDF و JPG و PNG و DOCX و XLSX.";

            if (content.Length == 0)
                return "الملف فارغ.";

            if (content.Length > MaxFileSizeBytes)
                return $"حجم الملف أكبر من {MaxFileSizeBytes / (1024 * 1024)} MB.";

            content.Position = 0;
            var matches = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".pdf" => StartsWith(content, "%PDF-"u8),
                ".jpg" or ".jpeg" => StartsWith(content, [0xFF, 0xD8, 0xFF]),
                ".png" => StartsWith(content, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
                ".docx" => IsOfficePackage(content, "word/document.xml"),
                ".xlsx" => IsOfficePackage(content, "xl/workbook.xml"),
                _ => false
            };
            content.Position = 0;

            return matches ? null : "محتوى الملف لا يطابق نوعه، أو أنه تالف أو محمي بكلمة مرور.";
        }

        private static bool StartsWith(Stream content, ReadOnlySpan<byte> signature)
        {
            Span<byte> header = stackalloc byte[signature.Length];
            return content.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) == header.Length
                && header.SequenceEqual(signature);
        }

        // Only the entry list is read; nothing is decompressed.
        private static bool IsOfficePackage(Stream content, string mainPart)
        {
            try
            {
                using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
                return zip.GetEntry("[Content_Types].xml") is not null
                    && zip.GetEntry(mainPart) is not null
                    && !zip.Entries.Any(e => e.Name.Equals("vbaProject.bin", StringComparison.OrdinalIgnoreCase));
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }
    }
}
