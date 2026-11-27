using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.DevTools;
using OpenQA.Selenium.Support.UI;
using Osmalyzer;

public static class WebsiteBrowsingHelper
{
    public static List<string> RecentRequestHeaders { get; } = new List<string>();
    
    public static List<string> RecentResponseHeaders { get; } = new List<string>();

    
#if !REMOTE_EXECUTION
    /// <summary> Chrome for Testing version for local runs; keep it within the DevTools versions of the Selenium.WebDriver package. A new one replaces the app's Chrome folder on the next run </summary>
    private const string localChromeVersion = "158.0.8127.88";
#endif

    private static IWebDriver? _driver;

    // Download directory to capture headless downloads
    private static string? downloadDirectory;


    [MustUseReturnValue]
    public static string Read(string url, bool canUseCache, (string, string)[]? cookies = null, params BrowsingAction[] browsingActions)
    {
        if (!WebsiteDownloadHelper.BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        RecentRequestHeaders.Clear();
        RecentResponseHeaders.Clear();
        
        if (canUseCache)
            if (WebsiteCache.IsCached(url))
                return WebsiteCache.GetCached(url);
        
        IWebDriver driver = PrepareChrome();

        string result;

        driver.Navigate().GoToUrl(url);

        if (cookies != null)
            foreach ((string name, string value) in cookies)
                driver.Manage().Cookies.AddCookie(new Cookie(name, value));
        //driver.Manage().Cookies.AddCookie(new Cookie(name, value, new Uri(url).Host, "", null)); -- can't set this before navigate apparently
        
        if (browsingActions.Length > 0)
        {
            foreach (BrowsingAction browsingAction in browsingActions)
            {
                switch (browsingAction)
                {
                    case WaitForElementOfClass waitForElementOfClass:
                    {
                        IWait<IWebDriver> wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
                        wait.Until(d => d.FindElements(By.ClassName(waitForElementOfClass.ClassName)).Count > 0);
                        break;
                    }

                    case ClickElementOfClass clickElementOfClass:
                    {
                        IWebElement nthElement;
                        
                        int attempts = 0;
                        
                        do
                        {
                            try
                            {
                                // todo: non multiple version
                                nthElement = driver.FindElements(By.ClassName(clickElementOfClass.ClassName)).ElementAt(clickElementOfClass.Index);
                                nthElement.Click();
                                break;
                            }
                            catch (StaleElementReferenceException) // not even joking - this is official doc recommendation for handling this
                            {
                                attempts++;
                                if (attempts == 10)
                                    throw;

                                Thread.Sleep(100);
                            }
                            
                        } while (true);
                        
                        break;
                    }

                    case WaitForElementOfClassToBeClickable waitForElementOfClassToBeClickable:
                    {
                        IWait<IWebDriver> wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
                        wait.Until(d =>
                        {
                            try
                            {
                                IWebElement element = d.FindElement(By.ClassName(waitForElementOfClassToBeClickable.ClassName));
                                return element.Displayed && element.Enabled;
                            }
                            catch (NoSuchElementException)
                            {
                                return false;
                            }
                        });
                        break;
                    }
                    
                    case WaitForTime waitForTime:
                        Thread.Sleep(waitForTime.Milliseconds);
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(browsingAction));
                }
            }

            // We cannot use page source, which is the original source we received, but the DOM can change after that - we need to grab the current page
            IJavaScriptExecutor jsExecutor = (IJavaScriptExecutor)driver;
            result = Convert.ToString(jsExecutor.ExecuteScript("return document.documentElement.outerHTML;")) ?? string.Empty;
        }
        else
        {
            // Always read current DOM to avoid stale PageSource differences and nullability issues
            IJavaScriptExecutor jsExecutor = (IJavaScriptExecutor)driver;
            result = Convert.ToString(jsExecutor.ExecuteScript("return document.documentElement.outerHTML;")) ?? string.Empty;
        }

        if (canUseCache)
            WebsiteCache.Cache(url, result);

        return result;
    }

    /// <summary> Saves the page at the URL, as the browser has it after the actions, to the file </summary>
    public static void DownloadPage(string url, string fileName, bool canUseCache = true, string? retryIfNotFoundInContent = null, params BrowsingAction[] browsingActions)
    {
        if (!WebsiteDownloadHelper.BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        // Perform navigation/actions and capture page HTML
        string contents = Read(url, canUseCache, null, browsingActions);

        // If caller expects specific content on the page, permit a short retry window only
        if (retryIfNotFoundInContent != null)
        {
            int retry = 0;
            while (!contents.Contains(retryIfNotFoundInContent) && retry < 2)
            {
                Thread.Sleep(1000 * (retry + 1));
                contents = Read(url, canUseCache, null, browsingActions);
                retry++;
            }
        }

        File.WriteAllText(fileName, contents);
    }

    /// <summary> Saves the file the browser downloads when it opens the URL </summary>
    public static void DownloadFile(string url, string fileName)
    {
        if (!WebsiteDownloadHelper.BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        // Ensure download directory exists and is cleared before navigation
        string downloads = downloadDirectory ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Downloads"));
        Directory.CreateDirectory(downloads);
        foreach (string path in Directory.GetFiles(downloads))
        {
            try { File.Delete(path); } catch { /* ignore file in use */ }
        }

        // Not from the cache, which has only the page the browser showed, so the browser navigates and downloads
        _ = Read(url, false);

        // Allow a brief stabilization window (<= 10s)
        string? downloadedPath = WaitForAnyDownload(downloads, TimeSpan.FromSeconds(10));

        if (downloadedPath == null)
            throw new Exception("Browser downloaded no file from " + url);

        File.Move(downloadedPath, fileName, true);

        // Local function: wait briefly for any file to appear and stabilize size
        static string? WaitForAnyDownload(string directory, TimeSpan timeout)
        {
            DateTime started = DateTime.UtcNow;
            string? candidatePath = null;
            long lastSize = -1;

            while (DateTime.UtcNow - started < timeout)
            {
                string[] files = Directory.GetFiles(directory);
                if (files.Length > 0)
                {
                    // pick the newest
                    FileInfo fi = files.Select(f => new FileInfo(f)).OrderByDescending(f => f.LastWriteTimeUtc).First();
                    if (candidatePath == null || candidatePath != fi.FullName)
                    {
                        candidatePath = fi.FullName;
                        lastSize = -1;
                    }

                    long size = fi.Length;
                    if (size > 0 && size == lastSize)
                        return candidatePath;

                    lastSize = size;
                }

                Thread.Sleep(300);
            }

            return null;
        }
    }

    public static string TryUnwrapJsonFromBoilerplateHtml(string source)
    {
        // TODO: we should be doing something like string json = driver.FindElement(By.TagName("body")).Text; and not this hard-coding
        
        // On remote it could be wrapped like this:
        // We were trying to parse: <html><head><meta name="color-scheme" content="light dark"><meta charset="utf-8"></head><body><pre>{JSON HERE...

        if (source.StartsWith("<"))
        {
            // Grab content between "<pre>", which seems what it is wrapped in
            source = source[
                (source.IndexOf("<pre>", StringComparison.Ordinal) + "<pre>".Length)
                ..
                source.LastIndexOf("</pre>", StringComparison.Ordinal)
            ];

            // The page's HTML escapes the text, e.g. "Sky&More" comes as "Sky&amp;More"
            source = System.Net.WebUtility.HtmlDecode(source);
        }

        return source;
    }


    [MustUseReturnValue]
    private static IWebDriver PrepareChrome()
    {
        if (_driver != null)
            return _driver;
        
        ChromeOptions options = new ChromeOptions();

#if REMOTE_EXECUTION
        ChromeDriverService service = ChromeDriverService.CreateDefaultService();
#else
        // Local runs use their own Chrome for Testing from a fixed folder beside the app:
        // the user's VPN lets only apps excluded by path bypass it, and the installed Chrome updates itself past the DevTools versions Selenium supports
        string chromeFolder = PrepareLocalChrome();
        options.BinaryLocation = Path.Combine(chromeFolder, "chrome.exe");
        ChromeDriverService service = ChromeDriverService.CreateDefaultService(chromeFolder, "chromedriver.exe");
#endif
        service.SuppressInitialDiagnosticInformation = true; // "Starting ChromeDriver" spam

        options.AddArgument("--headless=new");
        //options.AddArgument("--enable-javascript");
        options.AddArgument("--window-size=1600x1200");
        //options.AddArgument("--lang=en-US");
        options.AddArgument("--disable-extensions");
        options.AddArgument("--disable-notifications");
        options.SetLoggingPreference(LogType.Driver, LogLevel.Severe);
        options.AddArgument("--log-level=3");
        // it still has "ChromeDriver was started successfully." spam that I don't know how to disable
        
        // Disable Chrome's optimization guide features that can interfere with downloads,
        // and Gemini in Chrome (Glic), whose "Search with Chromium" launcher puts an icon in the user's tray even when headless
        options.AddArgument("--disable-features=OptimizationGuideModelDownloading,OptimizationHintsFetching,OptimizationTargetPrediction,OptimizationHints,Glic");
        
        // Ignore any SSL and such problems, because sites seem to have issues on GitHub 
        options.AcceptInsecureCertificates = true;
        options.AddArgument("--ignore-certificate-errors");
        options.AddArgument("--ignore-ssl-errors");

        downloadDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Downloads"));
        Directory.CreateDirectory(downloadDirectory);
        options.AddUserProfilePreference("download.default_directory", downloadDirectory);
        options.AddUserProfilePreference("download.prompt_for_download", false);
        options.AddUserProfilePreference("download.directory_upgrade", true);
        options.AddUserProfilePreference("safebrowsing.enabled", true);

        ChromeDriver chromeDriver = new ChromeDriver(service, options);

        _driver = chromeDriver;

        // Chrome and chromedriver are separate processes that outlive the app unless the driver quits
        AppDomain.CurrentDomain.ProcessExit += (_, _) => QuitDriver();
        AppDomain.CurrentDomain.UnhandledException += (_, _) => QuitDriver();

        chromeDriver.ExecuteCdpCommand(
            "Page.setDownloadBehavior",
            new Dictionary<string, object?>
            {
                { "behavior", "allow" },
                { "downloadPath", downloadDirectory }
            }
        );

        DevToolsSession session = ((IDevTools)chromeDriver).GetDevToolsSession();
        
        session.Domains.Network.EnableNetwork();

        // chromeDriver.ExecuteCdpCommand(
        //     "Network.setUserAgentOverride",
        //     new Dictionary<string, object>
        //     {
        //         { "userAgent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36" }
        //     }
        // );

        session.DevToolsEventReceived += OnDevToolsEventReceived;

        
        return _driver;

        
        void OnDevToolsEventReceived(object? sender, DevToolsEventReceivedEventArgs e)
        {
            // Debug.WriteLine("!!!!!!!! DevTools event: " + e.EventName);
            // Debug.WriteLine("!!!!!!!! DevTools domain name: " + e.DomainName);
            // Debug.WriteLine("!!!!!!!! DevTools data: " + e.EventData);
            
            if (e.EventName == "requestWillBeSentExtraInfo")
            {
                JsonElement eventData = e.EventData;
                if (eventData.TryGetProperty("headers", out JsonElement headers))
                    RecentRequestHeaders.Add(headers.ToString());
            }
            else if (e.EventName == "responseReceivedExtraInfo")
            {
                JsonElement eventData = e.EventData;
                if (eventData.TryGetProperty("headers", out JsonElement headers))
                    RecentResponseHeaders.Add(headers.ToString());
            }
        }
    }

    private static void QuitDriver()
    {
        if (_driver == null)
            return;

        try
        {
            _driver.Quit();
        }
        catch (WebDriverException)
        {
            // Chrome or chromedriver is already gone
        }

        _driver = null;
    }

#if !REMOTE_EXECUTION
    /// <summary> Puts Chrome for Testing <see cref="localChromeVersion"/> and its chromedriver into the app's Chrome folder, so the path the user excludes from the VPN never changes </summary>
    /// <returns>The Chrome folder</returns>
    [MustUseReturnValue]
    private static string PrepareLocalChrome()
    {
        string chromeFolder = Path.Combine(AppContext.BaseDirectory, "Chrome");
        string versionFile = Path.Combine(chromeFolder, "version.txt");

        EndLeftoverChrome();

        if (File.Exists(versionFile) && File.ReadAllText(versionFile) == localChromeVersion)
            return chromeFolder;

        // Selenium Manager downloads both into its cache, in folders named by version
        string cacheFolder = Path.Combine(AppContext.BaseDirectory, "Selenium");
        Environment.SetEnvironmentVariable("SE_CACHE_PATH", cacheFolder);
        Environment.SetEnvironmentVariable("SE_FORCE_BROWSER_DOWNLOAD", "true"); // never the installed Chrome, even at the same version

        DriverFinder finder = new DriverFinder(new ChromeOptions() { BrowserVersion = localChromeVersion });
        string browserPath = finder.GetBrowserPathAsync(CancellationToken.None).AsTask().Result;
        string driverPath = finder.GetDriverPathAsync(CancellationToken.None).AsTask().Result;

        if (Directory.Exists(chromeFolder))
            Directory.Delete(chromeFolder, true);

        CopyFolder(Path.GetDirectoryName(browserPath)!, chromeFolder);
        File.Copy(driverPath, Path.Combine(chromeFolder, "chromedriver.exe"));

        // Written last, so an interrupted copy is redone next time
        File.WriteAllText(versionFile, localChromeVersion);

        try
        {
            Directory.Delete(cacheFolder, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A Chrome still running from the cache (left by a crashed run) locks it; the next version's download clears it instead
            Console.WriteLine("Couldn't delete Selenium Manager's cache " + cacheFolder + ": " + exception.Message);
        }

        return chromeFolder;


        // A run stopped in the debugger never gets to quit its driver, so its Chrome keeps running and locks the folder
        void EndLeftoverChrome()
        {
            string folderPrefix = chromeFolder + Path.DirectorySeparatorChar;

            foreach (Process process in Process.GetProcessesByName("chrome").Concat(Process.GetProcessesByName("chromedriver")))
            {
                string? path;

                try
                {
                    path = process.MainModule?.FileName;
                }
                catch (Win32Exception)
                {
                    continue; // another user's or an elevated process, never ours
                }

                if (path != null && path.StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase))
                    process.Kill();
            }
        }

        static void CopyFolder(string source, string target)
        {
            Directory.CreateDirectory(target);

            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)));

            foreach (string folder in Directory.GetDirectories(source))
                CopyFolder(folder, Path.Combine(target, Path.GetFileName(folder)));
        }
    }
#endif
}