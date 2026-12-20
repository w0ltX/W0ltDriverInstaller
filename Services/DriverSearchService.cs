using System.Management;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace W0ltDriverInstaller.Services;

public enum DriverSource
{
    WindowsUpdate,
    MicrosoftCatalog,
    Local,
    /// <summary>Bilgisayar/anakart üreticisinin resmi sitesi (Dell, HP, Lenovo katalogları).</summary>
    Oem,
    /// <summary>Kullanıcının yapıştırdığı doğrudan indirme bağlantısı.</summary>
    Web
}

/// <summary>Bir arama sonucunda bulunan indirilebilir sürücü.</summary>
public sealed class DriverCandidate
{
    public DriverSource Source { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string Class { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public DateTime? Date { get; init; }
    public long SizeBytes { get; init; }
    public string HardwareId { get; init; } = string.Empty;
    /// <summary>WindowsUpdate: IUpdate COM nesnesi. Catalog: güncelleme GUID'i.</summary>
    public object? Handle { get; init; }
    public string CatalogId { get; init; } = string.Empty;
    /// <summary>Local: sürüklenip bırakılan .inf / .cab dosyası veya klasör yolu.</summary>
    public string LocalPath { get; init; } = string.Empty;
    /// <summary>Oem / Web: doğrudan indirme bağlantısı.</summary>
    public string DownloadUrl { get; init; } = string.Empty;
    /// <summary>Oem: üretici adı (Dell, HP, Lenovo...). İmza sahibi kontrolünde kullanılır.</summary>
    public string Vendor { get; init; } = string.Empty;
    /// <summary>Katalogda yayımlanmışsa MD5 özeti.</summary>
    public string Md5 { get; init; } = string.Empty;
}

/// <summary>Sorunlu (sürücüsü eksik / hatalı) aygıt.</summary>
public sealed class ProblemDevice
{
    public string Name { get; init; } = string.Empty;
    public string PnpClass { get; init; } = string.Empty;
    public int ErrorCode { get; init; }
    public List<string> HardwareIds { get; init; } = [];
}

public sealed record DriverInstallResult(int Succeeded, int Failed, bool RebootRequired);

/// <summary>
/// Microsoft kaynaklarından sürücü arar ve indirir:
///  1) Windows Update Agent (resmi COM API)
///  2) Microsoft Update Catalog (donanım kimliği ile arama)
/// Üretici sitelerinden (Dell/HP/Lenovo) arama ve indirme <see cref="OemDriverService"/> içindedir.
/// </summary>
public sealed class DriverSearchService
{
    private const string CatalogBase = "https://www.catalog.update.microsoft.com";
    private static readonly HttpClient Http = CreateClient();

    private readonly ProcessRunner _runner;
    private readonly LocalizationService _localization;

    public DriverSearchService(ProcessRunner runner, LocalizationService localization)
    {
        _runner = runner;
        _localization = localization;
    }

    public static string DownloadRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "W0ltDriverInstaller", "Downloads");

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("W0ltDriverInstaller", "1.2"));
        return client;
    }

    // ------------------------------------------------------------------
    // 1) Windows Update
    // ------------------------------------------------------------------

    public Task<List<DriverCandidate>> SearchWindowsUpdateAsync(CancellationToken token) => Task.Run(() =>
    {
        token.ThrowIfCancellationRequested();
        var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session")
            ?? throw new InvalidOperationException(_localization.Get("wua_unavailable"));
        dynamic session = Activator.CreateInstance(sessionType)!;
        dynamic searcher = session.CreateUpdateSearcher();
        searcher.ServerSelection = 2; // ssWindowsUpdate: doğrudan Microsoft sunucuları
        dynamic result = searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0");

        var list = new List<DriverCandidate>();
        int count = result.Updates.Count;
        for (var i = 0; i < count; i++)
        {
            token.ThrowIfCancellationRequested();
            dynamic update = result.Updates.Item(i);
            DateTime? date = null;
            try { date = (DateTime)update.DriverVerDate; } catch { /* alan boş olabilir */ }
            long size = 0;
            try { size = Convert.ToInt64((object)update.MaxDownloadSize); } catch { }
            list.Add(new DriverCandidate
            {
                Source = DriverSource.WindowsUpdate,
                Title = SafeString(() => (string)update.Title),
                Provider = SafeString(() => (string)update.DriverProvider),
                Class = SafeString(() => (string)update.DriverClass),
                Version = SafeString(() => (string)update.DriverModel), // model adı
                HardwareId = SafeString(() => (string)update.DriverHardwareID),
                Date = date,
                SizeBytes = size,
                Handle = (object)update
            });
        }
        return list.OrderByDescending(x => x.Date).ToList();
    }, token);

    public Task<DriverInstallResult> DownloadAndInstallWindowsUpdateAsync(
        IReadOnlyList<DriverCandidate> items, bool install, Action<string, string> log,
        IProgress<int> progress, CancellationToken token) => Task.Run(() =>
    {
        var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session")
            ?? throw new InvalidOperationException(_localization.Get("wua_unavailable"));
        dynamic session = Activator.CreateInstance(sessionType)!;
        int ok = 0, failed = 0;
        var reboot = false;

        for (var i = 0; i < items.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var item = items[i];
            try
            {
                dynamic update = item.Handle!;
                if (!(bool)update.EulaAccepted) update.AcceptEula();
                var collection = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl")!)!;
                ((dynamic)collection).Add(update);

                log(_localization.Format("downloading_item", item.Title), "info");
                dynamic downloader = session.CreateUpdateDownloader();
                downloader.Updates = collection;
                dynamic dl = downloader.Download();
                if ((int)dl.ResultCode != 2) // orcSucceeded
                    throw new InvalidOperationException(_localization.Format("wua_result_code", (int)dl.ResultCode));

                if (install)
                {
                    token.ThrowIfCancellationRequested();
                    log(_localization.Format("installing_item", item.Title), "info");
                    dynamic installer = session.CreateUpdateInstaller();
                    installer.Updates = collection;
                    installer.AllowSourcePrompts = false;
                    dynamic ir = installer.Install();
                    var code = (int)ir.ResultCode;
                    if (code != 2 && code != 3)
                        throw new InvalidOperationException(_localization.Format("wua_result_code", code));
                    if ((bool)ir.RebootRequired) reboot = true;
                }
                ok++;
                log(_localization.Format("item_done", item.Title), "success");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                failed++;
                log(_localization.Format("item_failed", item.Title, ex.Message), "error");
            }
            progress.Report((i + 1) * 100 / items.Count);
        }
        return new DriverInstallResult(ok, failed, reboot);
    }, token);

    // ------------------------------------------------------------------
    // 2) Sorunlu aygıtlar + Microsoft Update Catalog
    // ------------------------------------------------------------------

    public Task<List<ProblemDevice>> FindProblemDevicesAsync(CancellationToken token) => Task.Run(() =>
    {
        var devices = new List<ProblemDevice>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, PNPClass, HardwareID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
        foreach (ManagementObject obj in searcher.Get())
        {
            token.ThrowIfCancellationRequested();
            using (obj)
            {
                var code = Convert.ToInt32(obj["ConfigManagerErrorCode"] ?? 0);
                if (code == 22) continue; // kullanıcı tarafından devre dışı bırakılmış
                var ids = (obj["HardwareID"] as string[])?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? [];
                if (ids.Count == 0) continue;
                devices.Add(new ProblemDevice
                {
                    Name = obj["Name"]?.ToString() ?? "?",
                    PnpClass = obj["PNPClass"]?.ToString() ?? string.Empty,
                    ErrorCode = code,
                    HardwareIds = ids
                });
            }
        }
        return devices;
    }, token);

    /// <summary>Donanım kimliğinden (PCI\VEN_xxxx&amp;DEV_xxxx&amp;SUBSYS...) katalog sorgusu üretir.</summary>
    public static string BuildCatalogQuery(string hardwareId)
    {
        var slash = hardwareId.IndexOf('\\');
        var body = slash >= 0 ? hardwareId[(slash + 1)..] : hardwareId;
        var parts = body.Split('&')
            .Where(p => p.StartsWith("VEN_", StringComparison.OrdinalIgnoreCase) ||
                        p.StartsWith("DEV_", StringComparison.OrdinalIgnoreCase) ||
                        p.StartsWith("VID_", StringComparison.OrdinalIgnoreCase) ||
                        p.StartsWith("PID_", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return parts.Length >= 2 ? string.Join("&", parts) : hardwareId;
    }

    public async Task<List<DriverCandidate>> SearchCatalogAsync(string query, CancellationToken token)
    {
        var url = $"{CatalogBase}/Search.aspx?q={Uri.EscapeDataString(query)}";
        var html = await Http.GetStringAsync(url, token).ConfigureAwait(false);
        var results = new List<DriverCandidate>();

        foreach (Match row in Regex.Matches(html,
            @"<tr id=""(?<id>[0-9a-fA-F-]{36})_R\d+""[^>]*>(?<body>.*?)</tr>", RegexOptions.Singleline))
        {
            var id = row.Groups["id"].Value;
            var cells = Regex.Matches(row.Groups["body"].Value, @"<td[^>]*>(?<c>.*?)</td>", RegexOptions.Singleline)
                .Select(m => Clean(m.Groups["c"].Value)).ToList();
            // Sütunlar: [0] onay kutusu/boş, [1] başlık, [2] ürünler, [3] sınıf, [4] tarih, [5] sürüm, [6] boyut
            if (cells.Count < 6) continue;
            var title = cells[1];
            if (string.IsNullOrWhiteSpace(title)) continue;
            DateTime.TryParse(cells[4], System.Globalization.CultureInfo.GetCultureInfo("en-US"),
                System.Globalization.DateTimeStyles.None, out var date);
            results.Add(new DriverCandidate
            {
                Source = DriverSource.MicrosoftCatalog,
                Title = title,
                Provider = cells[2],
                Class = cells[3],
                Date = date == default ? null : date,
                Version = cells[5],
                SizeBytes = cells.Count > 6 ? ParseSize(cells[6]) : 0,
                HardwareId = query,
                CatalogId = id
            });
        }
        return results.OrderByDescending(x => x.Date).Take(40).ToList();
    }

    public async Task<DriverInstallResult> DownloadAndInstallCatalogAsync(
        IReadOnlyList<DriverCandidate> items, bool install, Action<string, string> log,
        IProgress<int> progress, CancellationToken token)
    {
        int ok = 0, failed = 0;
        var reboot = false;
        Directory.CreateDirectory(DownloadRoot);

        for (var i = 0; i < items.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var item = items[i];
            try
            {
                log(_localization.Format("downloading_item", item.Title), "info");
                var cab = await DownloadCatalogFileAsync(item, token, new Progress<double>(p =>
                    progress.Report((int)((i + p) * 100 / items.Count)))).ConfigureAwait(false);
                VerifyMicrosoftSignature(cab, log);
                log(_localization.Format("download_saved", cab), "success");

                if (install)
                {
                    var folder = Path.Combine(Path.GetDirectoryName(cab)!, Path.GetFileNameWithoutExtension(cab));
                    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
                    Directory.CreateDirectory(folder);

                    log(_localization.Format("extracting_item", item.Title), "info");
                    var expand = await _runner.RunAsync("expand.exe", ["-F:*", cab, folder],
                        (line, _) => log(line, "info"), token).ConfigureAwait(false);
                    if (!expand.Success)
                        throw new InvalidOperationException(_localization.Format("expand_failed", expand.ExitCode));

                    log(_localization.Format("installing_item", item.Title), "info");
                    var pnp = await _runner.RunAsync("pnputil.exe",
                        ["/add-driver", Path.Combine(folder, "*.inf"), "/subdirs", "/install"],
                        (line, _) => log(line, "info"), token).ConfigureAwait(false);
                    if (!pnp.Success && pnp.ExitCode != 3010) // 3010 = yeniden başlatma gerekli
                        throw new InvalidOperationException(_localization.Format("pnputil_failed", pnp.ExitCode));
                    if (pnp.ExitCode == 3010) reboot = true;
                }
                ok++;
                log(_localization.Format("item_done", item.Title), "success");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                failed++;
                log(_localization.Format("item_failed", item.Title, ex.Message), "error");
            }
            progress.Report((i + 1) * 100 / items.Count);
        }
        return new DriverInstallResult(ok, failed, reboot);
    }

    // ------------------------------------------------------------------
    // 3) Yerel dosyalar (sürükle-bırak ile eklenen .inf / .cab / klasör)
    // ------------------------------------------------------------------

    public async Task<DriverInstallResult> InstallLocalAsync(IReadOnlyList<DriverCandidate> items,
        Action<string, string> log, IProgress<int> progress, CancellationToken token)
    {
        int ok = 0, failed = 0;
        var reboot = false;
        for (var i = 0; i < items.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var item = items[i];
            try
            {
                var path = item.LocalPath;
                string[] args;
                if (Directory.Exists(path))
                {
                    if (!Directory.EnumerateFiles(path, "*.inf", SearchOption.AllDirectories).Any())
                        throw new InvalidOperationException(_localization.Format("no_inf_found", path));
                    args = ["/add-driver", Path.Combine(path, "*.inf"), "/subdirs", "/install"];
                }
                else if (path.EndsWith(".inf", StringComparison.OrdinalIgnoreCase))
                {
                    args = ["/add-driver", path, "/install"];
                }
                else if (path.EndsWith(".cab", StringComparison.OrdinalIgnoreCase))
                {
                    var folder = Path.Combine(DownloadRoot, "local_" + Path.GetFileNameWithoutExtension(path) + "_" + Guid.NewGuid().ToString("N")[..8]);
                    Directory.CreateDirectory(folder);
                    log(_localization.Format("extracting_item", item.Title), "info");
                    var expand = await _runner.RunAsync("expand.exe", ["-F:*", path, folder],
                        (line, _) => log(line, "info"), token).ConfigureAwait(false);
                    if (!expand.Success)
                        throw new InvalidOperationException(_localization.Format("expand_failed", expand.ExitCode));
                    args = ["/add-driver", Path.Combine(folder, "*.inf"), "/subdirs", "/install"];
                }
                else
                {
                    throw new InvalidOperationException(_localization.Format("untrusted_file", Path.GetFileName(path)));
                }

                log(_localization.Format("installing_item", item.Title), "info");
                var pnp = await _runner.RunAsync("pnputil.exe", args, (line, _) => log(line, "info"), token).ConfigureAwait(false);
                if (!pnp.Success && pnp.ExitCode != 3010)
                    throw new InvalidOperationException(_localization.Format("pnputil_failed", pnp.ExitCode));
                if (pnp.ExitCode == 3010) reboot = true;
                ok++;
                log(_localization.Format("item_done", item.Title), "success");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                failed++;
                log(_localization.Format("item_failed", item.Title, ex.Message), "error");
            }
            progress.Report((i + 1) * 100 / items.Count);
        }
        return new DriverInstallResult(ok, failed, reboot);
    }

    private async Task<string> DownloadCatalogFileAsync(DriverCandidate item, CancellationToken token, IProgress<double> progress)
    {
        var id = item.CatalogId;
        var payload = $"[{{\"size\":0,\"languages\":\"\",\"uidInfo\":\"{id}\",\"updateID\":\"{id}\"}}]";
        using var content = new FormUrlEncodedContent([new KeyValuePair<string, string>("updateIDs", payload)]);
        using var response = await Http.PostAsync($"{CatalogBase}/DownloadDialog.aspx", content, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);

        var match = Regex.Match(html, @"downloadInformation\[\d+\]\.files\[\d+\]\.url\s*=\s*'(?<u>[^']+)'");
        if (!match.Success) throw new InvalidOperationException(_localization.Get("catalog_no_url"));
        var fileUrl = new Uri(match.Groups["u"].Value);

        // Yalnızca Microsoft'un dağıtım sunucularından indir.
        var host = fileUrl.Host;
        if (fileUrl.Scheme != Uri.UriSchemeHttps ||
            !(host.EndsWith(".microsoft.com", StringComparison.OrdinalIgnoreCase) ||
              host.EndsWith(".windowsupdate.com", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException(_localization.Format("untrusted_host", host));

        var fileName = Regex.Replace(Path.GetFileName(fileUrl.LocalPath), @"[^\w.\-]", "_");
        if (!fileName.EndsWith(".cab", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(_localization.Format("untrusted_file", fileName));
        var target = Path.Combine(DownloadRoot, $"{id[..8]}_{fileName}");

        using var file = await Http.GetAsync(fileUrl, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        file.EnsureSuccessStatusCode();
        var total = file.Content.Headers.ContentLength ?? -1;
        await using var input = await file.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        await using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        var buffer = new byte[81920];
        long read = 0;
        int n;
        while ((n = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
            read += n;
            if (total > 0) progress.Report(read / (double)total);
        }
        return target;
    }

    private void VerifyMicrosoftSignature(string path, Action<string, string> log)
    {
        X509Certificate2? cert = null;
        try
        {
            cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            // İmza okunamadı. Windows, imzasız sürücü paketlerini pnputil aşamasında zaten reddeder.
            log(_localization.Get("signature_unreadable"), "warning");
            return;
        }
        using (cert)
        {
            if (!cert.Subject.Contains("Microsoft", StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(path);
                throw new InvalidOperationException(_localization.Format("bad_signature", cert.Subject));
            }
        }
    }

    // ------------------------------------------------------------------
    // Yardımcılar
    // ------------------------------------------------------------------

    private static string SafeString(Func<string> getter)
    {
        try { return getter() ?? string.Empty; } catch { return string.Empty; }
    }

    private static string Clean(string html)
    {
        var text = Regex.Replace(html, "<.*?>", " ", RegexOptions.Singleline);
        text = System.Net.WebUtility.HtmlDecode(text).Replace('\u00A0', ' ');
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private static long ParseSize(string text)
    {
        var m = Regex.Match(text, @"(?<n>[\d.,]+)\s*(?<u>KB|MB|GB)", RegexOptions.IgnoreCase);
        if (!m.Success) return 0;
        if (!double.TryParse(m.Groups["n"].Value.Replace(",", ""), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var value)) return 0;
        return (long)(value * m.Groups["u"].Value.ToUpperInvariant() switch { "KB" => 1024d, "MB" => 1048576d, _ => 1073741824d });
    }
}
