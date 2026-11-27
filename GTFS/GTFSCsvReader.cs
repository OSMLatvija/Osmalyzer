using CsvHelper;

namespace Osmalyzer;

/// <summary>
/// Reads a GTFS feed file, which is comma-separated with a header row
/// </summary>
internal sealed class GTFSCsvReader : IDisposable
{
    public IReadOnlyList<string> Headers => _csv.Headers;

    public int FieldCount => _repairedFields?.Count ?? _csv.FieldCount;


    private readonly CsvReader _csv;

    private string? _malformedRawRecord;

    private List<string>? _repairedFields;


    [MustDisposeResource]
    public GTFSCsvReader(string dataFileName)
    {
        _csv = CsvReader.FromFile(
            dataFileName,
            new CsvReaderOptions
            {
                HasHeader = true,
                Separator = ',',
                TrimWhitespace = true, // some feeds pad values, like "210680, 11:00:00, 11:00:00, 11382"
                OnMalformedRecord = record => _malformedRawRecord = record.RawRecord
            }
        );

        _csv.ReadHeader();
    }


    public bool Read()
    {
        _malformedRawRecord = null;
        _repairedFields = null;

        if (!_csv.Read())
            return false;

        // Some feeds don't escape quotes inside quoted values, like `8972, 4752, "Kultūras centrs "Ulbrokas Pērle"", , 56.94`
        if (_malformedRawRecord != null)
            _repairedFields = SplitLeniently(_malformedRawRecord);

        return true;
    }

    [Pure]
    public string GetString(int index)
    {
        if (_repairedFields != null)
            return index < _repairedFields.Count ? _repairedFields[index] : "";

        return _csv.GetString(index);
    }

    /// <summary>
    /// Index of the column with the given header, or -1 if there is none
    /// </summary>
    [Pure]
    public int IndexOf(string column)
    {
        IReadOnlyList<string> headers = _csv.Headers;

        for (int i = 0; i < headers.Count; i++)
            if (headers[i] == column)
                return i;

        return -1;
    }

    public void Dispose()
    {
        _csv.Dispose();
    }


    /// <summary>
    /// Splits a record where a quoted value ends at the last quote before the next separator,
    /// so unescaped quotes inside it are kept as they are
    /// </summary>
    [Pure]
    private static List<string> SplitLeniently(string rawRecord)
    {
        string raw = rawRecord.TrimEnd('\r', '\n');

        List<string> fields = [ ];

        int i = 0;

        while (true)
        {
            while (i < raw.Length && char.IsWhiteSpace(raw[i]))
                i++;

            if (i < raw.Length && raw[i] == '"')
            {
                int close = -1;
                int next = raw.Length;

                for (int j = i + 1; j < raw.Length; j++)
                {
                    if (raw[j] != '"')
                        continue;

                    int k = j + 1;
                    while (k < raw.Length && char.IsWhiteSpace(raw[k]))
                        k++;

                    if (k == raw.Length || raw[k] == ',')
                    {
                        close = j;
                        next = k;
                        break;
                    }
                }

                if (close == -1) // no closing quote, take the rest
                {
                    fields.Add(raw.Substring(i + 1));
                    break;
                }

                fields.Add(raw.Substring(i + 1, close - i - 1).Replace("\"\"", "\""));
                i = next;
            }
            else
            {
                int comma = raw.IndexOf(',', i);
                int end = comma == -1 ? raw.Length : comma;

                fields.Add(raw.Substring(i, end - i).Trim());
                i = end;
            }

            if (i < raw.Length && raw[i] == ',')
                i++; // another field follows, even if empty
            else
                break;
        }

        return fields;
    }
}
