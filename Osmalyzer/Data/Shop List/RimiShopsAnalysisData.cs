using Newtonsoft.Json.Linq;

namespace Osmalyzer;

[UsedImplicitly]
public class RimiShopsAnalysisData : ShopListAnalysisData
{
    public override string Name => "Rimi Shops";

    public override string ReportWebLink => @"https://www.rimi.lv/veikali";


    protected override string DataFileIdentifier => "shops-rimi";


    public string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".html");

    public override IEnumerable<ShopData> Shops => _shops;

    
    private List<ShopData> _shops = null!; // only null until prepared


    protected override void Download()
    {
        WebsiteDownloadHelper.Download(
            "https://www.rimi.lv/veikali", 
            DataFileName
        );
    }

    protected override void DoPrepare()
    {
        // APP.shops.list = [{"id":159426,"url":"https:\/\/www.rimi.lv\/veikali\/rimi-galerija-centrs","full_name":"Rimi Galerija centrs","business_name":"rimi galerija centrs","address_line_1":"audeju iela 16","keywords":null,"locality":"riga","icon":"https:\/\/rimibaltic-web-res.cloudinary.com\/image\/upload\/c_fit,f_auto,h_48,q_auto,w_48\/v1\/web-cms\/fd86ab20bf713e2cd42f2fbbe6a01a9459c20b4b.png","longitude":"24.11271384","latitude":"56.94801025","most_visited":1,"display":"\u201eRimi Galerija centrs\u201c, Aud\u0113ju iela 16, R\u012bga"},   
                
        string source = File.ReadAllText(DataFileName);

        // The list is a JSON array on one line, ending with "}];"
        Match listMatch = Regex.Match(
            source,
            @"APP\.shops\.list = (\[.*\]);"
        );

        if (!listMatch.Success)
            throw new Exception("Did not find the shop list on webpage");

        JArray list = JArray.Parse(listMatch.Groups[1].Value);

        if (list.Count == 0)
            throw new Exception("Did not match any items on webpage");

        _shops = new List<ShopData>();

        foreach (JToken item in list)
        {
            // {"id":159427,"url":"https:\/\/www.rimi.lv\/veikali\/rimi-dole","full_name":"Rimi Dole","business_name":"rimi dole","address_line_1":"maskavas iela 357","keywords":null,"locality":"riga","icon":"https:\/\/rimibaltic-web-res.cloudinary.com\/image\/upload\/c_fit,f_auto,h_48,q_auto,w_48\/v1\/web-cms\/fd86ab20bf713e2cd42f2fbbe6a01a9459c20b4b.png","longitude":"24.1909338","latitude":"56.90560051","most_visited":1,"display":"\u201eRimi Dole\u201c, Maskavas iela 357, R\u012bga"}

            string? display = item.Value<string>("display");
            //string name = item.Value<string>("full_name");
            double lat = double.Parse(item.Value<string>("latitude")!);
            double lon = double.Parse(item.Value<string>("longitude")!);

            _shops.Add(
                new ShopData(
                    "Rimi", 
                    !string.IsNullOrWhiteSpace(display) ? display : null, 
                    new OsmCoord(lat, lon)
                )
            );
        }
    }
}