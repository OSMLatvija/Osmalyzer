namespace Osmalyzer;

/// <summary>
/// "Agency information such as operator name and website."
/// </summary>
public class GTFSAgencies
{
    public IEnumerable<GTFSAgency> Agencies => _agencies.Values.AsEnumerable();

    
    private readonly Dictionary<string, GTFSAgency> _agencies;

    
    public GTFSAgencies(string dataFileName)
    {
        _agencies = new Dictionary<string, GTFSAgency>(StringComparer.OrdinalIgnoreCase);
        
        Parse(dataFileName);
    }

    
    [Pure]
    public GTFSAgency? GetAgency(string id)
    {
        ArgumentNullException.ThrowIfNull(id);

        return _agencies.TryGetValue(id, out GTFSAgency? agency) ? agency : null;
    }

    
    private void Parse(string dataFileName)
    {
        if (!File.Exists(dataFileName))
            return;

        using GTFSCsvReader csv = new GTFSCsvReader(dataFileName);

        if (csv.Headers.Count == 0)
            return;

        int agencyIdIndex = csv.IndexOf("agency_id");
        int agencyNameIndex = csv.IndexOf("agency_name");
        int agencyUrlIndex = csv.IndexOf("agency_url");
        int agencyTimezoneIndex = csv.IndexOf("agency_timezone");
        int agencyLangIndex = csv.IndexOf("agency_lang");
        int agencyPhoneIndex = csv.IndexOf("agency_phone");
        int agencyFareUrlIndex = csv.IndexOf("agency_fare_url");
        int agencyEmailIndex = csv.IndexOf("agency_email");

        if (agencyNameIndex == -1) throw new Exception($"Missing required column 'agency_name' in {dataFileName}");
        if (agencyUrlIndex == -1) throw new Exception($"Missing required column 'agency_url' in {dataFileName}");
        if (agencyTimezoneIndex == -1) throw new Exception($"Missing required column 'agency_timezone' in {dataFileName}");

        while (csv.Read())
        {
            if (csv.FieldCount <= agencyNameIndex || csv.FieldCount <= agencyUrlIndex || csv.FieldCount <= agencyTimezoneIndex)
                continue;

            string agencyId = agencyIdIndex != -1 && agencyIdIndex < csv.FieldCount ? csv.GetString(agencyIdIndex) : csv.GetString(agencyNameIndex);
            string agencyName = csv.GetString(agencyNameIndex);
            string agencyUrl = csv.GetString(agencyUrlIndex);
            string agencyTimezone = csv.GetString(agencyTimezoneIndex);

            if (string.IsNullOrWhiteSpace(agencyName) || string.IsNullOrWhiteSpace(agencyUrl) || string.IsNullOrWhiteSpace(agencyTimezone))
                continue;

            string? agencyLanguage = null;
            if (agencyLangIndex != -1 && agencyLangIndex < csv.FieldCount)
                agencyLanguage = csv.GetString(agencyLangIndex);

            string? agencyPhone = null;
            if (agencyPhoneIndex != -1 && agencyPhoneIndex < csv.FieldCount)
                agencyPhone = csv.GetString(agencyPhoneIndex);

            string? agencyFareUrl = null;
            if (agencyFareUrlIndex != -1 && agencyFareUrlIndex < csv.FieldCount)
                agencyFareUrl = csv.GetString(agencyFareUrlIndex);

            string? agencyEmail = null;
            if (agencyEmailIndex != -1 && agencyEmailIndex < csv.FieldCount)
                agencyEmail = csv.GetString(agencyEmailIndex);

            GTFSAgency agency = new GTFSAgency(
                agencyId,
                agencyName,
                agencyUrl,
                agencyTimezone,
                agencyLanguage,
                agencyPhone,
                agencyFareUrl,
                agencyEmail
            );

            _agencies.TryAdd(agency.Id, agency);
        }
    }
}

