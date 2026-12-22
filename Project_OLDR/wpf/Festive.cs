using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace ProjectOLDR.Wpf
{
    public static class Festive
    {
        public static readonly DateTime EventStart = new DateTime(2026, 12, 21);
        public static readonly DateTime EventEnd = new DateTime(2026, 12, 25);

        public static event Action Changed;

        public static readonly Geometry Star = BuildStar();

        public static bool Enabled
        {
            get { return UiSettings.Current.ChristmasMode; }
        }

        public static bool SnowOn
        {
            get { return Enabled && UiSettings.Current.Snow && Fx.On; }
        }

        public static bool HatOn
        {
            get { return Enabled && UiSettings.Current.SantaHat; }
        }

        public static bool LightsOn
        {
            get { return Enabled && UiSettings.Current.ChristmasLights; }
        }

        public static bool SparklesOn
        {
            get { return Enabled && UiSettings.Current.FestiveSparkles && Fx.On; }
        }

        public static bool EventActive
        {
            get
            {
                DateTime today = DateTime.Now.Date;
                return today >= EventStart && today <= EventEnd;
            }
        }

        public static void Refresh()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }

        public static Brush Solid(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public static Color Mix(Color a, Color b, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * amount),
                (byte)(a.G + (b.G - a.G) * amount),
                (byte)(a.B + (b.B - a.B) * amount));
        }

        private static Geometry BuildStar()
        {
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(new Point(0, -1), true, true);
                context.LineTo(new Point(0.24, -0.24), true, false);
                context.LineTo(new Point(1, 0), true, false);
                context.LineTo(new Point(0.24, 0.24), true, false);
                context.LineTo(new Point(0, 1), true, false);
                context.LineTo(new Point(-0.24, 0.24), true, false);
                context.LineTo(new Point(-1, 0), true, false);
                context.LineTo(new Point(-0.24, -0.24), true, false);
            }
            geometry.Freeze();
            return geometry;
        }
    }

    public sealed class SantaHat : FrameworkElement
    {
        private static readonly Geometry Body = Frozen(Geometry.Parse("M8,70 C10,38 30,8 58,8 C80,8 94,26 95,52 C84,46 72,48 66,58 L76,70 Z"));
        private static readonly Geometry Shine = Frozen(Geometry.Parse("M17,56 C20,36 32,20 50,15"));
        private static readonly Brush BodyBrush;
        private static readonly Brush ShadeBrush;
        private static readonly Brush BandBrush;
        private static readonly Brush PomBrush;
        private static readonly Pen ShinePen;
        private static readonly Pen BandPen;

        private readonly RotateTransform sway = new RotateTransform(-13);

        static SantaHat()
        {
            GradientStopCollection bodyStops = new GradientStopCollection
            {
                new GradientStop(Color.FromRgb(0xFF, 0x5E, 0x63), 0),
                new GradientStop(Color.FromRgb(0xE0, 0x2F, 0x39), 0.5),
                new GradientStop(Color.FromRgb(0xA0, 0x12, 0x1B), 1)
            };
            LinearGradientBrush body = new LinearGradientBrush(bodyStops, new Point(0, 0), new Point(1, 1));
            body.Freeze();
            BodyBrush = body;

            LinearGradientBrush shade = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(105, 40, 0, 0), new Point(0, 0), new Point(0, 1));
            shade.MappingMode = BrushMappingMode.Absolute;
            shade.StartPoint = new Point(0, 34);
            shade.EndPoint = new Point(0, 70);
            shade.Freeze();
            ShadeBrush = shade;

            LinearGradientBrush band = new LinearGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xD3, 0xE1, 0xF0), 90);
            band.Freeze();
            BandBrush = band;

            RadialGradientBrush pom = new RadialGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xCF, 0xDE, 0xEE));
            pom.GradientOrigin = new Point(0.38, 0.32);
            pom.Center = new Point(0.5, 0.5);
            pom.RadiusX = 0.75;
            pom.RadiusY = 0.75;
            pom.Freeze();
            PomBrush = pom;

            Pen shine = new Pen(new SolidColorBrush(Color.FromArgb(96, 255, 255, 255)), 3.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            shine.Freeze();
            ShinePen = shine;

            Pen bandPen = new Pen(new SolidColorBrush(Color.FromArgb(150, 170, 190, 212)), 0.7);
            bandPen.Freeze();
            BandPen = bandPen;
        }

        public SantaHat(double width)
        {
            Width = width;
            Height = width * 0.9;
            IsHitTestVisible = false;
            RenderTransformOrigin = new Point(0.3, 0.95);
            RenderTransform = sway;
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 5, ShadowDepth = 1.5, Direction = 270, Opacity = 0.4 };
            Loaded += (s, e) =>
            {
                Festive.Changed += Sync;
                Sync();
            };
            Unloaded += (s, e) =>
            {
                Festive.Changed -= Sync;
                sway.BeginAnimation(RotateTransform.AngleProperty, null);
            };
        }

        private static Geometry Frozen(Geometry geometry)
        {
            geometry.Freeze();
            return geometry;
        }

        private void Sync()
        {
            Visibility = Festive.HatOn ? Visibility.Visible : Visibility.Collapsed;
            sway.BeginAnimation(RotateTransform.AngleProperty, null);
            sway.Angle = -13;
            if (!Festive.HatOn || !Fx.On) return;
            DoubleAnimation animation = new DoubleAnimation(-16, -9, TimeSpan.FromSeconds(2.3))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            sway.BeginAnimation(RotateTransform.AngleProperty, animation);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double width = ActualWidth;
            if (width < 4) return;

            dc.PushTransform(new ScaleTransform(width / 100.0, width / 100.0));

            dc.DrawGeometry(BodyBrush, null, Body);
            dc.PushClip(Body);
            dc.DrawRectangle(ShadeBrush, null, new Rect(0, 34, 100, 40));
            dc.DrawGeometry(null, ShinePen, Shine);
            dc.Pop();

            dc.DrawRoundedRectangle(BandBrush, BandPen, new Rect(2, 62, 76, 20), 10, 10);
            for (int i = 0; i < 9; i++)
            {
                double x = 7 + i * 8.25;
                dc.DrawEllipse(BandBrush, null, new Point(x, 63), 5, 5);
                dc.DrawEllipse(BandBrush, null, new Point(x, 81), 5, 5);
            }
            dc.DrawRoundedRectangle(BandBrush, null, new Rect(5, 64, 70, 16), 6, 6);

            Point center = new Point(94, 57);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                dc.DrawEllipse(PomBrush, null, new Point(center.X + Math.Cos(angle) * 7, center.Y + Math.Sin(angle) * 7), 4.2, 4.2);
            }
            dc.DrawEllipse(PomBrush, null, center, 8.6, 8.6);

            dc.Pop();
        }
    }

    public sealed class FestiveLayer : FrameworkElement
    {
        private struct Flake
        {
            public double X;
            public double Y;
            public double Radius;
            public double Speed;
            public double Phase;
            public double Sway;
            public int Tier;
        }

        private struct Spark
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Life;
            public double MaxLife;
            public double Size;
            public double Rot;
            public double Spin;
            public bool Confetti;
            public Brush Brush;
        }

        private const double Sag = 13;
        private const int PerSegment = 5;

        private static readonly Color[] BulbColors =
        {
            Color.FromRgb(0xFF, 0x4D, 0x55),
            Color.FromRgb(0x3D, 0xDC, 0x84),
            Color.FromRgb(0xFF, 0xD3, 0x4D),
            Color.FromRgb(0x4D, 0xB2, 0xFF)
        };

        private static readonly Brush[] ConfettiBrushes =
        {
            Festive.Solid(Color.FromRgb(0xFF, 0x4D, 0x55)),
            Festive.Solid(Color.FromRgb(0x3D, 0xDC, 0x84)),
            Festive.Solid(Color.FromRgb(0xFF, 0xD3, 0x4D)),
            Festive.Solid(Color.FromRgb(0x4D, 0xB2, 0xFF)),
            Festive.Solid(Color.FromRgb(0xFF, 0xFF, 0xFF)),
            Festive.Solid(Color.FromRgb(0xC7, 0x7D, 0xFF))
        };

        private static readonly Brush[] StarBrushes =
        {
            Festive.Solid(Color.FromRgb(0xFF, 0xE2, 0x7A)),
            Festive.Solid(Color.FromRgb(0xFF, 0xFF, 0xFF)),
            Festive.Solid(Color.FromRgb(0xFF, 0xC8, 0x6B))
        };

        private static readonly Brush[] GlowBrushes = BuildGlowBrushes();
        private static readonly Brush[] BulbBrushes = BuildBulbBrushes();
        private static readonly Brush[] SnowDark = BuildSnowBrushes(Color.FromRgb(0xFF, 0xFF, 0xFF));
        private static readonly Brush[] SnowLight = BuildSnowBrushes(Color.FromRgb(0x7F, 0xAE, 0xD6));
        private static readonly Brush CapBrush = Festive.Solid(Color.FromRgb(0x8A, 0x94, 0xA3));
        private static readonly Brush HighlightBrush = Festive.Solid(Color.FromArgb(210, 255, 255, 255));
        private static readonly Pen WirePen = BuildWirePen();

        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Random random = new Random();
        private readonly List<Spark> sparks = new List<Spark>();
        private Flake[] flakes = new Flake[0];
        private string flakeAmount = "";
        private double last;
        private bool hooked;
        private double garlandWidth = -1;
        private Geometry garland;
        private Point[] bulbs = new Point[0];

        public FestiveLayer()
        {
            IsHitTestVisible = false;
            SizeChanged += (s, e) => InvalidateVisual();
            Loaded += (s, e) =>
            {
                if (hooked) return;
                hooked = true;
                last = clock.Elapsed.TotalSeconds;
                CompositionTarget.Rendering += Tick;
                Festive.Changed += Refresh;
                Theme.Changed += Refresh;
            };
            Unloaded += (s, e) =>
            {
                if (!hooked) return;
                hooked = false;
                CompositionTarget.Rendering -= Tick;
                Festive.Changed -= Refresh;
                Theme.Changed -= Refresh;
            };
        }

        public void Refresh()
        {
            InvalidateVisual();
        }

        public void Burst(Point origin, int count, bool confetti)
        {
            if (!Fx.On) return;
            for (int i = 0; i < count && sparks.Count < 450; i++)
            {
                double angle = random.NextDouble() * Math.PI * 2;
                double speed = confetti ? 180 + random.NextDouble() * 360 : 50 + random.NextDouble() * 170;
                Spark spark = new Spark
                {
                    X = origin.X,
                    Y = origin.Y,
                    Vx = Math.Cos(angle) * speed,
                    Vy = Math.Sin(angle) * speed - (confetti ? 240 : 50),
                    MaxLife = confetti ? 1.7 + random.NextDouble() * 1.3 : 0.7 + random.NextDouble() * 0.6,
                    Size = confetti ? 4.5 + random.NextDouble() * 5 : 3.5 + random.NextDouble() * 5,
                    Rot = random.NextDouble() * 360,
                    Spin = (random.NextDouble() - 0.5) * (confetti ? 720 : 200),
                    Confetti = confetti,
                    Brush = confetti ? ConfettiBrushes[random.Next(ConfettiBrushes.Length)] : StarBrushes[random.Next(StarBrushes.Length)]
                };
                spark.Life = spark.MaxLife;
                sparks.Add(spark);
            }
            InvalidateVisual();
        }

        private static Brush[] BuildGlowBrushes()
        {
            Brush[] brushes = new Brush[BulbColors.Length];
            for (int i = 0; i < brushes.Length; i++)
            {
                Color c = BulbColors[i];
                RadialGradientBrush brush = new RadialGradientBrush();
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(190, c.R, c.G, c.B), 0));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(70, c.R, c.G, c.B), 0.45));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
                brush.Freeze();
                brushes[i] = brush;
            }
            return brushes;
        }

        private static Brush[] BuildBulbBrushes()
        {
            Brush[] brushes = new Brush[BulbColors.Length];
            for (int i = 0; i < brushes.Length; i++)
            {
                Color c = BulbColors[i];
                RadialGradientBrush brush = new RadialGradientBrush { GradientOrigin = new Point(0.35, 0.3), Center = new Point(0.5, 0.5), RadiusX = 0.75, RadiusY = 0.75 };
                brush.GradientStops.Add(new GradientStop(Festive.Mix(c, Colors.White, 0.75), 0));
                brush.GradientStops.Add(new GradientStop(c, 0.5));
                brush.GradientStops.Add(new GradientStop(Festive.Mix(c, Colors.Black, 0.45), 1));
                brush.Freeze();
                brushes[i] = brush;
            }
            return brushes;
        }

        private static Brush[] BuildSnowBrushes(Color color)
        {
            double[] alphas = { 150, 205, 255 };
            Brush[] brushes = new Brush[alphas.Length];
            for (int i = 0; i < alphas.Length; i++)
            {
                RadialGradientBrush brush = new RadialGradientBrush();
                brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)alphas[i], color.R, color.G, color.B), 0));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alphas[i] * 0.8), color.R, color.G, color.B), 0.5));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
                brush.Freeze();
                brushes[i] = brush;
            }
            return brushes;
        }

        private static Pen BuildWirePen()
        {
            Pen pen = new Pen(new SolidColorBrush(Color.FromRgb(0x3A, 0x52, 0x43)), 1.5);
            pen.Freeze();
            return pen;
        }

        private int TargetFlakes(double w, double h)
        {
            string amount = UiSettings.Current.SnowAmount;
            double baseCount = amount == "Light" ? 60 : amount == "Blizzard" ? 240 : 120;
            double area = Math.Max(0.6, Math.Min(1.8, (w * h) / (1280.0 * 800.0)));
            return (int)(baseCount * area);
        }

        private Flake NewFlake(double w, double h, bool anywhere)
        {
            double roll = random.NextDouble();
            int tier = roll < 0.55 ? 0 : roll < 0.88 ? 1 : 2;
            double radius = tier == 0 ? 1.1 + random.NextDouble() * 0.8 : tier == 1 ? 1.9 + random.NextDouble() : 3 + random.NextDouble() * 1.5;
            double speed = tier == 0 ? 22 + random.NextDouble() * 18 : tier == 1 ? 42 + random.NextDouble() * 28 : 75 + random.NextDouble() * 40;
            return new Flake
            {
                X = random.NextDouble() * w,
                Y = anywhere ? random.NextDouble() * h : -10 - random.NextDouble() * 40,
                Radius = radius,
                Speed = speed,
                Phase = random.NextDouble() * Math.PI * 2,
                Sway = 8 + random.NextDouble() * 18,
                Tier = tier
            };
        }

        private void EnsureFlakes(double w, double h)
        {
            string amount = UiSettings.Current.SnowAmount;
            int target = TargetFlakes(w, h);
            if (flakes.Length == target && flakeAmount == amount) return;

            Flake[] next = new Flake[target];
            for (int i = 0; i < target; i++) next[i] = i < flakes.Length && flakeAmount == amount ? flakes[i] : NewFlake(w, h, true);
            flakes = next;
            flakeAmount = amount;
        }

        private void Tick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.05, now - last);
            last = now;

            double w = ActualWidth;
            double h = ActualHeight;
            if (w < 10 || h < 10) return;

            bool snow = Festive.SnowOn;
            bool lights = Festive.LightsOn && Fx.On;
            if (!snow && !lights && sparks.Count == 0) return;

            if (snow) StepSnow(dt, now, w, h);
            StepSparks(dt, h);
            InvalidateVisual();
        }

        private void StepSnow(double dt, double now, double w, double h)
        {
            EnsureFlakes(w, h);
            double wind = Math.Sin(now * 0.25) * 18 + Math.Sin(now * 0.07) * 10;
            Point mouse = Mouse.GetPosition(this);

            for (int i = 0; i < flakes.Length; i++)
            {
                Flake f = flakes[i];
                f.Y += f.Speed * dt;
                f.X += (wind * (0.4 + f.Radius / 6.0) + Math.Sin(now * 0.9 + f.Phase) * f.Sway) * dt;

                double dx = f.X - mouse.X;
                double dy = f.Y - mouse.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance < 110 && distance > 0.01)
                {
                    double push = (1 - distance / 110) * 150 * dt;
                    f.X += dx / distance * push;
                    f.Y += dy / distance * push * 0.5;
                }

                if (f.Y > h + 10)
                {
                    f = NewFlake(w, h, false);
                }
                else if (f.X < -12)
                {
                    f.X = w + 10;
                }
                else if (f.X > w + 12)
                {
                    f.X = -10;
                }
                flakes[i] = f;
            }
        }

        private void StepSparks(double dt, double h)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.Life -= dt;
                if (s.Life <= 0 || s.Y > h + 40)
                {
                    sparks.RemoveAt(i);
                    continue;
                }
                s.Vy += (s.Confetti ? 520 : 90) * dt;
                s.Vx *= s.Confetti ? 0.992 : 0.985;
                s.X += s.Vx * dt;
                s.Y += s.Vy * dt;
                s.Rot += s.Spin * dt;
                sparks[i] = s;
            }
        }

        private void BuildGarland(double w)
        {
            garlandWidth = w;
            int segments = Math.Max(4, (int)Math.Round(w / 170.0));
            double segmentWidth = w / segments;
            StreamGeometry geometry = new StreamGeometry();
            List<Point> points = new List<Point>();
            using (StreamGeometryContext context = geometry.Open())
            {
                for (int s = 0; s < segments; s++)
                {
                    double x0 = s * segmentWidth;
                    double x1 = x0 + segmentWidth;
                    double mid = (x0 + x1) / 2;
                    context.BeginFigure(new Point(x0, 1), false, false);
                    context.QuadraticBezierTo(new Point(mid, 1 + 2 * Sag), new Point(x1, 1), true, true);
                    for (int k = 0; k < PerSegment; k++)
                    {
                        double u = (k + 0.5) / PerSegment;
                        double inv = 1 - u;
                        double x = inv * inv * x0 + 2 * inv * u * mid + u * u * x1;
                        double y = inv * inv + 2 * inv * u * (1 + 2 * Sag) + u * u;
                        points.Add(new Point(x, y));
                    }
                }
            }
            geometry.Freeze();
            garland = geometry;
            bulbs = points.ToArray();
        }

        private void DrawLights(DrawingContext dc, double w, double t)
        {
            if (garland == null || Math.Abs(w - garlandWidth) > 0.5) BuildGarland(w);
            dc.DrawGeometry(null, WirePen, garland);

            bool animate = Fx.On;
            for (int i = 0; i < bulbs.Length; i++)
            {
                int color = i % BulbColors.Length;
                double level = animate ? 0.5 + 0.5 * Math.Sin(t * 2.4 - i * 0.7) : 0.85;
                Point p = bulbs[i];

                dc.PushOpacity(0.22 + 0.6 * level);
                dc.DrawEllipse(GlowBrushes[color], null, new Point(p.X, p.Y + 8.5), 14, 14);
                dc.Pop();

                dc.DrawRectangle(CapBrush, null, new Rect(p.X - 2, p.Y, 4, 3.6));
                dc.PushOpacity(0.55 + 0.45 * level);
                dc.DrawEllipse(BulbBrushes[color], null, new Point(p.X, p.Y + 8.4), 3.7, 5.3);
                dc.Pop();
                dc.DrawEllipse(HighlightBrush, null, new Point(p.X - 1.1, p.Y + 6.3), 0.9, 1.4);
            }
        }

        private void DrawSnow(DrawingContext dc)
        {
            Brush[] set = Theme.IsLight ? SnowLight : SnowDark;
            for (int i = 0; i < flakes.Length; i++)
            {
                Flake f = flakes[i];
                double r = f.Radius * 1.35;
                dc.DrawEllipse(set[f.Tier], null, new Point(f.X, f.Y), r, r);
            }
        }

        private void DrawSparks(DrawingContext dc)
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                Spark s = sparks[i];
                double fade = Math.Min(1, s.Life / (s.MaxLife * 0.45));
                Matrix matrix = Matrix.Identity;
                if (s.Confetti)
                {
                    double flip = Math.Abs(Math.Cos(s.Rot * 0.045)) * 0.75 + 0.2;
                    matrix.Scale(s.Size, s.Size * 0.55 * flip);
                }
                else
                {
                    matrix.Scale(s.Size, s.Size);
                }
                matrix.Rotate(s.Rot);
                matrix.Translate(s.X, s.Y);

                dc.PushOpacity(fade);
                dc.PushTransform(new MatrixTransform(matrix));
                if (s.Confetti) dc.DrawRectangle(s.Brush, null, new Rect(-0.5, -0.5, 1, 1));
                else dc.DrawGeometry(s.Brush, null, Festive.Star);
                dc.Pop();
                dc.Pop();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w < 10 || h < 10) return;

            double t = clock.Elapsed.TotalSeconds;
            if (Festive.Enabled)
            {
                if (Festive.LightsOn) DrawLights(dc, w, t);
                if (Festive.SnowOn) DrawSnow(dc);
            }
            DrawSparks(dc);
        }
    }
}
