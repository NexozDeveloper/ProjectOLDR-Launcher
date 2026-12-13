using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;

namespace ProjectOLDR.Wpf
{
    public sealed class ProfileOverlay : Grid
    {
        public ProfileOverlay(string me, LauncherProfile profile, bool online, string relation, Action close)
        {
            Background = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0));
            MouseLeftButtonDown += (s, e) =>
            {
                if (ReferenceEquals(e.OriginalSource, this)) close();
            };

            GlowSurface card = new GlowSurface
            {
                Width = 440,
                Radius = 28,
                Padding = new Thickness(32, 30, 32, 28),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel body = new StackPanel();

            AvatarView avatar = new AvatarView(104) { HorizontalAlignment = HorizontalAlignment.Center };
            avatar.SetProfile(profile);
            body.Children.Add(avatar);

            StackPanel name = Ui.NameRow(profile.DisplayLabel, profile.Username, 24, FontWeights.Bold);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 18, 0, 2);
            body.Children.Add(name);

            TextBlock handle = Ui.Text("@" + profile.Username, 13, FontWeights.Medium, "TextMute");
            handle.HorizontalAlignment = HorizontalAlignment.Center;
            body.Children.Add(handle);

            Border status = Ui.Pill(online ? "Online now" : "Offline", online ? "Success" : "TextMute");
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.Margin = new Thickness(0, 14, 0, 0);
            body.Children.Add(status);

            GlowSurface about = new GlowSurface { Radius = 16, FillKey = "SurfaceHi", Padding = new Thickness(18, 14, 18, 16), Margin = new Thickness(0, 22, 0, 0) };
            StackPanel aboutBody = new StackPanel();
            aboutBody.Children.Add(Ui.Caption("ABOUT"));
            bool hasBio = !string.IsNullOrWhiteSpace(profile.Bio);
            TextBlock bio = Ui.Text(hasBio ? profile.Bio.Trim() : "This player has not written a bio yet.", 13.5, FontWeights.Normal, hasBio ? "TextDim" : "TextMute");
            bio.TextWrapping = TextWrapping.Wrap;
            aboutBody.Children.Add(bio);
            about.Child = aboutBody;
            body.Children.Add(about);

            StackPanel actions = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
            if (relation == "none")
            {
                FxButton add = new FxButton("Send friend request", "plus", BtnKind.Primary, 46);
                add.Click += async b =>
                {
                    add.IsEnabled = false;
                    ApiResult result = await SupabaseApi.AddFriendAsync(me, profile.Username);
                    Toasts.Show(result.Message, result.Success);
                    if (result.Success) add.SetText("Request sent");
                    else add.IsEnabled = true;
                };
                actions.Children.Add(add);
            }
            else
            {
                string text = relation == "friend" ? "You are friends" : relation == "pending" ? "Request pending" : relation == "sent" ? "Request sent" : "This is you";
                string key = relation == "friend" ? "Success" : "TextDim";
                Border pill = Ui.Pill(text, key);
                pill.HorizontalAlignment = HorizontalAlignment.Center;
                actions.Children.Add(pill);

                if (relation == "friend")
                {
                    FxButton removeFriend = new FxButton("Remove friend", "trash", BtnKind.Ghost, 40, "Danger", 16) { Margin = new Thickness(0, 10, 0, 0) };
                    bool armed = false;
                    removeFriend.Click += async b =>
                    {
                        if (!armed)
                        {
                            armed = true;
                            removeFriend.SetText("Click again to confirm");
                            return;
                        }
                        removeFriend.IsEnabled = false;
                        ApiResult removed = await SupabaseApi.RemoveFriendAsync(me, profile.Username);
                        Toasts.Show(removed.Message, removed.Success);
                        if (removed.Success) close();
                        else
                        {
                            removeFriend.IsEnabled = true;
                            armed = false;
                            removeFriend.SetText("Remove friend");
                        }
                    };
                    actions.Children.Add(removeFriend);
                }

                if (relation == "sent")
                {
                    FxButton cancelRequest = new FxButton("Cancel request", "close", BtnKind.Ghost, 40, "Danger", 16) { Margin = new Thickness(0, 10, 0, 0) };
                    cancelRequest.Click += async b =>
                    {
                        cancelRequest.IsEnabled = false;
                        ApiResult canceled = await SupabaseApi.CancelFriendRequestAsync(me, profile.Username);
                        Toasts.Show(canceled.Message, canceled.Success);
                        if (canceled.Success) close();
                        else cancelRequest.IsEnabled = true;
                    };
                    actions.Children.Add(cancelRequest);
                }
            }

            FxButton closeButton = new FxButton("Close", null, BtnKind.Secondary, 44) { Margin = new Thickness(0, 12, 0, 0) };
            closeButton.Click += b => close();
            actions.Children.Add(closeButton);
            body.Children.Add(actions);

            card.Child = body;
            Children.Add(card);
            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 200);
            }
        }
    }

    public sealed class SearcherView : View
    {
        private readonly ShellView shell;
        private readonly Field searchField;
        private readonly StackPanel list = new StackPanel();
        private readonly Border countHost = new Border { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        private readonly DispatcherTimer refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        private readonly DispatcherTimer debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        private int generation;
        private List<LauncherProfile> cache = new List<LauncherProfile>();

        public SearcherView(ShellView shell)
        {
            this.shell = shell;

            GlowSurface card = new GlowSurface { Radius = 24, Padding = new Thickness(22) };
            Grid layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Children.Add(Ui.Header("Players", "Everyone who joined the launcher, online players first. Type a name to search."));
            Grid.SetColumn(countHost, 1);
            header.Children.Add(countHost);
            layout.Children.Add(header);

            searchField = new Field("search", "Search by username or display name");
            searchField.Margin = new Thickness(0, 16, 0, 16);
            searchField.Changed += () =>
            {
                debounce.Stop();
                debounce.Start();
            };
            Grid.SetRow(searchField, 1);
            layout.Children.Add(searchField);

            ScrollViewer scroller = Ui.Scroller(list);
            Grid.SetRow(scroller, 2);
            layout.Children.Add(scroller);

            card.Child = layout;
            Children.Add(card);

            debounce.Tick += async (s, e) =>
            {
                debounce.Stop();
                await LoadAsync();
            };
            refreshTimer.Tick += async (s, e) =>
            {
                if (searchField.Value.Trim().Length == 0) await LoadAsync(false);
            };
        }

        public override void OnShown()
        {
            _ = LoadAsync();
            refreshTimer.Start();
        }

        public override void OnHidden()
        {
            refreshTimer.Stop();
            debounce.Stop();
        }

        private async Task LoadAsync(bool full = true)
        {
            int ticket = ++generation;
            try
            {
                await SupabaseApi.RefreshOwnersAsync();
                string query = searchField.Value.Trim();
                HashSet<string> online = await SupabaseApi.GetOnlineUsernamesAsync();
                List<LauncherProfile> results = new List<LauncherProfile>();
                string error = null;

                if (query.Length == 0)
                {
                    if (full || cache.Count == 0)
                    {
                        Dictionary<string, LauncherProfile> merged = new Dictionary<string, LauncherProfile>(StringComparer.OrdinalIgnoreCase);
                        Dictionary<string, LauncherProfile> onlineProfiles = await ProfileStore.GetProfilesAsync(online);
                        foreach (string name in online)
                        {
                            LauncherProfile profile;
                            merged[name] = onlineProfiles.TryGetValue(name, out profile) && profile != null ? profile : new LauncherProfile { Username = name };
                        }

                        ApiResult all = await SupabaseApi.ListProfilesAsync(60);
                        if (all.Success)
                        {
                            JArray rows = JArray.Parse(all.Data ?? "[]");
                            foreach (JObject row in rows.OfType<JObject>())
                            {
                                LauncherProfile listed = ProfileStore.FromJObject(row);
                                if (!merged.ContainsKey(listed.Username)) merged[listed.Username] = listed;
                            }
                        }
                        cache = merged.Values.ToList();
                    }
                    else
                    {
                        foreach (string name in online)
                        {
                            string current = name;
                            if (!cache.Any(p => p.Username.Equals(current, StringComparison.OrdinalIgnoreCase))) cache.Add(new LauncherProfile { Username = current });
                        }
                    }
                    results = cache.ToList();
                }
                else
                {
                    ApiResult found = await SupabaseApi.SearchProfilesAsync(query);
                    if (!found.Success) error = found.Message;
                    else
                    {
                        JArray rows = JArray.Parse(found.Data ?? "[]");
                        foreach (JObject row in rows.OfType<JObject>()) results.Add(ProfileStore.FromJObject(row));
                    }
                }

                Dictionary<string, string> relations = await LoadRelationsAsync();
                if (ticket != generation) return;

                Render(results, online, relations, query, error);
            }
            catch (Exception ex)
            {
                if (ticket == generation) Render(new List<LauncherProfile>(), new HashSet<string>(), new Dictionary<string, string>(), "", ex.Message);
            }
        }

        private async Task<Dictionary<string, string>> LoadRelationsAsync()
        {
            Dictionary<string, string> relations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ApiResult result = await SupabaseApi.GetFriendsDataAsync(shell.Username);
            if (!result.Success) return relations;

            try
            {
                JArray rows = JArray.Parse(result.Data ?? "[]");
                foreach (JObject row in rows.OfType<JObject>())
                {
                    string sender = (string)row["sender"] ?? "";
                    string receiver = (string)row["receiver"] ?? "";
                    string state = (string)row["status"] ?? "";
                    string other = sender.Equals(shell.Username, StringComparison.OrdinalIgnoreCase) ? receiver : sender;
                    if (other.Length == 0) continue;
                    relations[other] = state == "accepted" ? "friend" : sender.Equals(shell.Username, StringComparison.OrdinalIgnoreCase) ? "sent" : "pending";
                }
            }
            catch
            {
            }
            return relations;
        }

        private string RelationOf(Dictionary<string, string> relations, string username)
        {
            if (username.Equals(shell.Username, StringComparison.OrdinalIgnoreCase)) return "self";
            string relation;
            return relations.TryGetValue(username, out relation) ? relation : "none";
        }

        private void Render(List<LauncherProfile> results, HashSet<string> online, Dictionary<string, string> relations, string query, string error)
        {
            list.Children.Clear();

            if (error != null)
            {
                list.Children.Add(Ui.Empty("search", "Search failed", error));
                countHost.Child = null;
                return;
            }

            countHost.Child = Ui.Pill(query.Length == 0 ? online.Count + " online  -  " + results.Count + " players" : results.Count + " found", "Accent");

            if (results.Count == 0)
            {
                list.Children.Add(query.Length == 0
                    ? Ui.Empty("users", "No players yet", "Players who join the launcher will show up here.")
                    : Ui.Empty("search", "No player found", "Check the spelling or try a shorter name."));
                return;
            }

            List<LauncherProfile> ordered = results
                .OrderByDescending(p => online.Contains(p.Username))
                .ThenBy(p => p.Username, StringComparer.OrdinalIgnoreCase)
                .ToList();

            for (int i = 0; i < ordered.Count; i++)
            {
                LauncherProfile profile = ordered[i];
                GlowSurface row = BuildRow(profile, online.Contains(profile.Username), RelationOf(relations, profile.Username));
                list.Children.Add(row);
                Fx.Reveal(row, Math.Min(i, 8) * 35, 12);
            }
        }

        private GlowSurface BuildRow(LauncherProfile profile, bool online, string relation)
        {
            GlowSurface row = new GlowSurface { Radius = 16, FillKey = "SurfaceHi", Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 10), LiftAmount = 1 };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid avatarHost = new Grid { Width = 46, Height = 46 };
            AvatarView avatar = new AvatarView(46);
            avatar.SetProfile(profile);
            avatarHost.Children.Add(avatar);
            Ellipse dot = new Ellipse { Width = 14, Height = 14, StrokeThickness = 2.5, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, -2, -2) };
            dot.SetResourceReference(Shape.FillProperty, online ? "Success" : "TextMute");
            dot.SetResourceReference(Shape.StrokeProperty, "SurfaceHi");
            avatarHost.Children.Add(dot);
            grid.Children.Add(avatarHost);

            StackPanel names = new StackPanel { Margin = new Thickness(14, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(names, 1);
            names.Children.Add(Ui.NameRow(profile.DisplayLabel, profile.Username, 14.5, FontWeights.SemiBold));
            string sub = "@" + profile.Username + "  -  " + (online ? "Online now" : "Offline");
            names.Children.Add(Ui.Text(sub, 12, FontWeights.Medium, online ? "Success" : "TextMute"));
            grid.Children.Add(names);

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(actions, 2);

            FxButton view = new FxButton("Profile", "user", BtnKind.Secondary, 36, null, 15) { Margin = new Thickness(0, 0, 6, 0) };
            view.Click += b => shell.Window.ShowProfile(shell.Username, profile, online, relation);
            actions.Children.Add(view);

            if (relation == "none")
            {
                FxButton add = new FxButton("", "plus", BtnKind.Ghost, 36, "Accent", 18) { ToolTip = "Send friend request" };
                add.Click += async b =>
                {
                    add.IsEnabled = false;
                    ApiResult result = await SupabaseApi.AddFriendAsync(shell.Username, profile.Username);
                    Toasts.Show(result.Message, result.Success);
                    if (result.Success) await LoadAsync();
                    else add.IsEnabled = true;
                };
                actions.Children.Add(add);
            }
            else if (relation == "sent")
            {
                FxButton cancel = new FxButton("Cancel", "close", BtnKind.Ghost, 36, "Danger", 15) { ToolTip = "Cancel friend request" };
                cancel.Click += async b =>
                {
                    cancel.IsEnabled = false;
                    ApiResult canceled = await SupabaseApi.CancelFriendRequestAsync(shell.Username, profile.Username);
                    Toasts.Show(canceled.Message, canceled.Success);
                    await LoadAsync(false);
                };
                actions.Children.Add(cancel);
            }
            else if (relation != "self")
            {
                Border pill = Ui.Pill(relation == "friend" ? "Friend" : "Pending", relation == "friend" ? "Success" : "TextMute");
                pill.VerticalAlignment = VerticalAlignment.Center;
                actions.Children.Add(pill);
            }
            else
            {
                Border pill = Ui.Pill("You", "Accent");
                pill.VerticalAlignment = VerticalAlignment.Center;
                actions.Children.Add(pill);
            }

            grid.Children.Add(actions);
            row.Child = grid;
            return row;
        }
    }
}
