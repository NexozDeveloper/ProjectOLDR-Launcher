using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public abstract class View : Grid
    {
        public virtual void OnShown()
        {
        }

        public virtual void OnHidden()
        {
        }
    }

    public sealed class GameRun
    {
        public GameVersion Version;
        public Process Process;
        public CancellationTokenSource Cancel;
    }

    public sealed class WpfOwner : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; private set; }

        public WpfOwner(Window window)
        {
            Handle = new WindowInteropHelper(window).Handle;
        }
    }

    public static class Ui
    {
        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI");

        public static TextBlock Text(string text, double size = 13, FontWeight? weight = null, string brushKey = "Text", bool display = false)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = weight ?? FontWeights.Normal,
                FontFamily = display ? DisplayFont : Font,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            block.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            return block;
        }

        public static void Tint(TextBlock block, string brushKey)
        {
            block.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        }

        public static Color Lerp(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        public static FrameworkElement Dot(string brushKey, double size, bool pulse)
        {
            Grid grid = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
            Ellipse ring = new Ellipse { Width = size, Height = size, Opacity = 0 };
            ring.SetResourceReference(Shape.FillProperty, brushKey);
            Ellipse core = new Ellipse { Width = size, Height = size };
            core.SetResourceReference(Shape.FillProperty, brushKey);
            grid.Children.Add(ring);
            grid.Children.Add(core);

            if (pulse)
            {
                ring.RenderTransformOrigin = new Point(0.5, 0.5);
                ScaleTransform scale = new ScaleTransform(1, 1);
                ring.RenderTransform = scale;
                DoubleAnimation grow = new DoubleAnimation(1, 2.6, TimeSpan.FromMilliseconds(1600)) { RepeatBehavior = RepeatBehavior.Forever };
                DoubleAnimation fade = new DoubleAnimation(0.55, 0, TimeSpan.FromMilliseconds(1600)) { RepeatBehavior = RepeatBehavior.Forever };
                grid.Loaded += (s, e) =>
                {
                    if (!Fx.On) return;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                    ring.BeginAnimation(UIElement.OpacityProperty, fade);
                };
            }
            return grid;
        }

        public static Border Pill(string text, string colorKey)
        {
            Border pill = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 3, 9, 3),
                VerticalAlignment = VerticalAlignment.Center
            };
            Action paint = () =>
            {
                Color c = Theme.Get(colorKey);
                pill.Background = new SolidColorBrush(Color.FromArgb(38, c.R, c.G, c.B));
            };
            paint();
            pill.Loaded += (s, e) =>
            {
                Theme.Changed -= paint;
                Theme.Changed += paint;
                paint();
            };
            pill.Unloaded += (s, e) => Theme.Changed -= paint;
            pill.Child = Text(text, 11, FontWeights.SemiBold, colorKey);
            return pill;
        }

        public static FrameworkElement Empty(string icon, string title, string message)
        {
            StackPanel panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 60, 0, 0) };
            GlowSurface badge = new GlowSurface { Width = 64, Height = 64, Radius = 20, FillKey = "SurfaceHi", HorizontalAlignment = HorizontalAlignment.Center };
            badge.Child = Icons.Create(icon, 26, "TextDim");
            panel.Children.Add(badge);
            TextBlock t = Text(title, 17, FontWeights.SemiBold, "Text", true);
            t.Margin = new Thickness(0, 16, 0, 4);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            panel.Children.Add(t);
            TextBlock m = Text(message, 13, FontWeights.Normal, "TextMute");
            m.HorizontalAlignment = HorizontalAlignment.Center;
            m.TextAlignment = TextAlignment.Center;
            m.TextWrapping = TextWrapping.Wrap;
            m.MaxWidth = 360;
            panel.Children.Add(m);
            Fx.Reveal(panel, 0, 12);
            return panel;
        }

        public static ScrollViewer Scroller(UIElement content)
        {
            return new ScrollViewer
            {
                Content = content,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false
            };
        }

        public static StackPanel Header(string title, string subtitle)
        {
            StackPanel panel = new StackPanel();
            panel.Children.Add(Text(title, 15, FontWeights.SemiBold, "Text", true));
            if (!string.IsNullOrEmpty(subtitle))
            {
                TextBlock sub = Text(subtitle, 12.5, FontWeights.Normal, "TextMute");
                sub.Margin = new Thickness(0, 3, 0, 0);
                sub.TextWrapping = TextWrapping.Wrap;
                panel.Children.Add(sub);
            }
            return panel;
        }

        private static BitmapImage logoSource;

        public static BitmapImage LogoSource
        {
            get
            {
                if (logoSource == null)
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.UriSource = new Uri("pack://application:,,,/ProjectOLDR;component/assets/app.png", UriKind.Absolute);
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.EndInit();
                    image.Freeze();
                    logoSource = image;
                }
                return logoSource;
            }
        }

        public static Border Logo(double size, double radius)
        {
            return new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(radius),
                Background = new ImageBrush(LogoSource) { Stretch = Stretch.UniformToFill },
                SnapsToDevicePixels = true
            };
        }

        public static FrameworkElement FestiveLogo(double size, double radius)
        {
            Grid holder = new Grid { Width = size, Height = size };
            holder.Children.Add(Logo(size, radius));
            SantaHat hat = new SantaHat(size * 0.8)
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(-size * 0.16, -size * 0.46, 0, 0)
            };
            holder.Children.Add(hat);
            return holder;
        }

        public static ImageSource DecodeImage(string data)
        {
            if (string.IsNullOrWhiteSpace(data)) return null;
            try
            {
                string value = data.Trim();
                if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    BitmapImage remote = new BitmapImage(new Uri(value, UriKind.Absolute));
                    return remote;
                }

                int marker = value.IndexOf("base64,", StringComparison.Ordinal);
                if (marker < 0) return null;
                byte[] bytes = Convert.FromBase64String(value.Substring(marker + 7));
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = new MemoryStream(bytes);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }

        public static string EncodeImageFile(string path, int maxSide)
        {
            BitmapImage source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.UriSource = new Uri(path, UriKind.Absolute);
            source.EndInit();

            BitmapSource frame = source;
            int longest = Math.Max(source.PixelWidth, source.PixelHeight);
            if (longest > maxSide)
            {
                double factor = (double)maxSide / longest;
                frame = new TransformedBitmap(source, new ScaleTransform(factor, factor));
            }

            JpegBitmapEncoder encoder = new JpegBitmapEncoder { QualityLevel = 88 };
            encoder.Frames.Add(BitmapFrame.Create(frame));
            using (MemoryStream stream = new MemoryStream())
            {
                encoder.Save(stream);
                return "data:image/jpeg;base64," + Convert.ToBase64String(stream.ToArray());
            }
        }

        public static TextBlock Caption(string text)
        {
            TextBlock block = Text(text, 11, FontWeights.SemiBold, "TextMute");
            block.Margin = new Thickness(2, 0, 0, 6);
            return block;
        }

        public static bool IsOwner(string username)
        {
            return SupabaseApi.IsOwner(username);
        }

        public static StackPanel NameRow(string text, string username, double size, FontWeight weight)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            TextBlock name = Text(text, size, weight, "Text");
            name.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(name);
            if (IsOwner(username))
            {
                Border badge = Pill("Owner", "Danger");
                badge.Margin = new Thickness(8, 0, 0, 0);
                badge.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(badge);
            }
            return row;
        }

        public static string FormatSize(long bytes)
        {
            return (bytes / 1048576.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " MB";
        }

        public static string FormatDate(string raw)
        {
            DateTime parsed;
            if (DateTime.TryParse(raw, out parsed)) return parsed.ToLocalTime().ToString("MMM d, yyyy");
            return raw ?? "";
        }
    }

    public sealed class Field : Grid
    {
        private readonly TextBox box;
        private readonly PasswordBox pass;
        private readonly TextBlock hint;
        private readonly bool password;
        private FxButton eye;
        private bool revealed;

        public event Action Changed;
        public event Action Submit;

        public Field(string icon, string placeholder, bool password = false, double height = 46, bool multiline = false)
        {
            this.password = password;
            Height = height;
            Style boxStyle = (Style)Application.Current.FindResource("FxTextBox");
            Style passStyle = (Style)Application.Current.FindResource("FxPasswordBox");
            double left = icon == null ? 16 : 44;
            double right = password ? 46 : 16;

            box = new TextBox { Style = boxStyle, Padding = new Thickness(left, multiline ? 12 : 0, right, multiline ? 12 : 0), FontFamily = Ui.Font };
            if (multiline)
            {
                box.TextWrapping = TextWrapping.Wrap;
                box.AcceptsReturn = true;
                box.VerticalContentAlignment = VerticalAlignment.Top;
            }
            box.TextChanged += (s, e) => OnChanged();
            box.KeyDown += OnKey;

            pass = new PasswordBox { Style = passStyle, Padding = new Thickness(left, 0, right, 0), FontFamily = Ui.Font };
            pass.PasswordChanged += (s, e) => OnChanged();
            pass.KeyDown += OnKey;

            Children.Add(password ? (UIElement)pass : box);
            if (password) { box.Visibility = Visibility.Collapsed; Children.Add(box); }

            if (icon != null)
            {
                FrameworkElement glyph = Icons.Create(icon, 18, "TextMute");
                glyph.HorizontalAlignment = HorizontalAlignment.Left;
                glyph.VerticalAlignment = multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
                glyph.Margin = new Thickness(14, multiline ? 14 : 0, 0, 0);
                Children.Add(glyph);
            }

            hint = Ui.Text(placeholder, 14, FontWeights.Normal, "TextMute");
            hint.IsHitTestVisible = false;
            hint.HorizontalAlignment = HorizontalAlignment.Left;
            hint.VerticalAlignment = multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
            hint.Margin = new Thickness(left + 1, multiline ? 12 : 0, 0, 0);
            Children.Add(hint);

            if (password)
            {
                eye = new FxButton("", "eye", BtnKind.Ghost, 32, "TextMute", 17);
                eye.HorizontalAlignment = HorizontalAlignment.Right;
                eye.VerticalAlignment = VerticalAlignment.Center;
                eye.Margin = new Thickness(0, 0, 7, 0);
                eye.Click += b => Toggle();
                Children.Add(eye);
            }
        }

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            if (Keyboard.Modifiers != ModifierKeys.None) return;
            Action handler = Submit;
            if (handler != null && !(sender is TextBox && box.AcceptsReturn)) handler();
        }

        private void OnChanged()
        {
            hint.Visibility = Value.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            Action handler = Changed;
            if (handler != null) handler();
        }

        private void Toggle()
        {
            string current = Value;
            revealed = !revealed;
            if (revealed)
            {
                box.Text = current;
                box.Visibility = Visibility.Visible;
                pass.Visibility = Visibility.Collapsed;
                eye.SetIcon("eyeoff");
                box.Focus();
                box.CaretIndex = box.Text.Length;
            }
            else
            {
                pass.Password = current;
                pass.Visibility = Visibility.Visible;
                box.Visibility = Visibility.Collapsed;
                eye.SetIcon("eye");
                pass.Focus();
            }
        }

        public string Value
        {
            get
            {
                if (!password) return box.Text;
                return revealed ? box.Text : pass.Password;
            }
            set
            {
                string v = value ?? "";
                if (!password) box.Text = v;
                else
                {
                    box.Text = v;
                    pass.Password = v;
                }
                hint.Visibility = v.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public void Limit(int length)
        {
            box.MaxLength = length;
            pass.MaxLength = length;
        }

        public void Focus2()
        {
            if (password && !revealed) pass.Focus();
            else box.Focus();
        }
    }

    public sealed class AvatarView : Grid
    {
        private readonly Ellipse photo;
        private readonly TextBlock initial;
        private readonly GlowSurface back;

        public AvatarView(double size)
        {
            Width = size;
            Height = size;
            back = new GlowSurface { Radius = size / 2, AccentFill = true, StrokeKey = null, Width = size, Height = size };
            initial = Ui.Text("?", size * 0.42, FontWeights.Bold, "OnAccent", true);
            initial.HorizontalAlignment = HorizontalAlignment.Center;
            initial.VerticalAlignment = VerticalAlignment.Center;
            photo = new Ellipse { Width = size, Height = size, Visibility = Visibility.Collapsed };
            Children.Add(back);
            Children.Add(initial);
            Children.Add(photo);
        }

        public void SetProfile(LauncherProfile profile)
        {
            if (profile == null) return;
            SetData(profile.AvatarData, profile.Initial);
        }

        public void SetData(string data, string letter)
        {
            initial.Text = string.IsNullOrEmpty(letter) ? "?" : letter;
            BitmapImage image = Decode(data);
            if (image == null)
            {
                photo.Visibility = Visibility.Collapsed;
                initial.Visibility = Visibility.Visible;
                return;
            }
            photo.Fill = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            photo.Visibility = Visibility.Visible;
            initial.Visibility = Visibility.Collapsed;
        }

        private static BitmapImage Decode(string data)
        {
            if (string.IsNullOrWhiteSpace(data)) return null;
            try
            {
                int marker = data.IndexOf("base64,", StringComparison.Ordinal);
                if (marker < 0) return null;
                byte[] bytes = Convert.FromBase64String(data.Substring(marker + 7));
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = new MemoryStream(bytes);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }
    }

    public static class Toasts
    {
        public static Panel Host;

        public static void Show(string text, bool ok = true)
        {
            if (Host == null) return;

            GlowSurface card = new GlowSurface
            {
                Radius = 14,
                FillKey = "SurfaceHi",
                Padding = new Thickness(14, 12, 18, 12),
                MinWidth = 240,
                MaxWidth = 440,
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            FrameworkElement icon = Icons.Create(ok ? "check" : "close", 18, ok ? "Success" : "Danger");
            icon.Margin = new Thickness(0, 0, 12, 0);
            TextBlock message = Ui.Text(text, 13, FontWeights.Medium, "Text");
            message.TextWrapping = TextWrapping.Wrap;
            message.MaxWidth = 340;
            message.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(icon);
            row.Children.Add(message);
            card.Child = row;

            Host.Children.Add(card);
            Fx.Reveal(card, 0, 26);

            DispatcherTimer life = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.6) };
            life.Tick += (s, e) =>
            {
                life.Stop();
                Fx.To(card, UIElement.OpacityProperty, 0, 280);
                DispatcherTimer remove = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) };
                remove.Tick += (s2, e2) =>
                {
                    remove.Stop();
                    Host.Children.Remove(card);
                };
                remove.Start();
            };
            life.Start();
        }
    }
}
