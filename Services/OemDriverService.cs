using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Management;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace W0ltDriverInstaller.Services;

public enum OemVendor { Unknown, Dell, Hp, Lenovo, Asus, Msi, Acer, Gigabyte, Samsung, Casper, Monster, Toshiba, Huawei }

/// <summary>Bu bilgisayarın üretici / model bilgisi (WMI).</summary>
public sealed record OemInfo(OemVendor Vendor, string Manufacturer, string Model,
    string SystemId, string BoardId, string MachineType, string Serial)
{
    public string Display => string.IsNullOrWhiteSpace(Model) ? Manufacturer : $"{Manufacturer} {Model}".Trim();
    public string VendorName => Vendor switch { OemVendor.Hp => "HP", OemVendor.Unknown => Manufacturer, _ => Vendor.ToString() };
}

/// <summary>
/// Bilgisayar üreticisinin resmi sitesinden sürücü bulur ve indirir.
///  - Dell, HP, Lenovo: üreticinin herkese açık sürücü paketi kataloğu model koduyla taranır.
///  - Diğer markalar ve donanım kimliği araması: resmi destek sayfası / web araması tarayıcıda açılır.
///  - Yapıştırılan doğrudan bağlantılar: https zorunlu; .exe dosyalarında geçerli Authenticode imzası zorunlu;
///    .cab/.zip paketlerini Windows imza denetimiyle pnputil kurar.
/// </summary>
public sealed class OemDriverService
{
    private const string DellCatalogUrl = "https://downloads.dell.com/catalog/DriverPackCatalog.cab";
    private const string HpCatalogUrl = "https://ftp.hp.com/pub/caps-softpaq/cmit/HPClientDriverPackCatalog.cab";
    private const string LenovoCatalogUrl = "https://download.lenovo.com/cdrt/td/catalogv2.xml";

    private static readonly string[] TrustedSuffixes =
    [
        ".dell.com", ".hp.com", ".lenovo.com", ".asus.com", ".msi.com", ".acer.com", ".gigabyte.com",
        ".samsung.com", ".dynabook.com", ".huawei.com", ".casper.com.tr", ".monsternotebook.com.tr",
        ".intel.com", ".amd.com", ".nvidia.com", ".microsoft.com", ".windowsupdate.com",
        ".realtek.com", ".qualcomm.com", ".mediatek.com", ".broadcom.com", ".ftdichip.com", ".silabs.com"
    ];

    private static readonly HttpClient Http = CreateClient();

    private readonly ProcessRunner _runner;
    private readonly LocalizationService _localization;

    public OemDriverService(ProcessRunner runner, LocalizationService localization)
    {
        _runner = runner;
        _localization = localization;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 5 })
        { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("W0ltDriverInstaller", "1.2"));
        return client;
    }

    // ------------------------------------------------------------------
    // Bilgisayar bilgisi
    // ------------------------------------------------------------------

    public static Task<OemInfo> DetectAsync() => Task.Run(DetectOemInfo);

    public static OemInfo DetectOemInfo()
    {
        var csManufacturer = Wmi("Win32_ComputerSystem", "Manufacturer");
        var csModel = Wmi("Win32_ComputerSystem", "Model");
        var sku = Wmi("Win32_ComputerSystem", "SystemSKUNumber");
        var productName = Wmi("Win32_ComputerSystemProduct", "Name");
        var productVersion = Wmi("Win32_ComputerSystemProduct", "Version");
        var boardManufacturer = Wmi("Win32_BaseBoard", "Manufacturer");
        var boardProduct = Wmi("Win32_BaseBoard", "Product");
        var serial = Wmi("Win32_BIOS", "SerialNumber");

        var vendor = IsPlaceholder(csManufacturer) ? OemVendor.Unknown : ParseVendor(csManufacturer);
        var manufacturer = csManufacturer;
        var model = csModel;
        if (vendor == OemVendor.Unknown)
        {
            // Montaj (özel) bilgisayarlarda üretici bilgisi anakart üreticisidir.
            vendor = ParseVendor(boardManufacturer);
            manufacturer = IsPlaceholder(boardManufacturer) ? csManufacturer : boardManufacturer;
            model = IsPlaceholder(boardProduct) ? csModel : boardProduct;
        }
        if (IsPlaceholder(model)) model = string.Empty;

        var machineType = string.Empty;
        if (vendor == OemVendor.Lenovo)
        {
            var source = !IsPlaceholder(productName) ? productName : csModel;
            if (source.Length >= 4) machineType = source[..4].ToUpperInvariant();
            if (!IsPlaceholder(productVersion)) model = productVersion;
        }
        return new OemInfo(vendor, manufacturer, model, IsPlaceholder(sku) ? string.Empty : sku.Trim(),
            IsPlaceholder(boardProduct) ? string.Empty : boardProduct.Trim(), machineType,
            IsPlaceholder(serial) ? string.Empty : serial.Trim());
    }

    private static string Wmi(string className, string property)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT {property} FROM {className}");
            foreach (ManagementObject obj in searcher.Get())
                using (obj)
                {
                    var value = obj[property]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(value)) return value;
                }
        }
        catch (Exception ex) when (ex is ManagementException or System.Runtime.InteropServices.COMException or UnauthorizedAccessException)
        {
            // WMI okunamadı; boş değer döner.
        }
        return string.Empty;
    }

    private static bool IsPlaceholder(string value) =>
        string.IsNullOrWhiteSpace(value) || Regex.IsMatch(value.Trim(),
            @"^(to be filled|default string|system (manufacturer|product name|serial number|version)|not applicable|not specified|none|o\.?e\.?m\.?$|0+$|unknown|type1)",
            RegexOptions.IgnoreCase);

    private static OemVendor ParseVendor(string text)
    {
        var t = (text ?? string.Empty).ToLowerInvariant();
        if (t.Contains("dell")) return OemVendor.Dell;
        if (t.Contains("hewlett") || Regex.IsMatch(t, @"\bhp\b")) return OemVendor.Hp;
        if (t.Contains("lenovo")) return OemVendor.Lenovo;
        if (t.Contains("asus")) return OemVendor.Asus;
        if (t.Contains("micro-star") || Regex.IsMatch(t, @"\bmsi\b")) return OemVendor.Msi;
        if (t.Contains("acer")) return OemVendor.Acer;
        if (t.Contains("gigabyte")) return OemVendor.Gigabyte;
        if (t.Contains("samsung")) return OemVendor.Samsung;
        if (t.Contains("casper")) return OemVendor.Casper;
        if (t.Contains("monster")) return OemVendor.Monster;
        if (t.Contains("toshiba") || t.Contains("dynabook")) return OemVendor.Toshiba;
        if (t.Contains("huawei")) return OemVendor.Huawei;
        return OemVendor.Unknown;
    }

    public static bool HasCatalog(OemVendor vendor) => vendor is OemVendor.Dell or OemVendor.Hp or OemVendor.Lenovo;

    // ------------------------------------------------------------------
    // Tarayıcıda açılacak adresler
    // ------------------------------------------------------------------

    /// <summary>Üreticinin resmi destek/sürücü sayfası (varsa seri numarasıyla).</summary>
    public static string BuildSupportUrl(OemInfo info)
    {
        if (info.Vendor == OemVendor.Dell && info.Serial.Length > 0)
            return $"https://www.dell.com/support/home/en-us/product-support/servicetag/{Uri.EscapeDataString(info.Serial)}/drivers";
        if (info.Vendor == OemVendor.Lenovo && info.Serial.Length > 0)
            return $"https://pcsupport.lenovo.com/products/{Uri.EscapeDataString(info.Serial)}";

        var domain = info.Vendor switch
        {
            OemVendor.Dell => "dell.com",
            OemVendor.Hp => "support.hp.com",
            OemVendor.Lenovo => "pcsupport.lenovo.com",
            OemVendor.Asus => "asus.com",
            OemVendor.Msi => "msi.com",
            OemVendor.Acer => "acer.com",
            OemVendor.Gigabyte => "gigabyte.com",
            OemVendor.Samsung => "samsung.com",
            OemVendor.Casper => "casper.com.tr",
            OemVendor.Monster => "monsternotebook.com.tr",
            OemVendor.Toshiba => "dynabook.com",
            OemVendor.Huawei => "consumer.huawei.com",
            _ => string.Empty
        };
        var query = $"{info.Manufacturer} {info.Model} driver download";
        if (domain.Length > 0) query += $" site:{domain}";
        return "https://www.google.com/search?q=" + Uri.EscapeDataString(query);
    }

    /// <summary>Donanım kimliği için web arama adresleri (genel arama + PCI/USB kimlik veritabanı).</summary>
    public static IReadOnlyList<string> BuildHardwareIdSearchUrls(string hardwareId)
    {
        var urls = new List<string>
        {
            "https://www.google.com/search?q=" + Uri.EscapeDataString(hardwareId + " driver")
        };
        var ven = Regex.Match(hardwareId, @"VEN_([0-9A-F]{4})", RegexOptions.IgnoreCase);
        var dev = Regex.Match(hardwareId, @"DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase);
        var vid = Regex.Match(hardwareId, @"VID_([0-9A-F]{4})", RegexOptions.IgnoreCase);
        var pid = Regex.Match(hardwareId, @"PID_([0-9A-F]{4})", RegexOptions.IgnoreCase);
        if (ven.Success && dev.Success)
            urls.Add($"https://devicehunt.com/search/type/pci/vendor/{ven.Groups[1].Value}/device/{dev.Groups[1].Value}");
        else if (vid.Success && pid.Success)
            urls.Add($"https://devicehunt.com/search/type/usb/vendor/{vid.Groups[1].Value}/device/{pid.Groups[1].Value}");
        return urls;
    }

    // ------------------------------------------------------------------
    // Güvenilir sunucu denetimi
    // ------------------------------------------------------------------

    public static bool IsTrustedHost(Uri uri)
    {
        if (uri.Scheme != Uri.UriSchemeHttps) return false;
        var host = uri.Host;
        return TrustedSuffixes.Any(s => host.EndsWith(s, StringComparison.OrdinalIgnoreCase) ||
                                        host.Equals(s.TrimStart('.'), StringComparison.OrdinalIgnoreCase));
    }

    // ------------------------------------------------------------------
    // Katalog araması (Dell / HP / Lenovo)
    // ------------------------------------------------------------------

    public async Task<List<DriverCandidate>> SearchAsync(OemInfo info, Action<string, string> log, CancellationToken token)
    {
        log(_localization.Format("oem_catalog_loading", info.VendorName), "info");
        var found = info.Vendor switch
        {
            OemVendor.Dell => await SearchDellAsync(info, token).ConfigureAwait(false),
            OemVendor.Hp => await SearchHpAsync(info, token).ConfigureAwait(false),
            OemVendor.Lenovo => await SearchLenovoAsync(info, token).ConfigureAwait(false),
            _ => new List<DriverCandidate>()
        };
        return found.OrderByDescending(x => x.Class.Contains(OsTag(), StringComparison.Ordinal) ? 1 : 0)
            .ThenByDescending(x => x.Date).Take(8).ToList();
    }

    private static string OsTag() => Environment.OSVersion.Version.Build >= 22000 ? "11" : "10";

    private async Task<List<DriverCandidate>> SearchDellAsync(OemInfo info, CancellationToken token)
    {
        if (info.SystemId.Length == 0 && info.Model.Length == 0) return [];
        var doc = await LoadCatalogAsync(DellCatalogUrl, token).ConfigureAwait(false);
        var baseHost = Attr(doc.Root!, "baseLocation");
        if (string.IsNullOrWhiteSpace(baseHost)) baseHost = "downloads.dell.com";
        baseHost = baseHost.Replace("https://", "", StringComparison.OrdinalIgnoreCase).Trim('/');

        var list = new List<DriverCandidate>();
        foreach (var pkg in Els(doc, "DriverPackage"))
        {
            token.ThrowIfCancellationRequested();
            var path = Attr(pkg, "path");
            if (path.Length == 0) continue;
            if (Attr(pkg, "type").Contains("winpe", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("winpe", StringComparison.OrdinalIgnoreCase)) continue;
            if (!(path.EndsWith(".cab", StringComparison.OrdinalIgnoreCase) ||
                  path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))) continue;

            var matches = Els(pkg, "Model").Any(m =>
                info.SystemId.Length > 0
                    ? Attr(m, "systemID").Equals(info.SystemId, StringComparison.OrdinalIgnoreCase)
                    : Attr(m, "name").Equals(info.Model, StringComparison.OrdinalIgnoreCase));
            if (!matches) continue;

            var osCodes = Els(pkg, "OperatingSystem").Select(o => Attr(o, "osCode")).ToList();
            var osText = osCodes.Count == 0 ? string.Empty : string.Join(", ", osCodes.Distinct());
            var display = Els(pkg, "Display").FirstOrDefault()?.Value.Trim();
            DateTime.TryParse(Attr(pkg, "dateTime"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
            long.TryParse(Attr(pkg, "size"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size);
            var version = Attr(pkg, "vendorVersion");
            if (version.Length == 0) version = Attr(pkg, "dellVersion");

            list.Add(new DriverCandidate
            {
                Source = DriverSource.Oem,
                Vendor = "Dell",
                Title = string.IsNullOrWhiteSpace(display) ? Path.GetFileName(path) : display!,
                Provider = info.Display,
                Class = ("Driver Pack " + osText).Trim().Replace("Windows", "Win"),
                Version = version,
                Date = date == default ? null : date,
                SizeBytes = size,
                HardwareId = info.SystemId,
                DownloadUrl = $"https://{baseHost}/{path.TrimStart('/')}",
                Md5 = Attr(pkg, "hashMD5")
            });
        }
        return list;
    }

    private async Task<List<DriverCandidate>> SearchHpAsync(OemInfo info, CancellationToken token)
    {
        if (info.BoardId.Length == 0) return [];
        var doc = await LoadCatalogAsync(HpCatalogUrl, token).ConfigureAwait(false);
        var list = new List<DriverCandidate>();

        foreach (var entry in doc.Descendants().Where(e => e.HasElements &&
                     e.Elements().Any(c => c.Name.LocalName.Equals("Url", StringComparison.OrdinalIgnoreCase))))
        {
            token.ThrowIfCancellationRequested();
            var fields = new Dictionary<string, string>();
            foreach (var a in entry.Attributes()) fields.TryAdd(a.Name.LocalName.ToLowerInvariant(), a.Value.Trim());
            foreach (var c in entry.Elements()) fields.TryAdd(c.Name.LocalName.ToLowerInvariant(), c.Value.Trim());

            var url = fields.GetValueOrDefault("url", string.Empty);
            if (url.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase)) url = "https://" + url[6..];
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url.TrimStart('/');
            if (!url.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;

            var ids = fields.Where(kv => kv.Key.Contains("sysid") || kv.Key.Contains("systemid") || kv.Key.Contains("platform"))
                .SelectMany(kv => kv.Value.Split(new[] { ',', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries));
            if (!ids.Any(x => x.Equals(info.BoardId, StringComparison.OrdinalIgnoreCase))) continue;

            var osText = string.Join(" ", fields.Where(kv => kv.Key.Contains("os")).Select(kv => kv.Value));
            var name = new[] { "name", "softpaqname", "title", "systemname" }
                .Select(k => fields.GetValueOrDefault(k, string.Empty)).FirstOrDefault(v => v.Length > 0) ?? Path.GetFileName(url);
            var dateText = fields.Where(kv => kv.Key.Contains("date")).Select(kv => kv.Value).FirstOrDefault() ?? string.Empty;
            DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
            long.TryParse(Regex.Replace(fields.GetValueOrDefault("size", string.Empty), @"[^\d]", ""),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var size);

            list.Add(new DriverCandidate
            {
                Source = DriverSource.Oem,
                Vendor = "HP",
                Title = name,
                Provider = info.Display,
                Class = ("Driver Pack " + (osText.Contains("11") ? "Win11" : osText.Contains("10") ? "Win10" : string.Empty)).Trim(),
                Version = fields.GetValueOrDefault("version", string.Empty),
                Date = date == default ? null : date,
                SizeBytes = size,
                HardwareId = info.BoardId,
                DownloadUrl = url
            });
        }
        return list;
    }

    private async Task<List<DriverCandidate>> SearchLenovoAsync(OemInfo info, CancellationToken token)
    {
        if (info.MachineType.Length == 0) return [];
        var doc = await LoadCatalogAsync(LenovoCatalogUrl, token).ConfigureAwait(false);
        var list = new List<DriverCandidate>();

        foreach (var model in Els(doc, "Model"))
        {
            token.ThrowIfCancellationRequested();
            if (!Els(model, "Type").Any(t => t.Value.Trim().Equals(info.MachineType, StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var pack in Els(model, "SCCM"))
            {
                var url = pack.Value.Trim();
                if (!url.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                var os = Attr(pack, "os");
                var version = Attr(pack, "version");
                DateTime.TryParse(Attr(pack, "date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
                list.Add(new DriverCandidate
                {
                    Source = DriverSource.Oem,
                    Vendor = "Lenovo",
                    Title = $"{Attr(model, "name")} - {os} {version}".Trim(' ', '-'),
                    Provider = info.Display,
                    Class = "Driver Pack " + os.Replace("win", "Win"),
                    Version = version,
                    Date = date == default ? null : date,
                    HardwareId = info.MachineType,
                    DownloadUrl = url
                });
            }
        }
        return list;
    }

    private async Task<XDocument> LoadCatalogAsync(string url, CancellationToken token)
    {
        var uri = new Uri(url);
        var fileName = Path.GetFileName(uri.LocalPath);
        var dir = Path.Combine(DriverSearchService.DownloadRoot, "catalogs", Path.GetFileNameWithoutExtension(fileName));
        Directory.CreateDirectory(dir);

        string XmlPath() => Directory.EnumerateFiles(dir, "*.xml").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault() ?? string.Empty;
        var existing = XmlPath();
        var fresh = existing.Length > 0 && DateTime.UtcNow - File.GetLastWriteTimeUtc(existing) < TimeSpan.FromHours(12);
        if (!fresh)
        {
            var downloaded = Path.Combine(dir, fileName);
            await DownloadFileAsync(uri, downloaded, requireTrustedHost: true, token, null).ConfigureAwait(false);
            if (fileName.EndsWith(".cab", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var old in Directory.EnumerateFiles(dir, "*.xml")) File.Delete(old);
                var expand = await _runner.RunAsync("expand.exe", ["-F:*", downloaded, dir], null, token).ConfigureAwait(false);
                if (!expand.Success)
                    throw new InvalidOperationException(_localization.Format("expand_failed", expand.ExitCode));
            }
        }
        var xmlPath = XmlPath();
        if (xmlPath.Length == 0) throw new InvalidOperationException(_localization.Get("oem_catalog_invalid"));

        return await Task.Run(() =>
        {
            using var stream = File.OpenRead(xmlPath);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true
            });
            return XDocument.Load(reader);
        }, token).ConfigureAwait(false);
    }

    private static string Attr(XElement element, string name) =>
        element.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value.Trim() ?? string.Empty;

    private static IEnumerable<XElement> Els(XContainer container, string name) =>
        container.Descendants().Where(e => e.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));

    // ------------------------------------------------------------------
    // İndirme ve kurulum (Oem + Web)
    // ------------------------------------------------------------------

    public async Task<DriverInstallResult> DownloadAndInstallAsync(IReadOnlyList<DriverCandidate> items, bool install,
        Action<string, string> log, IProgress<int> progress, CancellationToken token)
    {
        int ok = 0, failed = 0;
        var reboot = false;
        var root = Path.Combine(DriverSearchService.DownloadRoot, "oem");
        Directory.CreateDirectory(root);

        for (var i = 0; i < items.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var item = items[i];
            try
            {
                if (!Uri.TryCreate(item.DownloadUrl, UriKind.Absolute, out var uri))
                    throw new InvalidOperationException(_localization.Format("url_invalid", item.DownloadUrl));
                if (uri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidOperationException(_localization.Format("url_not_https", item.DownloadUrl));
                var requireTrusted = item.Source == DriverSource.Oem;
                if (requireTrusted && !IsTrustedHost(uri))
                    throw new InvalidOperationException(_localization.Format("untrusted_host", uri.Host));

                var fileName = Regex.Replace(Path.GetFileName(uri.LocalPath), @"[^\w.\-]", "_");
                var ext = Path.GetExtension(fileName).ToLowerInvariant();
                if (ext is not (".cab" or ".zip" or ".exe"))
                    throw new InvalidOperationException(_localization.Format("untrusted_file", fileName.Length > 0 ? fileName : uri.Host));
                var target = Path.Combine(root, $"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(item.DownloadUrl)))[..8]}_{fileName}");

                log(_localization.Format("downloading_item", item.Title), "info");
                var index = i;
                await DownloadFileAsync(uri, target, requireTrusted, token,
                    new Progress<double>(p => progress.Report((int)((index + p) * 100 / items.Count)))).ConfigureAwait(false);

                if (item.Md5.Length > 0)
                {
                    await using var stream = File.OpenRead(target);
                    var hash = Convert.ToHexString(await MD5.HashDataAsync(stream, token).ConfigureAwait(false));
                    if (!hash.Equals(item.Md5, StringComparison.OrdinalIgnoreCase))
                    {
                        stream.Close();
                        File.Delete(target);
                        throw new InvalidOperationException(_localization.Get("hash_mismatch"));
                    }
                }
                if (ext == ".exe") VerifyInstallerSignature(target, item, log);
                log(_localization.Format("download_saved", target), "success");

                if (install) reboot |= await InstallDownloadedAsync(target, ext, item, log, token).ConfigureAwait(false);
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

    private void VerifyInstallerSignature(string path, DriverCandidate item, Action<string, string> log)
    {
        if (!AuthenticodeVerifier.IsTrusted(path, out var subject))
        {
            File.Delete(path);
            throw new InvalidOperationException(_localization.Format("installer_unsigned", Path.GetFileName(path)));
        }
        if (item.Source == DriverSource.Oem)
        {
            var tokens = item.Vendor switch
            {
                "Dell" => new[] { "Dell" },
                "HP" => new[] { "HP Inc", "Hewlett" },
                "Lenovo" => new[] { "Lenovo" },
                _ => Array.Empty<string>()
            };
            if (tokens.Length > 0 && !tokens.Any(t => subject.Contains(t, StringComparison.OrdinalIgnoreCase)))
            {
                File.Delete(path);
                throw new InvalidOperationException(_localization.Format("installer_vendor_mismatch", subject));
            }
        }
        log(_localization.Format("signature_ok", subject), "info");
    }

    /// <summary>Paketi açıp pnputil ile kurar. Yeniden başlatma gerekiyorsa true döner.</summary>
    private async Task<bool> InstallDownloadedAsync(string file, string ext, DriverCandidate item,
        Action<string, string> log, CancellationToken token)
    {
        var knownExtractor = item.Source == DriverSource.Oem && item.Vendor is "Lenovo" or "HP";
        if (ext == ".exe" && !knownExtractor)
        {
            // Bu üreticinin sessiz kurulum anahtarları bilinmiyor: imzası doğrulanmış kurulum programını kullanıcı yönetimiyle başlat.
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            log(_localization.Format("installer_launched", Path.GetFileName(file)), "warning");
            return false;
        }

        var folder = Path.Combine(Path.GetDirectoryName(file)!, Path.GetFileNameWithoutExtension(file));
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(folder);

        log(_localization.Format("extracting_item", item.Title), "info");
        switch (ext)
        {
            case ".cab":
                var expand = await _runner.RunAsync("expand.exe", ["-F:*", file, folder],
                    (line, _) => log(line, "info"), token).ConfigureAwait(false);
                if (!expand.Success)
                    throw new InvalidOperationException(_localization.Format("expand_failed", expand.ExitCode));
                break;
            case ".zip":
                await Task.Run(() => ZipFile.ExtractToDirectory(file, folder), token).ConfigureAwait(false);
                break;
            default:
                var arguments = item.Vendor == "Lenovo"
                    ? $"/VERYSILENT /DIR=\"{folder}\" /EXTRACT=YES"
                    : $"-pdf -f\"{folder}\" -s -e";
                var code = await RunExtractorAsync(file, arguments, token).ConfigureAwait(false);
                if (code != 0)
                    throw new InvalidOperationException(_localization.Format("oem_extract_failed", code));
                break;
        }

        if (!Directory.EnumerateFiles(folder, "*.inf", SearchOption.AllDirectories).Any())
            throw new InvalidOperationException(_localization.Format("no_inf_found", folder));

        log(_localization.Format("installing_item", item.Title), "info");
        var pnp = await _runner.RunAsync("pnputil.exe",
            ["/add-driver", Path.Combine(folder, "*.inf"), "/subdirs", "/install"],
            (line, _) => log(line, "info"), token).ConfigureAwait(false);
        if (!pnp.Success && pnp.ExitCode != 3010)
            throw new InvalidOperationException(_localization.Format("pnputil_failed", pnp.ExitCode));
        return pnp.ExitCode == 3010;
    }

    private static async Task<int> RunExtractorAsync(string exe, string arguments, CancellationToken token)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = exe, Arguments = arguments, UseShellExecute = false, CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(exe)!
            }
        };
        process.Start();
        using var registration = token.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        });
        await process.WaitForExitAsync(token).ConfigureAwait(false);
        return process.ExitCode;
    }

    private async Task DownloadFileAsync(Uri url, string target, bool requireTrustedHost, CancellationToken token,
        IProgress<double>? progress)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        // Yönlendirmeden sonra da https ve (gerekiyorsa) güvenilir sunucu şartı geçerli.
        var finalUri = response.RequestMessage?.RequestUri ?? url;
        if (finalUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException(_localization.Format("url_not_https", finalUri));
        if (requireTrustedHost && !IsTrustedHost(finalUri))
            throw new InvalidOperationException(_localization.Format("untrusted_host", finalUri.Host));

        var total = response.Content.Headers.ContentLength ?? -1;
        await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        await using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        var buffer = new byte[81920];
        long read = 0;
        int n;
        while ((n = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
            read += n;
            if (total > 0) progress?.Report(read / (double)total);
        }
    }
}
