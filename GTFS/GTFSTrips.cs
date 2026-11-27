namespace Osmalyzer;

/// <summary>
/// "Trips for each route. A trip is a sequence of two or more stops that occur during a specific time period."
/// </summary>
public class GTFSTrips
{
    public IEnumerable<GTFSTrip> Trips => _trips.Values.AsEnumerable();

        
    private readonly Dictionary<string, GTFSTrip> _trips;

        
    public GTFSTrips(string dataFileName, GTFSRoutes routes, GTFSServices services, GTFSShapes? shapes)
    {
        _trips = new Dictionary<string, GTFSTrip>(StringComparer.OrdinalIgnoreCase);

        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        if (csv.Headers.Count == 0)
            return;

        int routeIdIndex = csv.IndexOf("route_id");
        int serviceIdIndex = csv.IndexOf("service_id");
        int tripIdIndex = csv.IndexOf("trip_id");
        int shapeIdIndex = csv.IndexOf("shape_id");

        if (routeIdIndex == -1) throw new Exception($"Missing required column 'route_id' in {dataFileName}");
        if (serviceIdIndex == -1) throw new Exception($"Missing required column 'service_id' in {dataFileName}");
        if (tripIdIndex == -1) throw new Exception($"Missing required column 'trip_id' in {dataFileName}");

        while (csv.Read())
        {
            if (csv.FieldCount <= routeIdIndex || csv.FieldCount <= serviceIdIndex || csv.FieldCount <= tripIdIndex)
                continue;

            // route_id,service_id,trip_id,trip_headsign,direction_id,block_id,shape_id,wheelchair_accessible
            // riga_bus_9,23274,1279,"Abrenes iela",1,169766,riga_bus_9_b-a,

            string tripId = csv.GetString(tripIdIndex);
            string routeId = csv.GetString(routeIdIndex);
            string serviceId = csv.GetString(serviceIdIndex);

            GTFSRoute route = routes.GetRoute(routeId);

            GTFSService? service = services.GetService(serviceId);

            GTFSShape? shape = null;
            if (shapeIdIndex != -1 && shapeIdIndex < csv.FieldCount)
                shape = shapes?.GetShape(csv.GetString(shapeIdIndex));

            GTFSTrip trip = new GTFSTrip(tripId, route, service, shape);
            _trips.TryAdd(trip.Id, trip);
            
            route.AddTrip(trip);

            if (service != null)
            {
                service.AddTrip(trip);

                // Add the service to the route (if it doesn't already know about it)
                // Service may be used for several routes, i.e. different bus numbers do the same service on different days/times or something
                // And vice-verse - add route to service (if not known)

                if (route.Services.All(s => s != service))
                    route.AddService(service);

                if (service.Routes.All(r => r != route))
                    service.AddRoute(route);
            }

            if (shape != null)
                shape.AddTrip(trip);
        }
    }

        
    [Pure]
    public GTFSTrip? GetTrip(string id)
    {
        if (_trips.TryGetValue(id, out GTFSTrip? s))
            return s;
            
        return null;
    }
}