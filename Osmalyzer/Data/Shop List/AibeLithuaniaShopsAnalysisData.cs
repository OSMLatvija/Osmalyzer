using Newtonsoft.Json.Linq;

namespace Osmalyzer;

[UsedImplicitly]
public class AibeLithuaniaShopsAnalysisData : ShopListAnalysisData
{
    public override string Name => "Aibė (Lithuania) Shops";

    public override string ReportWebLink => @"https://aibe.lt/parduotuves/";


    protected override string DataFileIdentifier => "shops-aibe-lithuania";


    public string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".html");

    public override IEnumerable<ShopData> Shops => _shops;

    
    private List<ShopData> _shops = null!; // only null until prepared


    protected override void Download()
    {
        WebsiteDownloadHelper.Download(
            "https://aibe.lt/parduotuves/", 
            DataFileName
        );
    }

    protected override void DoPrepare()
    {
        string source = File.ReadAllText(DataFileName);
        
        // Each shop is a JSON array starting with its coordinates, and fields get added at the end over time:
        // [55.510023,25.5851706,"Taikos g. 2, Utena, Utenos r. sav., Lietuva","P-0155","08:00","22:00","08:00","22:00","08:00","22:00","Utenos apskritis","utenos-apskritis","shop","false","false","0","Parduotuv\u0117 AIB\u0116","","","utenos-apskritis","","","","","","","utena",null,""]
        MatchCollection matches = Regex.Matches(
            source,
            @"\[-?[\d\.]+,-?[\d\.]+,""(?:[^""\\]|\\.)*""(?:,(?:""(?:[^""\\]|\\.)*""|null|true|false|-?[\d\.]+))*\]"
        );

        if (matches.Count == 0)
            throw new Exception("Did not match any items on webpage");

        _shops = new List<ShopData>();

        foreach (Match match in matches)
        {
            JArray row = JArray.Parse(match.Value);

            double lat = row[0].Value<double>();

            double lon = row[1].Value<double>();

            string address = row[2].Value<string>()!.Trim();

            string? company = row[3].Value<string>()!.Trim();
            if (company == "")
            {
                company = null;
            }
            else
            {
                company = Regex.Replace(company, @"V-\d+,\s*", ""); // prefix for something unknown "V-960, Falko-2 SIA"
                if (company.ToLower().Contains("aibe")) company = null; // i.e. self - "Aibe pārtika SIA";
            }

            ShopType shopType = ShopTypeFromRaw(row[12].Value<string>()!.Trim());

            if (shopType is ShopType.Shop or ShopType.Partner) // todo: gas and bar? these have different tagging in osm
            {
                _shops.Add(
                    new ShopData(
                        "Aibė",
                        (company != null ? company + ", " : "") + address,
                        new OsmCoord(lat, lon)
                    )
                );
            }
        }
    }

    
    private ShopType ShopTypeFromRaw(string rawType)
    {
        return rawType switch
        {
            "shop"    => ShopType.Shop,
            "Veikals" => ShopType.Shop, // looks like a manual input error
            "partner" => ShopType.Partner,
            "bar"     => ShopType.Bar,
            "gas"     => ShopType.Gas,

            _ => throw new ArgumentOutOfRangeException(nameof(rawType), rawType, null)
        };
    }

    
    private enum ShopType
    {
        Shop,
        Partner,
        Bar,
        Gas
    }
}