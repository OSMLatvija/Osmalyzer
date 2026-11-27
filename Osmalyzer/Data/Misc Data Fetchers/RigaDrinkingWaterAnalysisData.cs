using Newtonsoft.Json;

namespace Osmalyzer;

[UsedImplicitly]
public class RigaDrinkingWaterAnalysisData : AnalysisData, IUndatedAnalysisData
{
    public override string Name => "Riga Drinking Water";

    public override string ReportWebLink => @"https://experience.arcgis.com/experience/23c062bbe629471ea73b4b3b690f248b";

    public override bool NeedsPreparation => true;


    protected override string DataFileIdentifier => "riga-drinking-water";


    public List<DrinkingWater> DrinkingWaters { get; private set; } = null!; // only null before prepared


    protected override void Download()
    {
        // Rīgas ūdens' tap map is an ArcGIS Experience whose layer is a public feature service ("Brīvkrāni_skats")
        WebsiteDownloadHelper.Download(
            "https://services3.arcgis.com/zIYxGEC9r05gj2hc/arcgis/rest/services/Br%C4%ABvkr%C4%81ni_skats/FeatureServer/0/query?where=1%3D1&outFields=*&outSR=4326&f=geojson",
            Path.Combine(CacheBasePath, DataFileIdentifier + @".geojson")
        );
    }

    protected override void DoPrepare()
    {
        DrinkingWaters = new List<DrinkingWater>();

        string text = File.ReadAllText(Path.Combine(CacheBasePath, DataFileIdentifier + @".geojson"));

        // {"type":"Feature","id":3465,"geometry":{"type":"Point","coordinates":[24.081690171811,56.9214547721534]},
        //  "properties":{"OBJECTID":3465,"PLACEDESCRIPTION":"Indriķa iela (pretī Robežu ielai 1B, mobilitātes punkts \"Torņakalns\")","USAGESTATE":1,"USAGESTATE_DESC":"Pastāvīgs"}}

        dynamic content = JsonConvert.DeserializeObject<dynamic>(text)!;

        foreach (dynamic feature in content.features)
        {
            int usageState = feature.properties.USAGESTATE;

            DrinkingWater.InstallationType? type = UsageStateToType(usageState);
            if (type == null)
                continue; // not there (yet or anymore)

            string name = feature.properties.PLACEDESCRIPTION;
            double longitude = feature.geometry.coordinates[0];
            double latitude = feature.geometry.coordinates[1];

            DrinkingWaters.Add(new DrinkingWater(name, type.Value, new OsmCoord(latitude, longitude)));
        }

        if (DrinkingWaters.Count == 0) throw new Exception("No taps in the feature service's data");
    }

    [Pure]
    private static DrinkingWater.InstallationType? UsageStateToType(int usageState)
    {
        // The layer's domain: 1=Pastāvīgs; 2=Pagaidu; 3=Nedarbojas; 4=Rekonstrukcija; 5=Būvniecības stadija; 6=Demontēts; 0=Nav datu; -1=Nezināms
        return usageState switch
        {
            1  => DrinkingWater.InstallationType.Static, // permanent
            2  => DrinkingWater.InstallationType.Mobile, // temporary
            3  => DrinkingWater.InstallationType.Static, // not working, but installed
            4  => DrinkingWater.InstallationType.Static, // being reconstructed, but installed
            5  => null, // being built
            6  => null, // dismantled
            0  => DrinkingWater.InstallationType.Static, // no data
            -1 => DrinkingWater.InstallationType.Static, // unknown
            _  => throw new NotImplementedException("Unknown tap usage state " + usageState)
        };
    }
}
