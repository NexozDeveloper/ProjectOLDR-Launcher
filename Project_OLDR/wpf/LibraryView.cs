using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public sealed class VersionCard : GlowSurface
    {
        private static readonly Dictionary<string, string> QualityPreferences = new Dictionary<string, string>();

        private readonly LibraryView owner;
        private readonly FxButton action;
        private readonly FxButton folder;
        private readonly FxButton uninstall;
        private readonly Border dotHost = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        private readonly TextBlock statusText;
        private readonly TextBlock players;
        private readonly TextBlock visits;
        private readonly Grid progressRow;
        private readonly FxProgress progress;
        private readonly TextBlock progressLabel;

        public GameVersion Version { get; private set; }
        public string Quality { get; private set; }
        public bool IsDownloading { get; private set; }
        public CancellationTokenSource CancelSource;

        public VersionCard(LibraryView owner, GameVersion version)
        {
            this.owner = owner;
            Version = version;
            Radius = 22;
            Padding = new Thickness(20);
            Margin = new Thickness(0, 0, 0, 14);
            LiftAmount = 2;
            GlowSize = 360;

            Color accent = Theme.Parse(version.ColorAccent, Theme.AccentColor);
            if (accent.R > 245 && accent.G > 245 && accent.B > 245) accent = Theme.AccentColor;

            string saved;
            Quality = !version.HasQuality ? "" : QualityPreferences.TryGetValue(version.Id, out saved) ? saved : UiSettings.Current.DefaultQuality;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid main = new Grid();
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border art = new Border
            {
                Width = 88,
                Height = 88,
                CornerRadius = new CornerRadius(22),
                VerticalAlignment = VerticalAlignment.Center,
                Background = new LinearGradientBrush(accent, Theme.ShiftHue(accent, 38), 45)
            };
            ImageSource artImage = Ui.DecodeImage(version.ImageData);
            if (artImage != null) art.Background = new ImageBrush(artImage) { Stretch = Stretch.UniformToFill };
            else art.Child = Icons.CreateColored("gamepad", 38, Brushes.White);
            main.Children.Add(art);

            StackPanel info = new StackPanel { Margin = new Thickness(20, 0, 20, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(info, 1);
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(Ui.Text(version.Name, 21, FontWeights.Bold, "Text", true));
            Border tag = Ui.Pill(version.DisplayTag, "Accent");
            tag.Margin = new Thickness(12, 2, 0, 0);
            titleRow.Children.Add(tag);
            info.Children.Add(titleRow);

            string notes = string.IsNullOrWhiteSpace(version.Notes) ? "No release notes." : version.Notes.Trim();
            TextBlock noteText = Ui.Text(notes, 13, FontWeights.Normal, "TextDim");
            noteText.TextWrapping = TextWrapping.Wrap;
            noteText.TextTrimming = TextTrimming.CharacterEllipsis;
            noteText.MaxHeight = 38;
            noteText.Margin = new Thickness(0, 6, 0, 10);
            info.Children.Add(noteText);

            StackPanel meta = new StackPanel { Orientation = Orientation.Horizontal };
            StackPanel statusRow = new StackPanel { Orientation = Orientation.Horizontal };
            statusText = Ui.Text("", 12, FontWeights.SemiBold, "TextDim");
            statusText.VerticalAlignment = VerticalAlignment.Center;
            statusRow.Children.Add(dotHost);
            statusRow.Children.Add(statusText);
            meta.Children.Add(statusRow);
            FrameworkElement playerIcon = Icons.Create("users", 15, "TextMute");
            playerIcon.Margin = new Thickness(20, 0, 7, 0);
            meta.Children.Add(playerIcon);
            players = Ui.Text("0 playing now", 12, FontWeights.Medium, "TextMute");
            players.VerticalAlignment = VerticalAlignment.Center;
            meta.Children.Add(players);
            FrameworkElement visitIcon = Icons.Create("eye", 15, "TextMute");
            visitIcon.Margin = new Thickness(20, 0, 7, 0);
            meta.Children.Add(visitIcon);
            visits = Ui.Text("0 visits", 12, FontWeights.Medium, "TextMute");
            visits.VerticalAlignment = VerticalAlignment.Center;
            meta.Children.Add(visits);
            info.Children.Add(meta);
            main.Children.Add(info);

            StackPanel controls = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(controls, 2);
            Segmented quality = new Segmented(
                new string[] { "ORIGINAL", "MAX", "ULTRA" },
                new string[] { "OriginalQuality", "MaxQuality", "UltraPerformance" },
                Quality,
                value =>
                {
                    Quality = value;
                    QualityPreferences[Version.Id] = value;
                },
                26, 10.5);
            quality.HorizontalAlignment = HorizontalAlignment.Right;
            quality.ToolTip = "Graphics quality";
            if (version.HasQuality) controls.Children.Add(quality);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            folder = new FxButton("", "folder", BtnKind.Secondary, 46, "TextDim", 19) { ToolTip = "Open game files", Margin = new Thickness(0, 0, 8, 0) };
            uninstall = new FxButton("", "trash", BtnKind.Secondary, 46, "Danger", 19) { ToolTip = "Remove from this device", Margin = new Thickness(0, 0, 8, 0) };
            action = new FxButton("DOWNLOAD", "download", BtnKind.Secondary, 46) { Width = 158 };
            folder.Click += b => owner.OpenFolder(this);
            uninstall.Click += b => owner.Uninstall(this);
            action.Click += b =>
            {
                if (IsDownloading) owner.CancelDownload(this);
                else if (VersionManager.IsInstalled(Version)) owner.Play(this);
                else owner.StartDownload(this);
            };
            buttons.Children.Add(folder);
            buttons.Children.Add(uninstall);
            buttons.Children.Add(action);
            controls.Children.Add(buttons);
            main.Children.Add(controls);
            root.Children.Add(main);

            progressRow = new Grid { Margin = new Thickness(0, 18, 0, 0), Visibility = Visibility.Collapsed };
            Grid.SetRow(progressRow, 1);
            progressRow.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            progressRow.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            progress = new FxProgress();
            progressLabel = Ui.Text("", 12, FontWeights.Medium, "TextDim");
            progressLabel.Margin = new Thickness(0, 8, 0, 0);
            Grid.SetRow(progressLabel, 1);
            progressRow.Children.Add(progress);
            progressRow.Children.Add(progressLabel);
            root.Children.Add(progressRow);

            Child = root;
            Refresh();
        }

        public void Refresh()
        {
            if (IsDownloading) return;
            bool installed = VersionManager.IsInstalled(Version);
            action.IsEnabled = true;
            action.SetKind(installed ? BtnKind.Primary : BtnKind.Secondary);
            action.SetText(installed ? "PLAY" : "DOWNLOAD");
            action.SetIcon(installed ? "play" : "download");
            statusText.Text = installed ? "Installed" : "Not installed";
            Ui.Tint(statusText, installed ? "Success" : "TextMute");
            dotHost.Child = Ui.Dot(installed ? "Success" : "TextMute", 8, false);
            Visibility toolVisibility = installed ? Visibility.Visible : Visibility.Collapsed;
            folder.Visibility = toolVisibility;
            uninstall.Visibility = toolVisibility;
        }

        public void SetPlayers(int count)
        {
            players.Text = count + " playing now";
        }

        public void SetVisits(long count)
        {
            visits.Text = count.ToString("N0", CultureInfo.InvariantCulture) + (count == 1 ? " visit" : " visits");
        }

        public void BeginDownload()
        {
            IsDownloading = true;
            CancelSource = new CancellationTokenSource();
            action.IsEnabled = true;
            action.SetKind(BtnKind.Danger);
            action.SetText("CANCEL");
            action.SetIcon("close");
            progressRow.Visibility = Visibility.Visible;
            Fx.Reveal(progressRow, 0, 8);
            SetProgress(0, "Preparing download...");
        }

        public void SetProgress(int percent, string text)
        {
            progress.SetValue(percent);
            progressLabel.Text = text;
        }

        public void SetCancelling()
        {
            action.SetText("CANCELLING");
            action.IsEnabled = false;
        }

        public void EndDownload()
        {
            IsDownloading = false;
            if (CancelSource != null)
            {
                CancelSource.Dispose();
                CancelSource = null;
            }
            progressRow.Visibility = Visibility.Collapsed;
            progress.Reset();
            Refresh();
        }
    }

    public sealed class LibraryView : View
    {
        private readonly ShellView shell;
        private readonly StackPanel list = new StackPanel();
        private readonly List<VersionCard> cards = new List<VersionCard>();
        private readonly TextBlock status;
        private readonly Field search;
        private readonly DispatcherTimer reloadTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        private string filter = "All";
        private string signature = "";
        private bool loaded;

        public LibraryView(ShellView shell)
        {
            this.shell = shell;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid toolbar = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            search = new Field("search", "Search versions", false, 44) { Width = 320 };
            search.Changed += ApplyFilter;
            toolbar.Children.Add(search);

            Segmented chips = new Segmented(new string[] { "All", "Installed" }, new string[] { "All", "Installed" }, "All", value =>
            {
                filter = value;
                ApplyFilter();
            }, 34, 12.5);
            chips.Margin = new Thickness(12, 0, 0, 0);
            chips.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(chips, 1);
            toolbar.Children.Add(chips);

            status = Ui.Text("Loading versions...", 12.5, FontWeights.Medium, "Warn");
            status.HorizontalAlignment = HorizontalAlignment.Right;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.Margin = new Thickness(0, 0, 14, 0);
            Grid.SetColumn(status, 2);
            toolbar.Children.Add(status);

            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 44, "TextDim", 18) { ToolTip = "Refresh versions" };
            refresh.Click += b => Reload();
            Grid.SetColumn(refresh, 3);
            toolbar.Children.Add(refresh);
            Children.Add(toolbar);

            ScrollViewer scroller = Ui.Scroller(list);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            Grid.SetRow(scroller, 1);
            Children.Add(scroller);

            reloadTimer.Tick += async (s, e) =>
            {
                if (!AnyDownloading()) await LoadVersionsAsync();
            };
        }

        public override void OnShown()
        {
            if (!loaded) Reload();
            reloadTimer.Start();
        }

        public override void OnHidden()
        {
            reloadTimer.Stop();
        }

        public void Stop()
        {
            reloadTimer.Stop();
        }

        public void Reload()
        {
            _ = LoadVersionsAsync();
        }

        private bool AnyDownloading()
        {
            foreach (VersionCard card in cards)
            {
                if (card.IsDownloading) return true;
            }
            return false;
        }

        private void SetStatus(string text, string key)
        {
            status.Text = text;
            Ui.Tint(status, key);
        }

        private async Task LoadVersionsAsync()
        {
            if (AnyDownloading()) return;
            if (cards.Count == 0) SetStatus("Loading versions...", "Warn");
            VersionFetchResult result;
            try
            {
                result = await SupabaseApi.GetVersionsAsync();
            }
            catch (Exception ex)
            {
                result = VersionFetchResult.Fail(ex.Message);
            }
            Render(result);
        }

        private static string Signature(List<GameVersion> versions)
        {
            StringBuilder builder = new StringBuilder();
            foreach (GameVersion v in versions)
            {
                builder.Append(v.Id).Append('|').Append(v.Name).Append('|').Append(v.VersionTag).Append('|')
                    .Append(v.DownloadUrl).Append('|').Append(v.Notes).Append('|').Append(v.ColorAccent).Append('|')
                    .Append(v.IsActive).Append('|').Append(v.SortOrder).Append(';');
            }
            return builder.ToString();
        }

        private void Render(VersionFetchResult result)
        {
            if (AnyDownloading()) return;
            loaded = true;

            if (!result.Success)
            {
                SetStatus(result.SetupNeeded ? "Run supabase_setup.sql in Supabase to enable versions." : result.Message, "Danger");
                if (cards.Count == 0)
                {
                    list.Children.Clear();
                    list.Children.Add(Ui.Empty("globe", "Could not load versions", "Check your connection and press refresh."));
                }
                return;
            }

            if (result.Versions.Count == 0)
            {
                signature = "";
                cards.Clear();
                list.Children.Clear();
                list.Children.Add(Ui.Empty("library", "No versions published yet", "Admins can add one with F2."));
                SetStatus("0 versions", "TextMute");
                return;
            }

            string next = Signature(result.Versions);
            if (next == signature)
            {
                ApplyFilter();
                return;
            }

            signature = next;
            list.Children.Clear();
            cards.Clear();
            int index = 0;
            foreach (GameVersion version in result.Versions)
            {
                VersionCard card = new VersionCard(this, version);
                cards.Add(card);
                list.Children.Add(card);
                Fx.Reveal(card, index * 70, 22);
                index++;
            }
            ApplyFilter();
            _ = RefreshCountsAsync();
        }

        private void ApplyFilter()
        {
            if (cards.Count == 0) return;
            string query = search.Value.Trim();
            int shown = 0;
            foreach (VersionCard card in cards)
            {
                bool match = query.Length == 0
                    || card.Version.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || card.Version.DisplayTag.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                if (match && filter == "Installed") match = VersionManager.IsInstalled(card.Version);
                card.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                if (match) shown++;
            }
            SetStatus(shown == cards.Count ? cards.Count + " version(s) available" : shown + " of " + cards.Count + " shown", shown == 0 ? "TextMute" : "Success");
        }

        public async Task RefreshCountsAsync()
        {
            try
            {
                Dictionary<string, int> counts = await SupabaseApi.GetGamePlayerCountsAsync();
                Dictionary<string, long> visits = await SupabaseApi.GetVersionVisitsAsync();
                foreach (VersionCard card in cards)
                {
                    int count;
                    card.SetPlayers(counts.TryGetValue(card.Version.Id, out count) ? count : 0);
                    long total;
                    if (visits.Count > 0) card.SetVisits(visits.TryGetValue(card.Version.Id, out total) ? total : 0);
                }
            }
            catch
            {
            }
        }

        private static string FormatRemaining(double seconds)
        {
            int total = (int)Math.Ceiling(Math.Max(0, seconds));
            if (total >= 3600) return (total / 3600) + "h " + ((total % 3600) / 60).ToString("00") + "m";
            if (total >= 60) return (total / 60) + "m " + (total % 60).ToString("00") + "s";
            return total + "s";
        }

        private static string QualityText(string quality)
        {
            if (quality == "MaxQuality") return "MAX QUALITY";
            if (quality == "UltraPerformance") return "ULTRA PERFORMANCE";
            return "ORIGINAL QUALITY";
        }

        public async void Play(VersionCard card)
        {
            GameVersion version = card.Version;
            try
            {
                Process process = VersionManager.Launch(version, card.Quality);
                if (process == null) throw new Exception("Could not start the game.");

                GameRun run = new GameRun
                {
                    Version = version,
                    Process = process,
                    Cancel = new CancellationTokenSource()
                };
                shell.AddRun(run);

                Task visit = SupabaseApi.RecordVisitAsync(shell.Username, shell.Password, version.Id);
                await SupabaseApi.JoinGameSessionAsync(shell.Username, shell.Password, version.Id);
                await visit;
                _ = TrackRunAsync(run);

                Toasts.Show(string.IsNullOrEmpty(card.Quality) ? "Starting " + version.Name + "." : "Starting " + version.Name + " in " + QualityText(card.Quality) + ".");
                await RefreshCountsAsync();
            }
            catch (Exception ex)
            {
                Toasts.Show(ex.Message, false);
            }
        }

        private async Task TrackRunAsync(GameRun run)
        {
            try
            {
                while (!run.Cancel.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(8000, run.Cancel.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    bool exited;
                    try
                    {
                        exited = run.Process == null || run.Process.HasExited;
                    }
                    catch
                    {
                        exited = true;
                    }
                    if (exited) break;

                    await SupabaseApi.JoinGameSessionAsync(shell.Username, shell.Password, run.Version.Id);
                }
            }
            finally
            {
                try
                {
                    await SupabaseApi.LeaveGameSessionAsync(shell.Username, shell.Password, run.Version.Id);
                }
                catch
                {
                }

                shell.RemoveRun(run);
                try
                {
                    run.Cancel.Dispose();
                }
                catch
                {
                }
                await RefreshCountsAsync();
            }
        }

        public void OpenFolder(VersionCard card)
        {
            try
            {
                string path = VersionManager.OpenVersionFolder(card.Version, card.Quality);
                Toasts.Show("Opened game files: " + path);
            }
            catch (Exception ex)
            {
                Toasts.Show(ex.Message, false);
            }
        }

        public async void StartDownload(VersionCard card)
        {
            GameVersion version = card.Version;
            card.BeginDownload();
            try
            {
                Stopwatch clock = Stopwatch.StartNew();
                IProgress<int> progress = new Progress<int>(percent =>
                {
                    if (percent >= 97)
                    {
                        card.SetProgress(percent, "Installing files...");
                        return;
                    }

                    string remaining = "calculating...";
                    double seconds = clock.Elapsed.TotalSeconds;
                    if (percent >= 2 && seconds >= 2)
                    {
                        double left = seconds / percent * (96 - percent);
                        remaining = FormatRemaining(left);
                    }
                    card.SetProgress(percent, "Downloading... " + percent + "%  -  Time remaining: " + remaining);
                });
                await VersionManager.InstallAsync(version, progress, card.CancelSource.Token);
                Toasts.Show(version.Name + " installed.");
            }
            catch (OperationCanceledException)
            {
                Toasts.Show("Download cancelled.", false);
            }
            catch (Exception ex)
            {
                Toasts.Show(ex.Message, false);
            }
            finally
            {
                card.EndDownload();
                ApplyFilter();
            }
        }

        public void CancelDownload(VersionCard card)
        {
            if (card.CancelSource != null && !card.CancelSource.IsCancellationRequested)
            {
                card.CancelSource.Cancel();
                card.SetCancelling();
            }
        }

        public void Uninstall(VersionCard card)
        {
            try
            {
                VersionManager.Uninstall(card.Version);
                card.Refresh();
                ApplyFilter();
                Toasts.Show(card.Version.Name + " removed from this device.");
            }
            catch (Exception ex)
            {
                Toasts.Show(ex.Message, false);
            }
        }
    }
}
