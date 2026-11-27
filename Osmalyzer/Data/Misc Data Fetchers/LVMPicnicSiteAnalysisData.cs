using System.Text.Json;

namespace Osmalyzer;

[UsedImplicitly]
public class LVMPicnicSiteAnalysisData : AnalysisData
{
    public override string Name => "LVM Picnic Sites";

    public override string ReportWebLink => @"https://lvmgeo.lvm.lv/";

    protected override string DataFileIdentifier => "lvm-picnic-sites";

    public override bool NeedsPreparation => true;

    public string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".json");

    public List<LVMPicnicSiteData> PicnicSites = null!;

    protected override void Download()
    {
        // LVM's geoportal https://lvmgeo.lvm.lv (mammadaba.lv's map redirects there)
        // "LITEvLVMtourism" layer 15 = "Piknika vietas"
        WebsiteBrowsingHelper.DownloadPage( // HttpClient on Windows 10 can't complete a TLS handshake with lvmgeo.lvm.lv (Firefox can)
            @"https://lvmgeo.lvm.lv/proxy-service/ff3c80cd2ba34b30b536a62aa1641523/LITEvLVMtourism/MapServer/15/query?f=json&returnGeometry=true&where=1%3D1&outFields=*&outSR=4326",
            DataFileName
        );
    }

    protected override void DoPrepare()
    {
        string source = File.ReadAllText(DataFileName);

        // Due to headless browsing, it's wrapped in boilerplate HTML that we need to strip
        source = WebsiteBrowsingHelper.TryUnwrapJsonFromBoilerplateHtml(source);

        using (JsonDocument doc = JsonDocument.Parse(source))
        {
            JsonElement root = doc.RootElement;

            PicnicSites = new List<LVMPicnicSiteData>();

            foreach (JsonElement place in root.GetProperty("features").EnumerateArray())
            {
                JsonElement attributes = place.GetProperty("attributes");
                JsonElement geometry = place.GetProperty("geometry");

                string name = attributes.GetProperty("OBJECTNAME").GetString();

                double lat = geometry.GetProperty("y").GetDouble();
                double lon = geometry.GetProperty("x").GetDouble();

                PicnicSites.Add(
                    new LVMPicnicSiteData(
                        name,
                        new OsmCoord(lat, lon)
                    )
                );
            }
        }
    }
}