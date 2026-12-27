using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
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
        private sealed record VndbResponse([property: JsonPropertyName("results")] List<VndbItem> Results);
        private sealed record VndbItem(
            [property: JsonPropertyName("id")] string Id,
            [property: JsonPropertyName("title")] string Title,
            [property: JsonPropertyName("alttitle")] string AltTitle,
            [property: JsonPropertyName("released")] string Released,
            [property: JsonPropertyName("description")] string Description,
            [property: JsonPropertyName("image")] VndbImage Image,
            [property: JsonPropertyName("developers")] List<VndbDev> Developers);
        private sealed record VndbImage([property: JsonPropertyName("url")] string Url);
        private sealed record VndbDev([property: JsonPropertyName("name")] string Name);

        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static VndbClient() => _http.DefaultRequestHeaders.UserAgent.ParseAdd("LunaShell/2.0");

        public static string NormalizeVndbId(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "";
            var m = Regex.Match(input, @"(?:https?://)?(?:www\.)?vndb\.org/(v\d+)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
            return Regex.IsMatch(input, @"^v\d+$", RegexOptions.IgnoreCase) ? input.ToLowerInvariant() : "";
        }

        public static string BuildVndbUrl(string inputOrId, string fallbackTitle = "")
        {
            string id = NormalizeVndbId(inputOrId);
            if (!string.IsNullOrEmpty(id)) return $"https://vndb.org/{id}";
            string raw = (inputOrId ?? "").Trim();
            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return raw;
            return !string.IsNullOrWhiteSpace(fallbackTitle)
                ? $"https://vndb.org/v?sq={Uri.EscapeDataString(fallbackTitle.Trim())}"
                : "https://vndb.org/";
        }

        public static async Task<VndbEntry> FetchDirectAsync(string inputOrUrl)
        {
            string id = NormalizeVndbId(inputOrUrl);
            return string.IsNullOrEmpty(id) ? null : (await SearchAsync(id)).FirstOrDefault();
        }

        public static async Task<List<VndbEntry>> SearchAsync(string query)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrEmpty(query)) return new List<VndbEntry>();

            string vndbId = NormalizeVndbId(query);
            var payload = new
            {
                filters = !string.IsNullOrEmpty(vndbId) ? new object[] { "id", "=", vndbId } : new object[] { "search", "=", query },
                fields = "id, title, alttitle, released, image.url, developers{id, name}, description",
                results = 12
            };

            using var resp = await _http.PostAsJsonAsync("https://api.vndb.org/kana/vn", payload);
            resp.EnsureSuccessStatusCode();
            var data = await resp.Content.ReadFromJsonAsync<VndbResponse>();
            if (data?.Results == null) return new List<VndbEntry>();

            return data.Results.Select(x => new VndbEntry
            {
                Id = x.Id ?? "",
                Title = x.Title ?? "",
                AltTitle = x.AltTitle ?? "",
                Released = x.Released ?? "",
                Developer = x.Developers != null ? string.Join(", ", x.Developers.Select(d => d.Name).Where(n => !string.IsNullOrEmpty(n))) : "",
                ImageUrl = UpgradeCoverUrl(x.Image?.Url),
                Description = Regex.Replace(x.Description ?? "", @"\[/?[a-z]+(=[^\]]+)?\]", "", RegexOptions.IgnoreCase)
            }).ToList();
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