using System.Globalization;
using System.Text;

namespace C__programs;

public static class CustomStatistics
{
    public static string Analyze(string question, IReadOnlyList<CsvDataset> datasets)
    {
        var result = new StringBuilder();
        result.AppendLine("Authoritative custom calculations:");
        result.AppendLine(
            "Mean and median are computed from the valid numeric values in each column. " +
            "Standard deviation is the population standard deviation (variance divided by N).");

        var numericColumnsFound = false;
        foreach (var dataset in datasets)
        {
            for (var columnIndex = 0; columnIndex < dataset.Headers.Count; columnIndex++)
            {
                var values = dataset.Rows
                    .Select(row => row[columnIndex])
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .ToArray();
                var numericValues = values
                    .Select(value => double.TryParse(
                        value,
                        NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture,
                        out var number) && double.IsFinite(number) ? (double?)number : null)
                    .Where(number => number.HasValue)
                    .Select(number => number!.Value)
                    .Order()
                    .ToArray();

                if (numericValues.Length == 0)
                {
                    continue;
                }

                numericColumnsFound = true;
                var mean = 0d;
                var sumSquaredDifferences = 0d;
                for (var i = 0; i < numericValues.Length; i++)
                {
                    var value = numericValues[i];
                    var delta = value - mean;
                    mean += delta / (i + 1);
                    sumSquaredDifferences += delta * (value - mean);
                }

                var median = numericValues.Length % 2 == 0
                    ? numericValues[numericValues.Length / 2 - 1] / 2
                      + numericValues[numericValues.Length / 2] / 2
                    : numericValues[numericValues.Length / 2];
                var populationStandardDeviation =
                    Math.Sqrt(sumSquaredDifferences / numericValues.Length);
                var excludedCount = values.Length - numericValues.Length;

                result.AppendLine(
                    $"File: {Path.GetFileName(dataset.FilePath)}; column: {dataset.Headers[columnIndex]}");
                result.AppendLine($"  Numeric count: {numericValues.Length}");
                if (excludedCount > 0)
                {
                    result.AppendLine($"  Non-numeric non-empty values excluded: {excludedCount}");
                }
                result.AppendLine($"  Mean: {Format(mean)}");
                result.AppendLine($"  Median: {Format(median)}");
                result.AppendLine(
                    $"  Population standard deviation: {Format(populationStandardDeviation)}");
            }
        }

        if (!numericColumnsFound)
        {
            result.AppendLine("No numeric CSV values were available to calculate these statistics.");
        }

        return result.ToString().TrimEnd();
    }

    private static string Format(double value) => value.ToString("G", CultureInfo.InvariantCulture);
}
