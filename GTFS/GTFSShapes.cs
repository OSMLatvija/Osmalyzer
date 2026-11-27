namespace Osmalyzer;

public class GTFSShapes
{
    public IEnumerable<GTFSShape> Shapes => _shapes.Values.AsEnumerable();

    
    private readonly Dictionary<string, GTFSShape> _shapes;

    
    public GTFSShapes(string dataFileName)
    {
        _shapes = new Dictionary<string, GTFSShape>(StringComparer.OrdinalIgnoreCase);
        
        Parse(dataFileName);
    }


    [Pure]
    public GTFSShape? GetShape(string id)
    {
        ArgumentNullException.ThrowIfNull(id);

        return _shapes.TryGetValue(id, out GTFSShape? shape) ? shape : null;
    }

    
    private void Parse(string dataFileName)
    {
        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        if (csv.Headers.Count == 0)
            return;

        int shapeIdIndex = csv.IndexOf("shape_id");
        int shapeLatIndex = csv.IndexOf("shape_pt_lat");
        int shapeLonIndex = csv.IndexOf("shape_pt_lon");
        int shapeSequenceIndex = csv.IndexOf("shape_pt_sequence");
        int shapeDistanceIndex = csv.IndexOf("shape_dist_traveled");

        if (shapeIdIndex == -1) throw new Exception($"Missing required column 'shape_id' in {dataFileName}");
        if (shapeLatIndex == -1) throw new Exception($"Missing required column 'shape_pt_lat' in {dataFileName}");
        if (shapeLonIndex == -1) throw new Exception($"Missing required column 'shape_pt_lon' in {dataFileName}");
        if (shapeSequenceIndex == -1) throw new Exception($"Missing required column 'shape_pt_sequence' in {dataFileName}");

        while (csv.Read())
        {
            if (csv.FieldCount <= shapeIdIndex || csv.FieldCount <= shapeLatIndex || csv.FieldCount <= shapeLonIndex || csv.FieldCount <= shapeSequenceIndex)
                continue;

            string id = csv.GetString(shapeIdIndex);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            if (!double.TryParse(csv.GetString(shapeLatIndex), out double lat))
                continue;
            if (!double.TryParse(csv.GetString(shapeLonIndex), out double lon))
                continue;
            if (!int.TryParse(csv.GetString(shapeSequenceIndex), out int sequence))
                continue;

            double? distanceTraveled = null;
            if (shapeDistanceIndex != -1 && shapeDistanceIndex < csv.FieldCount)
            {
                string distanceValue = csv.GetString(shapeDistanceIndex);
                if (!string.IsNullOrWhiteSpace(distanceValue) && double.TryParse(distanceValue, out double distance))
                    distanceTraveled = distance;
            }

            GTFSShape shape = GetOrCreateShape(id);
            shape.AddPoint(new GTFSShapePoint(shape, new OsmCoord(lat, lon), sequence, distanceTraveled));
        }
    }

    private GTFSShape GetOrCreateShape(string id)
    {
        if (_shapes.TryGetValue(id, out GTFSShape? shape))
            return shape;

        shape = new GTFSShape(id);
        _shapes.Add(id, shape);
        return shape;
    }
}
