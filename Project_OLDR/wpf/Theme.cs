using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json;

namespace ProjectOLDR.Wpf
{
    public sealed class UiSettings
    {
        public string BaseTheme { get; set; } = "Dark";
        public string Accent { get; set; } = "#8B5CF6";
        public bool Animations { get; set; } = true;
        public bool CursorGlow { get; set; } = true;
        public bool Aurora { get; set; } = true;
        public bool AppearOffline { get; set; }
        public bool DiscordPresence { get; set; } = true;
        public bool ChristmasMode { get; set; } = true;
        public bool Snow { get; set; } = true;
        public string SnowAmount { get; set; } = "Normal";
        public bool SantaHat { get; set; } = true;
        public bool ChristmasLights { get; set; } = true;
        public bool FestiveSparkles { get; set; } = true;
        public string DefaultQuality { get; set; } = "OriginalQuality";

        private static string StorePath
        {
            get { return System.IO.Path.Combine(VersionManager.NexozFolder, "ui-settings.json"); }
        }

        public static UiSettings Current { get; private set; } = Load();

        private static UiSettings Load()
        {
            try
            {
                if (File.Exists(StorePath))
                {
                    UiSettings loaded = JsonConvert.DeserializeObject<UiSettings>(File.ReadAllText(StorePath));
                    if (loaded != null) return loaded;
                }
            }
            catch
            {
            }
            return new UiSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(VersionManager.NexozFolder);
                File.WriteAllText(StorePath, JsonConvert.SerializeObject(this, Newtonsoft.Json.Formatting.Indented));
            }
            catch
            {
            }
        }
    }

    public static class Theme
    {
        public static readonly string[][] AccentPresets = new string[][]
        {
            new string[] { "Violet", "#8B5CF6" },
            new string[] { "Blue", "#3B82F6" },
            new string[] { "Cyan", "#22D3EE" },
            new string[] { "Emerald", "#34D399" },
            new string[] { "Lime", "#A3E635" },
            new string[] { "Amber", "#FBBF24" },
            new string[] { "Rose", "#FB7185" },
            new string[] { "Fuchsia", "#E879F9" },
            new string[] { "Orange", "#F97316" },
            new string[] { "Red", "#EF4444" },
            new string[] { "Teal", "#14B8A6" },
            new string[] { "Sky", "#38BDF8" },
            new string[] { "Pink", "#EC4899" },
            new string[] { "Silver", "#E5E7EB" }
        };

        public static readonly string[][] BaseThemes = new string[][]
        {
            new string[] { "Dark", "Dark" },
            new string[] { "AMOLED", "AMOLED" },
            new string[] { "Light", "Light" },
            new string[] { "Midnight", "Midnight" },
            new string[] { "Forest", "Forest" },
            new string[] { "Sunset", "Sunset" },
            new string[] { "Ocean", "Ocean" }
        };

        public static readonly string[][] Presets = new string[][]
        {
            new string[] { "Neon Night", "Dark", "#8B5CF6" },
            new string[] { "Deep Space", "Midnight", "#3B82F6" },
            new string[] { "Evergreen", "Forest", "#34D399" },
            new string[] { "Christmas", "Forest", "#EF4444" },
            new string[] { "Frost", "Midnight", "#7DD3FC" },
            new string[] { "Candy Cane", "Light", "#EF4444" },
            new string[] { "Sunset", "Sunset", "#F97316" },
            new string[] { "Ocean", "Ocean", "#22D3EE" },
            new string[] { "Blackout", "AMOLED", "#E5E7EB" },
            new string[] { "Paper", "Light", "#3B82F6" }
        };

        private static readonly Dictionary<string, byte[][]> DarkBases = new Dictionary<string, byte[][]>
        {
            { "Midnight", new byte[][] { Rgb(6, 10, 24), Rgb(9, 15, 34), Rgb(14, 22, 48), Rgb(22, 33, 66), Rgb(36, 52, 94), Rgb(240, 244, 255), Rgb(172, 184, 220), Rgb(112, 126, 170) } },
            { "Forest", new byte[][] { Rgb(6, 14, 11), Rgb(9, 20, 16), Rgb(14, 30, 23), Rgb(21, 43, 33), Rgb(34, 64, 50), Rgb(240, 252, 246), Rgb(170, 206, 188), Rgb(112, 148, 130) } },
            { "Sunset", new byte[][] { Rgb(18, 8, 14), Rgb(26, 11, 18), Rgb(38, 16, 26), Rgb(54, 24, 36), Rgb(84, 38, 54), Rgb(255, 244, 244), Rgb(214, 176, 184), Rgb(160, 116, 128) } },
            { "Ocean", new byte[][] { Rgb(5, 14, 20), Rgb(8, 21, 30), Rgb(12, 31, 44), Rgb(18, 45, 62), Rgb(30, 70, 92), Rgb(238, 250, 255), Rgb(168, 204, 220), Rgb(108, 148, 168) } }
        };

        private static byte[] Rgb(byte r, byte g, byte b)
        {
            return new byte[] { r, g, b };
        }

        private static readonly string[] Keys = new string[]
        {
            "Bg", "BgAlt", "Surface", "SurfaceHi", "Stroke", "Accent", "Accent2", "AccentSoft",
            "Text", "TextDim", "TextMute", "Success", "Danger", "Warn", "OnAccent"
        };

        private static readonly Dictionary<string, SolidColorBrush> brushes = new Dictionary<string, SolidColorBrush>();

        public static event Action Changed;

        public static Color AccentColor { get; private set; }
        public static Color Accent2Color { get; private set; }
        public static bool IsLight { get; private set; }

        public static void Initialize(Application app)
        {
            foreach (string key in Keys)
            {
                SolidColorBrush brush = new SolidColorBrush(Colors.Transparent);
                brushes[key] = brush;
                app.Resources[key] = brush;
            }
            Apply(UiSettings.Current, false);
        }

        public static SolidColorBrush Brush(string key)
        {
            return brushes[key];
        }

        public static Color Get(string key)
        {
            return brushes[key].Color;
        }

        public static Color Parse(string value, Color fallback)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(value);
            }
            catch
            {
                return fallback;
            }
        }

        public static void Apply(UiSettings settings, bool animate)
        {
            Color accent = Parse(settings.Accent, Color.FromRgb(139, 92, 246));
            AccentColor = accent;
            Accent2Color = ShiftHue(accent, 42);
            IsLight = ThemeStore.IsLight(settings.BaseTheme);

            Dictionary<string, Color> palette = Palette(settings.BaseTheme, accent, Accent2Color);
            bool run = animate && settings.Animations;
            foreach (KeyValuePair<string, Color> pair in palette) SetBrush(pair.Key, pair.Value, run);

            RaiseChanged();
            if (tweens.Count == 0) FinishTween();
        }

        private static void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }

        private static void FinishTween()
        {
            if (tweenTimer != null) tweenTimer.Stop();
            Application app = Application.Current;
            if (app == null) return;
            app.Dispatcher.BeginInvoke(new Action(RaiseChanged), DispatcherPriority.Render);
        }

        private sealed class Tween
        {
            public Color From;
            public Color To;
            public DateTime Started;
        }

        private static readonly Dictionary<string, Tween> tweens = new Dictionary<string, Tween>();
        private static readonly TimeSpan TweenDuration = TimeSpan.FromMilliseconds(380);
        private static DispatcherTimer tweenTimer;

        private static void AssignColor(string key, Color color)
        {
            SolidColorBrush brush = brushes[key];
            try
            {
                brush.Color = color;
                return;
            }
            catch (InvalidOperationException)
            {
            }

            SolidColorBrush replacement = new SolidColorBrush(color);
            brushes[key] = replacement;
            Application.Current.Resources[key] = replacement;
        }

        private static void SetBrush(string key, Color targetColor, bool animate)
        {
            tweens.Remove(key);
            Color startingColor = brushes[key].Color;

            if (!animate || startingColor == targetColor)
            {
                AssignColor(key, targetColor);
                return;
            }

            tweens[key] = new Tween { From = startingColor, To = targetColor, Started = DateTime.UtcNow };

            if (tweenTimer == null)
            {
                tweenTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
                tweenTimer.Tick += OnTweenTick;
            }

            tweenTimer.Start();
        }

        private static void OnTweenTick(object sender, EventArgs e)
        {
            List<string> finished = new List<string>();

            foreach (KeyValuePair<string, Tween> pair in tweens)
            {
                double progress = (DateTime.UtcNow - pair.Value.Started).TotalMilliseconds / TweenDuration.TotalMilliseconds;
                if (progress >= 1.0)
                {
                    AssignColor(pair.Key, pair.Value.To);
                    finished.Add(pair.Key);
                    continue;
                }

                double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
                AssignColor(pair.Key, Blend(pair.Value.From, pair.Value.To, eased));
            }

            foreach (string key in finished) tweens.Remove(key);
            if (tweens.Count == 0)
            {
                tweenTimer.Stop();
                RaiseChanged();
            }
        }

        private static Color Blend(Color from, Color to, double amount)
        {
            return Color.FromArgb(
                (byte)Math.Round(from.A + (to.A - from.A) * amount),
                (byte)Math.Round(from.R + (to.R - from.R) * amount),
                (byte)Math.Round(from.G + (to.G - from.G) * amount),
                (byte)Math.Round(from.B + (to.B - from.B) * amount));
        }

        private static Dictionary<string, Color> Palette(string baseTheme, Color accent, Color accent2)
        {
            Dictionary<string, Color> p = new Dictionary<string, Color>();
            CustomTheme custom = ThemeStore.Find(baseTheme);
            bool light = custom != null ? custom.IsLightTheme() : baseTheme == "Light";

            if (custom != null)
            {
                foreach (KeyValuePair<string, Color> pair in custom.BuildPalette()) p[pair.Key] = pair.Value;
            }
            else if (light)
            {
                p["Bg"] = Color.FromRgb(242, 242, 250);
                p["BgAlt"] = Color.FromRgb(234, 234, 246);
                p["Surface"] = Color.FromRgb(255, 255, 255);
                p["SurfaceHi"] = Color.FromRgb(238, 238, 248);
                p["Stroke"] = Color.FromRgb(214, 214, 232);
                p["Text"] = Color.FromRgb(18, 18, 30);
                p["TextDim"] = Color.FromRgb(72, 72, 98);
                p["TextMute"] = Color.FromRgb(132, 132, 158);
            }
            else if (baseTheme != null && DarkBases.ContainsKey(baseTheme))
            {
                byte[][] c = DarkBases[baseTheme];
                string[] order = { "Bg", "BgAlt", "Surface", "SurfaceHi", "Stroke", "Text", "TextDim", "TextMute" };
                for (int i = 0; i < order.Length; i++) p[order[i]] = Color.FromRgb(c[i][0], c[i][1], c[i][2]);
            }
            else if (baseTheme == "AMOLED")
            {
                p["Bg"] = Color.FromRgb(0, 0, 0);
                p["BgAlt"] = Color.FromRgb(6, 6, 10);
                p["Surface"] = Color.FromRgb(11, 11, 16);
                p["SurfaceHi"] = Color.FromRgb(20, 20, 28);
                p["Stroke"] = Color.FromRgb(36, 36, 50);
                p["Text"] = Color.FromRgb(246, 246, 252);
                p["TextDim"] = Color.FromRgb(176, 176, 198);
                p["TextMute"] = Color.FromRgb(112, 112, 136);
            }
            else
            {
                p["Bg"] = Color.FromRgb(9, 9, 16);
                p["BgAlt"] = Color.FromRgb(13, 13, 23);
                p["Surface"] = Color.FromRgb(19, 19, 32);
                p["SurfaceHi"] = Color.FromRgb(28, 28, 46);
                p["Stroke"] = Color.FromRgb(42, 42, 66);
                p["Text"] = Color.FromRgb(244, 244, 252);
                p["TextDim"] = Color.FromRgb(180, 180, 206);
                p["TextMute"] = Color.FromRgb(120, 120, 150);
            }

            p["Accent"] = accent;
            p["Accent2"] = accent2;
            p["AccentSoft"] = Color.FromArgb((byte)(light ? 34 : 44), accent.R, accent.G, accent.B);
            p["Success"] = Color.FromRgb(52, 211, 153);
            p["Danger"] = Color.FromRgb(248, 113, 113);
            p["Warn"] = Color.FromRgb(251, 191, 36);

            double luminance = (0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B) / 255.0;
            p["OnAccent"] = luminance > 0.62 ? Color.FromRgb(12, 12, 22) : Color.FromRgb(255, 255, 255);
            return p;
        }

        public static Color ShiftHue(Color c, double degrees)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;
            double h = 0;
            if (d > 0)
            {
                if (max == r) h = ((g - b) / d) % 6;
                else if (max == g) h = (b - r) / d + 2;
                else h = (r - g) / d + 4;
                h *= 60;
                if (h < 0) h += 360;
            }
            double s = max == 0 ? 0 : d / max;
            h = (h + degrees) % 360;
            if (h < 0) h += 360;
            return FromHsv(h, s, max);
        }

        private static Color FromHsv(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            double m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
        }
    }
}
