namespace Osmalyzer;

[UsedImplicitly]
public class LatviaOsmAnalysisData : OsmAnalysisData
{
    protected override string DataFileIdentifier => "osm-latvia";

    protected override string CountryName => "Latvia";

    protected override string DownloadUrlSubpage => "europe/latvia/index.html";
    
    protected override string DownloadUrlFile => "europe/latvia/latvia-latest.osm.pbf";

    protected override string StateUrlFile => "europe/latvia/updates/state.txt";
}