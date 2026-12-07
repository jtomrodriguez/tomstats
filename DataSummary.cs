using System.Globalization;
using System.Text;

namespace C__programs;

internal static class DataSummary
{
    public static string Create(IReadOnlyList<CsvDataset> datasets)
    {
        if (datasets.Count == 0)
        {
            return "No CSV files were provided.";
        }

        var summary = new StringBuilder();
        foreach (var dataset in datasets)
        {
            summary.AppendLine($"File: {Path.GetFileName(dataset.FilePath)}");
            summary.AppendLine($"Rows: {dataset.Rows.Count}; columns: {dataset.Headers.Count}");
            summary.AppendLine("Column summaries:");

            for (var columnIndex = 0; columnIndex < dataset.Headers.Count; columnIndex++)
            {
                var values = dataset.Rows.Select(row => row[columnIndex])
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .ToList();
                var numericValues = values
                    .Select(value => double.TryParse(
                        value,
                        NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture,
                        out var number) && double.IsFinite(number) ? (double?)number : null)
                    .Where(number => number.HasValue)
                    .Select(number => number!.Value)
                    .ToArray();

                summary.Append($"- {dataset.Headers[columnIndex]}: {values.Count} non-empty");
                if (numericValues.Length > 0 && numericValues.Length == values.Count)
                {
                    AppendNumericStatistics(summary, numericValues);
                }
                else if (values.Count > 0)
                {
                    var common = values
                        .GroupBy(value => value, StringComparer.Ordinal)
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key, StringComparer.Ordinal)
                        .Take(5)
                        .Select(group => $"{Quote(group.Key)} ({group.Count()})");
                    summary.Append($"; most common: {string.Join(", ", common)}");
                    if (numericValues.Length > 0)
                    {
                        summary.Append($"; {numericValues.Length} values parse as numbers");
                    }
                }
                summary.AppendLine();
            }

            summary.AppendLine("Sample rows (up to 3):");
            summary.AppendLine(string.Join(" | ", dataset.Headers.Select(Quote)));
            foreach (var row in dataset.Rows.Take(3))
            {
                summary.AppendLine(string.Join(" | ", row.Select(Quote)));
            }
            summary.AppendLine();
        }

        const int maxCharacters = 30_000;
        if (summary.Length > maxCharacters)
        {
            summary.Length = maxCharacters;
            summary.AppendLine();
            summary.Append("[Summary truncated to fit the local model prompt.]");
        }

        return summary.ToString();
    }

    private static void AppendNumericStatistics(StringBuilder summary, double[] values)
    {
        Array.Sort(values);
        var mean = values.Average();
        var variance = values.Average(value => Math.Pow(value - mean, 2));
        var median = values.Length % 2 == 0
            ? (values[values.Length / 2 - 1] + values[values.Length / 2]) / 2
            : values[values.Length / 2];
        summary.Append(
            $"; numeric count {values.Length}, min {Format(values[0])}, max {Format(values[^1])}, " +
            $"mean {Format(mean)}, median {Format(median)}, population SD {Format(Math.Sqrt(variance))}");
    }

    private static string Format(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

    private static string Quote(string value)
    {
        var cleaned = value.Replace("\r", " ").Replace("\n", " ");
        return $"\"{cleaned.Replace("\"", "\"\"")}\"";
    }
}
