using System.Globalization;
using CsvHelper;

namespace Osmalyzer;

[UsedImplicitly]
public class CulturalCenterAnalysisData : AnalysisData, IUndatedAnalysisData
{
    public override string Name => "Cultural Centers";

    public override string ReportWebLink => @"https://data.gov.lv/dati/lv/dataset/kulturas-centru-statistika/resource/f08a670c-dfab-44db-9ac7-fc3303182af3";

    public override bool NeedsPreparation => true;


    protected override string DataFileIdentifier => "cultural-centers";


    public List<CulturalCenterData> CulturalCenters { get; private set; } = null!; // only null before prepared


    protected override void Download()
    {
        // CKAN's datastore CSV dump of the resource, a fixed URL by its id
        WebsiteDownloadHelper.Download(
            "https://data.gov.lv/dati/lv/datastore/dump/f08a670c-dfab-44db-9ac7-fc3303182af3?bom=True",
            Path.Combine(CacheBasePath, DataFileIdentifier + @".csv")
        );
    }

    protected override void DoPrepare()
    {
        CulturalCenters = [];

        string dataFileName = Path.Combine(CacheBasePath, DataFileIdentifier + @".csv");

        if (!File.Exists(dataFileName))
            throw new Exception("Expected cultural center data file not found: " + dataFileName);

        using StreamReader reader = new StreamReader(dataFileName, Encoding.UTF8);
        using CsvReader csv = CsvReader.Create(
            reader,
            new CsvReaderOptions
            {
                HasHeader = true,
                Separator = ',',
                TrimWhitespace = false
            }
        );

        csv.ReadHeader();

        if (csv.Headers.Count == 0)
            throw new Exception("No records found in cultural center CSV.");

        // Validate header
        // Fields: _id,Objekta nosaukums,ISIL kods,Adrese,LAT,LON,LKS-92 X,LKS-92 Y,
        //         Vadītājs/ direktors,Juridiskais statuss,Dibināšanas gads,Sākums,Misija,
        //         Darbība,Bezmaksas Wi-Fi,...,Darbojās 2022.gadā,...
        IReadOnlyList<string> header = csv.Headers;

        if (header.Count < 6 ||
            header[0] != "_id" ||
            header[1] != "Objekta nosaukums" ||
            header[3] != "Adrese" ||
            header[4] != "LAT" ||
            header[5] != "LON")
            throw new Exception(
                "Unexpected CSV header - cultural center data format may have changed. " +
                "First fields: " + string.Join(", ", header.Take(6).Select(h => "`" + h + "`"))
            );

        while (csv.Read())
        {
            if (csv.FieldCount < 6)
                continue;

            string name = csv.GetString(1).Trim();

            name = name.Replace("  ", " ");
            name = name.Replace('“', '"').Replace('”', '"');

            if (string.IsNullOrEmpty(name))
                continue;

            string address = csv.GetString(3).Trim();

            if (!double.TryParse(csv.GetString(4), NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) ||
                !double.TryParse(csv.GetString(5), NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) ||
                lat == 0 || lon == 0)
                throw new Exception("Cultural center `" + name + "` has no valid coordinates on row " + csv.RowNumber + ".");

            OsmCoord coord = new OsmCoord(lat, lon);

            CulturalCenters.Add(new CulturalCenterData(name, address, coord));
        }

        if (CulturalCenters.Count == 0)
            throw new Exception("Failed to parse any cultural centers from data.");
    }
}
