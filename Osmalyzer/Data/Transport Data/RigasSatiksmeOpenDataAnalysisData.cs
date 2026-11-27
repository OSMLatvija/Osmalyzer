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


    private const string requestStopDescription = "Pietura pēc pieprasījuma / Request stop";


    protected override void CleanUpGtfsData()
    {
        // RS no longer marks request stops in stop_times.txt (all pickup and drop-off types are 0, seen 2026-11),
        // but in the stop's description instead, like:
        // 5186a,,"Nacionālā bibliotēka","Pietura pēc pieprasījuma / Request stop",56.94143,24.09441,...
        // This is the only description they use (as of 2026-11), others are empty

        // RS has both regular and request stops, so not seeing either means we parsed something wrong
        bool anyRegular = false;
        bool anyRequest = false;

        foreach (GTFSStop stop in Network.Stops.Stops)
        {
            switch (stop.Description)
            {
                case null:
                    anyRegular = true;
                    break;

                case requestStopDescription:
                    stop.CommonPickupType = GTFSPickupType.MustCoordinateWithDriverToArrangePickup;
                    stop.CommonDropOffType = GTFSDropoffType.MustCoordinateWithDriverToArrangePickup;
                    anyRequest = true;
                    break;

                default:
                    throw new NotImplementedException($"Unknown Rigas Satiksme stop description `{stop.Description}` for stop {stop.Id}.");
            }
        }

        if (!anyRegular)
            throw new Exception("No regular Rigas Satiksme stops found; the data format may have changed.");

        if (!anyRequest)
            throw new Exception("No Rigas Satiksme request stops found; the data format may have changed.");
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
