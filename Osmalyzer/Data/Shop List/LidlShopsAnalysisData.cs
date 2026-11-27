using Newtonsoft.Json.Linq;

namespace Osmalyzer;

[UsedImplicitly]
public class LidlShopsAnalysisData : ShopListAnalysisData
{
    public override string Name => "Lidl Shops";

    public override string ReportWebLink => storeFinderUrl;

    public override bool NeedsPreparation => true;

    protected override string DataFileIdentifier => "shops-lidl";

    public override IEnumerable<ShopData> Shops => _shops;


    private List<ShopData> _shops = null!; // only null until prepared


    private const string storeFinderUrl = @"https://www.lidl.lv/s/lv-LV/veikala-mekletajs/";

    private string DataFolder => Path.Combine(CacheBasePath, DataFileIdentifier);


    protected override void Download()
    {
        // The store finder is a Nuxt site: each page's data is at "<page>_payload.json?_b=<build id>",
        // the build id changing with every deploy of the site

        string finderPage = WebsiteBrowsingHelper.Read(storeFinderUrl, true);

        Match buildMatch = Regex.Match(finderPage, @"_payload\.json\?_b=([^""&]+)");
        if (!buildMatch.Success)
            throw new Exception("Did not find the store finder's build id");

        string buildId = buildMatch.Groups[1].Value;

        // The finder lists the cities, linking to a city page with its stores or, for a city with one store, to that store's page

        JArray finderPayload = JArray.Parse(ReadPayload(storeFinderUrl));

        List<string> pageUrls = finderPayload
                                .OfType<JObject>()
                                .Where(o => o.ContainsKey("numberOfStores") && o.ContainsKey("url"))
                                .Select(o => @"https://www.lidl.lv" + finderPayload[o["url"]!.Value<int>()].Value<string>())
                                .ToList();

        if (pageUrls.Count == 0)
            throw new Exception("Did not find any cities in the store finder");

        // Files are numbered, so a shorter list would leave old ones behind
        if (Directory.Exists(DataFolder))
            Directory.Delete(DataFolder, true);

        Directory.CreateDirectory(DataFolder);

        for (int i = 0; i < pageUrls.Count; i++)
            File.WriteAllText(Path.Combine(DataFolder, (i + 1) + ".json"), ReadPayload(pageUrls[i]));

        return;


        string ReadPayload(string pageUrl)
        {
            string page = WebsiteBrowsingHelper.Read(pageUrl + "_payload.json?_b=" + buildId, true);

            // Due to headless browsing, it's wrapped in boilerplate HTML that we need to strip
            return WebsiteBrowsingHelper.TryUnwrapJsonFromBoilerplateHtml(page);
        }
    }

    protected override void DoPrepare()
    {
        _shops = new List<ShopData>();

        HashSet<string> seenStores = [ ];

        foreach (string file in Directory.GetFiles(DataFolder, "*.json"))
        {
            // A payload is one array where values are indices of other items in it, e.g.
            // {"objectNumber":229,"objectType":230,"storeName":231,"address":232,"status":239,...} with 229 = "LV00100", 230 = "STORE", 231 = "Rīga Anniņmuižas",
            // 232 = {"streetName":233,"streetNumber":234,"city":235,"zip":236,"state":198,"longitude":237,"latitude":238}
            JArray payload = JArray.Parse(File.ReadAllText(file));

            foreach (JObject store in payload.OfType<JObject>())
            {
                if (!store.ContainsKey("objectNumber") || !store.ContainsKey("objectType") || !store.ContainsKey("address"))
                    continue;

                string objectNumber = Item(store["objectNumber"]!).Value<string>()!;

                if (!seenStores.Add(objectNumber))
                    continue; // city pages also list nearby stores, so the same store comes up on several pages

                if (Item(store["objectType"]!).Value<string>() != "STORE")
                    continue;

                JToken address = Item(store["address"]!);

                string street = Item(address["streetName"]!).Value<string>()!;
                string number = Item(address["streetNumber"]!).Value<string>()!;
                string city = Item(address["city"]!).Value<string>()!;
                double lat = Item(address["latitude"]!).Value<double>();
                double lon = Item(address["longitude"]!).Value<double>();

                _shops.Add(
                    new ShopData(
                        "Lidl",
                        street + " " + number + ", " + city,
                        new OsmCoord(lat, lon)
                    )
                );
            }

            continue;


            JToken Item(JToken index) => payload[index.Value<int>()];
        }

        if (_shops.Count == 0)
            throw new Exception("Did not find any stores in the store finder's data");
    }
}
