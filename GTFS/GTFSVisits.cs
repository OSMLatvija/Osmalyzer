namespace Osmalyzer;

/// <summary>
/// "Times that a vehicle arrives at and departs from stops for each trip."
/// </summary>
public class GTFSVisits
{
    public IEnumerable<GTFSVisit> Visits => _visits.AsReadOnly();

        
    private readonly List<GTFSVisit> _visits;

        
    public GTFSVisits(string dataFileName, GTFSStops stops, GTFSTrips trips)
    {
        _visits = [ ];
            
        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        // https://gtfs.org/documentation/schedule/reference/#stop_timestxt
        // Columns vary by feed, e.g.
        // trip_id,arrival_time,departure_time,stop_id,stop_sequence,pickup_type,drop_off_type
        // trip_id,arrival_time,departure_time,stop_id,stop_sequence,stop_headsign,pickup_type,drop_off_type,shape_dist_traveled,timepoint

        int tripIdIndex = csv.IndexOf("trip_id");
        int stopIdIndex = csv.IndexOf("stop_id");
        int pickupTypeIndex = csv.IndexOf("pickup_type");
        int dropOffTypeIndex = csv.IndexOf("drop_off_type");

        if (tripIdIndex == -1) throw new Exception($"Missing required column 'trip_id' in {dataFileName}");
        if (stopIdIndex == -1) throw new Exception($"Missing required column 'stop_id' in {dataFileName}");

        while (csv.Read())
        {
            string tripId = csv.GetString(tripIdIndex);
            GTFSTrip? trip = trips.GetTrip(tripId);

            string stopId = csv.GetString(stopIdIndex);
            GTFSStop? stop = stops.GetStop(stopId);
            if (stop == null)
                continue; // broken data?

            GTFSPickupType pickupType = GTFSPickupType.Unknown;
            if (pickupTypeIndex != -1 && pickupTypeIndex < csv.FieldCount)
                pickupType = GetPickupTypeFromValue(csv.GetString(pickupTypeIndex));

            GTFSDropoffType dropOffType = GTFSDropoffType.Unknown;
            if (dropOffTypeIndex != -1 && dropOffTypeIndex < csv.FieldCount)
                dropOffType = GetDropoffTypeFromValue(csv.GetString(dropOffTypeIndex));
            
            GTFSVisit newVisit = new GTFSVisit(trip, stop, pickupType, dropOffType);

            _visits.Add(newVisit);

            trip?.AddPoint(newVisit);

            stop.AddPoint(newVisit);
        }
    }

    
    [Pure]
    private static GTFSPickupType GetPickupTypeFromValue(string value)
    {
        return value switch
        {
            "" or "0" => GTFSPickupType.RegularlyScheduledPickup, // empty means regular by the spec
            "1"       => GTFSPickupType.NoPickupAvailable,
            "2"       => GTFSPickupType.MustPhoneAgencyToArrangePickup,
            "3"       => GTFSPickupType.MustCoordinateWithDriverToArrangePickup,
            _         => GTFSPickupType.Invalid
        };
    }
    
    [Pure]
    private static GTFSDropoffType GetDropoffTypeFromValue(string value)
    {
        return value switch
        {
            "" or "0" => GTFSDropoffType.RegularlyScheduledPickup, // empty means regular by the spec
            "1"       => GTFSDropoffType.NoPickupAvailable,
            "2"       => GTFSDropoffType.MustPhoneAgencyToArrangePickup,
            "3"       => GTFSDropoffType.MustCoordinateWithDriverToArrangePickup,
            _         => GTFSDropoffType.Invalid
        };
    }
}


public enum GTFSPickupType
{
    Invalid,
    Unknown,
    Mixed,
    RegularlyScheduledPickup,
    NoPickupAvailable,
    MustPhoneAgencyToArrangePickup,
    MustCoordinateWithDriverToArrangePickup
}

public enum GTFSDropoffType
{
    Invalid,
    Unknown,
    Mixed,
    RegularlyScheduledPickup,
    NoPickupAvailable,
    MustPhoneAgencyToArrangePickup,
    MustCoordinateWithDriverToArrangePickup
}