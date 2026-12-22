using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ProjectOLDR.Wpf
{
    public static class CredentialStore
    {
        private static string PathValue
        {
            get
            {
                Directory.CreateDirectory(VersionManager.NexozFolder);
                return System.IO.Path.Combine(VersionManager.NexozFolder, "credentials.dat");
            }
        }

        public static void Save(string username, string password)
        {
            try
            {
                byte[] raw = Encoding.UTF8.GetBytes(username + "||" + password);
                byte[] sealedBytes = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
                File.WriteAllText(PathValue, Convert.ToBase64String(sealedBytes));
            }
            catch
            {
            }
        }

        public static string[] Load()
        {
            try
            {
                string path = PathValue;
                if (!File.Exists(path)) return null;
                byte[] sealedBytes = Convert.FromBase64String(File.ReadAllText(path).Trim());
                byte[] raw = ProtectedData.Unprotect(sealedBytes, null, DataProtectionScope.CurrentUser);
                string[] parts = Encoding.UTF8.GetString(raw).Split(new string[] { "||" }, StringSplitOptions.None);
                return parts.Length == 2 ? parts : null;
            }
            catch
            {
                return null;
            }
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(PathValue)) File.Delete(PathValue);
            }
            catch
            {
            }
        }
    }

    public sealed class StatusChip : GlowSurface
    {
        private readonly Border dotHost = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) };
        private readonly TextBlock label;

        public StatusChip(string text, string key, bool pulse)
        {
            Radius = 16;
            FillKey = "Surface";
            Padding = new Thickness(14, 7, 16, 7);
            HorizontalAlignment = HorizontalAlignment.Left;
            label = Ui.Text(text, 12, FontWeights.SemiBold, "TextDim");
            label.VerticalAlignment = VerticalAlignment.Center;
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(dotHost);
            row.Children.Add(label);
            Child = row;
            SetState(text, key, pulse);
        }

        public void SetState(string text, string key, bool pulse)
        {
            label.Text = text;
            dotHost.Child = Ui.Dot(key, 8, pulse);
        }
    }

    public sealed class LoginView : View
    {
        private readonly MainWindow window;
        private readonly Field userField;
        private readonly Field passField;
        private readonly FxButton signIn;
        private readonly FxButton register;
        private readonly TextBlock status;
        private readonly GlowSurface card;
        private readonly StatusChip serviceChip;
        private readonly StatusChip playersChip;

        public LoginView(MainWindow window)
        {
            this.window = window;
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel brand = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(80, 0, 40, 0), MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left };

            FrameworkElement logo = Ui.FestiveLogo(60, 18);
            logo.HorizontalAlignment = HorizontalAlignment.Left;
            brand.Children.Add(logo);
            Fx.Reveal(logo, 40);

            TextBlock title = Ui.Text("PROJECT OLDR", 46, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 26, 0, 0);
            brand.Children.Add(title);
            Fx.Reveal(title, 110);

            TextBlock edition = Ui.Text("SECRET NEIGHBOR EDITION", 12, FontWeights.SemiBold, "Accent");
            edition.Margin = new Thickness(3, 6, 0, 0);
            brand.Children.Add(edition);
            Fx.Reveal(edition, 160);

            string[][] features = new string[][]
            {
                new string[] { "library", "One library for every game version" },
                new string[] { "bolt", "Fast direct downloads, installed in AppData" },
                new string[] { "users", "Friends, live presence and community votes" }
            };
            StackPanel list = new StackPanel { Margin = new Thickness(0, 38, 0, 0) };
            for (int i = 0; i < features.Length; i++)
            {
                StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
                GlowSurface badge = new GlowSurface { Width = 38, Height = 38, Radius = 12, FillKey = "SurfaceHi" };
                badge.Child = Icons.Create(features[i][0], 18, "Accent");
                TextBlock text = Ui.Text(features[i][1], 14.5, FontWeights.Medium, "TextDim");
                text.Margin = new Thickness(16, 0, 0, 0);
                text.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(badge);
                row.Children.Add(text);
                list.Children.Add(row);
                Fx.Reveal(row, 240 + i * 90);
            }
            brand.Children.Add(list);

            StackPanel chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 0) };
            serviceChip = new StatusChip("Checking service", "Warn", true);
            playersChip = new StatusChip("Players online", "TextMute", false) { Margin = new Thickness(10, 0, 0, 0) };
            chips.Children.Add(serviceChip);
            chips.Children.Add(playersChip);
            brand.Children.Add(chips);
            Fx.Reveal(chips, 560);
            Children.Add(brand);

            card = new GlowSurface { Width = 450, Radius = 28, Padding = new Thickness(38, 36, 38, 30), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 40, 0) };
            Grid.SetColumn(card, 1);

            StackPanel form = new StackPanel();
            form.Children.Add(Ui.Text("WELCOME BACK", 11.5, FontWeights.Bold, "Accent"));
            TextBlock heading = Ui.Text("Sign in to your library", 27, FontWeights.Bold, "Text", true);
            heading.Margin = new Thickness(0, 8, 0, 6);
            form.Children.Add(heading);
            TextBlock sub = Ui.Text("Your games, versions and friends in one place.", 13, FontWeights.Normal, "TextMute");
            sub.Margin = new Thickness(0, 0, 0, 28);
            form.Children.Add(sub);

            form.Children.Add(Ui.Text("USERNAME", 11, FontWeights.SemiBold, "TextMute"));
            userField = new Field("user", "Your username");
            userField.Margin = new Thickness(0, 8, 0, 18);
            form.Children.Add(userField);

            form.Children.Add(Ui.Text("PASSWORD", 11, FontWeights.SemiBold, "TextMute"));
            passField = new Field("lock", "Your password", true);
            passField.Margin = new Thickness(0, 8, 0, 24);
            form.Children.Add(passField);

            signIn = new FxButton("Sign in", "arrow", BtnKind.Primary, 48);
            signIn.Click += b => Login();
            form.Children.Add(signIn);

            register = new FxButton("Create an account", "plus", BtnKind.Secondary, 46) { Margin = new Thickness(0, 12, 0, 0) };
            register.Click += b => Register();
            form.Children.Add(register);

            status = Ui.Text("Ready to connect.", 12.5, FontWeights.Medium, "TextMute");
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.Margin = new Thickness(0, 18, 0, 0);
            form.Children.Add(status);

            TextBlock inactivity = Ui.Text("Don't forget: if you don't launch the launcher or do any action in it for 90 days, your account will be deleted. You can recreate it later with the same username and password.", 11.5, FontWeights.Normal, "TextMute");
            inactivity.TextWrapping = TextWrapping.Wrap;
            inactivity.TextAlignment = TextAlignment.Center;
            inactivity.Margin = new Thickness(0, 14, 0, 0);
            form.Children.Add(inactivity);

            TextBlock hint = Ui.Text("Authorized staff can press F2 for the admin console.", 11.5, FontWeights.Normal, "TextMute");
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.Margin = new Thickness(0, 14, 0, 0);
            form.Children.Add(hint);

            card.Child = form;
            Children.Add(card);
            Fx.Reveal(card, 140, 30);

            userField.Submit += Login;
            passField.Submit += Login;

            string[] saved = CredentialStore.Load();
            if (saved != null)
            {
                userField.Value = saved[0];
                passField.Value = saved[1];
            }

            Loaded += async (s, e) => await InitializeAsync();
        }

        private async System.Threading.Tasks.Task InitializeAsync()
        {
            try
            {
                ApiResult health = await SupabaseApi.CheckDatabaseHealthAsync();
                serviceChip.SetState(health.Success ? "Service online" : "Service offline", health.Success ? "Success" : "Danger", health.Success);
                int count = await SupabaseApi.GetOnlinePlayersCountAsync();
                playersChip.SetState(count + " online", "Accent", false);
            }
            catch
            {
                serviceChip.SetState("Service offline", "Danger", false);
            }

            try
            {
                UpdateInfo info = await Updater.CheckAsync();
                if (info != null && info.HasUpdate) window.ShowUpdate(info);
            }
            catch
            {
            }
        }

        private void SetStatus(string text, string key)
        {
            status.Text = text;
            Ui.Tint(status, key);
        }

        private bool Validate(out string username, out string password)
        {
            username = userField.Value.Trim();
            password = passField.Value;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                SetStatus("Enter a username and a password.", "Danger");
                Fx.Shake(card);
                return false;
            }
            return true;
        }

        private async void Register()
        {
            string username, password;
            if (!Validate(out username, out password)) return;

            SetStatus("Creating your account...", "Warn");
            register.IsEnabled = false;
            ApiResult result = await SupabaseApi.RegisterAsync(username, password);
            register.IsEnabled = true;

            if (!result.Success)
            {
                SetStatus(result.Message, "Danger");
                Fx.Shake(card);
                return;
            }

            CredentialStore.Save(username, password);
            SetStatus("Account created. You can sign in now.", "Success");
        }

        private async void Login()
        {
            string username, password;
            if (!Validate(out username, out password)) return;

            SetStatus("Authenticating...", "Warn");
            signIn.IsEnabled = false;
            register.IsEnabled = false;
            ApiResult result = await SupabaseApi.LoginAsync(username, password);
            signIn.IsEnabled = true;
            register.IsEnabled = true;

            if (!result.Success)
            {
                SetStatus(result.Message, "Danger");
                Fx.Shake(card);
                return;
            }

            CredentialStore.Save(username, password);
            SetStatus("Access granted.", "Success");
            window.EnterShell(username, password);
        }
    }
}
