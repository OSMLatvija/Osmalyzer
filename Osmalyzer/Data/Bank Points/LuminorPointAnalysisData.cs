using Newtonsoft.Json.Linq;

namespace Osmalyzer;

[UsedImplicitly]
public class LuminorPointAnalysisData : BankPointAnalysisData
{
    public override string Name => "Luminor Points";

    public override string ReportWebLink => @"https://www.luminor.lv/lv/musu-tikls";

    public override bool NeedsPreparation => true;


    protected override string DataFileIdentifier => "luminor-points";
    public string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".json");


    protected override void Download()
    {
        WebsiteDownloadHelper.Download(
            "https://www.luminor.lv/lv/musu-tikls", 
            DataFileName
        );
        // WebsiteBrowsingHelper.DownloadPage(
        //     "https://www.luminor.lv/lv/musu-tikls", 
        //     Path.Combine(CacheBasePath, DataFileIdentifier + @".html"),
        //     true,
        //     null,
        //     new WaitForElementOfClass("contact-map") // loads JS garbage first that loads the rest of the page
        // );
    }

    protected override void DoPrepare()
    {
        string data = File.ReadAllText(DataFileName);

        Points = new List<BankPoint>();
        
        // The points are in the page's Drupal settings JSON: jQuery.extend(Drupal.settings, {...});
        Match settingsMatch = Regex.Match(data, @"jQuery\.extend\(Drupal\.settings, (\{.+?\})\);\s*//--><!\]\]>", RegexOptions.Singleline);

        if (!settingsMatch.Success)
            throw new Exception("Did not find the Drupal settings on webpage");

        JObject settings = JObject.Parse(settingsMatch.Groups[1].Value);

        // "map_objects":{"13488":{"title":"TC B\u0112RNU PASAULE","geolocation":{"lat":"56.95712","lng":"24.133350000000064"},"address":"Mat\u012bsa iela 25","pin_icon":"cash-in-out","object_types":[71],"town":{"county":169,"town":159}}, ...}
        JObject? mapObjects = settings.SelectToken("$..map_objects") as JObject;

        if (mapObjects == null || mapObjects.Count == 0)
            throw new Exception("Did not find items on webpage");

        foreach (JProperty mapObject in mapObjects.Properties())
        {
            JToken item = mapObject.Value;

            BankPointType type = RawTypeToPointType(
                item.Value<string>("pin_icon")!,
                out bool? deposit
            );

            OsmCoord coord = new OsmCoord(
                double.Parse(item["geolocation"]!.Value<string>("lat")!),
                double.Parse(item["geolocation"]!.Value<string>("lng")!)
            );

            string name = item.Value<string>("title")!;

            string address = item.Value<string>("address")!;

            BankPoint point = type switch
            {
                BankPointType.Branch => new BankBranchPoint("Luminor", name, address, coord),
                BankPointType.Atm    => new BankAtmPoint("Luminor", name, address, coord, deposit),

                _ => throw new ArgumentOutOfRangeException()
            };
            
            Points.Add(point);
        }
    }
    
    
    [Pure]
    private static BankPointType RawTypeToPointType(string rawType, out bool? deposit)
    {
        switch (rawType)
        {
            case "branch":
            case "consultation":
            case "partner":
                deposit = null;
                return BankPointType.Branch;
            
            case "cash-in-out":
                deposit = true;
                return BankPointType.Atm;
            
            case "cash-out":
                deposit = false;
                return BankPointType.Atm;
            
            default:
                throw new NotImplementedException();
        }
    }

    
    private enum BankPointType
    {
        Atm,
        Branch
    }
}