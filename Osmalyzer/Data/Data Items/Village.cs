namespace Osmalyzer;

public class Village : IDataItem
{
    public bool Valid { get; }
    
    public string ID { get; }

    public OsmCoord Coord { get; }
    
    public string Name { get; }
    
    public string Address { get; }
    
    public OsmMultiPolygon? Boundary { get; }


    public Village(bool valid, string id, OsmCoord coord, string name, string address, OsmMultiPolygon? boundary)
    {
        Valid = valid;
        ID = id;
        Coord = coord;
        Name = name;
        Address = address;
        Boundary = boundary;
    }
    
    
    public string ReportString()
    {
        return 
            (!Valid ? "Invalid " : "") + 
            "Village `" + Name + "`" +
            " #`" + ID + "`" + 
            " (`" + Address + "`)";
    }
}