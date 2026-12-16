using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Complice.Core.Contracts;

/// <summary>How a party made a mark on a contract (roadmap #102): drawn with a finger, mouse or stylus, or typed.</summary>
public static class MarkMethod
{
    public const string Drawn = "drawn";
    public const string Typed = "typed";
}

/// <summary>Why a mark was refused, or <see cref="Ok"/>.</summary>
public enum MarkStatus { Ok, Empty, TooSmall, Invalid }

/// <summary>A mark that passed the checks: the PNG drawn (Png) or the initials typed (Text), and the SHA-256 kept as proof.</summary>
public sealed record CheckedMark(string Method, byte[]? Png, string? Text, byte[] Hash);

/// <summary>
/// Checks a drawn signature or initials (signature_pad, MIT, on a canvas) and typed initials (roadmap #102). A drawing
/// must have enough strokes to be a signature: a dot or a scratch is refused with a clear message. The picture is a
/// PNG of reasonable size that the PDF library can read; its SHA-256 is recorded with the mark. Never the speed or
/// pressure of the strokes: only the picture is kept (brainstorm 2026-12-15, section 14).
/// </summary>
public static class SignatureMark
{
    public const int MaxPngBytes = 400 * 1024;
    public const int MaxStrokeJsonLength = 400_000;
    public const int MaxInitialsLength = 12;

    /// <summary>Points and size a drawing needs: a signature, or initials (smaller).</summary>
    public static (int Points, double Span) Minimum(bool initials) => initials ? (6, 12) : (15, 40);

    /// <param name="dataUrl">"data:image/png;base64,..." from the canvas.</param>
    /// <param name="strokesJson">signature_pad's toData(): [{"points":[{"x":..,"y":..},...]},...].</param>
    public static (MarkStatus Status, CheckedMark? Mark) CheckDrawn(string? dataUrl, string? strokesJson, bool initials)
    {
        if (string.IsNullOrWhiteSpace(dataUrl) || string.IsNullOrWhiteSpace(strokesJson)) return (MarkStatus.Empty, null);
        var (points, span) = Measure(strokesJson);
        if (points < 0) return (MarkStatus.Invalid, null);
        if (points == 0) return (MarkStatus.Empty, null);
        var (minPoints, minSpan) = Minimum(initials);
        if (points < minPoints || span < minSpan) return (MarkStatus.TooSmall, null);

        const string prefix = "data:image/png;base64,";
        if (!dataUrl.StartsWith(prefix, StringComparison.Ordinal)) return (MarkStatus.Invalid, null);
        byte[] png;
        try { png = Convert.FromBase64String(dataUrl[prefix.Length..]); }
        catch (FormatException) { return (MarkStatus.Invalid, null); }
        if (!IsPng(png)) return (MarkStatus.Invalid, null);
        return (MarkStatus.Ok, new CheckedMark(MarkMethod.Drawn, png, null, SHA256.HashData(png)));
    }

    /// <summary>Typed initials: letters, with dots, hyphens, apostrophes and spaces, at most 12 characters.</summary>
    public static (MarkStatus Status, CheckedMark? Mark) CheckTypedInitials(string? text)
    {
        var clean = string.Join(' ', (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (clean.Length == 0) return (MarkStatus.Empty, null);
        if (clean.Length > MaxInitialsLength || !clean.Any(char.IsLetter)
            || clean.Any(c => !(char.IsLetter(c) || c is '.' or '-' or '\'' or ' ')))
            return (MarkStatus.Invalid, null);
        return (MarkStatus.Ok, new CheckedMark(MarkMethod.Typed, null, clean, SHA256.HashData(Encoding.UTF8.GetBytes(clean))));
    }

    /// <summary>The initials a full name suggests: "Marie-Ève Tremblay" → "M.-È.T.".</summary>
    public static string InitialsOf(string? fullName)
    {
        var parts = (fullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new StringBuilder();
        foreach (var part in parts)
        {
            var pieces = part.Split('-', StringSplitOptions.RemoveEmptyEntries).Where(p => char.IsLetter(p[0])).ToList();
            if (pieces.Count == 0) continue;
            result.Append(string.Join("-", pieces.Select(p => char.ToUpperInvariant(p[0]) + ".")));
        }
        var initials = result.ToString();
        return initials.Length > MaxInitialsLength ? initials[..MaxInitialsLength] : initials;
    }

    /// <summary>Total points of the strokes and the larger side of the box around them; -1 when the JSON is not strokes.</summary>
    public static (int Points, double Span) Measure(string strokesJson)
    {
        if (strokesJson.Length > MaxStrokeJsonLength) return (-1, 0);
        try
        {
            using var json = JsonDocument.Parse(strokesJson);
            if (json.RootElement.ValueKind != JsonValueKind.Array) return (-1, 0);
            int count = 0;
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var stroke in json.RootElement.EnumerateArray())
            {
                if (stroke.ValueKind != JsonValueKind.Object || !stroke.TryGetProperty("points", out var points) || points.ValueKind != JsonValueKind.Array)
                    return (-1, 0);
                foreach (var point in points.EnumerateArray())
                {
                    if (!point.TryGetProperty("x", out var xs) || !point.TryGetProperty("y", out var ys)
                        || !xs.TryGetDouble(out var x) || !ys.TryGetDouble(out var y))
                        return (-1, 0);
                    count++;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                }
            }
            return count == 0 ? (0, 0) : (count, Math.Max(maxX - minX, maxY - minY));
        }
        catch (JsonException)
        {
            return (-1, 0);
        }
    }

    /// <summary>A PNG: its signature, an IHDR of sensible size, at most <see cref="MaxPngBytes"/>.</summary>
    public static bool IsPng(byte[] png)
    {
        if (png.Length < 33 || png.Length > MaxPngBytes) return false;
        if (!png.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return false;
        if (!png.AsSpan(12, 4).SequenceEqual("IHDR"u8)) return false;
        var width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        if (width is < 10 or > 4000 || height is < 10 or > 4000) return false;
        try
        {
            QuestPDF.Infrastructure.Image.FromBinaryData(png).Dispose();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
