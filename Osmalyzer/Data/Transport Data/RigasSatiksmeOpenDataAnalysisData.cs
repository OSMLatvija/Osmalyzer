using System.Text.Json;

namespace Osmalyzer;

/// <summary>
/// The data published in the open portal, once a month
/// </summary>
[UsedImplicitly]
public class RigasSatiksmeOpenDataAnalysisData : GTFSAnalysisData
{
    public override string Name => "Rigas Satiksme";

    public override string ReportWebLink => @"https://data.gov.lv/dati/dataset/marsrutu-saraksti-rigas-satiksme-sabiedriskajam-transportam";


    public override bool DataDateHasDayGranularity => true; // from the file's last modified header

    protected override string DataFileIdentifier => "rigas-satiksme-opendata";


    protected override string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".zip");

    public override string ExtractionFolder => "RS";

    protected override string DataURL => _dataUrl ??= FindNewestDataUrl();


    private string? _dataUrl;


    protected override void CleanUpGtfsData()
    {
        // We don't have any known global issues
    }


    /// <summary> Find the newest monthly GTFS zip in the open data portal dataset </summary>
    [MustUseReturnValue]
    private static string FindNewestDataUrl()
    {
        // Each month is a new resource with its own id, so there is no fixed URL for the latest
        string source = WebsiteDownloadHelper.Read(
            @"https://data.gov.lv/dati/api/3/action/package_show?id=marsrutu-saraksti-rigas-satiksme-sabiedriskajam-transportam",
            false
        );

        using JsonDocument doc = JsonDocument.Parse(source);

        string? newestUrl = null;
        string? newestCreated = null;

        foreach (JsonElement resource in doc.RootElement.GetProperty("result").GetProperty("resources").EnumerateArray())
        {
            string url = resource.GetProperty("url").GetString()!;

            if (!url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                continue;

            // ISO timestamps, so they sort as strings
            string created = resource.GetProperty("created").GetString()!;

            if (newestCreated == null || string.CompareOrdinal(created, newestCreated) > 0)
            {
                newestCreated = created;
                newestUrl = url;
            }
        }

        if (newestUrl == null)
            throw new Exception("Could not find any GTFS zip resource in the Rigas Satiksme open data dataset.");

        return newestUrl;
    }
}
