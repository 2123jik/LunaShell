using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public static class WebContentFilter
    {
        public const string DefaultBlockedDomains =
            "mayonez.jp\ntrans-suite.jp\nkurashi-no.jp\ntap-biz.jp\neigobu.jp\n" +
            "meaning-book.com\nmeaning.jp\nkotonohaweb.net\nword-dictionary.jp\n" +
            "chigai-allguide.com\nproverb-encyclopedia.com\ndomani.shogakukan.co.jp\n" +
            "oggi.jp\nprecious.jp\ncancam.jp\ncareer-picks.com\nboxil.jp\n" +
            "ferret-plus.com\npinterest.com\npinterest.jp";

        private static readonly string[] AdNetworkHosts =
        {
            "doubleclick.net", "googlesyndication.com", "googleadservices.com",
            "adservice.google.com", "adservice.google.co.jp", "criteo.com", "criteo.net",
            "taboola.com", "outbrain.com", "adnxs.com", "amazon-adsystem.com",
            "microad.jp", "microad.net", "geniee.jp", "i-mobile.co.jp", "imobile.co.jp",
            "nend.net", "fluct.jp", "adingo.jp", "popin.cc", "yads.c.yimg.jp",
            "yads.yjtag.yahoo.co.jp", "logly.co.jp", "glossom.co.jp", "fout.jp",
            "rubiconproject.com", "pubmatic.com", "openx.net", "casalemedia.com",
            "scorecardresearch.com", "quantserve.com", "adsafeprotected.com"
        };

        public static event Action BlockedDomainsChanged;

        public static string BuildSearchUrl(string engine, string query)
        {
            string q = Uri.EscapeDataString((query ?? "").Trim());
            switch (engine)
            {
                case "google_clean":
                    return $"https://www.google.co.jp/search?q={q}+(site:kotobank.jp+OR+site:weblio.jp+OR+site:dic.pixiv.net+OR+site:ja.wikipedia.org+OR+site:ja.wiktionary.org+OR+site:detail.chiebukuro.yahoo.co.jp)&udm=14";
                case "ddg":
                    return $"https://html.duckduckgo.com/html/?q={q}";
                case "startpage":
                    return $"https://www.startpage.com/sp/search?query={q}";
                case "searx":
                    return $"https://searx.be/search?q={q}";
                case "custom":
                {
                    string tpl = (SharedWebViewEnv.Config.CustomSearchUrl ?? "").Trim();
                    if (string.IsNullOrEmpty(tpl))
                        return $"https://www.google.co.jp/search?q={q}&udm=14&hl=ja";
                    return tpl.Contains("{q}", StringComparison.Ordinal) ? tpl.Replace("{q}", q) : tpl + q;
                }
                default:
                    return $"https://www.google.co.jp/search?q={q}&udm=14&hl=ja";
            }
        }

        public static List<string> GetBlockedDomainList()
        {
            string raw = SharedWebViewEnv.Config.WebBlockedDomains ?? "";
            return raw.Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().TrimStart('.').ToLowerInvariant())
                .Where(x => !string.IsNullOrWhiteSpace(x) && !x.StartsWith("#"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static void AddBlockedDomain(string domain)
        {
            domain = (domain ?? "").Trim().TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(domain)) return;
            var list = GetBlockedDomainList();
            if (list.Contains(domain, StringComparer.OrdinalIgnoreCase)) return;
            list.Add(domain);
            SharedWebViewEnv.Config.WebBlockedDomains = string.Join(Environment.NewLine, list);
            SharedWebViewEnv.SaveConfig();
            AppLog.Write($"[网页净化] 已拉黑域名: {domain}");
            BlockedDomainsChanged?.Invoke();
        }

        private static bool HostMatches(string host, string pattern) =>
            host.Equals(pattern, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + pattern, StringComparison.OrdinalIgnoreCase);

        public static async Task AttachAsync(CoreWebView2 webView)
        {
            if (webView == null) return;
            try { webView.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark; } catch { }
            webView.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            webView.WebResourceRequested += (_, e) =>
            {
                if (!SharedWebViewEnv.Config.WebBlockAdsAndAi) return;
                if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)) return;
                if (uri.Scheme != "http" && uri.Scheme != "https") return;
                string host = uri.Host;

                bool block = false;
                if (e.ResourceContext != CoreWebView2WebResourceContext.Document)
                {
                    foreach (var ad in AdNetworkHosts)
                    {
                        if (HostMatches(host, ad)) { block = true; break; }
                    }
                }
                if (!block)
                {
                    foreach (var bad in GetBlockedDomainList())
                    {
                        if (HostMatches(host, bad)) { block = true; break; }
                    }
                }
                if (block)
                {
                    try { e.Response = webView.Environment.CreateWebResourceResponse(Stream.Null, 204, "Blocked", ""); }
                    catch { }
                }
            };

            webView.WebMessageReceived += (_, e) =>
            {
                try
                {
                    using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("action", out var act) && act.GetString() == "block_domain" &&
                        root.TryGetProperty("domain", out var dom))
                    {
                        AddBlockedDomain(dom.GetString());
                    }
                }
                catch { }
            };

            string script = WebPurifyScript.Build(SharedWebViewEnv.Config.WebBlockAdsAndAi, GetBlockedDomainList());
            await webView.AddScriptToExecuteOnDocumentCreatedAsync(script);
            webView.NavigationCompleted += async (_, __) => await PushSettingsToPageAsync(webView);
        }

        public static async Task PushSettingsToPageAsync(CoreWebView2 webView)
        {
            if (webView == null) return;
            try
            {
                string enabled = SharedWebViewEnv.Config.WebBlockAdsAndAi ? "true" : "false";
                string domainsJson = JsonSerializer.Serialize(GetBlockedDomainList());
                await webView.ExecuteScriptAsync($"window.__lunaSetPurify && window.__lunaSetPurify({enabled}, {domainsJson});");
            }
            catch { }
        }
    }
}