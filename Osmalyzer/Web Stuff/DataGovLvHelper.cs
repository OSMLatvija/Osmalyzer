using System.Globalization;
using System.Text.Json;

namespace Osmalyzer;

/// <summary> Reads dataset metadata from the data.gov.lv open data portal through its CKAN action API </summary>
public static class DataGovLvHelper
{
    /// <summary> Get the resources (files) listed in the given dataset </summary>
    /// <param name="datasetId">the dataset's name as in its page URL, or its id</param>
    [MustUseReturnValue]
    public static List<DataGovLvResource> GetResources(string datasetId)
    {
        string source = WebsiteDownloadHelper.Read(
            @"https://data.gov.lv/dati/api/3/action/package_show?id=" + Uri.EscapeDataString(datasetId),
            false
        );

        using JsonDocument doc = JsonDocument.Parse(source);

        if (!doc.RootElement.GetProperty("success").GetBoolean()) throw new Exception("Could not read the data.gov.lv dataset \"" + datasetId + "\".");

        List<DataGovLvResource> resources = [ ];

        foreach (JsonElement resource in doc.RootElement.GetProperty("result").GetProperty("resources").EnumerateArray())
        {
            string? lastModified = resource.GetProperty("last_modified").GetString();

            resources.Add(
                new DataGovLvResource(
                    resource.GetProperty("id").GetString()!,
                    resource.GetProperty("name").GetString(),
                    resource.GetProperty("format").GetString(),
                    resource.GetProperty("url").GetString()!,
                    ParseTimestamp(resource.GetProperty("created").GetString()!),
                    lastModified != null ? ParseTimestamp(lastModified) : null
                )
            );
        }

        return resources;
    }

    /// <summary> Find the newest resource in the given dataset that matches </summary>
    /// <param name="datasetId">the dataset's name as in its page URL, or its id</param>
    [MustUseReturnValue]
    public static DataGovLvResource FindResource(string datasetId, Func<DataGovLvResource, bool> match)
    {
        DataGovLvResource? newest = null;

        foreach (DataGovLvResource resource in GetResources(datasetId))
            if (match(resource))
                if (newest == null || resource.Created > newest.Created)
                    newest = resource;

        if (newest == null) throw new Exception("Could not find the expected resource in the data.gov.lv dataset \"" + datasetId + "\".");

        return newest;
    }


    [Pure]
    private static DateTime ParseTimestamp(string value)
    {
        // CKAN gives UTC ISO timestamps without a zone
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }
}


/// <summary> A resource (file) in a data.gov.lv dataset </summary>
/// <param name="Url">the file's download URL, which may be on another host</param>
/// <param name="LastModified">when the file was last changed, if the portal knows</param>
public record DataGovLvResource(string Id, string? Name, string? Format, string Url, DateTime Created, DateTime? LastModified)
{
    /// <summary> Whether the download URL's file name is the given one, ignoring case </summary>
    [Pure]
    public bool HasFileName(string fileName)
    {
        return Url.EndsWith("/" + fileName, StringComparison.OrdinalIgnoreCase);
    }
}
