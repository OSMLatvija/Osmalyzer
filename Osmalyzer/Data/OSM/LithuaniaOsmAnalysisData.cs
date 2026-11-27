namespace Osmalyzer;

[UsedImplicitly]
public class LithuaniaOsmAnalysisData : OsmAnalysisData
{
    protected override string DataFileIdentifier => "osm-lithuania";

    protected override string CountryName => "Lithuania";

    protected override string DownloadUrlSubpage => "europe/lithuania/index.html";
    
    protected override string DownloadUrlFile => "europe/lithuania/lithuania-latest.osm.pbf";

    protected override string StateUrlFile => "europe/lithuania/updates/state.txt";
}