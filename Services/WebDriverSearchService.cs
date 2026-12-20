using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace W0ltDriverInstaller.Services;

/// <summary>Arama sonucunda bulunan ama doğrudan dosya bağlantısı içermeyen üretici sayfası.</summary>
public sealed record WebPageHit(string Url, string Title);

/// <summary>Bir web aramasının sonucu: doğrudan indirilebilir dosyalar + (bağlantı çıkmayan) üretici sayfaları.</summary>
public sealed class WebSearchOutcome
{
    public List<DriverCandidate> Downloads { get; } = [];
    public List<WebPageHit> Pages { get; } = [];
}

/// <summary>
/// Arka planda internette sürücü arar:
///  1) Arama motorundan (DuckDuckGo, olmazsa Bing) sonuç adreslerini alır.
///  2) Yalnızca güvenilir üretici/çip sitelerine (<see cref="OemDriverService.IsTrustedHost"/>) ait https sonuçlarını tutar.
///  3) Sonuç doğrudan .exe/.zip/.cab ise bağlantıyı olduğu gibi, değilse sayfayı okuyup içindeki indirme bağlantılarını çıkarır.
/// Hiçbir şey otomatik kurulmaz; bulunan bağlantılar listeye eklenir, indirme/kurulum mevcut imza denetimleriyle yapılır.
/// </summary>
public sealed class WebDriverSearchService
{
    private const int MaxPagesPerQuery = 8;
    private const int MaxLinksPerPage = 6;
    private const int MaxPageBytes = 2_000_000;

    private static readonly HttpClient Http = CreateClient();
    private static readonly string[] FileExtensions = [".exe", ".zip", ".cab"];

    private readonly LocalizationService _localization;

    public WebDriverSearchService(LocalizationService localization) => _localization = localization;

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        // Arama motorları özel kullanıcı kimliklerini sık sık reddeder; sıradan bir tarayıcı kimliği kullanılır.
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.8");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.5");
        return client;
    }

    // ------------------------------------------------------------------
    // Sorgu üretimi
    // ------------------------------------------------------------------

    /// <summary>PCI/USB kimliğindeki üretici kodundan çipin resmi sürücü sitesi (varsa).</summary>
    public static string? VendorDomainFor(string hardwareIdOrQuery)
    {
        var m = Regex.Match(hardwareIdOrQuery, @"(?:VEN|VID)_([0-9A-F]{4})", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        return m.Groups[1].Value.ToUpperInvariant() switch
        {
            "8086" => "intel.com",
            "10DE" => "nvidia.com",
            "1002" or "1022" => "amd.com",
            "10EC" or "0BDA" => "realtek.com",
            "14E4" => "broadcom.com",
            "168C" or "17CB" => "qualcomm.com",
            "14C3" or "0E8D" => "mediatek.com",
            "0403" => "ftdichip.com",
            "10C4" => "silabs.com",
            _ => null
        };
    }

    /// <summary>Kullanıcının yazdığı veya donanım kimliğinden gelen sorgudan arama motoru sorguları üretir.</summary>
    public static List<string> BuildQueries(string query, string? deviceName)
    {
        query = query.Trim();
        var isHardwareId = Regex.IsMatch(query, @"(VEN|DEV|VID|PID)_[0-9A-F]{4}", RegexOptions.IgnoreCase);
        var core = isHardwareId ? DriverSearchService.BuildCatalogQuery(query).Replace('&', ' ') : query;
        if (!string.IsNullOrWhiteSpace(deviceName) && isHardwareId) core = $"{deviceName} {core}";
        if (!Regex.IsMatch(core, @"\b(driver|sürücü|download)\b", RegexOptions.IgnoreCase)) core += " driver download";

        var queries = new List<string> { core };
        var domain = VendorDomainFor(query);
        if (domain != null) queries.Add($"{core} site:{domain}");
        return queries;
    }

    // ------------------------------------------------------------------
    // Arama
    // ------------------------------------------------------------------

    public async Task<WebSearchOutcome> SearchAsync(string query, string? deviceName,
        Action<string, string> log, CancellationToken token)
    {
        var outcome = new WebSearchOutcome();
        var resultUrls = new List<Uri>();
        var skipped = 0;

        foreach (var q in BuildQueries(query, deviceName))
        {
            token.ThrowIfCancellationRequested();
            log(_localization.Format("web_query", q), "info");
            var urls = await SearchEnginesAsync(q, log, token).ConfigureAwait(false);
            foreach (var u in urls)
            {
                if (!OemDriverService.IsTrustedHost(u)) { skipped++; continue; }
                if (resultUrls.All(x => x.AbsoluteUri != u.AbsoluteUri)) resultUrls.Add(u);
            }
        }
        if (skipped > 0) log(_localization.Format("web_skipped", skipped), "info");

        var pages = resultUrls.Take(MaxPagesPerQuery * 2).ToList();
        using var gate = new SemaphoreSlim(4);
        var tasks = pages.Select(async url =>
        {
            await gate.WaitAsync(token).ConfigureAwait(false);
            try { return await InspectResultAsync(url, token).ConfigureAwait(false); }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                token.ThrowIfCancellationRequested();
                return (Files: new List<DriverCandidate>(), Page: (WebPageHit?)null);
            }
            finally { gate.Release(); }
        }).ToList();

        foreach (var (files, page) in await Task.WhenAll(tasks).ConfigureAwait(false))
        {
            foreach (var f in files)
                if (outcome.Downloads.All(x => !x.DownloadUrl.Equals(f.DownloadUrl, StringComparison.OrdinalIgnoreCase)))
                    outcome.Downloads.Add(f);
            if (files.Count == 0 && page != null && outcome.Pages.All(x => x.Url != page.Url))
                outcome.Pages.Add(page);
        }

        var ordered = outcome.Downloads.OrderByDescending(Score).ToList();
        outcome.Downloads.Clear();
        outcome.Downloads.AddRange(ordered.Take(25));
        return outcome;
    }

    private static int Score(DriverCandidate c)
    {
        var s = c.DownloadUrl.ToLowerInvariant();
        var score = 0;
        if (s.Contains("driver")) score += 3;
        if (Regex.IsMatch(s, @"win(dows)?[-_ ]?(10|11)")) score += 2;
        if (Regex.IsMatch(s, @"x64|64bit|64-bit|amd64")) score += 1;
        if (Regex.IsMatch(s, @"manual|readme|guide|firmware|bios")) score -= 3;
        if (c.Class == "CAB" || c.Class == "ZIP") score += 1; // .inf içerdikleri için doğrudan kurulabilir
        return score;
    }

    private async Task<List<Uri>> SearchEnginesAsync(string query, Action<string, string> log, CancellationToken token)
    {
        try
        {
            var duck = await SearchDuckDuckGoAsync(query, token).ConfigureAwait(false);
            if (duck.Count > 0) return duck;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            token.ThrowIfCancellationRequested();
            log(_localization.Format("web_engine_failed", "DuckDuckGo", ex.Message), "warning");
        }
        try
        {
            return await SearchBingAsync(query, token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            token.ThrowIfCancellationRequested();
            log(_localization.Format("web_engine_failed", "Bing", ex.Message), "warning");
            return [];
        }
    }

    private static async Task<List<Uri>> SearchDuckDuckGoAsync(string query, CancellationToken token)
    {
        var html = await Http.GetStringAsync("https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(query), token)
            .ConfigureAwait(false);
        return ParseDuckDuckGo(html);
    }

    private static async Task<List<Uri>> SearchBingAsync(string query, CancellationToken token)
    {
        var html = await Http.GetStringAsync("https://www.bing.com/search?q=" + Uri.EscapeDataString(query), token)
            .ConfigureAwait(false);
        return ParseBing(html);
    }

    // ------------------------------------------------------------------
    // Arama sonucu ayrıştırma (public: test edilebilsin)
    // ------------------------------------------------------------------

    public static List<Uri> ParseDuckDuckGo(string html)
    {
        var list = new List<Uri>();
        foreach (Match tag in Regex.Matches(html, @"<a\b[^>]*result__a[^>]*>", RegexOptions.IgnoreCase))
        {
            var href = Regex.Match(tag.Value, @"href\s*=\s*[""'](?<h>[^""']+)[""']", RegexOptions.IgnoreCase);
            if (!href.Success) continue;
            var raw = WebUtility.HtmlDecode(href.Groups["h"].Value);
            var uddg = Regex.Match(raw, @"[?&]uddg=(?<u>[^&]+)");
            if (uddg.Success) raw = Uri.UnescapeDataString(uddg.Groups["u"].Value);
            else if (raw.StartsWith("//")) raw = "https:" + raw;
            if (Uri.TryCreate(raw, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
                !uri.Host.EndsWith("duckduckgo.com", StringComparison.OrdinalIgnoreCase))
                list.Add(uri);
        }
        return list;
    }

    public static List<Uri> ParseBing(string html)
    {
        var list = new List<Uri>();
        foreach (Match m in Regex.Matches(html,
                     @"<li class=""b_algo""[^>]*>.*?<a[^>]+href=""(?<h>[^""]+)""", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var raw = WebUtility.HtmlDecode(m.Groups["h"].Value);
            if (Uri.TryCreate(raw, UriKind.Absolute, out var uri) &&
                uri.Host.EndsWith("bing.com", StringComparison.OrdinalIgnoreCase) && uri.AbsolutePath.StartsWith("/ck/"))
            {
                // Bing izleme bağlantısı: u=a1<base64url(gerçek adres)>
                var u = Regex.Match(uri.Query, @"[?&]u=(?<u>[^&]+)").Groups["u"].Value;
                if (u.StartsWith("a1") && TryDecodeBase64Url(u[2..], out var decoded)) raw = decoded;
            }
            if (Uri.TryCreate(raw, UriKind.Absolute, out var final) && final.Scheme == Uri.UriSchemeHttps &&
                !final.Host.EndsWith("bing.com", StringComparison.OrdinalIgnoreCase))
                list.Add(final);
        }
        return list;
    }

    private static bool TryDecodeBase64Url(string value, out string result)
    {
        result = string.Empty;
        try
        {
            var s = value.Replace('-', '+').Replace('_', '/');
            s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
            result = Encoding.UTF8.GetString(Convert.FromBase64String(s));
            return true;
        }
        catch (FormatException) { return false; }
    }

    /// <summary>Bir sayfa HTML'inden doğrudan indirme bağlantılarını (.exe/.zip/.cab) çıkarır.</summary>
    public static List<Uri> ExtractFileLinks(string html, Uri baseUri)
    {
        var links = new List<Uri>();
        foreach (Match m in Regex.Matches(html, @"href\s*=\s*[""'](?<u>[^""'#<>\s]+)[""']", RegexOptions.IgnoreCase))
        {
            var raw = WebUtility.HtmlDecode(m.Groups["u"].Value);
            if (!Uri.TryCreate(baseUri, raw, out var uri)) continue;
            if (uri.Scheme != Uri.UriSchemeHttps || !OemDriverService.IsTrustedHost(uri)) continue;
            var ext = Path.GetExtension(uri.LocalPath).ToLowerInvariant();
            if (!FileExtensions.Contains(ext)) continue;
            if (links.All(x => x.AbsoluteUri != uri.AbsoluteUri)) links.Add(uri);
            if (links.Count >= MaxLinksPerPage) break;
        }
        return links;
    }

    // ------------------------------------------------------------------
    // Sonuç sayfasını inceleme
    // ------------------------------------------------------------------

    private async Task<(List<DriverCandidate> Files, WebPageHit? Page)> InspectResultAsync(Uri url, CancellationToken token)
    {
        var files = new List<DriverCandidate>();
        var ext = Path.GetExtension(url.LocalPath).ToLowerInvariant();
        if (FileExtensions.Contains(ext))
        {
            files.Add(MakeCandidate(url, url.Host));
            return (files, null);
        }

        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var finalUri = response.RequestMessage?.RequestUri ?? url;
        // Yönlendirmeden sonra da https ve güvenilir sunucu şartı geçerli.
        if (!OemDriverService.IsTrustedHost(finalUri)) return (files, null);

        var mediaType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (!mediaType.Contains("html", StringComparison.OrdinalIgnoreCase)) return (files, null);

        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        var html = await ReadLimitedAsync(stream, MaxPageBytes, token).ConfigureAwait(false);
        var title = Regex.Match(html, @"<title[^>]*>(?<t>.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)
            .Groups["t"].Value;
        title = Regex.Replace(WebUtility.HtmlDecode(title), @"\s+", " ").Trim();

        foreach (var link in ExtractFileLinks(html, finalUri))
            files.Add(MakeCandidate(link, title.Length > 0 ? title : link.Host));
        return (files, files.Count == 0 ? new WebPageHit(finalUri.AbsoluteUri, title) : null);
    }

    private static DriverCandidate MakeCandidate(Uri file, string pageTitle)
    {
        var name = Path.GetFileName(file.LocalPath);
        var ext = Path.GetExtension(name).TrimStart('.').ToUpperInvariant();
        return new DriverCandidate
        {
            Source = DriverSource.Web,
            Title = name,
            Provider = file.Host,
            Class = ext,
            Version = pageTitle.Length > 80 ? pageTitle[..80] + "…" : pageTitle,
            DownloadUrl = file.AbsoluteUri
        };
    }

    private static async Task<string> ReadLimitedAsync(Stream stream, int maxBytes, CancellationToken token)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16384];
        int n;
        while (buffer.Length < maxBytes && (n = await stream.ReadAsync(chunk, token).ConfigureAwait(false)) > 0)
            buffer.Write(chunk, 0, n);
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }
}
