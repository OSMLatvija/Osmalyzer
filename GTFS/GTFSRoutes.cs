namespace Osmalyzer;

/// <summary>
/// "Transit routes. A route is a group of trips that are displayed to riders as a single service."
/// </summary>
public class GTFSRoutes
{
    public IEnumerable<GTFSRoute> Routes => _routes.Values.AsEnumerable();

    
    private readonly Dictionary<string, GTFSRoute> _routes;


    public GTFSRoutes(string dataFileName, GTFSAgencies? agencies)
    {
        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        _routes = new Dictionary<string, GTFSRoute>(StringComparer.OrdinalIgnoreCase);

        if (csv.Headers.Count == 0)
            return;

        int routeIdIndex = csv.IndexOf("route_id");
        int agencyIdIndex = csv.IndexOf("agency_id");
        int shortNameIndex = csv.IndexOf("route_short_name");
        int longNameIndex = csv.IndexOf("route_long_name");

        if (routeIdIndex == -1) throw new Exception($"Missing required column 'route_id' in {dataFileName}");

        while (csv.Read())
        {
            if (csv.FieldCount <= routeIdIndex)
                continue;

            string id = csv.GetString(routeIdIndex);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            string number = shortNameIndex != -1 && shortNameIndex < csv.FieldCount ? csv.GetString(shortNameIndex) : "";
            string name = longNameIndex != -1 && longNameIndex < csv.FieldCount ? csv.GetString(longNameIndex) : number;

            if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(number))
                name = number;

            GTFSAgency? agency = null;
            if (agencies != null && agencyIdIndex != -1 && agencyIdIndex < csv.FieldCount)
            {
                string agencyId = csv.GetString(agencyIdIndex);
                if (!string.IsNullOrWhiteSpace(agencyId))
                    agency = agencies.GetAgency(agencyId);
            }

            GTFSRouteVehicleType type = TypeFromId(id);

            GTFSRoute route = new GTFSRoute(id, name, number, type, agency);
            _routes.TryAdd(route.Id, route);

            agency?.AddRoute(route);
        }
    }

    
    [Pure]
    public GTFSRoute GetRoute(string id)
    {
        return _routes[id];
    }


    [Pure]
    private static GTFSRouteVehicleType TypeFromId(string id)
    {
        string[] split = id.Split('_');

        if (split.Length == 1)
            return GTFSRouteVehicleType.Bus; // Default to bus if no type found

        string rawType = split[1];
        // riga_bus_60
        // riga_tram_5
        // riga_trol_16

        return rawType switch
        {
            "bus"      => GTFSRouteVehicleType.Bus,
            "nightbus" => GTFSRouteVehicleType.NightBus,
            "trol"     => GTFSRouteVehicleType.Trolleybus,
            "tram"     => GTFSRouteVehicleType.Tram,
            "minibus"  => GTFSRouteVehicleType.Minibus,
            _          => throw new ArgumentOutOfRangeException()
        };
    }
}