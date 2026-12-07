using System.Globalization;
using System.Text;

namespace C__programs;

internal static class PdfReportWriter
{
    private const int LinesPerPage = 58;

    public static void Write(string outputPath, ReportContent report)
    {
        var lines = BuildLines(report)
            .SelectMany(Wrap)
            .ToList();
        var pages = lines.Chunk(LinesPerPage).Select(page => page.ToArray()).ToArray();
        if (pages.Length == 0)
        {
            pages = [[]];
        }

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"
        };
        var pageObjectIds = new List<int>();
        foreach (var pageLines in pages)
        {
            var pageObjectId = objects.Count + 1;
            var streamObjectId = pageObjectId + 1;
            pageObjectIds.Add(pageObjectId);
            objects.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] " +
                $"/Resources << /Font << /F1 3 0 R >> >> /Contents {streamObjectId} 0 R >>");
            objects.Add(CreateContentStream(pageLines));
        }

        objects[1] =
            $"<< /Type /Pages /Kids [{string.Join(" ", pageObjectIds.Select(id => $"{id} 0 R"))}] " +
            $"/Count {pageObjectIds.Count} >>";

        var fullPath = Path.GetFullPath(outputPath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var output = new MemoryStream();
        WriteAscii(output, "%PDF-1.4\n");
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            WriteAscii(output, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefOffset = output.Position;
        WriteAscii(output, $"xref\n0 {objects.Count + 1}\n");
        WriteAscii(output, "0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
        {
            WriteAscii(output, $"{offset.ToString("D10", CultureInfo.InvariantCulture)} 00000 n \n");
        }
        WriteAscii(output,
            $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
        File.WriteAllBytes(fullPath, output.ToArray());
    }

    private static IEnumerable<string> BuildLines(ReportContent report)
    {
        yield return "CSV QUESTION ANALYSIS";
        yield return $"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}";
        yield return "";
        yield return "QUESTION";
        yield return report.Question;
        yield return "";
        yield return "SOURCE FILES";
        if (report.CsvPaths.Count == 0)
        {
            yield return "No CSV files provided.";
        }
        else
        {
            foreach (var path in report.CsvPaths)
            {
                yield return Path.GetFileName(path);
            }
        }

        yield return "";
        yield return "DATA SUMMARIES";
        foreach (var line in report.GeneralStatistics.Split('\n'))
        {
            yield return line.TrimEnd('\r');
        }

        if (!string.IsNullOrWhiteSpace(report.CustomStatistics))
        {
            yield return "";
            yield return "CUSTOM STATISTICS";
            foreach (var line in report.CustomStatistics.Split('\n'))
            {
                yield return line.TrimEnd('\r');
            }
        }

        yield return "";
        yield return "LOCAL MODEL ANSWER";
        foreach (var line in report.Answer.Split('\n'))
        {
            yield return line.TrimEnd('\r');
        }
    }

    private static IEnumerable<string> Wrap(string line)
    {
        var normalized = ToPdfText(line);
        if (normalized.Length == 0)
        {
            yield return "";
            yield break;
        }

        const int maxLineLength = 92;
        while (normalized.Length > maxLineLength)
        {
            var breakAt = normalized.LastIndexOf(' ', maxLineLength);
            if (breakAt <= 0)
            {
                breakAt = maxLineLength;
            }

            yield return normalized[..breakAt];
            normalized = normalized[breakAt..].TrimStart();
        }

        yield return normalized;
    }

    private static string ToPdfText(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            result.Append(character is >= ' ' and <= '~' ? character : '?');
        }

        return result.ToString();
    }

    private static string CreateContentStream(string[] lines)
    {
        var content = new StringBuilder("BT\n/F1 10 Tf\n50 750 Td\n12 TL\n");
        foreach (var line in lines)
        {
            content.Append('(')
                .Append(line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)"))
                .Append(") Tj\nT*\n");
        }
        content.Append("ET");

        var stream = content.ToString();
        var length = Encoding.ASCII.GetByteCount(stream);
        return $"<< /Length {length} >>\nstream\n{stream}\nendstream";
    }

    private static void WriteAscii(Stream output, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        output.Write(bytes, 0, bytes.Length);
    }
}
