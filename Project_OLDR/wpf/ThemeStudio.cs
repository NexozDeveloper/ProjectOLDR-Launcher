using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Newtonsoft.Json;

namespace ProjectOLDR.Wpf
{
    internal static class ThemeMath
    {
        public static double Luminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromRgb(
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static string Hex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;
            h = 0;
            if (d > 0)
            {
                if (max == r) h = ((g - b) / d) % 6;
                else if (max == g) h = (b - r) / d + 2;
                else h = (r - g) / d + 4;
                h *= 60;
                if (h < 0) h += 360;
            }
            s = max == 0 ? 0 : d / max;
            v = max;
        }

        public static Color FromHsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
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
            return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
        }

        public static Color BaseFromAccent(Color accent, bool light)
        {
            double h, s, v;
            ToHsv(accent, out h, out s, out v);
            if (light) return FromHsv(h, 0.07, 0.97);
            return FromHsv(h, Math.Min(0.65, Math.Max(0.25, s * 0.7)), 0.09);
        }

        public static Dictionary<string, Color> Derive(Color seed, bool light)
        {
            Color white = Colors.White;
            Color black = Colors.Black;
            Dictionary<string, Color> p = new Dictionary<string, Color>();
            if (light)
            {
                p["Bg"] = seed;
                p["BgAlt"] = Mix(seed, black, 0.03);
                p["Surface"] = Mix(seed, white, 0.7);
                p["SurfaceHi"] = Mix(seed, black, 0.04);
                p["Stroke"] = Mix(seed, black, 0.12);
                p["Text"] = Mix(seed, black, 0.92);
                p["TextDim"] = Mix(seed, black, 0.65);
                p["TextMute"] = Mix(seed, black, 0.42);
            }
            else
            {
                p["Bg"] = seed;
                p["BgAlt"] = Mix(seed, white, 0.03);
                p["Surface"] = Mix(seed, white, 0.07);
                p["SurfaceHi"] = Mix(seed, white, 0.12);
                p["Stroke"] = Mix(seed, white, 0.2);
                p["Text"] = Mix(seed, white, 0.94);
                p["TextDim"] = Mix(seed, white, 0.7);
                p["TextMute"] = Mix(seed, white, 0.46);
            }
            return p;
        }
    }

    public sealed class CustomTheme
    {
        public static readonly string[] PaletteKeys = { "Bg", "BgAlt", "Surface", "SurfaceHi", "Stroke", "Text", "TextDim", "TextMute" };

        [JsonProperty("app")]
        public string App { get; set; } = "ProjectOLDR";

        [JsonProperty("version")]
        public int Version { get; set; } = 1;

        [JsonProperty("name")]
        public string Name { get; set; } = "";

        [JsonProperty("mode")]
        public string Mode { get; set; } = "two";

        [JsonProperty("light")]
        public bool Light { get; set; }

        [JsonProperty("accent")]
        public string Accent { get; set; } = "#8B5CF6";

        [JsonProperty("base")]
        public string Base { get; set; } = "#0D0D17";

        [JsonProperty("colors")]
        public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>();

        public CustomTheme Clone()
        {
            return new CustomTheme
            {
                Name = Name,
                Mode = Mode,
                Light = Light,
                Accent = Accent,
                Base = Base,
                Colors = new Dictionary<string, string>(Colors ?? new Dictionary<string, string>())
            };
        }

        public Dictionary<string, Color> BuildPalette()
        {
            Color accent = Theme.Parse(Accent, Color.FromRgb(139, 92, 246));
            Color seed = Theme.Parse(Base, Color.FromRgb(13, 13, 23));

            if (Mode == "one")
            {
                return ThemeMath.Derive(ThemeMath.BaseFromAccent(accent, Light), Light);
            }

            Dictionary<string, Color> palette = ThemeMath.Derive(seed, ThemeMath.Luminance(seed) > 0.55);
            if (Mode == "advanced" && Colors != null)
            {
                foreach (string key in PaletteKeys)
                {
                    string hex;
                    if (Colors.TryGetValue(key, out hex)) palette[key] = Theme.Parse(hex, palette[key]);
                }
            }
            return palette;
        }

        public bool IsLightTheme()
        {
            return ThemeMath.Luminance(BuildPalette()["Bg"]) > 0.55;
        }
    }

    public static class ThemeStore
    {
        public const string Prefix = "custom:";

        public static string Folder
        {
            get { return System.IO.Path.Combine(VersionManager.NexozFolder, "Themes"); }
        }

        public static bool IsCustom(string baseTheme)
        {
            return baseTheme != null && baseTheme.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsLight(string baseTheme)
        {
            if (baseTheme == "Light") return true;
            CustomTheme theme = Find(baseTheme);
            return theme != null && theme.IsLightTheme();
        }

        public static CustomTheme Find(string baseTheme)
        {
            if (!IsCustom(baseTheme)) return null;
            string name = baseTheme.Substring(Prefix.Length);
            return LoadAll().FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public static string SafeFileName(string name)
        {
            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            string clean = new string((name ?? "").Where(c => !invalid.Contains(c)).ToArray()).Trim();
            return clean;
        }

        public static string FilePath(string name)
        {
            return System.IO.Path.Combine(Folder, SafeFileName(name) + ".json");
        }

        public static List<CustomTheme> LoadAll()
        {
            List<CustomTheme> list = new List<CustomTheme>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (string file in Directory.GetFiles(Folder, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        FileInfo info = new FileInfo(file);
                        if (info.Length > 65536) continue;
                        CustomTheme theme = JsonConvert.DeserializeObject<CustomTheme>(File.ReadAllText(file));
                        if (Normalize(theme)) list.Add(theme);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return list;
        }

        private static bool Normalize(CustomTheme theme)
        {
            if (theme == null) return false;

            string name = (theme.Name ?? "").Trim();
            if (name.Length > 24) name = name.Substring(0, 24).Trim();
            name = SafeFileName(name);
            if (name.Length == 0) return false;
            theme.Name = name;

            if (theme.Mode != "one" && theme.Mode != "two" && theme.Mode != "advanced") theme.Mode = "two";

            theme.Accent = ThemeMath.Hex(Theme.Parse(theme.Accent, Color.FromRgb(139, 92, 246)));
            theme.Base = ThemeMath.Hex(Theme.Parse(theme.Base, Color.FromRgb(13, 13, 23)));

            Dictionary<string, string> cleaned = new Dictionary<string, string>();
            if (theme.Colors != null)
            {
                foreach (string key in CustomTheme.PaletteKeys)
                {
                    string hex;
                    if (theme.Colors.TryGetValue(key, out hex)) cleaned[key] = ThemeMath.Hex(Theme.Parse(hex, Colors.Black));
                }
            }
            theme.Colors = cleaned;
            return true;
        }

        public static bool Exists(string name)
        {
            return LoadAll().Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool Save(CustomTheme theme)
        {
            try
            {
                if (!Normalize(theme)) return false;
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FilePath(theme.Name), JsonConvert.SerializeObject(theme, Newtonsoft.Json.Formatting.Indented));
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void Delete(string name)
        {
            try
            {
                string path = FilePath(name);
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }
        }

        public static CustomTheme Import(string path, out string error)
        {
            error = null;
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length > 65536)
                {
                    error = "This file is too large to be a theme.";
                    return null;
                }

                CustomTheme theme = JsonConvert.DeserializeObject<CustomTheme>(File.ReadAllText(path));
                if (!Normalize(theme))
                {
                    error = "This file is not a valid Project OLDR theme.";
                    return null;
                }

                string baseName = theme.Name;
                int counter = 2;
                while (Exists(theme.Name))
                {
                    string suffix = " (" + counter + ")";
                    string trimmed = baseName.Length + suffix.Length > 24 ? baseName.Substring(0, 24 - suffix.Length) : baseName;
                    theme.Name = trimmed + suffix;
                    counter++;
                }

                if (!Save(theme))
                {
                    error = "Could not save this theme.";
                    return null;
                }
                return theme;
            }
            catch
            {
                error = "This file is not a valid Project OLDR theme.";
                return null;
            }
        }
    }

    public sealed class ColorPad : Grid
    {
        private const double PadWidth = 300;
        private const double PadHeight = 150;
        private const double HueWidth = 300;
        private const double HueHeight = 16;

        private readonly Grid svGrid;
        private readonly Rectangle hueFill;
        private readonly Canvas svCanvas;
        private readonly Ellipse svThumb;
        private readonly Grid hueGrid;
        private readonly Canvas hueCanvas;
        private readonly Border hueThumb;
        private readonly Field hexField;
        private double hue;
        private double sat = 1;
        private double val = 1;
        private bool updating;

        public event Action<Color> ColorChanged;

        public ColorPad()
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            svGrid = new Grid { Width = PadWidth, Height = PadHeight, Clip = new RectangleGeometry(new Rect(0, 0, PadWidth, PadHeight), 14, 14), Cursor = Cursors.Cross, Background = Brushes.Transparent };
            hueFill = new Rectangle();
            svGrid.Children.Add(hueFill);
            svGrid.Children.Add(new Rectangle
            {
                Fill = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(1, 0))
            });
            svGrid.Children.Add(new Rectangle
            {
                Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1))
            });
            svCanvas = new Canvas { IsHitTestVisible = false };
            svThumb = new Ellipse { Width = 18, Height = 18, Stroke = Brushes.White, StrokeThickness = 2.5, Fill = Brushes.Transparent };
            svThumb.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = 0.7 };
            svCanvas.Children.Add(svThumb);
            svGrid.Children.Add(svCanvas);
            svGrid.MouseLeftButtonDown += (s, e) =>
            {
                svGrid.CaptureMouse();
                PickSv(e.GetPosition(svGrid));
            };
            svGrid.MouseMove += (s, e) =>
            {
                if (svGrid.IsMouseCaptured) PickSv(e.GetPosition(svGrid));
            };
            svGrid.MouseLeftButtonUp += (s, e) => svGrid.ReleaseMouseCapture();
            Children.Add(svGrid);

            hueGrid = new Grid { Width = HueWidth, Height = HueHeight, Margin = new Thickness(0, 12, 0, 0), Cursor = Cursors.Hand, Background = Brushes.Transparent };
            GradientStopCollection stops = new GradientStopCollection();
            for (int i = 0; i <= 6; i++) stops.Add(new GradientStop(ThemeMath.FromHsv(i * 60, 1, 1), i / 6.0));
            Border hueBar = new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(stops, new Point(0, 0), new Point(1, 0)) };
            hueGrid.Children.Add(hueBar);
            hueCanvas = new Canvas { IsHitTestVisible = false };
            hueThumb = new Border
            {
                Width = 12,
                Height = 22,
                CornerRadius = new CornerRadius(6),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2.5),
                Background = Brushes.Transparent,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = 0.7 }
            };
            Canvas.SetTop(hueThumb, -3);
            hueCanvas.Children.Add(hueThumb);
            hueGrid.Children.Add(hueCanvas);
            hueGrid.MouseLeftButtonDown += (s, e) =>
            {
                hueGrid.CaptureMouse();
                PickHue(e.GetPosition(hueGrid));
            };
            hueGrid.MouseMove += (s, e) =>
            {
                if (hueGrid.IsMouseCaptured) PickHue(e.GetPosition(hueGrid));
            };
            hueGrid.MouseLeftButtonUp += (s, e) => hueGrid.ReleaseMouseCapture();
            Grid.SetRow(hueGrid, 1);
            Children.Add(hueGrid);

            hexField = new Field("palette", "#RRGGBB", false, 44) { Margin = new Thickness(0, 14, 0, 0), Width = PadWidth, HorizontalAlignment = HorizontalAlignment.Left };
            hexField.Limit(7);
            hexField.Changed += OnHexChanged;
            Grid.SetRow(hexField, 2);
            Children.Add(hexField);

            Value = Color.FromRgb(139, 92, 246);
        }

        public Color Value
        {
            get { return ThemeMath.FromHsv(hue, sat, val); }
            set
            {
                ThemeMath.ToHsv(value, out hue, out sat, out val);
                UpdateVisuals(true);
            }
        }

        private void PickSv(Point p)
        {
            sat = Math.Max(0, Math.Min(1, p.X / PadWidth));
            val = 1 - Math.Max(0, Math.Min(1, p.Y / PadHeight));
            UpdateVisuals(true);
            Raise();
        }

        private void PickHue(Point p)
        {
            hue = Math.Max(0, Math.Min(1, p.X / HueWidth)) * 359.99;
            UpdateVisuals(true);
            Raise();
        }

        private void OnHexChanged()
        {
            if (updating) return;
            string text = hexField.Value.Trim();
            if (!text.StartsWith("#")) text = "#" + text;
            if (text.Length != 7) return;
            try
            {
                Color parsed = (Color)ColorConverter.ConvertFromString(text);
                ThemeMath.ToHsv(parsed, out hue, out sat, out val);
                UpdateVisuals(false);
                Raise();
            }
            catch
            {
            }
        }

        private void UpdateVisuals(bool writeHex)
        {
            hueFill.Fill = new SolidColorBrush(ThemeMath.FromHsv(hue, 1, 1));
            Canvas.SetLeft(svThumb, sat * PadWidth - 9);
            Canvas.SetTop(svThumb, (1 - val) * PadHeight - 9);
            Canvas.SetLeft(hueThumb, hue / 359.99 * HueWidth - 6);
            if (writeHex)
            {
                updating = true;
                hexField.Value = ThemeMath.Hex(Value);
                updating = false;
            }
        }

        private void Raise()
        {
            Action<Color> handler = ColorChanged;
            if (handler != null) handler(Value);
        }
    }

    public sealed class ColorSlot : Border
    {
        private readonly Border swatch;
        private readonly TextBlock hexText;
        private bool active;
        private bool hover;

        public string Key { get; private set; }
        public string Title { get; private set; }
        public Color Value { get; private set; }

        public event Action<ColorSlot> Selected;

        public ColorSlot(string key, string title, string hint, Color value)
        {
            Key = key;
            Title = title;
            Value = value;
            CornerRadius = new CornerRadius(16);
            BorderThickness = new Thickness(2);
            Padding = new Thickness(12);
            Margin = new Thickness(0, 0, 0, 10);
            Cursor = Cursors.Hand;
            SetResourceReference(BackgroundProperty, "SurfaceHi");

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            swatch = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Background = new SolidColorBrush(value) };
            swatch.SetResourceReference(BorderBrushProperty, "TextMute");
            grid.Children.Add(swatch);

            StackPanel texts = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(texts, 1);
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(Ui.Text(title, 14.5, FontWeights.SemiBold, "Text"));
            hexText = Ui.Text(ThemeMath.Hex(value), 13, FontWeights.SemiBold, "TextDim");
            hexText.FontFamily = new FontFamily("Consolas");
            hexText.Margin = new Thickness(10, 1, 0, 0);
            titleRow.Children.Add(hexText);
            texts.Children.Add(titleRow);
            TextBlock hintText = Ui.Text(hint, 12, FontWeights.Normal, "TextMute");
            hintText.TextWrapping = TextWrapping.Wrap;
            hintText.Margin = new Thickness(0, 3, 0, 0);
            texts.Children.Add(hintText);
            grid.Children.Add(texts);
            Child = grid;

            Refresh();
        }

        public void SetColor(Color value)
        {
            Value = value;
            swatch.Background = new SolidColorBrush(value);
            hexText.Text = ThemeMath.Hex(value);
        }

        public void SetActive(bool on)
        {
            active = on;
            Refresh();
        }

        private void Refresh()
        {
            SetResourceReference(BorderBrushProperty, active ? "Accent" : hover ? "TextMute" : "Stroke");
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Refresh();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Refresh();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            Action<ColorSlot> handler = Selected;
            if (handler != null) handler(this);
        }
    }

    public sealed class ThemePreview : Border
    {
        private readonly Border sidebar;
        private readonly Border navActive;
        private readonly Border navOne;
        private readonly Border navTwo;
        private readonly Border card;
        private readonly Border cardBar;
        private readonly Border button;
        private readonly TextBlock title;
        private readonly TextBlock dim;
        private readonly TextBlock mute;
        private readonly TextBlock buttonText;

        public ThemePreview()
        {
            Height = 150;
            CornerRadius = new CornerRadius(18);
            Padding = new Thickness(12);
            BorderThickness = new Thickness(1.5);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            sidebar = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10) };
            StackPanel nav = new StackPanel();
            navActive = new Border { Height = 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 0, 10) };
            navOne = new Border { Height = 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 0, 10) };
            navTwo = new Border { Height = 10, CornerRadius = new CornerRadius(5) };
            nav.Children.Add(navActive);
            nav.Children.Add(navOne);
            nav.Children.Add(navTwo);
            sidebar.Child = nav;
            grid.Children.Add(sidebar);

            StackPanel content = new StackPanel { Margin = new Thickness(12, 2, 0, 0) };
            Grid.SetColumn(content, 1);
            title = new TextBlock { Text = "Library", FontSize = 15, FontWeight = FontWeights.Bold };
            dim = new TextBlock { Text = "Your games, ready to play", FontSize = 11.5, Margin = new Thickness(0, 2, 0, 8) };
            content.Children.Add(title);
            content.Children.Add(dim);

            card = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10) };
            StackPanel cardBody = new StackPanel();
            cardBar = new Border { Height = 8, Width = 90, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left };
            mute = new TextBlock { Text = "Version 1.0.0", FontSize = 10.5, Margin = new Thickness(0, 6, 0, 8) };
            button = new Border { Height = 24, Width = 74, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Left };
            buttonText = new TextBlock { Text = "Play", FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            button.Child = buttonText;
            cardBody.Children.Add(cardBar);
            cardBody.Children.Add(mute);
            cardBody.Children.Add(button);
            card.Child = cardBody;
            content.Children.Add(card);
            grid.Children.Add(content);

            Child = grid;
        }

        public void Update(Dictionary<string, Color> palette, Color accent)
        {
            Background = new SolidColorBrush(palette["Bg"]);
            BorderBrush = new SolidColorBrush(palette["Stroke"]);
            sidebar.Background = new SolidColorBrush(palette["Surface"]);
            navActive.Background = new SolidColorBrush(accent);
            navOne.Background = new SolidColorBrush(palette["Stroke"]);
            navTwo.Background = new SolidColorBrush(palette["Stroke"]);
            card.Background = new SolidColorBrush(palette["Surface"]);
            cardBar.Background = new SolidColorBrush(palette["SurfaceHi"]);
            button.Background = new SolidColorBrush(accent);
            title.Foreground = new SolidColorBrush(palette["Text"]);
            dim.Foreground = new SolidColorBrush(palette["TextDim"]);
            mute.Foreground = new SolidColorBrush(palette["TextMute"]);
            buttonText.Foreground = ThemeMath.Luminance(accent) > 0.62 ? new SolidColorBrush(Color.FromRgb(12, 12, 22)) : Brushes.White;
        }
    }

    public sealed class ThemeStudio : Grid
    {
        private CustomTheme original;
        private readonly Action<CustomTheme> saved;
        private readonly Action<CustomTheme> applied;
        private readonly Action close;
        private readonly Dictionary<string, Color> values = new Dictionary<string, Color>();
        private readonly List<ColorSlot> slots = new List<ColorSlot>();
        private readonly StackPanel slotsPanel = new StackPanel();
        private readonly ThemePreview preview = new ThemePreview();
        private readonly ColorPad pad = new ColorPad();
        private readonly TextBlock editing;
        private readonly Field nameField;
        private readonly TextBlock status;
        private readonly Segmented modeSelector;
        private readonly Grid lightRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        private readonly GlowSurface card;
        private string mode;
        private bool light;
        private ColorSlot selected;

        public ThemeStudio(CustomTheme existing, Action<CustomTheme> saved, Action<CustomTheme> applied, Action close)
        {
            this.saved = saved;
            this.applied = applied;
            this.close = close;
            original = existing;
            Background = new SolidColorBrush(AdminUi.DimColor);

            CustomTheme start = existing != null ? existing.Clone() : new CustomTheme
            {
                Mode = "two",
                Accent = UiSettings.Current.Accent,
                Base = ThemeMath.Hex(Theme.Get("Bg"))
            };
            mode = start.Mode;
            light = start.Light;
            values["accent"] = Theme.Parse(start.Accent, Color.FromRgb(139, 92, 246));
            values["base"] = Theme.Parse(start.Base, Color.FromRgb(13, 13, 23));
            foreach (KeyValuePair<string, Color> pair in start.BuildPalette()) values[pair.Key] = pair.Value;

            card = new GlowSurface
            {
                Radius = 28,
                Padding = new Thickness(30, 26, 30, 24),
                MaxWidth = 940,
                MaxHeight = 700,
                Margin = new Thickness(40, 36, 40, 36),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Stretch,
                FillKey = "Surface"
            };

            Grid layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel head = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            head.Children.Add(Ui.Text(existing == null ? "Create a theme" : "Edit theme", 24, FontWeights.Bold, "Text", true));
            TextBlock sub = Ui.Text("Click a color, choose it with the picker, then press Save Color. When you are done, press Save Theme and Apply.", 13, FontWeights.Normal, "TextDim");
            sub.TextWrapping = TextWrapping.Wrap;
            sub.Margin = new Thickness(0, 4, 0, 0);
            head.Children.Add(sub);
            layout.Children.Add(head);

            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(body, 1);

            StackPanel left = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            preview.Height = 128;
            left.Children.Add(preview);

            editing = Ui.Text("Editing", 13.5, FontWeights.SemiBold, "Text");
            editing.Margin = new Thickness(2, 16, 0, 10);
            left.Children.Add(editing);
            left.Children.Add(pad);

            FxButton saveColor = new FxButton("Save Color", "check", BtnKind.Secondary, 44, null, 17) { Margin = new Thickness(0, 14, 0, 0), Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            saveColor.Click += b => SaveColor();
            left.Children.Add(saveColor);

            ScrollViewer leftScroller = Ui.Scroller(left);
            body.Children.Add(leftScroller);

            Grid right = new Grid { Margin = new Thickness(10, 0, 0, 0) };
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(right, 1);

            nameField = new Field("palette", "Theme name");
            nameField.Limit(24);
            nameField.Value = existing != null ? existing.Name : "";
            right.Children.Add(AdminUi.Labeled("NAME", nameField));

            modeSelector = new Segmented(new[] { "One Color", "Two Colors", "Advanced" }, new[] { "one", "two", "advanced" }, mode, SetMode, 36, 12.5);
            StackPanel modeBlock = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            modeBlock.Children.Add(Ui.Caption("MODE"));
            modeBlock.Children.Add(modeSelector);
            Grid.SetRow(modeBlock, 1);
            right.Children.Add(modeBlock);

            lightRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lightRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lightRow.Children.Add(Ui.Text("Light theme", 14, FontWeights.SemiBold, "Text"));
            FxSwitch lightSwitch = new FxSwitch(light);
            lightSwitch.Toggled += value =>
            {
                light = value;
                RefreshPreview();
            };
            Grid.SetColumn(lightSwitch, 1);
            lightRow.Children.Add(lightSwitch);
            Grid.SetRow(lightRow, 2);
            right.Children.Add(lightRow);

            ScrollViewer scroller = Ui.Scroller(slotsPanel);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            Grid.SetRow(scroller, 3);
            right.Children.Add(scroller);
            body.Children.Add(right);
            layout.Children.Add(body);

            Grid footer = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            status = Ui.Text("", 12.5, FontWeights.Medium, "TextDim");
            status.VerticalAlignment = VerticalAlignment.Center;
            status.TextWrapping = TextWrapping.Wrap;
            footer.Children.Add(status);
            FxButton cancel = new FxButton("Cancel", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            cancel.Click += b => this.close();
            Grid.SetColumn(cancel, 1);
            footer.Children.Add(cancel);
            FxButton saveTheme = new FxButton("Save Theme", "folder", BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            saveTheme.Click += b => SaveTheme();
            Grid.SetColumn(saveTheme, 2);
            footer.Children.Add(saveTheme);
            FxButton apply = new FxButton("Apply", "check", BtnKind.Primary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            apply.Click += b => Apply();
            Grid.SetColumn(apply, 3);
            footer.Children.Add(apply);
            Grid.SetRow(footer, 2);
            layout.Children.Add(footer);

            card.Child = layout;
            Children.Add(card);

            BuildSlots();
            UpdateLightRow();
            RefreshPreview();

            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 200);
            }
        }

        private void UpdateLightRow()
        {
            lightRow.Visibility = mode == "one" ? Visibility.Visible : Visibility.Collapsed;
        }

        private CustomTheme Collect()
        {
            CustomTheme theme = new CustomTheme
            {
                Name = nameField.Value.Trim(),
                Mode = mode,
                Light = light,
                Accent = ThemeMath.Hex(values["accent"]),
                Base = ThemeMath.Hex(values["base"]),
                Colors = new Dictionary<string, string>()
            };
            if (mode == "advanced")
            {
                foreach (string key in CustomTheme.PaletteKeys) theme.Colors[key] = ThemeMath.Hex(values[key]);
            }
            return theme;
        }

        private void SetMode(string next)
        {
            if (next == mode) return;

            CustomTheme current = Collect();
            Dictionary<string, Color> palette = current.BuildPalette();
            if (mode == "one") values["base"] = palette["Bg"];
            if (next == "advanced")
            {
                foreach (KeyValuePair<string, Color> pair in palette) values[pair.Key] = pair.Value;
            }

            mode = next;
            UpdateLightRow();
            BuildSlots();
            RefreshPreview();
        }

        private void BuildSlots()
        {
            slotsPanel.Children.Clear();
            slots.Clear();
            selected = null;

            if (mode == "one")
            {
                AddSlot("accent", "Main color", "The whole theme is built from this single color.");
            }
            else if (mode == "two")
            {
                AddSlot("base", "Base color", "Backgrounds, panels and text are built from it.");
                AddSlot("accent", "Accent color", "Buttons, highlights and active items.");
            }
            else
            {
                AddSlot("accent", "Accent", "Buttons, highlights and active items.");
                AddSlot("Bg", "Background", "The main window background.");
                AddSlot("BgAlt", "Background alt", "Secondary areas behind the content.");
                AddSlot("Surface", "Panel", "Cards and panels.");
                AddSlot("SurfaceHi", "Panel hover", "Inputs and highlighted panels.");
                AddSlot("Stroke", "Border", "Outlines and separators.");
                AddSlot("Text", "Text", "Main text.");
                AddSlot("TextDim", "Muted text", "Secondary text.");
                AddSlot("TextMute", "Faint text", "Hints and captions.");
            }

            for (int i = 0; i < slots.Count; i++) Fx.Reveal(slots[i], i * 30, 10);
            if (slots.Count > 0) SelectSlot(slots[0]);
        }

        private void AddSlot(string key, string title, string hint)
        {
            ColorSlot slot = new ColorSlot(key, title, hint, values[key]);
            slot.Selected += s => SelectSlot(s);
            slots.Add(slot);
            slotsPanel.Children.Add(slot);
        }

        private void SelectSlot(ColorSlot slot)
        {
            if (selected != null) selected.SetActive(false);
            selected = slot;
            slot.SetActive(true);
            pad.Value = slot.Value;
            editing.Text = "Editing: " + slot.Title;
        }

        private void SaveColor()
        {
            if (selected == null)
            {
                Say("Click a color on the right first.", "Warn");
                return;
            }

            Color color = pad.Value;
            values[selected.Key] = color;
            selected.SetColor(color);
            RefreshPreview();
            Say(selected.Title + " saved.", "Success");
        }

        private void RefreshPreview()
        {
            CustomTheme theme = Collect();
            preview.Update(theme.BuildPalette(), values["accent"]);
        }

        private CustomTheme Persist()
        {
            CustomTheme theme = Collect();
            string safe = ThemeStore.SafeFileName(theme.Name);
            if (safe.Length == 0)
            {
                Fail("Give your theme a name.");
                return null;
            }
            theme.Name = safe.Length > 24 ? safe.Substring(0, 24).Trim() : safe;

            bool creating = original == null;
            bool renamed = original != null && !string.Equals(original.Name, theme.Name, StringComparison.OrdinalIgnoreCase);
            if ((creating || renamed) && ThemeStore.Exists(theme.Name))
            {
                Fail("A theme with this name already exists.");
                return null;
            }

            if (!ThemeStore.Save(theme))
            {
                Fail("Could not save the theme.");
                return null;
            }
            if (renamed) ThemeStore.Delete(original.Name);

            original = theme.Clone();
            return theme;
        }

        private void SaveTheme()
        {
            CustomTheme theme = Persist();
            if (theme == null) return;
            Say("Theme '" + theme.Name + "' saved. Press Apply to use it.", "Success");
            saved(theme);
        }

        private void Apply()
        {
            CustomTheme theme = Persist();
            if (theme == null) return;
            applied(theme);
            close();
        }

        private void Say(string message, string key)
        {
            status.Text = message;
            Ui.Tint(status, key);
        }

        private void Fail(string message)
        {
            Say(message, "Danger");
            Fx.Shake(card);
        }
    }
}
