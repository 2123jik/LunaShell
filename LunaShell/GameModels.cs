using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LunaShell
{
    public class GameRecord : INotifyPropertyChanged
    {
        private string _cachedCoverPath;
        private BitmapSource _cachedCoverImage;

        public event PropertyChangedEventHandler PropertyChanged;

        public long Id { get; set; }
        public string Title { get; set; } = "";
        public string AltTitle { get; set; } = "";
        public string ExePath { get; set; } = "";
        public string ExeName { get; set; } = "";
        public string LaunchArgs { get; set; } = "";
        public bool UseLe { get; set; } = true;
        public string LeProfile { get; set; } = "";
        public string CustomLaunchCmd { get; set; } = "";
        public string VndbId { get; set; } = "";
        public string Developer { get; set; } = "";
        public string Released { get; set; } = "";
        public string CoverPath { get; set; } = "";
        public string Description { get; set; } = "";
        public string ScriptFile { get; set; } = "";
        public string LastPlayedAt { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public int CustomWidth { get; set; }
        public int CustomHeight { get; set; }
        public int LineCount { get; set; }

        public string Subtitle => !string.IsNullOrWhiteSpace(AltTitle) ? AltTitle : ExeName;
        public string LaunchBadge => !string.IsNullOrWhiteSpace(CustomLaunchCmd) ? "自定义" : (UseLe ? "LE转区" : "直启");
        public string MetaLine => string.Join(" · ", new[] { Developer, Released, $"{LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));

        public double EffectiveCoverHeight =>
            CustomHeight > 0 ? CustomHeight : Math.Clamp(SharedWebViewEnv.Config.GameCardHeight, 130, 360);

        public double EffectiveCoverWidth
        {
            get
            {
                if (CustomWidth > 0) return CustomWidth;
                double h = EffectiveCoverHeight;
                if (CoverImage is BitmapSource bmp && bmp.PixelWidth > 0 && bmp.PixelHeight > 0)
                {
                    double ratio = (double)bmp.PixelWidth / bmp.PixelHeight;
                    return Math.Round(Math.Clamp(h * ratio, h * 0.56, h * 1.85));
                }
                return Math.Round(h * 0.72);
            }
        }

        public void NotifyCardSizeChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EffectiveCoverWidth)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EffectiveCoverHeight)));
        }

        public ImageSource CoverImage
        {
            get
            {
                string full = ResolvePath(CoverPath);
                if (string.IsNullOrEmpty(full) || !File.Exists(full)) return null;
                if (_cachedCoverPath == full && _cachedCoverImage != null) return _cachedCoverImage;
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bmp.UriSource = new Uri(full, UriKind.Absolute);
                    bmp.DecodePixelWidth = 600;
                    bmp.EndInit();
                    bmp.Freeze();
                    _cachedCoverPath = full;
                    _cachedCoverImage = bmp;
                    return bmp;
                }
                catch { return null; }
            }
        }

        public static string ResolvePath(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return "";
            return Path.IsPathRooted(p) ? p : Path.Combine(AppContext.BaseDirectory, p);
        }
    }

    public class DbLine
    {
        public long Id { get; set; }
        public long GameId { get; set; }
        public string GameTitle { get; set; } = "";
        public DateTime TimeUtc { get; set; }
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
        public string RawText { get; set; } = "";
        public string HookCode { get; set; } = "";
        public string HookName { get; set; } = "";
        public string SpeakerHint { get; set; } = "";
    }
}