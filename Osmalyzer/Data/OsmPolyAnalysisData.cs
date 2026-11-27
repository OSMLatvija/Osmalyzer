namespace Osmalyzer;

[UsedImplicitly]
public class OsmPolyAnalysisData : AnalysisData, IDatedAnalysisData
{
    public override string Name => "OSM Poly";

    public override string ReportWebLink => @"https://download.geofabrik.de/europe/latvia.html";

    public override bool NeedsPreparation => false;


    public bool DataDateHasDayGranularity => true;

    protected override string DataFileIdentifier => "osm-latvia-poly";


    public DateTime? RetrieveDataDate()
    {
        return OsmAnalysisData.ReadGeofabrikStateDate(OsmAnalysisData.GeofabrikBaseUrl + "/europe/latvia/updates/state.txt");
    }

    protected override void Download()
    {
        WebsiteDownloadHelper.Download(
            "https://download.geofabrik.de/europe/latvia.poly",
            Path.Combine(CacheBasePath, DataFileIdentifier + @".poly")
        );
    }

    protected override void DoPrepare()
    {
        throw new InvalidOperationException();
    }
}