using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace LunaShell
{
    public class VndbEntry
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string AltTitle { get; set; } = "";
        public string Released { get; set; } = "";
        public string Developer { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public string Description { get; set; } = "";
        public string DisplayTitle => string.IsNullOrWhiteSpace(AltTitle) ? Title : $"{AltTitle} ({Title})";
        public string Meta => string.Join(" · ", new[] { Id, Developer, Released }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    public static class VndbClient
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static VndbClient()
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("LunaShell/2.0");
        }

        public static string NormalizeVndbId(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "";
            var m = Regex.Match(input, @"(?:https?://)?(?:www\.)?vndb\.org/(v\d+)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
            if (Regex.IsMatch(input, @"^v\d+$", RegexOptions.IgnoreCase))
                return input.ToLowerInvariant();
            return "";
        }

        public static string BuildVndbUrl(string inputOrId, string fallbackTitle = "")
        {
            string id = NormalizeVndbId(inputOrId);
            if (!string.IsNullOrEmpty(id))
                return $"https://vndb.org/{id}";
            string raw = (inputOrId ?? "").Trim();
            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return raw;
            if (!string.IsNullOrWhiteSpace(fallbackTitle))
                return $"https://vndb.org/v?sq={Uri.EscapeDataString(fallbackTitle.Trim())}";
            return "https://vndb.org/";
        }

        public static async Task<VndbEntry> FetchDirectAsync(string inputOrUrl)
        {
            string id = NormalizeVndbId(inputOrUrl);
            if (string.IsNullOrEmpty(id)) return null;
            var list = await SearchAsync(id);
            return list.FirstOrDefault();
        }

        public static async Task<List<VndbEntry>> SearchAsync(string query)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrEmpty(query)) return new List<VndbEntry>();

            string vndbId = NormalizeVndbId(query);
            object filters = !string.IsNullOrEmpty(vndbId)
                ? new object[] { "id", "=", vndbId }
                : new object[] { "search", "=", query };

            var payload = new
            {
                filters,
                fields = "id, title, alttitle, released, image.url, developers{id, name}, description",
                results = 12
            };

            string json = JsonSerializer.Serialize(payload);
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.vndb.org/kana/vn");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            string body = await resp.Content.ReadAsStringAsync();

            var list = new List<VndbEntry>();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("results", out var results)) return list;

            foreach (var item in results.EnumerateArray())
            {
                string id = item.TryGetProperty("id", out var pId) ? (pId.GetString() ?? "") : "";
                string title = item.TryGetProperty("title", out var pT) ? (pT.GetString() ?? "") : "";
                string alt = item.TryGetProperty("alttitle", out var pA) && pA.ValueKind == JsonValueKind.String ? (pA.GetString() ?? "") : "";
                string rel = item.TryGetProperty("released", out var pR) && pR.ValueKind == JsonValueKind.String ? (pR.GetString() ?? "") : "";
                string desc = item.TryGetProperty("description", out var pD) && pD.ValueKind == JsonValueKind.String ? (pD.GetString() ?? "") : "";
                string img = "";
                if (item.TryGetProperty("image", out var pImg) && pImg.ValueKind == JsonValueKind.Object &&
                    pImg.TryGetProperty("url", out var pUrl) && pUrl.ValueKind == JsonValueKind.String)
                {
                    img = UpgradeCoverUrl(pUrl.GetString() ?? "");
                }
                string dev = "";
                if (item.TryGetProperty("developers", out var pDevs) && pDevs.ValueKind == JsonValueKind.Array)
                {
                    var names = new List<string>();
                    foreach (var d in pDevs.EnumerateArray())
                    {
                        if (d.TryGetProperty("name", out var dn) && dn.ValueKind == JsonValueKind.String)
                            names.Add(dn.GetString());
                    }
                    dev = string.Join(", ", names);
                }

                list.Add(new VndbEntry
                {
                    Id = id,
                    Title = title,
                    AltTitle = alt,
                    Released = rel,
                    Developer = dev,
                    ImageUrl = img,
                    Description = Regex.Replace(desc, @"\[/?[a-z]+(=[^\]]+)?\]", "", RegexOptions.IgnoreCase)
                });
            }
            return list;
        }

        public static string UpgradeCoverUrl(string url)
        {
            url = (url ?? "").Trim();
            if (string.IsNullOrEmpty(url)) return "";
            if (url.StartsWith("//")) url = "https:" + url;
            return Regex.Replace(url, @"(https?://t\.vndb\.org/)(cv)\.t(/)", "$1$2$3", RegexOptions.IgnoreCase);
        }

        public static async Task<string> DownloadCoverAsync(string imageUrl, string vndbId)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || string.IsNullOrWhiteSpace(vndbId)) return "";
            GameDb.Init();
            string upgraded = UpgradeCoverUrl(imageUrl);
            string ext = Path.GetExtension(new Uri(upgraded).AbsolutePath);
            if (string.IsNullOrWhiteSpace(ext) || ext.Length > 5) ext = ".jpg";
            string relPath = Path.Combine("data", "covers", $"{vndbId}{ext}");
            string fullPath = Path.Combine(AppContext.BaseDirectory, relPath);
            byte[] bytes;
            try { bytes = await _http.GetByteArrayAsync(upgraded); }
            catch when (upgraded != imageUrl) { bytes = await _http.GetByteArrayAsync(imageUrl); }
            File.WriteAllBytes(fullPath, bytes);
            return relPath;
        }
    }
}