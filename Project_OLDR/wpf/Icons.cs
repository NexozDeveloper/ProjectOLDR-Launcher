using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ProjectOLDR.Wpf
{
    public static class Icons
    {
        private static readonly Dictionary<string, string> Data = new Dictionary<string, string>
        {
            { "library", "M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z" },
            { "download", "M12,3 V15 M7,10 L12,15 L17,10 M4,20 H20" },
            { "play", "M7,4.5 L19,12 L7,19.5 Z" },
            { "users", "M9,11 A3.5,3.5 0 1 0 9,4 A3.5,3.5 0 1 0 9,11 Z M2.5,20.5 C2.5,16.8 5.4,14.8 9,14.8 C12.6,14.8 15.5,16.8 15.5,20.5 M16,4.6 A3.2,3.2 0 0 1 16,10.6 M18,14.9 C20.2,15.6 21.5,17.4 21.5,20.5" },
            { "user", "M12,12 A4,4 0 1 0 12,4 A4,4 0 1 0 12,12 Z M4,21 C4,16.6 7.5,14 12,14 C16.5,14 20,16.6 20,21" },
            { "lock", "M5,11 H19 V21 H5 Z M8,11 V7 A4,4 0 0 1 16,7 V11" },
            { "eye", "M2,12 C5,6.5 8.5,5 12,5 C15.5,5 19,6.5 22,12 C19,17.5 15.5,19 12,19 C8.5,19 5,17.5 2,12 Z M12,15 A3,3 0 1 0 12,9 A3,3 0 1 0 12,15 Z" },
            { "eyeoff", "M2,12 C5,6.5 8.5,5 12,5 C15.5,5 19,6.5 22,12 C19,17.5 15.5,19 12,19 C8.5,19 5,17.5 2,12 Z M12,15 A3,3 0 1 0 12,9 A3,3 0 1 0 12,15 Z M4,4 L20,20" },
            { "brush", "M20,3.5 C21,4.5 21,6 20,7 L11,16 L8,13 L17,4 C18,3 19,2.7 20,3.5 Z M7,14 C5.2,14 4,15.2 4,17 C4,18.4 3.4,19.4 2.5,20 C6,21 10,20.6 10,17 C10,15.2 8.8,14 7,14 Z" },
            { "check", "M4,12.5 L9.5,18 L20,6.5" },
            { "close", "M5,5 L19,19 M19,5 L5,19" },
            { "plus", "M12,5 V19 M5,12 H19" },
            { "arrow", "M4,12 H20 M14,6 L20,12 L14,18" },
            { "refresh", "M20,12 A8,8 0 1 1 17.7,6.3 M20,4 V9 H15" },
            { "trash", "M4,7 H20 M9,7 V4 H15 V7 M6,7 L7,20 H17 L18,7 M10,11 V16 M14,11 V16" },
            { "folder", "M3,6 H10 L12,8.5 H21 V19 H3 Z" },
            { "news", "M3,10 V14 H7 L14,18.5 V5.5 L7,10 Z M17,9 C18.3,10.3 18.3,13.7 17,15" },
            { "chart", "M5,20 V11 M12,20 V4 M19,20 V14" },
            { "palette", "M12,3 C7,3 3,7 3,12 C3,17 7,21 12,21 C13.5,21 14,20 14,19 C14,17.5 15,17 16.5,17 H18 C19.7,17 21,15.7 21,14 C21,8 17,3 12,3 Z M8,11 L8.01,11 M12,8 L12.01,8 M16,11 L16.01,11" },
            { "sliders", "M4,7 H20 M4,17 H20 M9,4.5 V9.5 M15,14.5 V19.5" },
            { "shield", "M12,3 L20,6 V12 C20,16.5 16.5,20 12,21.5 C7.5,20 4,16.5 4,12 V6 Z" },
            { "gamepad", "M7,8 H17 C19.8,8 21.5,10.5 21.5,14 C21.5,16 20.3,17 19,17 C17.8,17 17,16.2 16.2,15 H7.8 C7,16.2 6.2,17 5,17 C3.7,17 2.5,16 2.5,14 C2.5,10.5 4.2,8 7,8 Z M8,10.5 V13.5 M6.5,12 H9.5 M16,11 L16.01,11 M18,13 L18.01,13" },
            { "search", "M10.5,18 A7.5,7.5 0 1 0 10.5,3 A7.5,7.5 0 1 0 10.5,18 Z M16,16 L21,21" },
            { "minimize", "M6,12 H18" },
            { "maximize", "M6,6 H18 V18 H6 Z" },
            { "logout", "M9,4 H5 V20 H9 M15,8 L20,12 L15,16 M20,12 H9" },
            { "bolt", "M13,2 L4,14 H11 L10,22 L20,9 H13 Z" },
            { "copy", "M8,8 H20 V20 H8 Z M16,8 V4 H4 V16 H8" },
            { "image", "M4,5 H20 V19 H4 Z M4,16 L9,11 L14,16 L17,13 L20,16 M8.5,9 L8.51,9" },
            { "globe", "M12,21 A9,9 0 1 0 12,3 A9,9 0 1 0 12,21 Z M3,12 H21 M12,3 C15,6 15,18 12,21 M12,3 C9,6 9,18 12,21" },
            { "sparkle", "M12,3 L14,10 L21,12 L14,14 L12,21 L10,14 L3,12 L10,10 Z" },
            { "info", "M12,21 A9,9 0 1 0 12,3 A9,9 0 1 0 12,21 Z M12,11 V16 M12,8 L12.01,8" },
            { "gift", "M4,10 H20 V21 H4 Z M3,6.5 H21 V10 H3 Z M12,6.5 V21 M12,6.5 C12,6.5 9.5,6.5 8.2,5.4 C6.8,4.2 7.6,2.2 9.4,2.8 C11.2,3.4 12,6.5 12,6.5 M12,6.5 C12,6.5 14.5,6.5 15.8,5.4 C17.2,4.2 16.4,2.2 14.6,2.8 C12.8,3.4 12,6.5 12,6.5" },
            { "snow", "M12,2 V22 M3.3,7 L20.7,17 M3.3,17 L20.7,7 M9.5,3.8 L12,6 L14.5,3.8 M9.5,20.2 L12,18 L14.5,20.2" },
            { "crown", "M3,8 L7.5,12.5 L12,5 L16.5,12.5 L21,8 L19,19 H5 Z M5,22 H19" },
            { "ban", "M12,21 A9,9 0 1 0 12,3 A9,9 0 1 0 12,21 Z M5.6,5.6 L18.4,18.4" },
            { "clock", "M12,21 A9,9 0 1 0 12,3 A9,9 0 1 0 12,21 Z M12,7 V12 L15.5,14" }
        };

        public static FrameworkElement Create(string name, double size, string brushKey)
        {
            Path path = Build(name);
            path.SetResourceReference(Shape.StrokeProperty, brushKey);
            return Wrap(path, size);
        }

        public static FrameworkElement CreateColored(string name, double size, Brush brush)
        {
            Path path = Build(name);
            path.Stroke = brush;
            return Wrap(path, size);
        }

        public static void Tint(FrameworkElement icon, string brushKey)
        {
            Viewbox box = icon as Viewbox;
            if (box == null) return;
            Canvas canvas = box.Child as Canvas;
            if (canvas == null || canvas.Children.Count == 0) return;
            Path path = canvas.Children[0] as Path;
            if (path != null) path.SetResourceReference(Shape.StrokeProperty, brushKey);
        }

        private static Path Build(string name)
        {
            return new Path
            {
                Data = Geometry.Parse(Data[name]),
                StrokeThickness = 1.8,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        private static FrameworkElement Wrap(Path path, double size)
        {
            Canvas canvas = new Canvas { Width = 24, Height = 24 };
            canvas.Children.Add(path);
            return new Viewbox
            {
                Width = size,
                Height = size,
                Child = canvas,
                IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
    }
}
