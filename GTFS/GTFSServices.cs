namespace Osmalyzer;

/// <summary>
/// "Service dates specified using a weekly schedule with start and end dates."
/// </summary>
public class GTFSServices
{
    public IEnumerable<GTFSService> Services => _services.Values.AsEnumerable();

        
    private readonly Dictionary<string, GTFSService> _services;

        
    public GTFSServices(string dataFileName)
    {
        _services = new Dictionary<string, GTFSService>(StringComparer.OrdinalIgnoreCase);

        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        while (csv.Read())
        {
            // service_id,monday,tuesday,wednesday,thursday,friday,saturday,sunday,start_date,end_date
            // 24837,0,0,0,0,0,1,1,20230415,20240401

            // service_id - 24837
            // monday - 0
            // tuesday - 0
            // wednesday - 0
            // thursday - 0
            // friday - 0
            // saturday - 1
            // sunday - 1
            // start_date - 20230415
            // end_date - 20240401

            string serviceId = csv.GetString(0);

            GTFSService service = new GTFSService(serviceId);
            _services.TryAdd(service.Id, service);
        }
    }

        
    [Pure]
    public GTFSService? GetService(string id)
    {
        if (_services.TryGetValue(id, out GTFSService? s))
            return s;
            
        return null;
    }
}