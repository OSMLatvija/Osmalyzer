using System.Globalization;

namespace Osmalyzer;

[UsedImplicitly]
public abstract class OsmAnalysisData : AnalysisData, IDatedAnalysisData
{
    public const string GeofabrikBaseUrl = "https://download.geofabrik.de";
    
    
    public override string Name => "OSM (" + CountryName + ")";

    public override string ReportWebLink => GeofabrikBaseUrl + "/" + DownloadUrlSubpage;

    public override bool NeedsPreparation => true;


    public bool DataDateHasDayGranularity => true;


    public OsmData MasterData { get; private set; } = null!; // only null during initialization


    protected abstract string CountryName { get; }

    protected abstract string DownloadUrlSubpage { get; }
    
    protected abstract string DownloadUrlFile { get; }

    /// <summary> The extract's replication state file, which has the time of its data </summary>
    protected abstract string StateUrlFile { get; }


    public DateTime? RetrieveDataDate()
    {
        return ReadGeofabrikStateDate(GeofabrikBaseUrl + "/" + StateUrlFile);
    }

    /// <summary> Reads the data time from a Geofabrik extract's replication state file </summary>
    public static DateTime ReadGeofabrikStateDate(string stateFileUrl)
    {
        string result = WebsiteDownloadHelper.Read(stateFileUrl, true);

        // e.g. "timestamp=2026-11-26T21\:21\:01Z", with the colons escaped
        Match match = Regex.Match(result, @"^timestamp=(.+)$", RegexOptions.Multiline);
        if (!match.Success)
            throw new Exception("Could not find data date in Geofabrik state file " + stateFileUrl);

        string newestDateString = match.Groups[1].Value.Trim().Replace(@"\:", ":");

        return DateTime.Parse(newestDateString, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }

    protected override void Download()
    {
        WebsiteDownloadHelper.Download(
            GeofabrikBaseUrl + "/" + DownloadUrlFile, 
            Path.Combine(CacheBasePath, DataFileIdentifier + @".osm.pbf")
        );
    }

    protected override void DoPrepare()
    {
        MasterData = new OsmData(Path.Combine(CacheBasePath, DataFileIdentifier + @".osm.pbf"));
    }
}