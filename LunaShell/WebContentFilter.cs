using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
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

        public const string NoWhiteFlashScript = """
            (function () {
                'use strict';
                if (window.__lunaNoWhiteFlash) return;
                window.__lunaNoWhiteFlash = true;
                if (!document.documentElement) return;

                const st = document.createElement('style');
                st.id = 'luna-no-white-flash';
                st.textContent = 'html { background-color: #1E1F22 !important; color-scheme: dark; }';
                document.documentElement.appendChild(st);

                function settleCanvas() {
                    if (!document.body) return;
                    st.remove();
                    try {
                        const htmlBg = getComputedStyle(document.documentElement).backgroundColor;
                        const bodyBg = getComputedStyle(document.body).backgroundColor;
                        const isTrans = c => !c || c === 'transparent' || c === 'rgba(0, 0, 0, 0)';
                        if (isTrans(htmlBg) && isTrans(bodyBg)) {
                            const bodyColor = getComputedStyle(document.body).color;
                            const m = bodyColor && bodyColor.match(/\d+/g);
                            if (m && m.length >= 3) {
                                const lum = 0.299 * +m[0] + 0.587 * +m[1] + 0.114 * +m[2];
                                if (lum > 140) {
                                    document.documentElement.style.backgroundColor = '#1E1F22';
                                }
                            }
                        }
                    } catch {}
                }

                if (document.readyState === 'loading') {
                    document.addEventListener('DOMContentLoaded', settleCanvas, { once: true });
                    window.addEventListener('load', settleCanvas, { once: true });
                } else {
                    settleCanvas();
                }
            })();
            """;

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

        public static async System.Threading.Tasks.Task AttachAsync(CoreWebView2 webView)
        {
            if (webView == null) return;
            try { webView.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark; } catch { }
            await webView.AddScriptToExecuteOnDocumentCreatedAsync(NoWhiteFlashScript);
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

            await webView.AddScriptToExecuteOnDocumentCreatedAsync(BuildPurifyScript());
            webView.NavigationCompleted += async (_, __) => await PushSettingsToPageAsync(webView);
        }

        public static async System.Threading.Tasks.Task PushSettingsToPageAsync(CoreWebView2 webView)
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

        private static string BuildPurifyScript()
        {
            string enabled = SharedWebViewEnv.Config.WebBlockAdsAndAi ? "true" : "false";
            string domainsJson = JsonSerializer.Serialize(GetBlockedDomainList());
            return """
                (function () {
                    'use strict';
                    if (window.__lunaPurifyInstalled) return;
                    window.__lunaPurifyInstalled = true;

                    let enabled = __ENABLED__;
                    let blocked = __DOMAINS__;
                    let timer = null;

                    const AD_CSS = `
                        ins.adsbygoogle,
                        iframe[id^="google_ads_"],
                        div[id^="div-gpt-ad"],
                        div[id^="google_ads_"],
                        .adsbygoogle,
                        [data-ad-slot],
                        [data-text-ad],
                        #tads, #tadsb, #bottomads,
                        .commercial-unit-desktop-top,
                        .commercial-unit-desktop-rhs,
                        .pla-unit-container {
                            display: none !important;
                        }
                        .luna-block-btn {
                            display: inline-block;
                            margin-left: 8px;
                            padding: 0 6px;
                            font-size: 11px;
                            line-height: 17px;
                            border-radius: 4px;
                            border: 1px solid rgba(140,145,155,0.45);
                            color: #9aa0a6;
                            background: rgba(30,31,34,0.65);
                            cursor: pointer;
                            user-select: none;
                            vertical-align: middle;
                        }
                        .luna-block-btn:hover {
                            background: #c94f4f;
                            color: #fff;
                            border-color: #c94f4f;
                        }
                        #luna-purify-badge {
                            position: fixed;
                            right: 12px;
                            bottom: 12px;
                            z-index: 2147483647;
                            padding: 4px 10px;
                            border-radius: 6px;
                            font-size: 11.5px;
                            background: rgba(30,31,34,0.9);
                            color: #dfe1e5;
                            border: 1px solid #3574f0;
                            pointer-events: none;
                        }
                    `;

                    function ensureStyle() {
                        let st = document.getElementById('luna-purify-style');
                        if (enabled) {
                            if (!st) {
                                st = document.createElement('style');
                                st.id = 'luna-purify-style';
                                st.textContent = AD_CSS;
                                (document.head || document.documentElement).appendChild(st);
                            }
                        } else if (st) {
                            st.remove();
                        }
                    }

                    function isBlockedHost(host) {
                        host = (host || '').toLowerCase();
                        if (!host) return false;
                        for (const d of blocked) {
                            if (host === d || host.endsWith('.' + d)) return true;
                        }
                        return false;
                    }

                    function isSearchPage() {
                        const h = location.hostname.toLowerCase();
                        return h.includes('google.') || h.includes('duckduckgo.com') || h.includes('startpage.com') || h.includes('bing.com');
                    }

                    function runPurify() {
                        ensureStyle();
                        if (!document.body) return;
                        if (!enabled) {
                            document.querySelectorAll('[data-luna-hidden="1"]').forEach(el => {
                                el.style.display = '';
                                delete el.dataset.lunaHidden;
                            });
                            const oldBadge = document.getElementById('luna-purify-badge');
                            if (oldBadge) oldBadge.remove();
                            return;
                        }

                        if (!isSearchPage()) return;

                        let hiddenCount = 0;
                        const host = location.hostname.toLowerCase();

                        // 屏蔽 Google AI 摘要块（不误伤正常搜索结果容器）
                        if (host.includes('google.')) {
                            document.querySelectorAll('div[data-mcpr], div[data-attrid*="ai_overview"]').forEach(el => {
                                if (!el.querySelector('#rso') && !el.querySelector('#search')) {
                                    el.style.display = 'none';
                                    el.dataset.lunaHidden = '1';
                                    hiddenCount++;
                                }
                            });
                            document.querySelectorAll('#rcnt strong, #rcnt span, #rcnt h1, #rcnt h2').forEach(lbl => {
                                const t = (lbl.textContent || '').trim();
                                if (t === 'AI による概要' || t === 'AI Overview') {
                                    let box = lbl.closest('div[data-hveid]');
                                    while (box && box.parentElement && !box.parentElement.matches('#center_col, #rcnt, #rso')) {
                                        box = box.parentElement;
                                    }
                                    if (box && !box.querySelector('#rso') && !box.querySelector('#search')) {
                                        box.style.display = 'none';
                                        box.dataset.lunaHidden = '1';
                                        hiddenCount++;
                                    }
                                }
                            });
                        }

                        const selectors = host.includes('google.')
                            ? '#rso .MjjYud, #rso .g'
                            : host.includes('duckduckgo.com')
                                ? '.result, .web-result'
                                : host.includes('startpage.com')
                                    ? '.w-gl__result'
                                    : '#b_results > li.b_algo';

                        document.querySelectorAll(selectors).forEach(card => {
                            if (card.querySelector('#rso')) return;
                            const links = card.querySelectorAll('a[href^="http"]');
                            let targetUrl = null;
                            for (const a of links) {
                                try {
                                    const u = new URL(a.href);
                                    if (u.hostname.includes('google.') && u.pathname.startsWith('/search')) continue;
                                    if (u.hostname.includes('webcache.googleusercontent.com')) continue;
                                    targetUrl = u;
                                    break;
                                } catch {}
                            }
                            if (!targetUrl) return;
                            const rHost = targetUrl.hostname.replace(/^www\./i, '').toLowerCase();
                            if (isBlockedHost(rHost)) {
                                card.style.display = 'none';
                                card.dataset.lunaHidden = '1';
                                hiddenCount++;
                                return;
                            }
                            if (card.dataset.lunaHidden === '1') {
                                card.style.display = '';
                                delete card.dataset.lunaHidden;
                            }
                            if (!card.querySelector('.luna-block-btn')) {
                                const h3 = card.querySelector('h2, h3, .result__title');
                                if (h3 && h3.parentElement) {
                                    const btn = document.createElement('span');
                                    btn.className = 'luna-block-btn';
                                    btn.textContent = '屏蔽 ' + rHost;
                                    btn.title = '永久拉黑此域名 (' + rHost + ')';
                                    btn.addEventListener('click', ev => {
                                        ev.preventDefault();
                                        ev.stopPropagation();
                                        if (!isBlockedHost(rHost)) blocked.push(rHost);
                                        if (window.chrome && window.chrome.webview) {
                                            window.chrome.webview.postMessage({ action: 'block_domain', domain: rHost });
                                        }
                                        runPurify();
                                    });
                                    h3.parentElement.appendChild(btn);
                                }
                            }
                        });

                        let badge = document.getElementById('luna-purify-badge');
                        if (hiddenCount > 0) {
                            if (!badge) {
                                badge = document.createElement('div');
                                badge.id = 'luna-purify-badge';
                                document.body.appendChild(badge);
                            }
                            badge.textContent = '🛡 已过滤 ' + hiddenCount + ' 条商业/AI/垃圾站结果';
                        } else if (badge) {
                            badge.remove();
                        }
                    }

                    window.__lunaSetPurify = function (en, list) {
                        enabled = !!en;
                        if (Array.isArray(list)) blocked = list;
                        runPurify();
                    };

                    const obs = new MutationObserver(() => {
                        clearTimeout(timer);
                        timer = setTimeout(runPurify, 120);
                    });

                    if (document.documentElement) {
                        ensureStyle();
                        obs.observe(document.documentElement, { childList: true, subtree: true });
                    }
                    document.addEventListener('DOMContentLoaded', runPurify);
                })();
                """.Replace("__ENABLED__", enabled).Replace("__DOMAINS__", domainsJson);
        }
    }
}