using System;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public static class AppHost
    {
        public static void Run()
        {
            Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ProjectOLDR;component/wpf/Styles.xaml", UriKind.Relative)
            });
            Theme.Initialize(app);
            MainWindow window = new MainWindow();
            app.Run(window);
        }
    }

    public sealed class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private readonly Grid root = new Grid();
        private readonly AuroraBackground aurora = new AuroraBackground();
        private readonly Grid stage = new Grid();
        private readonly Grid overlayHost = new Grid();
        private readonly StackPanel toasts = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 28, 24) };
        private readonly FxButton maximizeButton;
        private readonly FestiveLayer festive = new FestiveLayer();
        private UIElement current;
        private ShellView shell;
        private AdminSession adminSession;
        private AdminGate adminGate;
        private AdminConsole adminConsole;
        private ProfileOverlay profileOverlay;
        private PasswordResetOverlay passwordOverlay;
        private ThemeStudio themeStudio;
        private bool updateShown;

        public MainWindow()
        {
            Title = "Project OLDR";
            Width = 1280;
            Height = 800;
            MinWidth = 1080;
            MinHeight = 700;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            Background = Theme.Brush("Bg");
            FontFamily = Ui.Font;
            Icon = Ui.LogoSource;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 48,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            });

            StackPanel controls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 10, 14, 0) };
            FxButton minimize = new FxButton("", "minimize", BtnKind.Ghost, 32, "TextDim", 16) { Width = 40, Margin = new Thickness(0, 0, 4, 0) };
            maximizeButton = new FxButton("", "maximize", BtnKind.Ghost, 32, "TextDim", 14) { Width = 40, Margin = new Thickness(0, 0, 4, 0) };
            FxButton close = new FxButton("", "close", BtnKind.Danger, 32, null, 16) { Width = 40 };
            minimize.Click += b => WindowState = WindowState.Minimized;
            maximizeButton.Click += b => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            close.Click += b => Close();
            controls.Children.Add(minimize);
            controls.Children.Add(maximizeButton);
            controls.Children.Add(close);
            WindowChrome.SetIsHitTestVisibleInChrome(controls, true);

            Toasts.Host = toasts;
            root.Children.Add(aurora);
            root.Children.Add(stage);
            root.Children.Add(festive);
            root.Children.Add(controls);
            root.Children.Add(overlayHost);
            root.Children.Add(toasts);
            Content = root;

            SourceInitialized += (s, e) =>
            {
                int preference = 2;
                DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref preference, sizeof(int));
            };

            StateChanged += (s, e) =>
            {
                bool max = WindowState == WindowState.Maximized;
                root.Margin = max ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 1) : new Thickness(0);
                maximizeButton.SetIcon(max ? "copy" : "maximize");
            };

            PreviewKeyDown += OnKeys;
            PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (Festive.SparklesOn) festive.Burst(e.GetPosition(festive), 8, false);
            };
            Loaded += (s, e) => ShowLogin();
        }

        public AuroraBackground Aurora
        {
            get { return aurora; }
        }

        public FestiveLayer Effects
        {
            get { return festive; }
        }

        private void Present(UIElement next)
        {
            UIElement old = current;
            current = next;
            stage.Children.Add(next);
            Fx.Reveal(next, 60, 20);
            if (old == null) return;
            if (!Fx.On)
            {
                stage.Children.Remove(old);
                return;
            }
            Fx.To(old, UIElement.OpacityProperty, 0, 200);
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                stage.Children.Remove(old);
            };
            timer.Start();
        }

        public void ShowLogin()
        {
            Present(new LoginView(this));
        }

        public void EnterShell(string username, string password)
        {
            shell = new ShellView(this, username, password);
            if (adminSession != null) shell.EnableAdmin();
            Present(shell);
            _ = SupabaseApi.RefreshOwnersAsync(true);
            _ = SupabaseApi.TouchAccountAsync(username, password);
        }

        public void SignOut()
        {
            ShellView old = shell;
            shell = null;
            if (old != null) old.Stop();
            ShowLogin();
        }

        public void ShowThemeStudio(CustomTheme existing, Action<CustomTheme> saved, Action<CustomTheme> applied)
        {
            if (themeStudio != null) return;
            themeStudio = new ThemeStudio(existing, saved, applied, CloseThemeStudio);
            overlayHost.Children.Add(themeStudio);
        }

        private void CloseThemeStudio()
        {
            if (themeStudio == null) return;
            overlayHost.Children.Remove(themeStudio);
            themeStudio = null;
        }

        public void ShowPasswordReset(string username)
        {
            if (passwordOverlay != null) return;
            passwordOverlay = new PasswordResetOverlay(username, ClosePasswordReset, () =>
            {
                ClosePasswordReset();
                CredentialStore.Clear();
                SignOut();
                Toasts.Show("Password changed. Sign in again with your new password.");
            });
            overlayHost.Children.Add(passwordOverlay);
        }

        private void ClosePasswordReset()
        {
            if (passwordOverlay == null) return;
            overlayHost.Children.Remove(passwordOverlay);
            passwordOverlay = null;
        }

        public void ShowProfile(string me, LauncherProfile profile, bool online, string relation)
        {
            CloseProfile();
            profileOverlay = new ProfileOverlay(me, profile, online, relation, CloseProfile);
            overlayHost.Children.Add(profileOverlay);
        }

        private void CloseProfile()
        {
            if (profileOverlay == null) return;
            overlayHost.Children.Remove(profileOverlay);
            profileOverlay = null;
        }

        public void OpenAdmin()
        {
            if (adminGate != null || adminConsole != null) return;

            if (adminSession == null)
            {
                adminGate = new AdminGate(
                    session =>
                    {
                        adminSession = session;
                        CloseAdminGate();
                        if (shell != null) shell.EnableAdmin();
                        Toasts.Show("Admin access granted.");
                        OpenAdminConsole();
                    },
                    CloseAdminGate);
                overlayHost.Children.Add(adminGate);
                return;
            }

            OpenAdminConsole();
        }

        private void CloseAdminGate()
        {
            if (adminGate == null) return;
            overlayHost.Children.Remove(adminGate);
            adminGate = null;
        }

        private void OpenAdminConsole()
        {
            adminConsole = new AdminConsole(adminSession, CloseAdminConsole, () =>
            {
                if (shell != null) shell.ReloadVersions();
            });
            overlayHost.Children.Add(adminConsole);
        }

        private void CloseAdminConsole()
        {
            if (adminConsole == null) return;
            overlayHost.Children.Remove(adminConsole);
            adminConsole = null;
            if (shell != null) shell.ReloadVersions();
        }

        public void ShowUpdate(UpdateInfo info)
        {
            if (updateShown) return;
            updateShown = true;
            UpdateOverlay overlay = null;
            overlay = new UpdateOverlay(info, () =>
            {
                overlayHost.Children.Remove(overlay);
                updateShown = false;
            });
            overlayHost.Children.Add(overlay);
        }

        private void OnKeys(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
            {
                e.Handled = true;
                OpenAdmin();
                return;
            }

            if (e.Key == Key.Escape)
            {
                if (themeStudio != null)
                {
                    e.Handled = true;
                    CloseThemeStudio();
                    return;
                }
                if (passwordOverlay != null)
                {
                    e.Handled = true;
                    ClosePasswordReset();
                    return;
                }
                if (profileOverlay != null)
                {
                    e.Handled = true;
                    CloseProfile();
                    return;
                }
                if (adminConsole != null)
                {
                    e.Handled = true;
                    adminConsole.HandleEscape();
                    return;
                }
                if (adminGate != null)
                {
                    e.Handled = true;
                    CloseAdminGate();
                    return;
                }
            }

            if (shell != null && Keyboard.Modifiers == ModifierKeys.Control && e.Key >= Key.D1 && e.Key <= Key.D8)
            {
                e.Handled = true;
                shell.NavigateIndex(e.Key - Key.D1);
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (shell != null) shell.Shutdown();
        }
    }

    public sealed class UpdateOverlay : Grid
    {
        private bool installing;

        public UpdateOverlay(UpdateInfo info, Action close)
        {
            Background = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0));

            GlowSurface card = new GlowSurface
            {
                Width = 480,
                Radius = 26,
                Padding = new Thickness(32),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel body = new StackPanel();
            GlowSurface badge = new GlowSurface { Width = 52, Height = 52, Radius = 16, AccentFill = true, StrokeKey = null, HorizontalAlignment = HorizontalAlignment.Left };
            badge.Child = Icons.Create("download", 24, "OnAccent");
            body.Children.Add(badge);

            TextBlock title = Ui.Text(info.IsMandatory ? "Update required" : "Update available", 24, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 20, 0, 6);
            body.Children.Add(title);

            string subtitle = info.IsMandatory
                ? "Release " + info.Tag + " is required to continue playing. The grace period has ended."
                : "Release " + info.Tag + " is ready to install (" + info.RemainingDays + " day(s) before it becomes mandatory).";
            TextBlock sub = Ui.Text(subtitle, 13.5, FontWeights.Normal, "TextDim");
            sub.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(sub);

            FxProgress progress = new FxProgress { Margin = new Thickness(0, 22, 0, 0), Visibility = Visibility.Collapsed };
            TextBlock status = Ui.Text("Ready to download and replace the launcher.", 12.5, FontWeights.Normal, "TextMute");
            status.Margin = new Thickness(0, 12, 0, 0);
            body.Children.Add(progress);
            body.Children.Add(status);

            Grid buttons = new Grid { Margin = new Thickness(0, 26, 0, 0) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            FxButton install = new FxButton("Install update", "download", BtnKind.Primary, 46);
            FxButton later = new FxButton(info.IsMandatory ? "Exit launcher" : "Later", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            Grid.SetColumn(later, 1);
            buttons.Children.Add(install);
            buttons.Children.Add(later);
            body.Children.Add(buttons);

            install.Click += async b =>
            {
                if (installing) return;
                installing = true;
                install.IsEnabled = false;
                later.IsEnabled = false;
                progress.Visibility = Visibility.Visible;
                Progress<int> p = new Progress<int>(v => progress.SetValue(v));
                Progress<string> s = new Progress<string>(t => status.Text = t);
                try
                {
                    await Updater.ApplyAsync(info, p, s);
                }
                catch (Exception ex)
                {
                    installing = false;
                    install.IsEnabled = true;
                    later.IsEnabled = true;
                    status.Text = "Update failed: " + ex.Message;
                    Ui.Tint(status, "Danger");
                }
            };

            later.Click += b =>
            {
                if (info.IsMandatory) Environment.Exit(0);
                else close();
            };

            card.Child = body;
            Children.Add(card);
            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 260);
            }
        }
    }
}
