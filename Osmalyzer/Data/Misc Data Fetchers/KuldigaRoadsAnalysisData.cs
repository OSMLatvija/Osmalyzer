using System.Globalization;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;

namespace Osmalyzer;

[UsedImplicitly]
public class KuldigaRoadsAnalysisData : AnalysisData, IDatedAnalysisData
{
    public override string Name => "Kuldiga Roads";

    public override string ReportWebLink => dataPageUrl;

    public override bool NeedsPreparation => true;


    public bool DataDateHasDayGranularity => false; // only day given on data page

    protected override string DataFileIdentifier => "kuldiga-roads";


    public List<string> RoadNames { get; private set; } = null!; // only null until prepared


    private const string dataPageUrl = @"https://kuldigasnovads.lv/buvvalde/vide/autocelu-klasifikacija/";


    public DateTime? RetrieveDataDate()
    {
        string result = WebsiteDownloadHelper.Read(dataPageUrl, true);

        // The page's structured data, e.g. "dateModified":"2026-06-09T11:18:24+00:00"
        Match dateMatch = Regex.Match(result, @"""dateModified"":""([^""]+)""");
        if (!dateMatch.Success) throw new Exception("Data page has no modified date");

        return DateTimeOffset.Parse(dateMatch.Groups[1].Value, CultureInfo.InvariantCulture).UtcDateTime;
    }

    protected override void Download()
    {
        // Storing files in sub-folder because we have many
        string folder = Path.Combine(CacheBasePath, DataFileIdentifier);

        // Files are numbered, so a shorter list would leave old ones behind
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);

        Directory.CreateDirectory(folder);

        string result = WebsiteDownloadHelper.Read(dataPageUrl, true);

        // The PDFs are in the "existing road classification" section; the site's menu and footer link other PDFs
        int sectionStart = result.IndexOf("Esošo autoceļu klasifikācija", StringComparison.Ordinal);
        if (sectionStart == -1) throw new Exception("Data page has no road classification section");

        int sectionEnd = result.IndexOf("su-spoiler-title", sectionStart, StringComparison.Ordinal);
        string section = sectionEnd == -1 ? result[sectionStart..] : result[sectionStart..sectionEnd];

        MatchCollection urlMatches = Regex.Matches(section, @"<a href=""(https://kuldigasnovads\.lv/wp-content/uploads/[^""]+\.pdf)""");
        if (urlMatches.Count == 0) throw new Exception("Data page has no road classification PDFs");

        for (int i = 0; i < urlMatches.Count; i++)
        {
            WebsiteDownloadHelper.Download(
                urlMatches[i].Groups[1].Value,
                Path.Combine(folder, (i + 1) + ".pdf")
            );
        }
    }

    protected override void DoPrepare()
    {
        RoadNames = new List<string>();
            
        string[] files = Directory.GetFiles(Path.Combine(CacheBasePath, DataFileIdentifier), "*.pdf");

        for (int i = 0; i < files.Length; i++)
        {
            using PdfReader reader = new PdfReader(files[i]);

            using PdfDocument document = new PdfDocument(reader);

            for (int pageNumber = 1; pageNumber <= document.GetNumberOfPages(); pageNumber++)
            {
                SimpleTextExtractionStrategy strategy = new SimpleTextExtractionStrategy();

                string pageText = PdfTextExtractor.GetTextFromPage(document.GetPage(pageNumber), strategy);

                //File.WriteAllText(i + pageNumber + ".txt", pageText);

                if (!pageText.Any(char.IsLetterOrDigit))
                    continue; // some files end with a blank page, or one with a stray mark

                // 50 Dārzniecības iela 0,897 C
                    
                // 13 6242B007 Kļaviņas – Gaņģīši 1,87 D 15 Stacijas iela 1,12 C
                    
                // 48 6242C024 Izgāztuves ceļš 0,78 D
                    
                // 15
                // 6254C001 Žubītes – Jocēni
                // 0,35 D                   
                    
                // 1
                // 6254A001 Krastnieki-Mazīvande 6,81 C

                // 2 6268D001 Vēju iela 0,62 D

                // Newer files:
                // 1 A100335100001 Ogpurvu ceļš 3.07 D

                MatchCollection matches = Regex.Matches(pageText, @"(?<![,.\d])\d{1,3}\s*(?:\d{4}[A-D]\d{3}\s*|[A-Z]\d{12}\s*)?([^\n,]{8,}?)\s*\d+[,.]\d+");
                // at some point regexes just look like I randomly mashed the keyboard

                if (matches.Count == 0) throw new Exception("Something wrong with PDF or extracted text");

                foreach (Match match in matches)
                {
                    RoadNames.Add(match.Groups[1].ToString());
                }
            }
        }
    }
}