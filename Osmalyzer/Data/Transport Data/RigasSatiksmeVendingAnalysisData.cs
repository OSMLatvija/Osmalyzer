using SharpKml.Dom;
using SharpKml.Engine;

namespace Osmalyzer;

[UsedImplicitly]
public class RigasSatiksmeVendingAnalysisData : AnalysisData, IUndatedAnalysisData
{
    public override string Name => "Rīgas Satiksme ticket vending machines";

    public override string ReportWebLink => @"https://www.rigassatiksme.lv/lv/biletes/bilesu-tirdzniecibas-vietas/tirdzniecibas-vietas/";

    public override bool NeedsPreparation => true;


    protected override string DataFileIdentifier => "riga-satiksme-ticket-vending";


    public List<TicketVendingMachine> VendingMachines { get; private set; } = null!; // only null before prepared


    protected override void Download()
    {
        const string mapId = "zyg34wpl1-Bk.kKd944OiyVNA";
        // stable, so not retrieving from the RS page, which is geoblocked for the GitHub runner and embeds the map in a way that changes

        string kmlUrl = $@"https://www.google.com/maps/d/kml?mid={mapId}&forcekml=1";
        // forcekml to be readable xml kml and not "encoded" kmd
        // https://www.google.com/maps/d/kml?mid=1fHZLaJ1t5cPs9PbaUotV_-IlwVs&forcekml=1

        try
        {
            WebsiteDownloadHelper.Download(
                kmlUrl,
                Path.Combine(CacheBasePath, DataFileIdentifier + @".kml")
            );
        }
        catch (Exception e)
        {
            throw new Exception("Failed to read Google Maps kml page (" + kmlUrl + ")", e);
        }
    }

    protected override void DoPrepare()
    {
        VendingMachines = new List<TicketVendingMachine>();

        using FileStream fileStream = File.OpenRead(Path.Combine(CacheBasePath, DataFileIdentifier + @".kml"));
            
        KmlFile kmlFile = KmlFile.Load(fileStream);

        IEnumerable<Placemark> placemarks = kmlFile.Root.Flatten().OfType<Placemark>();
            
        foreach (Placemark placemark in placemarks)
        {
            if (placemark.Geometry is Point point)
            {
                if (placemark.Name != "Biļešu automāts")
                    continue; // map includes all the shops that sell tickets, not just vending machines
                
                (string? address, string? location) = ExtractLocation(placemark.Description?.Text);
                
                VendingMachines.Add(
                    new TicketVendingMachine(
                        new OsmCoord(point.Coordinate.Latitude, point.Coordinate.Longitude),
                        location,
                        address
                    )
                );
            }
        }
    }

    
    [Pure]
    private static (string? address, string? location) ExtractLocation(string? value)
    {
        if (value == null)
            return (null, null);
        
        // 13. janvāra iela, Rīga     Biļešu automāts atrodas Prāgas-Vaļņu ielas tunelī, Vecrīgas pusē

        Match match = Regex.Match(value, @"(?<addr>.+?)\s+Biļešu automāts atrodas (?<loc>.+)");
        
        // Valdeķu iela 56, Rīga. <br>Biļešu automāts atrodas veikalā "Mego"
        
        if (!match.Success)
            match = Regex.Match(value, @"(?<addr>.+?)\s?<br>\s?Biļešu automāts atrodas (?<loc>.+)");

        // Biļešu automāts atrodas netālu no slimnīcas “Gaiļezers” galvenās ieejas, pie lauksaimnieku tirgus vietām <br>Hipokrāta iela 2
        
        if (!match.Success)
            match = Regex.Match(value, @"Biļešu automāts atrodas (?<loc>.+?)\s?<br>(?<addr>.+)");
        
        // Nometņu iela 64 automāts atrodas p/v "Āgenskalna tirgus"
        
        if (!match.Success)
            match = Regex.Match(value, @"(?<addr>.+?)\s+automāts atrodas (?<loc>.+)");
        
        if (!match.Success)
            return (null, value);
        
        return (match.Groups["addr"].ToString(), match.Groups["loc"].ToString());
    }
}