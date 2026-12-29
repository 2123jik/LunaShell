using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace LunaShell
{
    internal static class ExtensionPackageExtractor
    {
        public static string ExtractExtensionPackage(string packagePath, string extensionsDir)
        {
            Directory.CreateDirectory(extensionsDir);
            string baseName = Path.GetFileNameWithoutExtension(packagePath);
            string safeName = string.Concat(baseName.Where(c => !Path.GetInvalidFileNameChars().Contains(c) && c != '.')).Trim();
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "ext";
            string targetDir = Path.Combine(extensionsDir, $"{safeName}_{DateTime.Now:yyyyMMddHHmmss}");
            Directory.CreateDirectory(targetDir);

            try
            {
                using var fs = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                long zipOffset = DetectCrxZipOffset(fs);
                using Stream zipStream = zipOffset == 0 ? fs : CopySliceToMemoryStream(fs, zipOffset);
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);

                string fullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                  + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string destPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                    if (!destPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    string dir = Path.GetDirectoryName(destPath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    entry.ExtractToFile(destPath, overwrite: true);
                }

                if (File.Exists(Path.Combine(targetDir, "manifest.json")))
                    return targetDir;

                var manifests = Directory.GetFiles(targetDir, "manifest.json", SearchOption.AllDirectories)
                    .OrderBy(p => p.Length)
                    .ToList();
                if (manifests.Count > 0)
                    return Path.GetDirectoryName(manifests[0])!;

                throw new FileNotFoundException("压缩包内未找到 manifest.json");
            }
            catch
            {
                try { if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true); } catch { }
                throw;
            }
        }

        private static long DetectCrxZipOffset(FileStream fs)
        {
            if (fs.Length < 12) return 0;
            Span<byte> hdr = stackalloc byte[16];
            int read = fs.Read(hdr);
            fs.Position = 0;
            if (read < 12) return 0;

            if (hdr[0] == (byte)'C' && hdr[1] == (byte)'r' && hdr[2] == (byte)'2' && hdr[3] == (byte)'4')
            {
                uint version = BitConverter.ToUInt32(hdr.Slice(4, 4));
                if (version == 2 && read >= 16)
                {
                    uint pubLen = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    uint sigLen = BitConverter.ToUInt32(hdr.Slice(12, 4));
                    return 16L + pubLen + sigLen;
                }
                if (version == 3)
                {
                    uint hdrSize = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    return 12L + hdrSize;
                }
                throw new InvalidDataException($"不支持的 CRX 格式版本: {version}");
            }
            return 0;
        }

        private static MemoryStream CopySliceToMemoryStream(FileStream fs, long offset)
        {
            if (offset < 0 || offset >= fs.Length)
                throw new InvalidDataException("CRX 包头偏移无效");
            var ms = new MemoryStream();
            fs.Position = offset;
            fs.CopyTo(ms);
            ms.Position = 0;
            return ms;
        }

        public static string ReadManifestEntryPage(string manifestPath)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("options_page", out var op) && op.ValueKind == JsonValueKind.String)
                    return op.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("options_ui", out var oui) && oui.ValueKind == JsonValueKind.Object &&
                    oui.TryGetProperty("page", out var ouip) && ouip.ValueKind == JsonValueKind.String)
                    return ouip.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("action", out var act) && act.ValueKind == JsonValueKind.Object &&
                    act.TryGetProperty("default_popup", out var ap) && ap.ValueKind == JsonValueKind.String)
                    return ap.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("browser_action", out var ba) && ba.ValueKind == JsonValueKind.Object &&
                    ba.TryGetProperty("default_popup", out var bp) && bp.ValueKind == JsonValueKind.String)
                    return bp.GetString()?.TrimStart('/') ?? "";
            }
            catch { }
            return "";
        }
    }
}