using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;

namespace ProjectOLDR.Wpf
{
    public sealed class FriendsView : View
    {
        private readonly ShellView shell;
        private readonly StackPanel friendsList = new StackPanel();
        private readonly StackPanel requestsList = new StackPanel();
        private readonly Border friendsCount = new Border();
        private readonly Border requestsCount = new Border();
        private readonly Field addField;
        private readonly TextBlock status;
        private readonly FxButton sendButton;
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        private bool refreshing;

        public FriendsView(ShellView shell)
        {
            this.shell = shell;
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            GlowSurface friendsCard = new GlowSurface { Radius = 24, Padding = new Thickness(22), Margin = new Thickness(0, 0, 18, 0) };
            Grid friendsGrid = new Grid();
            friendsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            friendsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            friendsGrid.Children.Add(SectionHeader("Friends", friendsCount, "users"));
            ScrollViewer friendsScroll = Ui.Scroller(friendsList);
            friendsScroll.Margin = new Thickness(0, 16, 0, 0);
            Grid.SetRow(friendsScroll, 1);
            friendsGrid.Children.Add(friendsScroll);
            friendsCard.Child = friendsGrid;
            Children.Add(friendsCard);

            Grid right = new Grid();
            Grid.SetColumn(right, 1);
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            GlowSurface addCard = new GlowSurface { Radius = 24, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18) };
            StackPanel addBody = new StackPanel();
            addBody.Children.Add(Ui.Header("Add a friend", "Send a request using their exact username."));
            addField = new Field("user", "Player username");
            addField.Margin = new Thickness(0, 16, 0, 12);
            addField.Submit += SendRequest;
            addBody.Children.Add(addField);
            sendButton = new FxButton("Send request", "plus", BtnKind.Primary, 44);
            sendButton.Click += b => SendRequest();
            addBody.Children.Add(sendButton);
            status = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            status.Margin = new Thickness(0, 12, 0, 0);
            status.TextWrapping = TextWrapping.Wrap;
            addBody.Children.Add(status);
            addCard.Child = addBody;
            right.Children.Add(addCard);

            GlowSurface requestsCard = new GlowSurface { Radius = 24, Padding = new Thickness(22) };
            Grid.SetRow(requestsCard, 1);
            Grid requestsGrid = new Grid();
            requestsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            requestsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            requestsGrid.Children.Add(SectionHeader("Requests", requestsCount, "bolt"));
            ScrollViewer requestsScroll = Ui.Scroller(requestsList);
            requestsScroll.Margin = new Thickness(0, 16, 0, 0);
            Grid.SetRow(requestsScroll, 1);
            requestsGrid.Children.Add(requestsScroll);
            requestsCard.Child = requestsGrid;
            right.Children.Add(requestsCard);
            Children.Add(right);

            timer.Tick += async (s, e) => await RefreshAsync();
        }

        private static FrameworkElement SectionHeader(string title, Border countHost, string icon)
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            FrameworkElement glyph = Icons.Create(icon, 20, "Accent");
            glyph.Margin = new Thickness(0, 0, 12, 0);
            left.Children.Add(glyph);
            left.Children.Add(Ui.Text(title, 18, FontWeights.Bold, "Text", true));
            grid.Children.Add(left);
            countHost.HorizontalAlignment = HorizontalAlignment.Right;
            countHost.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(countHost, 1);
            grid.Children.Add(countHost);
            return grid;
        }

        public override void OnShown()
        {
            _ = RefreshAsync();
            timer.Start();
        }

        public override void OnHidden()
        {
            timer.Stop();
        }

        private void SetStatus(string text, string key)
        {
            status.Text = text;
            Ui.Tint(status, key);
        }

        private async Task RefreshAsync()
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                await shell.PresenceTickAsync();
                await SupabaseApi.RefreshOwnersAsync();
                ApiResult result = await SupabaseApi.GetFriendsDataAsync(shell.Username);
                if (!result.Success)
                {
                    SetStatus("Could not load friends: " + result.Message, "Danger");
                    return;
                }

                List<string> friendNames = new List<string>();
                List<string> requestNames = new List<string>();
                List<string> sentNames = new List<string>();
                JArray rows = JArray.Parse(result.Data ?? "[]");
                foreach (JObject row in rows.OfType<JObject>())
                {
                    string sender = (string)row["sender"] ?? "";
                    string receiver = (string)row["receiver"] ?? "";
                    string state = (string)row["status"] ?? "";

                    if (state == "accepted")
                    {
                        string name = sender.Equals(shell.Username, StringComparison.OrdinalIgnoreCase) ? receiver : sender;
                        if (name.Length > 0 && !friendNames.Contains(name)) friendNames.Add(name);
                    }
                    else if (state == "pending" && receiver.Equals(shell.Username, StringComparison.OrdinalIgnoreCase))
                    {
                        if (sender.Length > 0 && !requestNames.Contains(sender)) requestNames.Add(sender);
                    }
                    else if (state == "pending" && sender.Equals(shell.Username, StringComparison.OrdinalIgnoreCase))
                    {
                        if (receiver.Length > 0 && !sentNames.Contains(receiver)) sentNames.Add(receiver);
                    }
                }

                Dictionary<string, LauncherProfile> profiles = await ProfileStore.GetProfilesAsync(friendNames.Concat(requestNames).Concat(sentNames));
                HashSet<string> online = await SupabaseApi.GetOnlineUsernamesAsync();
                playing = await LoadPlayingAsync();

                RenderFriends(friendNames, profiles, online);
                RenderRequests(requestNames, sentNames, profiles);

                int onlineCount = friendNames.Count(n => online.Contains(n));
                SetCount(friendsCount, friendNames.Count + " total  -  " + onlineCount + " online", "Accent");
                SetCount(requestsCount, requestNames.Count + " pending" + (sentNames.Count > 0 ? "  -  " + sentNames.Count + " sent" : ""), requestNames.Count > 0 ? "Warn" : "TextMute");
            }
            catch (Exception ex)
            {
                SetStatus("Could not refresh friends: " + ex.Message, "Danger");
            }
            finally
            {
                refreshing = false;
            }
        }

        private Dictionary<string, string> playing = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> versionNames;
        private DateTime versionNamesAt = DateTime.MinValue;

        private async Task<Dictionary<string, string>> LoadPlayingAsync()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> sessions = await SupabaseApi.GetFriendActivityAsync();
            if (sessions.Count == 0) return result;

            if (versionNames == null || (DateTime.UtcNow - versionNamesAt).TotalMinutes > 2)
            {
                VersionFetchResult versions = await SupabaseApi.GetVersionsAsync();
                if (versions.Success)
                {
                    Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (GameVersion version in versions.Versions) names[version.Id] = version.Name;
                    versionNames = names;
                    versionNamesAt = DateTime.UtcNow;
                }
            }

            foreach (KeyValuePair<string, string> pair in sessions)
            {
                string game;
                result[pair.Key] = versionNames != null && versionNames.TryGetValue(pair.Value, out game) ? game : "a game";
            }
            return result;
        }

        private static void SetCount(Border host, string text, string key)
        {
            Border pill = Ui.Pill(text, key);
            host.Child = pill;
        }

        private static LauncherProfile Lookup(Dictionary<string, LauncherProfile> profiles, string name)
        {
            LauncherProfile profile;
            if (profiles != null && profiles.TryGetValue(name, out profile) && profile != null) return profile;
            return new LauncherProfile { Username = name };
        }

        private void RenderFriends(List<string> names, Dictionary<string, LauncherProfile> profiles, HashSet<string> online)
        {
            friendsList.Children.Clear();
            if (names.Count == 0)
            {
                friendsList.Children.Add(Ui.Empty("users", "No friends yet", "Send a request to start building your circle."));
                return;
            }

            List<string> ordered = names.OrderByDescending(n => online.Contains(n)).ThenBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                string name = ordered[i];
                GlowSurface row = BuildRow(name, Lookup(profiles, name), online.Contains(name), true);
                friendsList.Children.Add(row);
                Fx.Reveal(row, Math.Min(i, 8) * 40, 12);
            }
        }

        private void RenderRequests(List<string> names, List<string> sentNames, Dictionary<string, LauncherProfile> profiles)
        {
            requestsList.Children.Clear();
            if (names.Count == 0 && sentNames.Count == 0)
            {
                requestsList.Children.Add(Ui.Empty("check", "All caught up", "No pending requests right now."));
                return;
            }

            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                GlowSurface row = BuildRow(name, Lookup(profiles, name), false, false);
                requestsList.Children.Add(row);
                Fx.Reveal(row, Math.Min(i, 8) * 40, 12);
            }

            if (sentNames.Count > 0)
            {
                TextBlock caption = Ui.Caption("SENT REQUESTS");
                caption.Margin = new Thickness(2, names.Count > 0 ? 8 : 0, 0, 8);
                requestsList.Children.Add(caption);

                for (int i = 0; i < sentNames.Count; i++)
                {
                    string name = sentNames[i];
                    GlowSurface row = BuildRow(name, Lookup(profiles, name), false, false, true);
                    requestsList.Children.Add(row);
                    Fx.Reveal(row, Math.Min(i, 8) * 40, 12);
                }
            }
        }

        private GlowSurface BuildRow(string name, LauncherProfile profile, bool online, bool isFriend, bool sent = false)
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
            if (isFriend)
            {
                Ellipse dot = new Ellipse { Width = 14, Height = 14, StrokeThickness = 2.5, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, -2, -2) };
                dot.SetResourceReference(Shape.FillProperty, online ? "Success" : "TextMute");
                dot.SetResourceReference(Shape.StrokeProperty, "SurfaceHi");
                avatarHost.Children.Add(dot);
            }
            grid.Children.Add(avatarHost);

            StackPanel names = new StackPanel { Margin = new Thickness(14, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(names, 1);
            names.Children.Add(Ui.NameRow(profile.DisplayLabel, name, 14.5, FontWeights.SemiBold));
            string sub = isFriend ? (online ? (playing.ContainsKey(name) ? "Online  -  Playing " + playing[name] : "Online now") : "Offline") : sent ? "Waiting for a response" : "@" + name;
            names.Children.Add(Ui.Text(sub, 12, FontWeights.Medium, isFriend && online ? "Success" : "TextMute"));
            grid.Children.Add(names);

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(actions, 2);
            FxButton view = new FxButton("", "user", BtnKind.Ghost, 36, "TextMute", 16) { ToolTip = "View profile", Margin = new Thickness(0, 0, 4, 0) };
            view.Click += b => shell.Window.ShowProfile(shell.Username, profile, online, isFriend ? "friend" : sent ? "sent" : "pending");
            actions.Children.Add(view);
            if (isFriend)
            {
                FxButton copy = new FxButton("", "copy", BtnKind.Ghost, 36, "TextMute", 16) { ToolTip = "Copy username" };
                copy.Click += b =>
                {
                    try
                    {
                        Clipboard.SetText(name);
                        Toasts.Show("Copied " + name + ".");
                    }
                    catch
                    {
                        Toasts.Show("Could not access the clipboard.", false);
                    }
                };
                actions.Children.Add(copy);

                FxButton removeFriend = new FxButton("", "trash", BtnKind.Ghost, 36, "Danger", 16) { ToolTip = "Remove friend", Margin = new Thickness(4, 0, 0, 0) };
                bool armed = false;
                DispatcherTimer reset = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                reset.Tick += (s, e) =>
                {
                    reset.Stop();
                    armed = false;
                };
                removeFriend.Click += async b =>
                {
                    if (!armed)
                    {
                        armed = true;
                        reset.Start();
                        Toasts.Show("Click the trash icon again to remove " + profile.DisplayLabel + ".");
                        return;
                    }
                    reset.Stop();
                    armed = false;
                    ApiResult removed = await SupabaseApi.RemoveFriendAsync(shell.Username, name);
                    Toasts.Show(removed.Message, removed.Success);
                    await RefreshAsync();
                };
                actions.Children.Add(removeFriend);
            }
            else if (sent)
            {
                FxButton cancel = new FxButton("Cancel", "close", BtnKind.Ghost, 36, "Danger", 15) { ToolTip = "Cancel request" };
                cancel.Click += async b =>
                {
                    cancel.IsEnabled = false;
                    ApiResult canceled = await SupabaseApi.CancelFriendRequestAsync(shell.Username, name);
                    Toasts.Show(canceled.Message, canceled.Success);
                    await RefreshAsync();
                };
                actions.Children.Add(cancel);
            }
            else
            {
                FxButton accept = new FxButton("", "check", BtnKind.Ghost, 36, "Success", 18) { ToolTip = "Accept request", Margin = new Thickness(0, 0, 4, 0) };
                FxButton decline = new FxButton("", "close", BtnKind.Ghost, 36, "Danger", 18) { ToolTip = "Decline request" };
                accept.Click += async b => await AnswerAsync(name, true);
                decline.Click += async b => await AnswerAsync(name, false);
                actions.Children.Add(accept);
                actions.Children.Add(decline);
            }
            grid.Children.Add(actions);
            row.Child = grid;
            return row;
        }

        private async Task AnswerAsync(string sender, bool accept)
        {
            SetStatus(accept ? "Accepting request..." : "Declining request...", "TextMute");
            ApiResult result = accept
                ? await SupabaseApi.AcceptFriendAsync(shell.Username, sender)
                : await SupabaseApi.DeclineFriendAsync(shell.Username, sender);

            if (result.Success)
            {
                SetStatus("", "TextMute");
                Toasts.Show(accept ? "You are now friends with " + sender + "." : "Request from " + sender + " declined.");
            }
            else
            {
                SetStatus(result.Message, "Danger");
                Toasts.Show(result.Message, false);
            }
            await RefreshAsync();
        }

        private async void SendRequest()
        {
            string target = addField.Value.Trim();
            if (target.Length == 0)
            {
                SetStatus("Enter a player username.", "Warn");
                return;
            }

            if (target.Equals(shell.Username, StringComparison.OrdinalIgnoreCase))
            {
                SetStatus("You cannot add yourself as a friend.", "Warn");
                return;
            }

            sendButton.IsEnabled = false;
            SetStatus("Sending request...", "TextMute");
            ApiResult result = await SupabaseApi.AddFriendAsync(shell.Username, target);
            sendButton.IsEnabled = true;

            if (result.Success)
            {
                addField.Value = "";
                SetStatus("Request sent to " + target + ".", "Success");
                await RefreshAsync();
            }
            else
            {
                SetStatus(result.Message, "Danger");
            }
        }
    }
}
