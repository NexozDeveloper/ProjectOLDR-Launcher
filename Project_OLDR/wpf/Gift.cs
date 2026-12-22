using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public sealed class GiftBox : FrameworkElement
    {
        public static readonly DependencyProperty LiftProperty = DependencyProperty.Register("Lift", typeof(double), typeof(GiftBox),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush ShadowBrush = Festive.Solid(Color.FromArgb(70, 0, 0, 0));
        private static readonly Brush SheenBrush = Festive.Solid(Color.FromArgb(60, 255, 255, 255));
        private static readonly Brush GlowBrush = BuildGlow();
        private static readonly Brush SparkBrush = Festive.Solid(Color.FromRgb(0xFF, 0xF0, 0xA8));

        private readonly Brush bodyBrush;
        private readonly Brush lidBrush;
        private readonly Brush ribbonBrush;
        private readonly Pen loopPen;

        public GiftBox(Color color, Color ribbon)
        {
            IsHitTestVisible = false;
            bodyBrush = Gradient(Festive.Mix(color, Colors.White, 0.22), Festive.Mix(color, Colors.Black, 0.32), 90);
            lidBrush = Gradient(Festive.Mix(color, Colors.White, 0.4), Festive.Mix(color, Colors.Black, 0.1), 90);
            ribbonBrush = Gradient(Festive.Mix(ribbon, Colors.White, 0.45), Festive.Mix(ribbon, Colors.Black, 0.18), 0);
            Pen pen = new Pen(Festive.Solid(Festive.Mix(ribbon, Colors.Black, 0.35)), 0.8);
            pen.Freeze();
            loopPen = pen;
        }

        public double Lift
        {
            get { return (double)GetValue(LiftProperty); }
            set { SetValue(LiftProperty, value); }
        }

        private static Brush Gradient(Color from, Color to, double angle)
        {
            LinearGradientBrush brush = new LinearGradientBrush(from, to, angle);
            brush.Freeze();
            return brush;
        }

        private static Brush BuildGlow()
        {
            RadialGradientBrush brush = new RadialGradientBrush();
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(235, 255, 244, 190), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(110, 255, 214, 120), 0.5));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 200, 90), 1));
            brush.Freeze();
            return brush;
        }

        private void DrawStar(DrawingContext dc, double x, double y, double size, double opacity)
        {
            if (opacity <= 0.02) return;
            dc.PushOpacity(Math.Min(1, opacity));
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new ScaleTransform(size, size));
            dc.DrawGeometry(SparkBrush, null, Festive.Star);
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double scale = Math.Min(ActualWidth, ActualHeight) / 100.0;
            if (scale < 0.05) return;
            double lift = Math.Max(0, Math.Min(1.2, Lift));

            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.DrawEllipse(ShadowBrush, null, new Point(50, 93), 32, 4.5);

            if (lift > 0.02)
            {
                dc.PushOpacity(Math.Min(1, lift * 1.3));
                dc.DrawEllipse(GlowBrush, null, new Point(50, 42), 30 + 16 * lift, 20 + 16 * lift);
                dc.Pop();
                DrawStar(dc, 32, 30 - lift * 14, 4.2, lift * 1.2);
                DrawStar(dc, 68, 24 - lift * 18, 5.2, lift * 1.2);
                DrawStar(dc, 50, 14 - lift * 12, 3.4, lift * 1.2);
            }

            dc.DrawRoundedRectangle(bodyBrush, null, new Rect(14, 48, 72, 42), 6, 6);
            dc.DrawRoundedRectangle(SheenBrush, null, new Rect(17, 51, 7, 36), 3, 3);
            dc.DrawRectangle(ribbonBrush, null, new Rect(43, 48, 14, 42));

            TransformGroup lid = new TransformGroup();
            lid.Children.Add(new RotateTransform(-lift * 22, 8, 50));
            lid.Children.Add(new TranslateTransform(-lift * 9, -lift * 24));
            dc.PushTransform(lid);
            dc.DrawRoundedRectangle(lidBrush, null, new Rect(8, 34, 84, 16), 5, 5);
            dc.DrawRectangle(ribbonBrush, null, new Rect(43, 34, 14, 16));
            dc.DrawRoundedRectangle(SheenBrush, null, new Rect(12, 36, 76, 2.6), 1.3, 1.3);

            dc.PushTransform(new RotateTransform(-28, 40, 31));
            dc.DrawEllipse(ribbonBrush, loopPen, new Point(40, 29), 11, 6.5);
            dc.Pop();
            dc.PushTransform(new RotateTransform(28, 60, 31));
            dc.DrawEllipse(ribbonBrush, loopPen, new Point(60, 29), 11, 6.5);
            dc.Pop();
            dc.DrawEllipse(ribbonBrush, loopPen, new Point(50, 31), 5.6, 5.2);
            dc.Pop();

            dc.Pop();
        }
    }

    internal enum GiftState
    {
        Locked,
        Available,
        Claimed,
        Missed
    }

    internal sealed class GiftCard : GlowSurface
    {
        private readonly Grid root = new Grid();
        private readonly Grid art = new Grid { Width = 112, Height = 112, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 4) };
        private readonly Grid badgeHost = new Grid { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 2, 2) };
        private readonly Grid footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        private readonly Ellipse ring;
        private readonly ScaleTransform ringScale = new ScaleTransform(1, 1);
        private readonly RotateTransform boxRotate = new RotateTransform(0);
        private readonly TranslateTransform boxShift = new TranslateTransform(0, 0);
        private readonly GiftBox box;
        private readonly Color color;
        private readonly int index;
        private readonly string unlockText;

        public event Action<GiftCard> OpenRequested;

        public int Day { get; private set; }
        public GiftBox Box { get { return box; } }

        public GiftCard(int day, DateTime date, int reward, Color color, Color ribbon, int index)
        {
            Day = day;
            this.color = color;
            this.index = index;
            unlockText = "Unlocks " + date.ToString("MMM d", CultureInfo.InvariantCulture);

            Radius = 22;
            Padding = new Thickness(14, 18, 14, 16);
            Margin = new Thickness(6);
            LiftAmount = 3;
            GlowSize = 300;

            StackPanel content = new StackPanel();
            TextBlock dayLabel = Ui.Text("DAY " + day, 11, FontWeights.SemiBold, "TextMute");
            dayLabel.HorizontalAlignment = HorizontalAlignment.Center;
            content.Children.Add(dayLabel);
            TextBlock dateLabel = Ui.Text(date.ToString("MMM d", CultureInfo.InvariantCulture), 15, FontWeights.SemiBold, "Text");
            dateLabel.HorizontalAlignment = HorizontalAlignment.Center;
            dateLabel.Margin = new Thickness(0, 2, 0, 0);
            content.Children.Add(dateLabel);

            RadialGradientBrush halo = new RadialGradientBrush();
            halo.GradientStops.Add(new GradientStop(Color.FromArgb(120, color.R, color.G, color.B), 0));
            halo.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            Ellipse glow = new Ellipse { Width = 112, Height = 112, Fill = halo, IsHitTestVisible = false };
            art.Children.Add(glow);

            ring = new Ellipse { Width = 92, Height = 92, StrokeThickness = 2, Visibility = Visibility.Collapsed, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = ringScale, IsHitTestVisible = false };
            ring.SetResourceReference(Shape.StrokeProperty, "Accent");
            art.Children.Add(ring);

            box = new GiftBox(color, ribbon) { Width = 86, Height = 86, RenderTransformOrigin = new Point(0.5, 0.85) };
            TransformGroup group = new TransformGroup();
            group.Children.Add(boxRotate);
            group.Children.Add(boxShift);
            box.RenderTransform = group;
            art.Children.Add(box);
            art.Children.Add(badgeHost);
            content.Children.Add(art);

            TextBlock amount = Ui.Text("+" + reward, 30, FontWeights.Bold, "Text", true);
            amount.HorizontalAlignment = HorizontalAlignment.Center;
            content.Children.Add(amount);
            TextBlock unit = Ui.Text(reward == 1 ? "day of VIP" : "days of VIP", 12, FontWeights.Medium, "TextMute");
            unit.HorizontalAlignment = HorizontalAlignment.Center;
            content.Children.Add(unit);
            content.Children.Add(footer);

            root.Children.Add(content);
            Child = root;
            Unloaded += (s, e) => StopIdle();
        }

        private static FrameworkElement Badge(string icon, string fillKey)
        {
            GlowSurface badge = new GlowSurface { Width = 30, Height = 30, Radius = 15, FillKey = fillKey, StrokeKey = null };
            badge.Child = Icons.Create(icon, 16, "OnAccent");
            return badge;
        }

        public void SetState(GiftState state)
        {
            StopIdle();
            badgeHost.Children.Clear();
            footer.Children.Clear();
            box.BeginAnimation(GiftBox.LiftProperty, null);
            box.Lift = state == GiftState.Claimed ? 1 : 0;
            art.Opacity = state == GiftState.Locked || state == GiftState.Missed ? 0.5 : 1;
            ring.Visibility = state == GiftState.Available ? Visibility.Visible : Visibility.Collapsed;
            Tint = state == GiftState.Available || state == GiftState.Claimed ? color : (Color?)null;

            if (state == GiftState.Locked)
            {
                GlowSurface lockBadge = new GlowSurface { Width = 30, Height = 30, Radius = 15, FillKey = "SurfaceHi" };
                lockBadge.Child = Icons.Create("lock", 15, "TextDim");
                badgeHost.Children.Add(lockBadge);
                TextBlock text = Ui.Text(unlockText, 12.5, FontWeights.Medium, "TextMute");
                text.HorizontalAlignment = HorizontalAlignment.Center;
                text.Margin = new Thickness(0, 10, 0, 10);
                footer.Children.Add(text);
            }
            else if (state == GiftState.Available)
            {
                FxButton open = new FxButton("Open gift", "gift", BtnKind.Primary, 44, null, 18);
                open.Click += b =>
                {
                    Action<GiftCard> handler = OpenRequested;
                    if (handler != null) handler(this);
                };
                footer.Children.Add(open);
                StartIdle();
            }
            else if (state == GiftState.Claimed)
            {
                FrameworkElement check = Badge("check", "Success");
                badgeHost.Children.Add(check);
                if (Fx.On)
                {
                    check.RenderTransformOrigin = new Point(0.5, 0.5);
                    ScaleTransform pop = new ScaleTransform(0.2, 0.2);
                    check.RenderTransform = pop;
                    Fx.To(pop, ScaleTransform.ScaleXProperty, 1, 520, Fx.Spring);
                    Fx.To(pop, ScaleTransform.ScaleYProperty, 1, 520, Fx.Spring);
                }
                Border pill = Ui.Pill("Opened", "Success");
                pill.HorizontalAlignment = HorizontalAlignment.Center;
                pill.Margin = new Thickness(0, 8, 0, 8);
                footer.Children.Add(pill);
            }
            else
            {
                TextBlock text = Ui.Text("Expired", 12.5, FontWeights.Medium, "TextMute");
                text.HorizontalAlignment = HorizontalAlignment.Center;
                text.Margin = new Thickness(0, 10, 0, 10);
                footer.Children.Add(text);
            }
            InvalidateVisual();
        }

        private void StartIdle()
        {
            if (!Fx.On) return;

            DoubleAnimation bob = new DoubleAnimation(-3.5, 3.5, TimeSpan.FromMilliseconds(1300))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                BeginTime = TimeSpan.FromMilliseconds(index * 170)
            };
            boxShift.BeginAnimation(TranslateTransform.YProperty, bob);

            DoubleAnimationUsingKeyFrames wiggle = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(600 + index * 350) };
            double[][] frames = { new double[] { 0, 0 }, new double[] { -9, 90 }, new double[] { 9, 190 }, new double[] { -7, 290 }, new double[] { 6, 380 }, new double[] { 0, 460 }, new double[] { 0, 3600 } };
            foreach (double[] frame in frames) wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(frame[0], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(frame[1]))));
            boxRotate.BeginAnimation(RotateTransform.AngleProperty, wiggle);

            DoubleAnimation grow = new DoubleAnimation(0.78, 1.32, TimeSpan.FromMilliseconds(1700)) { RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Fx.Out };
            ringScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            ringScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            DoubleAnimation fade = new DoubleAnimation(0.85, 0, TimeSpan.FromMilliseconds(1700)) { RepeatBehavior = RepeatBehavior.Forever };
            ring.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        private void StopIdle()
        {
            boxShift.BeginAnimation(TranslateTransform.YProperty, null);
            boxRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            ringScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            ringScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            ring.BeginAnimation(UIElement.OpacityProperty, null);
            boxShift.Y = 0;
            boxRotate.Angle = 0;
            ring.Opacity = 1;
        }

        public void PlayOpen()
        {
            StopIdle();
            ring.Visibility = Visibility.Collapsed;
            if (Fx.On)
            {
                DoubleAnimationUsingKeyFrames shake = new DoubleAnimationUsingKeyFrames();
                double[][] frames = { new double[] { 0, 0 }, new double[] { -12, 70 }, new double[] { 12, 150 }, new double[] { -10, 230 }, new double[] { 10, 310 }, new double[] { -6, 390 }, new double[] { 0, 470 } };
                foreach (double[] frame in frames) shake.KeyFrames.Add(new EasingDoubleKeyFrame(frame[0], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(frame[1]))));
                boxRotate.BeginAnimation(RotateTransform.AngleProperty, shake);
                Fx.Scale(art, 1.16, 220);
                DispatcherTimer settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(520) };
                settle.Tick += (s, e) =>
                {
                    settle.Stop();
                    Fx.Scale(art, 1, 420);
                };
                settle.Start();
            }
            Fx.To(box, GiftBox.LiftProperty, 1, 760, Fx.Spring, Fx.On ? 480 : 0);
        }

        public void FloatText(string text)
        {
            TextBlock label = Ui.Text(text, 19, FontWeights.Bold, "Accent", true);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Top;
            label.Margin = new Thickness(0, 90, 0, 0);
            label.IsHitTestVisible = false;
            root.Children.Add(label);
            if (!Fx.On)
            {
                DispatcherTimer quick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
                quick.Tick += (s, e) =>
                {
                    quick.Stop();
                    root.Children.Remove(label);
                };
                quick.Start();
                return;
            }

            Fx.Xf(label);
            Fx.Lift(label, -70, 1500);
            Fx.To(label, UIElement.OpacityProperty, 0, 1500, null, 500);
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2100) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                root.Children.Remove(label);
            };
            timer.Start();
        }

        public Point Center()
        {
            return new Point(ActualWidth / 2, 98);
        }
    }

    public sealed class GiftView : View
    {
        private static readonly Color[] BoxColors =
        {
            Color.FromRgb(0xE5, 0x38, 0x3B),
            Color.FromRgb(0x2E, 0xBF, 0x6B),
            Color.FromRgb(0xF2, 0xB1, 0x1F),
            Color.FromRgb(0x3A, 0xA7, 0xFF),
            Color.FromRgb(0xB0, 0x5C, 0xFF),
            Color.FromRgb(0xFF, 0x7A, 0x45),
            Color.FromRgb(0x2D, 0xD4, 0xBF)
        };

        private static readonly Color[] RibbonColors =
        {
            Color.FromRgb(0xFF, 0xD7, 0x6A),
            Color.FromRgb(0xFF, 0xE0, 0x8A),
            Color.FromRgb(0xE5, 0x38, 0x3B),
            Color.FromRgb(0xFF, 0xFF, 0xFF),
            Color.FromRgb(0xFF, 0xD7, 0x6A),
            Color.FromRgb(0xFF, 0xF1, 0xC2),
            Color.FromRgb(0xFF, 0xFF, 0xFF)
        };

        private readonly ShellView shell;
        private readonly Grid stage = new Grid();
        private readonly DispatcherTimer ticker = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly List<GiftCard> cards = new List<GiftCard>();
        private GiftStatus status;
        private TimeSpan offset = TimeSpan.Zero;
        private TextBlock vipValue;
        private TextBlock christmasValue;
        private int generation;
        private bool busy;

        public GiftView(ShellView shell)
        {
            this.shell = shell;
            Children.Add(stage);
            ticker.Tick += (s, e) => UpdateClocks();
        }

        public override void OnShown()
        {
            ticker.Start();
            _ = LoadAsync();
        }

        public override void OnHidden()
        {
            ticker.Stop();
        }

        private DateTimeOffset Now
        {
            get { return DateTimeOffset.UtcNow + offset; }
        }

        private void ShowMessage(string message)
        {
            stage.Children.Clear();
            cards.Clear();
            stage.Children.Add(Ui.Empty("gift", "Gifts are not available", message));
        }

        private async Task LoadAsync()
        {
            int ticket = ++generation;
            try
            {
                ApiResult result = await SupabaseApi.GetGiftStatusAsync(shell.Username, shell.Password);
                if (ticket != generation) return;
                if (!result.Success)
                {
                    ShowMessage(result.Message);
                    return;
                }

                GiftStatus parsed = GiftStatus.Parse(result.Data);
                if (parsed == null)
                {
                    ShowMessage("The gift data could not be read.");
                    return;
                }

                status = parsed;
                SyncClock(status.ServerNow);
                Render();
                _ = shell.RefreshGiftBadgeAsync();
            }
            catch (Exception ex)
            {
                if (ticket == generation) ShowMessage(ex.Message);
            }
        }

        private void SyncClock(string serverNow)
        {
            DateTimeOffset? server = GiftStatus.ParseTime(serverNow);
            if (server.HasValue) offset = server.Value - DateTimeOffset.UtcNow;
        }

        private GiftState StateOf(int day)
        {
            if (status.Claimed.Contains(day)) return GiftState.Claimed;
            if (status.TodayDay > status.TotalDays) return GiftState.Missed;
            if (day <= status.TodayDay) return GiftState.Available;
            return GiftState.Locked;
        }

        private void Render()
        {
            stage.Children.Clear();
            cards.Clear();

            StackPanel page = new StackPanel();
            UIElement hero = BuildHero();
            page.Children.Add(hero);
            Fx.Reveal(hero, 0, 14);

            int total = Math.Max(1, Math.Min(status.TotalDays, 7));
            UniformGrid grid = new UniformGrid { Columns = total, Margin = new Thickness(-6, 0, -6, 0) };
            DateTime first = status.FirstDay();
            for (int day = 1; day <= total; day++)
            {
                int slot = (day - 1) % BoxColors.Length;
                GiftCard card = new GiftCard(day, first.AddDays(day - 1), GiftStatus.RewardDays(day), BoxColors[slot], RibbonColors[slot], day - 1);
                card.SetState(StateOf(day));
                card.OpenRequested += c => _ = ClaimAsync(c);
                cards.Add(card);
                grid.Children.Add(card);
                Fx.Reveal(card, 120 + (day - 1) * 90, 24);
            }
            page.Children.Add(grid);

            int sum = (1 << total) - 1;
            TextBlock summary = Ui.Text("Open all " + total + " gifts to collect " + sum + " days of VIP. Every gift doubles the one before it.", 12.5, FontWeights.Medium, "TextMute");
            summary.TextWrapping = TextWrapping.Wrap;
            summary.TextAlignment = TextAlignment.Center;
            summary.HorizontalAlignment = HorizontalAlignment.Center;
            summary.Margin = new Thickness(0, 10, 0, 0);
            page.Children.Add(summary);
            Fx.Reveal(summary, 520, 10);

            UIElement bar = BuildVipBar();
            page.Children.Add(bar);
            Fx.Reveal(bar, 620, 18);

            ScrollViewer scroller = Ui.Scroller(page);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            stage.Children.Add(scroller);
            UpdateClocks();
        }

        private UIElement BuildHero()
        {
            GlowSurface hero = new GlowSurface { Radius = 24, Padding = new Thickness(26, 22, 26, 22), Margin = new Thickness(0, 0, 0, 14), Tint = Color.FromRgb(0xE5, 0x38, 0x3B), GlowSize = 460 };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            GlowSurface badge = new GlowSurface { Width = 56, Height = 56, Radius = 18, AccentFill = true, StrokeKey = null, VerticalAlignment = VerticalAlignment.Center };
            badge.Child = Icons.Create("gift", 28, "OnAccent");
            left.Children.Add(badge);

            StackPanel texts = new StackPanel { Margin = new Thickness(18, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Ui.Text("Christmas Gifts", 24, FontWeights.Bold, "Text", true));
            TextBlock sub = Ui.Text("Open a gift every day until Christmas. Each gift gives twice the VIP time of the day before, and it all stacks.", 13, FontWeights.Normal, "TextDim");
            sub.TextWrapping = TextWrapping.Wrap;
            sub.TextTrimming = TextTrimming.None;
            sub.MaxWidth = 520;
            sub.Margin = new Thickness(0, 4, 0, 0);
            texts.Children.Add(sub);
            left.Children.Add(texts);
            grid.Children.Add(left);

            GlowSurface chip = new GlowSurface { Radius = 16, Padding = new Thickness(18, 12, 18, 12), FillKey = "SurfaceHi", VerticalAlignment = VerticalAlignment.Center };
            StackPanel chipBody = new StackPanel { Orientation = Orientation.Horizontal };
            chipBody.Children.Add(Icons.Create("snow", 20, "Accent"));
            christmasValue = Ui.Text("", 15, FontWeights.Bold, "Text", true);
            christmasValue.Margin = new Thickness(10, 0, 0, 0);
            christmasValue.VerticalAlignment = VerticalAlignment.Center;
            chipBody.Children.Add(christmasValue);
            chip.Child = chipBody;
            Grid.SetColumn(chip, 1);
            grid.Children.Add(chip);

            hero.Child = grid;
            return hero;
        }

        private UIElement BuildVipBar()
        {
            GlowSurface bar = new GlowSurface { Radius = 22, Padding = new Thickness(24, 18, 24, 18), Margin = new Thickness(0, 16, 0, 6), GlowSize = 420 };
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            GlowSurface crown = new GlowSurface { Width = 48, Height = 48, Radius = 15, AccentFill = true, StrokeKey = null, VerticalAlignment = VerticalAlignment.Center };
            crown.Child = Icons.Create("crown", 24, "OnAccent");
            row.Children.Add(crown);

            StackPanel texts = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(Ui.Text("VIP Left Time : ", 18, FontWeights.SemiBold, "TextDim"));
            vipValue = Ui.Text("", 20, FontWeights.Bold, "Accent", true);
            line.Children.Add(vipValue);
            texts.Children.Add(line);
            TextBlock note = Ui.Text("Every gift you open is added on top of your current VIP time.", 12.5, FontWeights.Normal, "TextMute");
            note.Margin = new Thickness(0, 3, 0, 0);
            texts.Children.Add(note);
            row.Children.Add(texts);

            bar.Child = row;
            return bar;
        }

        private static string FormatSpan(TimeSpan span)
        {
            if (span < TimeSpan.Zero) span = TimeSpan.Zero;
            return string.Format(CultureInfo.InvariantCulture, "{0}d {1:00}h {2:00}m {3:00}s", (int)span.TotalDays, span.Hours, span.Minutes, span.Seconds);
        }

        private void UpdateClocks()
        {
            if (status == null) return;
            DateTimeOffset now = Now;

            if (vipValue != null)
            {
                if (status.VipPermanent)
                {
                    vipValue.Text = "Permanent";
                }
                else
                {
                    DateTimeOffset? until = GiftStatus.ParseTime(status.VipExpiresAt);
                    vipValue.Text = until.HasValue ? FormatSpan(until.Value - now) : FormatSpan(TimeSpan.Zero);
                }
            }

            if (christmasValue != null)
            {
                DateTimeOffset? christmas = GiftStatus.ParseTime(status.ChristmasAt);
                DateTimeOffset? end = GiftStatus.ParseTime(status.EventEndAt);
                if (christmas.HasValue && now < christmas.Value) christmasValue.Text = "Christmas in " + FormatSpan(christmas.Value - now);
                else if (end.HasValue && now >= end.Value) christmasValue.Text = "See you next Christmas!";
                else christmasValue.Text = "Merry Christmas!";
            }
        }

        private async Task ClaimAsync(GiftCard card)
        {
            if (busy || status == null) return;
            busy = true;
            ApiResult result = await SupabaseApi.ClaimGiftAsync(shell.Username, shell.Password, card.Day);
            busy = false;

            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                Fx.Shake(card);
                await LoadAsync();
                return;
            }

            GiftClaimResult claim = GiftClaimResult.Parse(result.Data);
            int days = claim != null && claim.DaysGranted > 0 ? claim.DaysGranted : GiftStatus.RewardDays(card.Day);
            if (!status.Claimed.Contains(card.Day)) status.Claimed.Add(card.Day);
            if (claim != null)
            {
                status.VipPermanent = claim.VipPermanent;
                status.VipExpiresAt = claim.VipExpiresAt;
                SyncClock(claim.ServerNow);
            }

            card.PlayOpen();
            card.FloatText("+" + days + (days == 1 ? " day" : " days"));
            Point origin = card.TranslatePoint(card.Center(), shell.Window.Effects);
            shell.Window.Effects.Burst(origin, 90, true);
            shell.Window.Effects.Burst(origin, 16, false);

            if (claim != null && claim.VipPermanent) Toasts.Show("Gift opened! Your VIP is already permanent, enjoy the gift.");
            else Toasts.Show("+" + days + (days == 1 ? " day" : " days") + " of VIP added to your account!");

            UpdateClocks();
            _ = shell.RefreshGiftBadgeAsync();

            await Task.Delay(Fx.On ? 1100 : 0);
            if (status != null && cards.Contains(card)) card.SetState(GiftState.Claimed);
            UpdateClocks();
        }
    }
}
