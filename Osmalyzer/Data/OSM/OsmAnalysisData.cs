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


    public DateTime? RetrieveDataDate()
    {
        string result = WebsiteDownloadHelper.Read(GeofabrikBaseUrl + "/" + DownloadUrlSubpage, true);
                
        Match match = Regex.Match(result, @"contains all OSM data up to <time[^>]*datetime=""([^""]+)""");
        if (!match.Success)
            throw new Exception("Could not find data date in Geofabrik download page for " + GeofabrikBaseUrl + "/" + DownloadUrlSubpage);
        
        string newestDateString = match.Groups[1].ToString(); // will be something like "2026-11-26T21:21:01+00:00"
            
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