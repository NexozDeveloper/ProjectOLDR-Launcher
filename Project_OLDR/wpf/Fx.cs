using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public static class Fx
    {
        public static readonly IEasingFunction Out = new CubicEase { EasingMode = EasingMode.EaseOut };
        public static readonly IEasingFunction Spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };

        public static bool On
        {
            get { return UiSettings.Current.Animations; }
        }

        public static void To(IAnimatable target, DependencyProperty property, double value, int ms, IEasingFunction ease = null, int delay = 0)
        {
            if (!On || ms <= 0)
            {
                target.BeginAnimation(property, null);
                ((DependencyObject)target).SetValue(property, value);
                return;
            }
            DoubleAnimation animation = new DoubleAnimation
            {
                To = value,
                Duration = TimeSpan.FromMilliseconds(ms),
                EasingFunction = ease ?? Out,
                BeginTime = TimeSpan.FromMilliseconds(delay)
            };
            target.BeginAnimation(property, animation);
        }

        public static TransformGroup Xf(UIElement element)
        {
            TransformGroup group = element.RenderTransform as TransformGroup;
            if (group != null && group.Children.Count == 2 && group.Children[0] is ScaleTransform && group.Children[1] is TranslateTransform) return group;
            group = new TransformGroup();
            group.Children.Add(new ScaleTransform(1, 1));
            group.Children.Add(new TranslateTransform(0, 0));
            element.RenderTransform = group;
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            return group;
        }

        public static void Scale(UIElement element, double scale, int ms)
        {
            ScaleTransform transform = (ScaleTransform)Xf(element).Children[0];
            To(transform, ScaleTransform.ScaleXProperty, scale, ms);
            To(transform, ScaleTransform.ScaleYProperty, scale, ms);
        }

        public static void Lift(UIElement element, double y, int ms)
        {
            TranslateTransform transform = (TranslateTransform)Xf(element).Children[1];
            To(transform, TranslateTransform.YProperty, y, ms);
        }

        public static void Reveal(UIElement element, int delay = 0, double dy = 16)
        {
            if (!On)
            {
                element.Opacity = 1;
                return;
            }
            element.Opacity = 0;
            TranslateTransform transform = (TranslateTransform)Xf(element).Children[1];
            transform.Y = dy;
            To(element, UIElement.OpacityProperty, 1, 460, Out, delay);
            To(transform, TranslateTransform.YProperty, 0, 560, Out, delay);
        }

        public static void Shake(UIElement element)
        {
            if (!On) return;
            TranslateTransform transform = (TranslateTransform)Xf(element).Children[1];
            double[] steps = { 0, -10, 9, -7, 5, -2, 0 };
            DoubleAnimationUsingKeyFrames frames = new DoubleAnimationUsingKeyFrames();
            for (int i = 0; i < steps.Length; i++)
            {
                frames.KeyFrames.Add(new EasingDoubleKeyFrame(steps[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i * 60))));
            }
            transform.BeginAnimation(TranslateTransform.XProperty, frames);
        }
    }

    public class GlowSurface : Border
    {
        public static readonly DependencyProperty GlowProperty = DependencyProperty.Register("Glow", typeof(double), typeof(GlowSurface),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SelProperty = DependencyProperty.Register("Sel", typeof(double), typeof(GlowSurface),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private Point mouse;

        public double Glow
        {
            get { return (double)GetValue(GlowProperty); }
            set { SetValue(GlowProperty, value); }
        }

        public double Sel
        {
            get { return (double)GetValue(SelProperty); }
            set { SetValue(SelProperty, value); }
        }

        public double Radius { get; set; } = 16;
        public string FillKey { get; set; } = "Surface";
        public string StrokeKey { get; set; } = "Stroke";
        public bool AccentFill { get; set; }
        public double LiftAmount { get; set; }
        public double GlowSize { get; set; } = 260;
        public Color? Tint { get; set; }

        public GlowSurface()
        {
            SnapsToDevicePixels = true;
            Loaded += (s, e) => Theme.Changed += OnThemeChanged;
            Unloaded += (s, e) => Theme.Changed -= OnThemeChanged;
        }

        private void OnThemeChanged()
        {
            InvalidateVisual();
        }

        public void SetSelected(bool selected)
        {
            Fx.To(this, SelProperty, selected ? 1 : 0, 260);
        }

        protected virtual Brush FillBrush()
        {
            if (AccentFill) return new LinearGradientBrush(Theme.AccentColor, Theme.Accent2Color, 0);
            return FillKey == null ? null : Theme.Brush(FillKey);
        }

        protected virtual Color GlowColor()
        {
            return Tint.HasValue ? Tint.Value : Theme.AccentColor;
        }

        protected virtual void Overlay(DrawingContext dc, Rect rect)
        {
            if (!Tint.HasValue) return;
            Color t = Tint.Value;
            LinearGradientBrush brush = new LinearGradientBrush(Color.FromArgb(34, t.R, t.G, t.B), Color.FromArgb(0, t.R, t.G, t.B), 0);
            dc.DrawRectangle(brush, null, rect);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            mouse = e.GetPosition(this);
            Fx.To(this, GlowProperty, 1, 220);
            if (LiftAmount != 0) Fx.Lift(this, -LiftAmount, 220);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mouse = e.GetPosition(this);
            if (Glow > 0.01) InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Fx.To(this, GlowProperty, 0, 380);
            if (LiftAmount != 0) Fx.Lift(this, 0, 300);
        }

        private RadialGradientBrush Radial(Color color, int alpha, double radius)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                Center = mouse,
                GradientOrigin = mouse,
                RadiusX = radius,
                RadiusY = radius
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)Math.Max(0, Math.Min(255, alpha)), color.R, color.G, color.B), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            return brush;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w < 3 || h < 3) return;

            Rect rect = new Rect(0.5, 0.5, w - 1, h - 1);
            double r = Radius;
            Pen stroke = StrokeKey == null ? null : new Pen(Theme.Brush(StrokeKey), 1);
            Brush fill = FillBrush() ?? Brushes.Transparent;
            dc.DrawRoundedRectangle(fill, stroke, rect, r, r);

            double sel = Sel;
            if (sel > 0.01)
            {
                Color a = Theme.AccentColor;
                dc.DrawRoundedRectangle(
                    new SolidColorBrush(Color.FromArgb((byte)(sel * 40), a.R, a.G, a.B)),
                    new Pen(new SolidColorBrush(Color.FromArgb((byte)(sel * 140), a.R, a.G, a.B)), 1),
                    rect, r, r);
            }

            dc.PushClip(new RectangleGeometry(rect, r, r));
            Overlay(dc, rect);

            double g = Glow;
            bool glow = g > 0.01 && Fx.On && UiSettings.Current.CursorGlow;
            if (glow)
            {
                Color gc = GlowColor();
                dc.DrawRectangle(Radial(gc, (int)(52 * g), GlowSize), null, rect);
            }
            dc.Pop();

            if (glow)
            {
                Color gc = GlowColor();
                dc.DrawRoundedRectangle(null, new Pen(Radial(gc, (int)(230 * g), GlowSize * 0.7), 1.2), rect, r, r);
            }
        }
    }

    public enum BtnKind
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    public sealed class FxButton : GlowSurface
    {
        private readonly TextBlock label;
        private readonly StackPanel row;
        private readonly string tintKey;
        private readonly double iconSize;
        private FrameworkElement icon;
        private BtnKind kind;
        private bool pressed;

        public event Action<FxButton> Click;

        public FxButton(string text, string iconName = null, BtnKind kind = BtnKind.Secondary, double height = 44, string tintKey = null, double iconSize = 18)
        {
            this.tintKey = tintKey;
            this.iconSize = iconSize;
            Radius = 12;
            Height = height;
            Cursor = Cursors.Hand;
            Padding = new Thickness(text.Length == 0 ? 0 : 18, 0, text.Length == 0 ? 0 : 18, 0);

            row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            label = Ui.Text(text, 13.5, FontWeights.SemiBold, "Text");
            label.VerticalAlignment = VerticalAlignment.Center;
            label.TextTrimming = TextTrimming.None;
            row.Children.Add(label);
            Child = row;

            if (text.Length == 0) Width = height;
            this.kind = kind;
            Configure();
            if (iconName != null) SetIcon(iconName);

            IsEnabledChanged += (s, e) =>
            {
                Opacity = IsEnabled ? 1 : 0.45;
                Cursor = IsEnabled ? Cursors.Hand : Cursors.Arrow;
            };
        }

        private string TextKey
        {
            get
            {
                if (tintKey != null) return tintKey;
                if (kind == BtnKind.Primary) return "OnAccent";
                if (kind == BtnKind.Danger) return "Danger";
                return "Text";
            }
        }

        private void Configure()
        {
            AccentFill = kind == BtnKind.Primary;
            FillKey = kind == BtnKind.Secondary ? "SurfaceHi" : null;
            StrokeKey = kind == BtnKind.Secondary ? "Stroke" : null;
            LiftAmount = kind == BtnKind.Ghost ? 0 : 1;
            Ui.Tint(label, TextKey);
            if (icon != null) Icons.Tint(icon, TextKey);
            InvalidateVisual();
        }

        public void SetKind(BtnKind value)
        {
            kind = value;
            Configure();
        }

        public void SetText(string text)
        {
            label.Text = text;
        }

        public void SetIcon(string name)
        {
            if (icon != null) row.Children.Remove(icon);
            icon = Icons.Create(name, iconSize, TextKey);
            icon.Margin = new Thickness(0, 0, label.Text.Length > 0 ? 10 : 0, 0);
            row.Children.Insert(0, icon);
        }

        protected override Brush FillBrush()
        {
            if (kind == BtnKind.Danger)
            {
                Color d = Theme.Get("Danger");
                return new SolidColorBrush(Color.FromArgb((byte)(34 + Glow * 20), d.R, d.G, d.B));
            }
            if (kind == BtnKind.Ghost)
            {
                Color t = Theme.Get("Text");
                return new SolidColorBrush(Color.FromArgb((byte)(Glow * 26), t.R, t.G, t.B));
            }
            return base.FillBrush();
        }

        protected override Color GlowColor()
        {
            return kind == BtnKind.Primary ? Colors.White : base.GlowColor();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled) return;
            pressed = true;
            CaptureMouse();
            Fx.Scale(this, 0.97, 110);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!pressed) return;
            pressed = false;
            ReleaseMouseCapture();
            Fx.Scale(this, 1, 260);
            if (IsMouseOver && IsEnabled)
            {
                Action<FxButton> handler = Click;
                if (handler != null) handler(this);
            }
        }
    }

    public sealed class Chip : GlowSurface
    {
        private readonly TextBlock label;
        public string Value { get; private set; }
        public event Action<Chip> Picked;

        public Chip(string text, string value, double height = 30, double fontSize = 12)
        {
            Value = value;
            Radius = 10;
            FillKey = null;
            StrokeKey = null;
            Height = height;
            Cursor = Cursors.Hand;
            Padding = new Thickness(14, 0, 14, 0);
            label = Ui.Text(text, fontSize, FontWeights.SemiBold, "TextDim");
            label.VerticalAlignment = VerticalAlignment.Center;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            Child = label;
        }

        public void Mark(bool selected)
        {
            SetSelected(selected);
            Ui.Tint(label, selected ? "Text" : "TextDim");
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            Action<Chip> handler = Picked;
            if (handler != null) handler(this);
        }
    }

    public sealed class Segmented : GlowSurface
    {
        private readonly StackPanel strip = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly System.Collections.Generic.List<Chip> chips = new System.Collections.Generic.List<Chip>();
        private readonly Action<string> changed;

        public Segmented(string[] labels, string[] values, string selected, Action<string> changed, double chipHeight = 30, double fontSize = 12)
        {
            this.changed = changed;
            Radius = 13;
            FillKey = "SurfaceHi";
            Padding = new Thickness(3);
            HorizontalAlignment = HorizontalAlignment.Left;
            for (int i = 0; i < labels.Length; i++)
            {
                Chip chip = new Chip(labels[i], values[i], chipHeight, fontSize);
                chip.Picked += OnPicked;
                chips.Add(chip);
                strip.Children.Add(chip);
            }
            Child = strip;
            Select(selected, false);
        }

        private void OnPicked(Chip chip)
        {
            Select(chip.Value, true);
            if (changed != null) changed(chip.Value);
        }

        public void Select(string value, bool animate)
        {
            foreach (Chip chip in chips)
            {
                bool on = chip.Value == value;
                if (animate) chip.Mark(on);
                else
                {
                    chip.Sel = on ? 1 : 0;
                    Ui.Tint((TextBlock)chip.Child, on ? "Text" : "TextDim");
                }
            }
        }
    }

    public sealed class FxSwitch : FrameworkElement
    {
        public static readonly DependencyProperty TProperty = DependencyProperty.Register("T", typeof(double), typeof(FxSwitch),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private bool isOn;

        public event Action<bool> Toggled;

        public FxSwitch(bool initial)
        {
            Width = 46;
            Height = 26;
            Cursor = Cursors.Hand;
            isOn = initial;
            SetValue(TProperty, initial ? 1.0 : 0.0);
            Loaded += (s, e) => Theme.Changed += Refresh;
            Unloaded += (s, e) => Theme.Changed -= Refresh;
        }

        private void Refresh()
        {
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            isOn = !isOn;
            Fx.To(this, TProperty, isOn ? 1 : 0, 240, Fx.Spring);
            Action<bool> handler = Toggled;
            if (handler != null) handler(isOn);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double t = (double)GetValue(TProperty);
            t = Math.Max(0, Math.Min(1, t));
            Color track = Ui.Lerp(Theme.Get("Stroke"), Theme.AccentColor, t);
            dc.DrawRoundedRectangle(new SolidColorBrush(track), null, new Rect(0, 0, 46, 26), 13, 13);
            double x = 13 + 20 * t;
            dc.DrawEllipse(new SolidColorBrush(Colors.White), null, new Point(x, 13), 9.5, 9.5);
        }
    }

    public sealed class FxProgress : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(double), typeof(FxProgress),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public FxProgress()
        {
            Height = 8;
            Loaded += (s, e) => Theme.Changed += Refresh;
            Unloaded += (s, e) => Theme.Changed -= Refresh;
        }

        private void Refresh()
        {
            InvalidateVisual();
        }

        public void SetValue(double value)
        {
            Fx.To(this, ValueProperty, Math.Max(0, Math.Min(100, value)), 280);
        }

        public void Reset()
        {
            BeginAnimation(ValueProperty, null);
            SetValue(ValueProperty, 0.0);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w < 2) return;
            dc.DrawRoundedRectangle(Theme.Brush("SurfaceHi"), null, new Rect(0, 0, w, h), h / 2, h / 2);
            double v = (double)GetValue(ValueProperty);
            if (v <= 0.01) return;
            double fill = Math.Max(h, w * v / 100.0);
            dc.DrawRoundedRectangle(new LinearGradientBrush(Theme.AccentColor, Theme.Accent2Color, 0), null, new Rect(0, 0, fill, h), h / 2, h / 2);
        }
    }

    public sealed class Swatch : FrameworkElement
    {
        public static readonly DependencyProperty SelProperty = DependencyProperty.Register("Sel", typeof(double), typeof(Swatch),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly Color color;
        public string Hex { get; private set; }
        public event Action<Swatch> Picked;

        public Swatch(string hex, string name)
        {
            Hex = hex;
            color = Theme.Parse(hex, Colors.White);
            Width = 34;
            Height = 34;
            Cursor = Cursors.Hand;
            ToolTip = name;
            Loaded += (s, e) => Theme.Changed += Refresh;
            Unloaded += (s, e) => Theme.Changed -= Refresh;
        }

        private void Refresh()
        {
            InvalidateVisual();
        }

        public void Mark(bool selected, bool animate)
        {
            Fx.To(this, SelProperty, selected ? 1 : 0, animate ? 260 : 0, Fx.Spring);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            Fx.Scale(this, 1.12, 160);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Fx.Scale(this, 1, 220);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            Action<Swatch> handler = Picked;
            if (handler != null) handler(this);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double sel = (double)GetValue(SelProperty);
            Point c = new Point(17, 17);
            dc.DrawEllipse(new LinearGradientBrush(color, Theme.ShiftHue(color, 42), 45), null, c, 12, 12);
            if (sel > 0.01)
            {
                dc.DrawEllipse(null, new Pen(Theme.Brush("Text"), 2), c, 12 + 3.5 * sel, 12 + 3.5 * sel);
            }
        }
    }

    public sealed class AuroraBackground : FrameworkElement
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private Point smooth = new Point(400, 300);
        private bool hooked;
        private int frame;

        public AuroraBackground()
        {
            IsHitTestVisible = false;
            Loaded += (s, e) =>
            {
                if (hooked) return;
                hooked = true;
                CompositionTarget.Rendering += Tick;
                Theme.Changed += Refresh;
            };
            Unloaded += (s, e) =>
            {
                if (!hooked) return;
                hooked = false;
                CompositionTarget.Rendering -= Tick;
                Theme.Changed -= Refresh;
            };
        }

        public void Refresh()
        {
            InvalidateVisual();
        }

        private void Tick(object sender, EventArgs e)
        {
            if (!UiSettings.Current.Aurora || !Fx.On) return;
            frame++;
            if ((frame & 1) == 1) return;
            if (ActualWidth < 10 || ActualHeight < 10) return;

            Point p = Mouse.GetPosition(this);
            p.X = Math.Max(0, Math.Min(ActualWidth, p.X));
            p.Y = Math.Max(0, Math.Min(ActualHeight, p.Y));
            smooth.X += (p.X - smooth.X) * 0.09;
            smooth.Y += (p.Y - smooth.Y) * 0.09;
            InvalidateVisual();
        }

        private static void Blob(DrawingContext dc, Rect bounds, Point center, double radius, Color color, double alpha)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                Center = center,
                GradientOrigin = center,
                RadiusX = radius,
                RadiusY = radius
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)Math.Max(0, Math.Min(255, alpha)), color.R, color.G, color.B), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            dc.DrawRectangle(brush, null, bounds);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w < 10 || h < 10) return;

            Rect bounds = new Rect(0, 0, w, h);
            dc.DrawRectangle(Theme.Brush("Bg"), null, bounds);

            bool live = UiSettings.Current.Aurora && Fx.On;
            double t = live ? clock.Elapsed.TotalSeconds : 0;
            double px = live ? smooth.X / w - 0.5 : 0;
            double py = live ? smooth.Y / h - 0.5 : 0;
            double k = Theme.IsLight ? 0.5 : 1.0;
            double span = Math.Max(w, h);

            Blob(dc, bounds, new Point(w * 0.16 + Math.Sin(t * 0.21) * w * 0.06 - px * 80, h * 0.18 + Math.Cos(t * 0.17) * h * 0.07 - py * 60), span * 0.55, Theme.AccentColor, 78 * k);
            Blob(dc, bounds, new Point(w * 0.88 + Math.Cos(t * 0.19) * w * 0.05 - px * 50, h * 0.82 + Math.Sin(t * 0.23) * h * 0.06 - py * 40), span * 0.5, Theme.Accent2Color, 64 * k);
            Blob(dc, bounds, new Point(w * 0.7 + Math.Sin(t * 0.14) * w * 0.08 + px * 40, h * 0.12 + Math.Cos(t * 0.2) * h * 0.05 + py * 30), span * 0.35, Theme.ShiftHue(Theme.AccentColor, -70), 38 * k);

            if (live) Blob(dc, bounds, smooth, 300, Theme.AccentColor, 36 * k);
        }
    }
}
