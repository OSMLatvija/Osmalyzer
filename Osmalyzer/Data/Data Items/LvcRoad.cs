namespace Osmalyzer;

/// <summary> A state road in LVC's road register </summary>
public class LvcRoad
{
    /// <summary> e.g. "A1", "P5" or "V1489" </summary>
    public string Code { get; }

    public string? Name { get; }


    public LvcRoad(string code, string? name)
    {
        Code = code;
        Name = name;
    }
}
