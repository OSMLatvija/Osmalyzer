using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Osmalyzer;

[UsedImplicitly]
public class LvcRoadsAnalysisData : AnalysisData, IDatedAnalysisData
{
    public override string Name => "LVC Roads";

    public override string ReportWebLink => @"https://www.transportdata.gov.lv/lv"; // the dataset's own page has no stable URL

    public override bool NeedsPreparation => true;


    public bool DataDateHasDayGranularity => true;

    protected override string DataFileIdentifier => "lvc-roads";


    /// <summary> The state roads currently in the register </summary>
    public List<LvcRoad> Roads { get; private set; } = null!; // only null before prepared


    /// <summary> LVC's "Valsts autoceļu klasifikācija" dataset on the national transport access point </summary>
    private const string datasetCardId = "e246031a-b4f1-4faa-8772-f4c7e8467ea1";

    private const string metadataUrl = @"https://www.transportdata.gov.lv/lv/api/v1/metadata/data/" + datasetCardId;

    private string DataFileName => Path.Combine(CacheBasePath, DataFileIdentifier + @".geojson");


    public DateTime? RetrieveDataDate()
    {
        // e.g. "field_update_datetime":"2026-08-28T13:56:09"
        string updated = ReadMetadata().Value<string>("field_update_datetime")!;

        return DateTime.Parse(updated, CultureInfo.InvariantCulture);
    }

    protected override void Download()
    {
        // The file's URL changes with each update (it has the year and month in it), so it comes from the metadata
        string fileUrl = ReadMetadata()["field_download_url"]![0]!["field_file"]![0]!.Value<string>("url")!;

        WebsiteDownloadHelper.Download(fileUrl, DataFileName);
    }

    protected override void DoPrepare()
    {
        // {"type":"FeatureCollection","features":[{"type":"Feature","id":1,"geometry":{...},
        //   "properties":{"OBJECTID":1,"routeid":"A1","fromdate":"2020-01-01","todate":"None","ac_type":"A","ac_name":"Rīga (Baltezers) - Igaunijas robeža (Ainaži)","Shape_Length":99351.21}}, ...]}
        // Roads no longer in the register have a "todate"

        using StreamReader reader = new StreamReader(DataFileName);
        using JsonTextReader jsonReader = new JsonTextReader(reader);

        FeatureCollection collection = new JsonSerializer().Deserialize<FeatureCollection>(jsonReader)!; // reads only the properties, skipping the geometry

        Roads = [ ];

        foreach (Feature feature in collection.Features)
        {
            FeatureProperties properties = feature.Properties;

            if (properties.ToDate != "None")
                continue; // no longer in the register

            if (properties.RouteId == null || !Regex.IsMatch(properties.RouteId, @"^[AVP][1-9][0-9]{0,3}$"))
                continue; // a few pieces have ids like "A1_" or "V2B1", which aren't road codes

            Roads.Add(new LvcRoad(properties.RouteId, properties.Name));
        }

        if (Roads.Count == 0)
            throw new Exception("Did not find any current roads in the data");
    }


    private static JObject ReadMetadata()
    {
        return JObject.Parse(WebsiteDownloadHelper.Read(metadataUrl, true));
    }


    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private class FeatureCollection
    {
        [JsonProperty("features")] public List<Feature> Features { get; set; } = null!;
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private class Feature
    {
        [JsonProperty("properties")] public FeatureProperties Properties { get; set; } = null!;
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private class FeatureProperties
    {
        [JsonProperty("routeid")] public string? RouteId { get; set; }
        [JsonProperty("todate")] public string? ToDate { get; set; }
        [JsonProperty("ac_name")] public string? Name { get; set; }
    }
}
