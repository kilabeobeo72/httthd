using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace HTTTHD.Api.Signing;

/// <summary>
/// Builds minimal valid PDF 1.4 documents for signing snapshots and issued archival records,
/// and computes lowercase SHA-256 checksums for tamper detection.
/// </summary>
public static class SignedDocumentPdfBuilder
{
    public static (byte[] Bytes, string Sha256) Build(string title, IReadOnlyList<string> lines)
    {
        var content = new StringBuilder();
        content.Append("BT\n/F1 14 Tf\n50 760 Td\n");
        content.Append('(').Append(Escape(ToAscii(title))).Append(") Tj\n");
        content.Append("/F1 10 Tf\n0 -24 Td\n");
        foreach (var line in lines)
        {
            content.Append('(').Append(Escape(ToAscii(line))).Append(") Tj\n0 -16 Td\n");
        }
        content.Append("ET\n");
        var stream = content.ToString();
        var streamLen = Encoding.ASCII.GetByteCount(stream);

        var objects = new[]
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n",
            $"4 0 obj\n<< /Length {streamLen} >>\nstream\n{stream}endstream\nendobj\n",
            "5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n"
        };

        var pdf = new StringBuilder();
        pdf.Append("%PDF-1.4\n");
        var offsets = new List<int>(objects.Length + 1) { 0 };
        foreach (var obj in objects)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.Append(obj);
        }
        var xrefStart = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.Append($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            pdf.Append(offsets[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        }
        pdf.Append($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n");

        var bytes = Encoding.ASCII.GetBytes(pdf.ToString());
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        return (bytes, hash);
    }

    public static string Sha256Hex(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static string Escape(string input) =>
        input.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("(", "\\(", StringComparison.Ordinal)
             .Replace(")", "\\)", StringComparison.Ordinal);

    private static string ToAscii(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var normalized = text.Replace('Đ', 'D').Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch >= 32 && ch <= 126 ? ch : '?');
        }
        return sb.ToString();
    }
}
