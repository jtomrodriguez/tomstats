using System.Text;

namespace C__programs;

public sealed record CsvDataset(string FilePath, IReadOnlyList<string> Headers, IReadOnlyList<string[]> Rows);

internal static class CsvReader
{
    public static CsvDataset Read(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"CSV file not found: {filePath}", filePath);
        }

        using var reader = new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var records = ParseRecords(reader.ReadToEnd());
        if (records.Count == 0 || records[0].All(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException($"CSV file has no header row: {filePath}");
        }

        var headers = records[0].Select((header, index) =>
        {
            var cleanHeader = header.Trim();
            return string.IsNullOrEmpty(cleanHeader) ? $"Column{index + 1}" : cleanHeader;
        }).ToArray();

        var rows = new List<string[]>();
        for (var i = 1; i < records.Count; i++)
        {
            var record = records[i];
            if (record.Count == 1 && string.IsNullOrWhiteSpace(record[0]))
            {
                continue;
            }

            if (record.Count != headers.Length)
            {
                throw new InvalidDataException(
                    $"CSV file '{filePath}' has {record.Count} fields on row {i + 1}; expected {headers.Length}.");
            }

            rows.Add(record.ToArray());
        }

        return new CsvDataset(Path.GetFullPath(filePath), headers, rows);
    }

    private static List<List<string>> ParseRecords(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var current = text[i];
            if (inQuotes)
            {
                if (current == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(current);
                }

                continue;
            }

            switch (current)
            {
                case '"':
                    if (field.Length != 0)
                    {
                        throw new InvalidDataException("A quoted CSV field must begin at the start of a field.");
                    }
                    inQuotes = true;
                    break;
                case ',':
                    record.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }
                    record = AddRecord(records, record, field);
                    break;
                case '\n':
                    record = AddRecord(records, record, field);
                    break;
                default:
                    field.Append(current);
                    break;
            }
        }

        if (inQuotes)
        {
            throw new InvalidDataException("CSV file ends inside a quoted field.");
        }

        if (field.Length > 0 || record.Count > 0 || (text.Length > 0 && text[^1] != '\n' && text[^1] != '\r'))
        {
            AddRecord(records, record, field);
        }

        return records;
    }

    private static List<string> AddRecord(List<List<string>> records, List<string> record, StringBuilder field)
    {
        record.Add(field.ToString());
        records.Add(record);
        field.Clear();
        return [];
    }
}
