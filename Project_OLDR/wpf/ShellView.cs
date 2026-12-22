using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public sealed class NavItem : GlowSurface
    {
        private readonly TextBlock label;
        private readonly FrameworkElement icon;
        private readonly System.Windows.Shapes.Ellipse badge;
        private readonly ScaleTransform badgeScale = new ScaleTransform(1, 1);

        public event Action<NavItem> Click;

        public NavItem(string iconName, string text)
        {
            Radius = 14;
            FillKey = null;
            StrokeKey = null;
            Height = 46;
            Cursor = Cursors.Hand;
            Margin = new Thickness(0, 0, 0, 6);
            Padding = new Thickness(16, 0, 12, 0);

            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            icon = Icons.Create(iconName, 20, "TextDim");
            label = Ui.Text(text, 14, FontWeights.SemiBold, "TextDim");
            label.Margin = new Thickness(14, 0, 0, 0);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(icon);
            row.Children.Add(label);
            badge = new System.Windows.Shapes.Ellipse
            {
                Width = 9,
                Height = 9,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = badgeScale
            };
            badge.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Danger");
            row.Children.Add(badge);
            Child = row;
        }

        public void SetBadge(bool on)
        {
            badge.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            badgeScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            badgeScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            badgeScale.ScaleX = 1;
            badgeScale.ScaleY = 1;
            if (!on || !Fx.On) return;
            DoubleAnimation pulse = new DoubleAnimation(0.75, 1.3, TimeSpan.FromMilliseconds(650))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            badgeScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            badgeScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }

        public void Mark(bool on)
        {
            SetSelected(on);
            Ui.Tint(label, on ? "Text" : "TextDim");
            Icons.Tint(icon, on ? "Accent" : "TextDim");
        }

        protected override void Overlay(DrawingContext dc, Rect rect)
        {
            base.Overlay(dc, rect);
            double sel = Sel;
            if (sel <= 0.01) return;
            dc.DrawRoundedRectangle(Theme.Brush("Accent"), null,
                new Rect(rect.X + 2, rect.Y + rect.Height * (0.5 - 0.2 * sel), 3.5, rect.Height * 0.4 * sel), 2, 2);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            Action<NavItem> handler = Click;
            if (handler != null) handler(this);
        }
    }

    public sealed class ShellView : Grid
    {
        private static readonly string[] Titles = { "Library", "Friends", "Searcher", "News", "Community votes", "VIP", "Gift", "Settings" };
        private static readonly string[] Subtitles =
        {
            "Install, update and launch every game version.",
            "See who is online and manage your requests.",
            "Find every connected player and open their profile.",
            "Announcements from the OLDR team.",
            "Have your say on what comes next.",
            "Exclusive tools and services for VIP members.",
            "Open a gift every day until Christmas and collect free VIP time.",
            "Appearance, motion, profile and launcher options."
        };

        private readonly MainWindow window;
        private readonly List<NavItem> navItems = new List<NavItem>();
        private readonly View[] pages = new View[8];
        private readonly Grid host = new Grid();
        private readonly TextBlock title;
        private readonly TextBlock subtitle;
        private readonly StatusChip serviceChip;
        private readonly StatusChip playersChip;
        private readonly AvatarView avatar;
        private readonly TextBlock nameLabel;
        private readonly TextBlock subLabel;
        private readonly NavItem adminItem;
        private NavItem giftItem;
        private int statsTick;
        private static bool greeted;
        private readonly List<GameRun> runs = new List<GameRun>();
        private readonly object runsLock = new object();
        private readonly DispatcherTimer presenceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        private readonly DispatcherTimer statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        private View currentView;
        private int currentIndex = -1;
        private bool stopped;

        public string Username { get; private set; }
        public string Password { get; private set; }
        public MainWindow Window { get { return window; } }
        public LauncherProfile Profile { get; private set; }

        public event Action ProfileChanged;

        public ShellView(MainWindow window, string username, string password)
        {
            this.window = window;
            Username = username;
            Password = password;
            Profile = new LauncherProfile { Username = username };

            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(252) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            GlowSurface sidebar = new GlowSurface { Radius = 26, Margin = new Thickness(16), Padding = new Thickness(16, 20, 16, 16), FillKey = "Surface" };
            Grid side = new Grid();
            side.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            side.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            side.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4, 0, 28) };
            FrameworkElement logo = Ui.FestiveLogo(42, 13);
            StackPanel brandText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(Ui.Text("PROJECT OLDR", 15, FontWeights.Bold, "Text", true));
            brandText.Children.Add(Ui.Text("Launcher", 11.5, FontWeights.Medium, "TextMute"));
            brand.Children.Add(logo);
            brand.Children.Add(brandText);
            side.Children.Add(brand);

            StackPanel nav = new StackPanel();
            string[][] items = new string[][]
            {
                new string[] { "library", "Library" },
                new string[] { "users", "Friends" },
                new string[] { "search", "Searcher" },
                new string[] { "news", "News" },
                new string[] { "chart", "Votes" },
                new string[] { "crown", "VIP" },
                new string[] { "gift", "Gift" },
                new string[] { "sliders", "Settings" }
            };
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                NavItem item = new NavItem(items[i][0], items[i][1]);
                item.Click += n => NavigateIndex(index);
                navItems.Add(item);
                if (items[i][1] == "Gift") giftItem = item;
                nav.Children.Add(item);
                Fx.Reveal(item, 120 + i * 55, 10);
            }
            adminItem = new NavItem("shield", "Admin") { Visibility = Visibility.Collapsed };
            adminItem.Click += n => window.OpenAdmin();
            nav.Children.Add(adminItem);
            Grid.SetRow(nav, 1);
            side.Children.Add(nav);

            Grid profile = new Grid();
            profile.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            profile.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            GlowSurface profileCard = new GlowSurface { Radius = 18, FillKey = "SurfaceHi", Padding = new Thickness(12), Cursor = Cursors.Hand, LiftAmount = 1 };
            Grid.SetColumn(profileCard, 0);
            StackPanel profileRow = new StackPanel { Orientation = Orientation.Horizontal };
            avatar = new AvatarView(40);
            avatar.SetData("", username.Length > 0 ? username.Substring(0, 1).ToUpperInvariant() : "?");
            StackPanel names = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Width = 96 };
            nameLabel = Ui.Text(username, 13.5, FontWeights.SemiBold, "Text");
            subLabel = Ui.Text("@" + username, 11.5, FontWeights.Normal, "TextMute");
            names.Children.Add(nameLabel);
            names.Children.Add(subLabel);
            profileRow.Children.Add(avatar);
            profileRow.Children.Add(names);
            profileCard.Child = profileRow;
            profileCard.MouseLeftButtonUp += (s, e) => NavigateIndex(7);
            profile.Children.Add(profileCard);

            FxButton signOut = new FxButton("", "logout", BtnKind.Ghost, 40, "TextDim", 18) { Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = "Sign out" };
            signOut.Click += b => window.SignOut();
            Grid.SetColumn(signOut, 1);
            profile.Children.Add(signOut);
            Grid.SetRow(profile, 2);
            side.Children.Add(profile);

            sidebar.Child = side;
            Children.Add(sidebar);
            Fx.Reveal(sidebar, 0, 0);

            Grid content = new Grid { Margin = new Thickness(18, 58, 30, 24) };
            Grid.SetColumn(content, 1);
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 22) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel titles = new StackPanel();
            title = Ui.Text("Library", 32, FontWeights.Bold, "Text", true);
            subtitle = Ui.Text(Subtitles[0], 13.5, FontWeights.Normal, "TextMute");
            subtitle.Margin = new Thickness(2, 4, 0, 0);
            titles.Children.Add(title);
            titles.Children.Add(subtitle);
            header.Children.Add(titles);

            StackPanel chips = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            serviceChip = new StatusChip("Checking service", "Warn", true);
            playersChip = new StatusChip("Players online", "TextMute", false) { Margin = new Thickness(10, 0, 0, 0) };
            chips.Children.Add(serviceChip);
            chips.Children.Add(playersChip);
            Grid.SetColumn(chips, 1);
            header.Children.Add(chips);
            content.Children.Add(header);

            Grid.SetRow(host, 1);
            content.Children.Add(host);
            Children.Add(content);

            presenceTimer.Tick += async (s, e) => { if (!stopped) await SafeAsync(PresenceTickAsync); };
            statsTimer.Tick += async (s, e) => { if (!stopped) await RefreshStatsAsync(); };

            Loaded += async (s, e) =>
            {
                if (UiSettings.Current.DiscordPresence) DiscordPresence.Start();
                NavigateIndex(0);
                await SafeAsync(PresenceTickAsync);
                presenceTimer.Start();
                statsTimer.Start();
                await RefreshProfileAsync();
                await RefreshStatsAsync();
                Greet();
            };
        }

        private static async Task SafeAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch
            {
            }
        }

        private View GetPage(int index)
        {
            if (pages[index] != null) return pages[index];
            switch (index)
            {
                case 0: pages[index] = new LibraryView(this); break;
                case 1: pages[index] = new FriendsView(this); break;
                case 2: pages[index] = new SearcherView(this); break;
                case 3: pages[index] = new NewsView(); break;
                case 4: pages[index] = new VotesView(this); break;
                case 5: pages[index] = new VipView(this); break;
                case 6: pages[index] = new GiftView(this); break;
                default: pages[index] = new SettingsView(this); break;
            }
            return pages[index];
        }

        public void NavigateIndex(int index)
        {
            if (index < 0 || index >= pages.Length) return;
            if (index == currentIndex && currentView != null) return;

            View next = GetPage(index);
            View old = currentView;
            if (old != null) old.OnHidden();

            currentIndex = index;
            currentView = next;
            UpdateDiscord();
            for (int i = 0; i < navItems.Count; i++) navItems[i].Mark(i == index);

            title.Text = Titles[index];
            subtitle.Text = Subtitles[index];
            Fx.Reveal(title, 0, 10);

            if (!host.Children.Contains(next)) host.Children.Add(next);
            Fx.Reveal(next, 40, 18);
            next.OnShown();

            if (old == null) return;
            if (!Fx.On)
            {
                host.Children.Remove(old);
                return;
            }
            Fx.To(old, UIElement.OpacityProperty, 0, 150);
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                if (old != currentView) host.Children.Remove(old);
            };
            timer.Start();
        }

        public void EnableAdmin()
        {
            if (adminItem.Visibility == Visibility.Visible) return;
            adminItem.Visibility = Visibility.Visible;
            Fx.Reveal(adminItem, 0, 8);
        }

        public void ReloadVersions()
        {
            LibraryView library = pages[0] as LibraryView;
            if (library != null) library.Reload();
        }

        public void AddRun(GameRun run)
        {
            lock (runsLock) runs.Add(run);
            UpdateDiscord();
        }

        public void RemoveRun(GameRun run)
        {
            lock (runsLock) runs.Remove(run);
            UpdateDiscord();
        }

        private static readonly string[] DiscordStates =
        {
            "Browsing Library",
            "Browsing Friends",
            "Searching for players",
            "Reading the news",
            "Browsing community votes",
            "Browsing VIP",
            "Opening Christmas gifts",
            "Changing settings"
        };

        public void UpdateDiscord()
        {
            string details = "Viewing ProjectOLDR-Launcher";
            string state = DiscordStates[Math.Max(0, Math.Min(currentIndex, DiscordStates.Length - 1))];

            GameRun running = null;
            lock (runsLock)
            {
                if (runs.Count > 0) running = runs[0];
            }
            if (running != null && running.Version != null)
            {
                details = "Playing " + running.Version.Name;
                state = "Launched with ProjectOLDR-Launcher";
            }

            DiscordPresence.Update(details, state);
        }

        private bool presenceHidden;

        public async Task PresenceTickAsync()
        {
            if (UiSettings.Current.AppearOffline)
            {
                if (!presenceHidden)
                {
                    presenceHidden = true;
                    await SupabaseApi.RemovePresenceAsync(Username);
                }
                return;
            }

            presenceHidden = false;
            await SupabaseApi.UpdatePresenceAsync(Username);
        }

        public Task ApplyVisibilityAsync()
        {
            return SafeAsync(PresenceTickAsync);
        }

        private async Task RefreshStatsAsync()
        {
            try
            {
                BanStatus ban = await SupabaseApi.GetBanStatusAsync(Username);
                if (ban != null && ban.Banned)
                {
                    string message = ban.Message;
                    window.SignOut();
                    Toasts.Show(message, false);
                    return;
                }

                int count = await SupabaseApi.GetOnlinePlayersCountAsync();
                playersChip.SetState(count + " online", "Accent", false);

                ApiResult health = await SupabaseApi.CheckDatabaseHealthAsync();
                serviceChip.SetState(health.Success ? "Service online" : "Service offline", health.Success ? "Success" : "Danger", health.Success);

                LibraryView library = pages[0] as LibraryView;
                if (library != null) await library.RefreshCountsAsync();

                if (statsTick++ % 6 == 0) await RefreshGiftBadgeAsync();
            }
            catch
            {
            }
        }

        public async Task RefreshGiftBadgeAsync()
        {
            try
            {
                if (giftItem == null || stopped) return;
                ApiResult result = await SupabaseApi.GetGiftStatusAsync(Username, Password);
                if (!result.Success) return;
                GiftStatus status = GiftStatus.Parse(result.Data);
                if (status == null) return;
                giftItem.SetBadge(status.HasAvailable);
            }
            catch
            {
            }
        }

        private void Greet()
        {
            if (greeted || stopped || !Festive.Enabled) return;
            greeted = true;
            DateTime now = DateTime.Now;
            if (now.Month == 12 && now.Day >= 24 && now.Day <= 26) Toasts.Show("Merry Christmas, " + Profile.DisplayLabel + "! Open your gifts in the Gift tab.");
            else if (Festive.EventActive) Toasts.Show("The Christmas event is live! Open a gift in the Gift tab.");
        }

        public async Task RefreshProfileAsync()
        {
            try
            {
                LauncherProfile loaded = await ProfileStore.GetProfileAsync(Username);
                if (loaded == null) loaded = new LauncherProfile { Username = Username };
                await ProfileStore.SyncLocalAsync(loaded, Password);
                Profile = loaded;
                avatar.SetProfile(loaded);
                nameLabel.Text = loaded.DisplayLabel;
                string bio = loaded.Bio == null ? "" : loaded.Bio.Trim();
                subLabel.Text = bio.Length == 0 ? "@" + Username : bio;
                Action handler = ProfileChanged;
                if (handler != null) handler();
            }
            catch
            {
            }
        }

        private List<GameRun> TakeRuns()
        {
            lock (runsLock)
            {
                List<GameRun> copy = new List<GameRun>(runs);
                return copy;
            }
        }

        public void Stop()
        {
            if (stopped) return;
            stopped = true;
            presenceTimer.Stop();
            statsTimer.Stop();
            DiscordPresence.Stop();
            LibraryView library = pages[0] as LibraryView;
            if (library != null) library.Stop();

            string user = Username;
            string pass = Password;
            List<GameRun> snapshot = TakeRuns();
            Task.Run(async () =>
            {
                foreach (GameRun run in snapshot)
                {
                    try
                    {
                        run.Cancel.Cancel();
                        await SupabaseApi.LeaveGameSessionAsync(user, pass, run.Version.Id);
                    }
                    catch
                    {
                    }
                }
                try
                {
                    await SupabaseApi.RemovePresenceAsync(user);
                }
                catch
                {
                }
            });
        }

        public void Shutdown()
        {
            if (stopped) return;
            stopped = true;
            presenceTimer.Stop();
            statsTimer.Stop();
            DiscordPresence.Stop();

            string user = Username;
            string pass = Password;
            foreach (GameRun run in TakeRuns())
            {
                try
                {
                    run.Cancel.Cancel();
                    string versionId = run.Version.Id;
                    Task.Run(() => SupabaseApi.LeaveGameSessionAsync(user, pass, versionId)).GetAwaiter().GetResult();
                }
                catch
                {
                }
            }

            try
            {
                Task.Run(() => SupabaseApi.RemovePresenceAsync(user)).GetAwaiter().GetResult();
            }
            catch
            {
            }
            Environment.Exit(0);
        }
    }
}
