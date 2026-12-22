using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    public sealed class SettingsView : View
    {
        private readonly ShellView shell;
        private readonly AvatarView avatarPreview;
        private readonly Field nameField;
        private readonly Field bioField;
        private readonly TextBlock profileStatus;
        private readonly FxButton saveButton;
        private Segmented baseSelector;
        private WrapPanel presetPanel;
        private WrapPanel swatchPanel;
        private StackPanel customThemeList;
        private readonly List<Swatch> swatches = new List<Swatch>();
        private readonly Field customField;
        private readonly TextBlock updateStatus;
        private string pendingAvatar = "";
        private bool avatarChanged;

        public SettingsView(ShellView shell)
        {
            this.shell = shell;
            UiSettings settings = UiSettings.Current;

            StackPanel page = new StackPanel { MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 8, 24) };

            StackPanel profileBody = new StackPanel();
            profileBody.Children.Add(Ui.Header("Profile", "How other players see you across the launcher."));
            Grid top = new Grid { Margin = new Thickness(0, 20, 0, 0) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avatarPreview = new AvatarView(88);
            avatarPreview.SetProfile(shell.Profile);
            top.Children.Add(avatarPreview);
            StackPanel photoButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
            Grid.SetColumn(photoButtons, 1);
            FxButton change = new FxButton("Change photo", "image", BtnKind.Secondary, 42);
            FxButton remove = new FxButton("Remove", "trash", BtnKind.Ghost, 42, "TextDim") { Margin = new Thickness(10, 0, 0, 0) };
            change.Click += b => PickPhoto();
            remove.Click += b =>
            {
                pendingAvatar = "";
                avatarChanged = true;
                avatarPreview.SetData("", Initial());
                SetProfileStatus("Photo removed. Save to apply.", "TextMute");
            };
            photoButtons.Children.Add(change);
            photoButtons.Children.Add(remove);
            top.Children.Add(photoButtons);
            profileBody.Children.Add(top);

            profileBody.Children.Add(Label("DISPLAY NAME", 20));
            nameField = new Field("user", "Display name");
            nameField.Limit(20);
            nameField.Value = shell.Profile.DisplayName ?? "";
            nameField.Margin = new Thickness(0, 8, 0, 0);
            profileBody.Children.Add(nameField);

            profileBody.Children.Add(Label("BIO", 16));
            bioField = new Field(null, "Tell people about yourself", false, 96, true);
            bioField.Limit(200);
            bioField.Value = shell.Profile.Bio ?? "";
            bioField.Margin = new Thickness(0, 8, 0, 0);
            profileBody.Children.Add(bioField);

            StackPanel saveRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
            saveButton = new FxButton("Save changes", "check", BtnKind.Primary, 44);
            saveButton.Click += b => SaveProfile();
            profileStatus = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            profileStatus.Margin = new Thickness(16, 0, 0, 0);
            profileStatus.VerticalAlignment = VerticalAlignment.Center;
            saveRow.Children.Add(saveButton);
            saveRow.Children.Add(profileStatus);
            profileBody.Children.Add(saveRow);
            page.Children.Add(Section(profileBody));

            StackPanel appearance = new StackPanel();
            appearance.Children.Add(Ui.Header("Appearance", "Pick a base and an accent color. Changes apply instantly."));
            appearance.Children.Add(Label("THEME PRESETS", 16));
            presetPanel = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            RebuildPresets();
            appearance.Children.Add(presetPanel);

            appearance.Children.Add(Label("BASE THEME", 12));
            string[] baseLabels = Theme.BaseThemes.Select(t => t[0]).ToArray();
            string[] baseValues = Theme.BaseThemes.Select(t => t[1]).ToArray();
            baseSelector = new Segmented(baseLabels, baseValues, settings.BaseTheme, value =>
            {
                UiSettings.Current.BaseTheme = value;
                ApplyTheme();
            }, 34, 12.5);
            baseSelector.Margin = new Thickness(0, 10, 0, 0);
            appearance.Children.Add(baseSelector);

            appearance.Children.Add(Label("MY THEMES", 22));
            TextBlock themesHint = Ui.Text("Build your own theme with a color picker. Themes are saved as .json files you can share with friends.", 12.5, FontWeights.Normal, "TextMute");
            themesHint.TextWrapping = TextWrapping.Wrap;
            themesHint.Margin = new Thickness(0, 6, 0, 0);
            appearance.Children.Add(themesHint);

            WrapPanel themeActions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            FxButton createTheme = new FxButton("Create theme", "plus", BtnKind.Primary, 42, null, 16) { Margin = new Thickness(0, 0, 10, 10) };
            createTheme.Click += b => OpenThemeStudio(null);
            FxButton importTheme = new FxButton("Import theme", "download", BtnKind.Secondary, 42, null, 16) { Margin = new Thickness(0, 0, 10, 10) };
            importTheme.Click += b => ImportTheme();
            FxButton openThemes = new FxButton("Open themes folder", "folder", BtnKind.Secondary, 42, null, 16) { Margin = new Thickness(0, 0, 10, 10) };
            openThemes.Click += b => OpenThemesFolder();
            themeActions.Children.Add(createTheme);
            themeActions.Children.Add(importTheme);
            themeActions.Children.Add(openThemes);
            appearance.Children.Add(themeActions);

            customThemeList = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            appearance.Children.Add(customThemeList);
            RebuildCustomThemes();

            appearance.Children.Add(Label("ACCENT COLOR", 22));
            swatchPanel = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            RebuildSwatches();
            appearance.Children.Add(swatchPanel);

            StackPanel customRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            customField = new Field("palette", "#RRGGBB", false, 44) { Width = 200 };
            customField.Submit += ApplyCustom;
            FxButton apply = new FxButton("Apply", null, BtnKind.Secondary, 44) { Margin = new Thickness(10, 0, 0, 0) };
            apply.Click += b => ApplyCustom();
            customRow.Children.Add(customField);
            customRow.Children.Add(apply);
            appearance.Children.Add(customRow);
            MarkSwatches(false);
            page.Children.Add(Section(appearance));

            StackPanel motion = new StackPanel();
            motion.Children.Add(Ui.Header("Motion and effects", "Tune animations to your taste or your hardware."));
            motion.Children.Add(Row("Animations", "Transitions, hover motion and reveal effects.", Toggle(settings.Animations, v =>
            {
                UiSettings.Current.Animations = v;
                SaveAndRefresh();
            })));
            motion.Children.Add(Row("Cursor glow", "Cards and buttons light up around your cursor.", Toggle(settings.CursorGlow, v =>
            {
                UiSettings.Current.CursorGlow = v;
                SaveAndRefresh();
            })));
            motion.Children.Add(Row("Animated background", "Soft moving light that follows your cursor.", Toggle(settings.Aurora, v =>
            {
                UiSettings.Current.Aurora = v;
                SaveAndRefresh();
            })));
            page.Children.Add(Section(motion));

            StackPanel christmas = new StackPanel();
            christmas.Children.Add(Ui.Header("Christmas", "Festive effects for the holidays. Turn off anything you do not like."));
            christmas.Children.Add(Row("Christmas mode", "Master switch for every festive effect below.", Toggle(settings.ChristmasMode, v =>
            {
                UiSettings.Current.ChristmasMode = v;
                FestiveSave();
            })));
            christmas.Children.Add(Row("Snowfall", "Snowflakes drift across the launcher and move away from your cursor.", Toggle(settings.Snow, v =>
            {
                UiSettings.Current.Snow = v;
                FestiveSave();
            })));
            Segmented snowAmount = new Segmented(
                new string[] { "Light", "Normal", "Blizzard" },
                new string[] { "Light", "Normal", "Blizzard" },
                string.IsNullOrEmpty(settings.SnowAmount) ? "Normal" : settings.SnowAmount,
                value =>
                {
                    UiSettings.Current.SnowAmount = value;
                    FestiveSave();
                },
                34, 12.5);
            christmas.Children.Add(Row("Snow amount", "How much snow falls.", snowAmount));
            christmas.Children.Add(Row("Santa hat", "A Santa hat on the Project OLDR logo.", Toggle(settings.SantaHat, v =>
            {
                UiSettings.Current.SantaHat = v;
                FestiveSave();
            })));
            christmas.Children.Add(Row("Christmas lights", "A twinkling garland along the top of the window.", Toggle(settings.ChristmasLights, v =>
            {
                UiSettings.Current.ChristmasLights = v;
                FestiveSave();
            })));
            christmas.Children.Add(Row("Click sparkles", "Little stars pop where you click.", Toggle(settings.FestiveSparkles, v =>
            {
                UiSettings.Current.FestiveSparkles = v;
                FestiveSave();
            })));
            StackPanel festiveThemes = new StackPanel { Orientation = Orientation.Horizontal };
            FxButton christmasTheme = new FxButton("Christmas", "gift", BtnKind.Secondary, 42);
            christmasTheme.Click += b => ApplyPreset("Forest", "#EF4444");
            FxButton frostTheme = new FxButton("Frost", "snow", BtnKind.Secondary, 42) { Margin = new Thickness(8, 0, 0, 0) };
            frostTheme.Click += b => ApplyPreset("Midnight", "#7DD3FC");
            festiveThemes.Children.Add(christmasTheme);
            festiveThemes.Children.Add(frostTheme);
            christmas.Children.Add(Row("Festive themes", "Apply a ready made holiday look in one click.", festiveThemes));
            page.Children.Add(Section(christmas));

            StackPanel privacy = new StackPanel();
            privacy.Children.Add(Ui.Header("Privacy", "Choose what other players and Discord can see."));
            privacy.Children.Add(Row("Appear offline", "Friends and the Searcher see you as offline while this is on.", Toggle(settings.AppearOffline, v =>
            {
                UiSettings.Current.AppearOffline = v;
                SaveAndRefresh();
                _ = shell.ApplyVisibilityAsync();
            })));
            privacy.Children.Add(Row("Discord Rich Presence", "Show what you are doing in the launcher on your Discord profile.", Toggle(settings.DiscordPresence, v =>
            {
                UiSettings.Current.DiscordPresence = v;
                SaveAndRefresh();
                if (v)
                {
                    DiscordPresence.Start();
                    shell.UpdateDiscord();
                }
                else
                {
                    DiscordPresence.Stop();
                }
            })));
            page.Children.Add(Section(privacy));

            StackPanel launcher = new StackPanel();
            launcher.Children.Add(Ui.Header("Launcher", "Defaults and local data."));
            Segmented quality = new Segmented(
                new string[] { "Original", "Max", "Ultra" },
                new string[] { "OriginalQuality", "MaxQuality", "UltraPerformance" },
                settings.DefaultQuality,
                value =>
                {
                    UiSettings.Current.DefaultQuality = value;
                    UiSettings.Current.Save();
                },
                34, 12.5);
            launcher.Children.Add(Row("Default quality", "Used for versions you have not configured yet.", quality));
            FxButton openFolder = new FxButton("Open folder", "folder", BtnKind.Secondary, 42);
            openFolder.Click += b => OpenDataFolder();
            launcher.Children.Add(Row("Game data", "Where versions are installed on this device.", openFolder));
            FxButton forget = new FxButton("Forget login", "lock", BtnKind.Secondary, 42);
            forget.Click += b =>
            {
                CredentialStore.Clear();
                Toasts.Show("Saved login removed from this device.");
            };
            launcher.Children.Add(Row("Saved login", "Remove the credentials stored on this device.", forget));
            page.Children.Add(Section(launcher));

            StackPanel about = new StackPanel();
            about.Children.Add(Ui.Header("About and updates", "Project OLDR Launcher " + Updater.GetCurrentVersionString()));
            FxButton check = new FxButton("Check for updates", "refresh", BtnKind.Secondary, 42);
            updateStatus = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            updateStatus.Margin = new Thickness(0, 12, 0, 0);
            check.Click += async b => await CheckUpdateAsync(check);
            about.Children.Add(Row("Updates", "Download the newest launcher release.", check));
            about.Children.Add(updateStatus);
            page.Children.Add(Section(about));

            StackPanel account = new StackPanel();
            account.Children.Add(Ui.Header("Account", "Signed in as @" + shell.Username));
            FxButton signOut = new FxButton("Sign out", "logout", BtnKind.Danger, 42);
            signOut.Click += b => shell.Window.SignOut();
            account.Children.Add(Row("Session", "Leave the library and return to the login screen.", signOut));
            FxButton resetPassword = new FxButton("Reset Password", "lock", BtnKind.Secondary, 42);
            resetPassword.Click += b => shell.Window.ShowPasswordReset(shell.Username);
            account.Children.Add(Row("Password", "Change your password. You will be signed out afterwards.", resetPassword));
            TextBlock credentialsNote = Ui.Text("Do not share your credentials.dat. Your saved username and password are stored inside it, so if it leaks, your account can be compromised.", 12, FontWeights.Normal, "TextMute");
            credentialsNote.TextWrapping = TextWrapping.Wrap;
            credentialsNote.Margin = new Thickness(0, 12, 0, 0);
            account.Children.Add(credentialsNote);
            page.Children.Add(Section(account));

            ScrollViewer scroller = Ui.Scroller(page);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            Children.Add(scroller);

            shell.ProfileChanged += () =>
            {
                if (!avatarChanged) avatarPreview.SetProfile(shell.Profile);
            };
        }

        private static void FestiveSave()
        {
            UiSettings.Current.Save();
            Festive.Refresh();
        }

        private static GlowSurface Section(UIElement content)
        {
            return new GlowSurface { Radius = 22, Padding = new Thickness(26), Margin = new Thickness(0, 0, 0, 16), GlowSize = 420, Child = content };
        }

        private static TextBlock Label(string text, double top)
        {
            TextBlock label = Ui.Text(text, 11, FontWeights.SemiBold, "TextMute");
            label.Margin = new Thickness(0, top, 0, 0);
            return label;
        }

        private static Grid Row(string title, string description, FrameworkElement control)
        {
            Grid grid = new Grid { Margin = new Thickness(0, 20, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 20, 0) };
            text.Children.Add(Ui.Text(title, 14, FontWeights.SemiBold, "Text"));
            TextBlock desc = Ui.Text(description, 12.5, FontWeights.Normal, "TextMute");
            desc.Margin = new Thickness(0, 2, 0, 0);
            desc.TextWrapping = TextWrapping.Wrap;
            text.Children.Add(desc);
            grid.Children.Add(text);
            control.VerticalAlignment = VerticalAlignment.Center;
            control.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(control, 1);
            grid.Children.Add(control);
            return grid;
        }

        private static FxSwitch Toggle(bool initial, Action<bool> changed)
        {
            FxSwitch toggle = new FxSwitch(initial);
            toggle.Toggled += changed;
            return toggle;
        }

        private string Initial()
        {
            string name = shell.Profile.DisplayLabel;
            return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
        }

        private void SetProfileStatus(string text, string key)
        {
            profileStatus.Text = text;
            Ui.Tint(profileStatus, key);
        }

        private void RebuildPresets()
        {
            presetPanel.Children.Clear();
            foreach (string[] preset in Theme.Presets)
            {
                string[] chosen = preset;
                FxButton presetButton = new FxButton(preset[0], null, BtnKind.Secondary, 38) { Margin = new Thickness(0, 0, 10, 10) };
                presetButton.Click += b => ApplyPreset(chosen[1], chosen[2]);
                presetPanel.Children.Add(presetButton);
            }

            foreach (CustomTheme theme in ThemeStore.LoadAll())
            {
                CustomTheme chosenTheme = theme;
                FxButton themeButton = new FxButton(theme.Name, "palette", BtnKind.Secondary, 38, null, 15) { Margin = new Thickness(0, 0, 10, 10), ToolTip = "Custom theme" };
                themeButton.Click += b => ApplyCustomTheme(chosenTheme);
                presetPanel.Children.Add(themeButton);
            }
        }

        private void RebuildSwatches()
        {
            swatchPanel.Children.Clear();
            swatches.Clear();
            foreach (string[] preset in Theme.AccentPresets)
            {
                Swatch swatch = new Swatch(preset[1], preset[0]) { Margin = new Thickness(0, 0, 12, 8) };
                swatch.Picked += s => SetAccent(s.Hex);
                swatches.Add(swatch);
                swatchPanel.Children.Add(swatch);
            }

            foreach (CustomTheme theme in ThemeStore.LoadAll())
            {
                Swatch swatch = new Swatch(theme.Accent, theme.Name) { Margin = new Thickness(0, 0, 12, 8) };
                swatch.Picked += s => SetAccent(s.Hex);
                swatches.Add(swatch);
                swatchPanel.Children.Add(swatch);
            }
            MarkSwatches(false);
        }

        private void RebuildCustomThemes()
        {
            customThemeList.Children.Clear();
            List<CustomTheme> themes = ThemeStore.LoadAll();
            if (themes.Count == 0)
            {
                TextBlock empty = Ui.Text("No custom themes yet. Create one, or import a .json file from a friend.", 12.5, FontWeights.Normal, "TextMute");
                empty.TextWrapping = TextWrapping.Wrap;
                empty.Margin = new Thickness(2, 6, 0, 4);
                customThemeList.Children.Add(empty);
                return;
            }

            foreach (CustomTheme theme in themes)
            {
                CustomTheme item = theme;
                Dictionary<string, Color> palette = item.BuildPalette();
                Color accent = Theme.Parse(item.Accent, Colors.Gray);

                GlowSurface row = new GlowSurface { Radius = 16, FillKey = "SurfaceHi", Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(0, 0, 0, 10) };
                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                foreach (Color dotColor in new[] { palette["Bg"], palette["Surface"], accent })
                {
                    System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 22, Height = 22, Margin = new Thickness(0, 0, -6, 0), Fill = new SolidColorBrush(dotColor), StrokeThickness = 2 };
                    dot.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "SurfaceHi");
                    dots.Children.Add(dot);
                }
                grid.Children.Add(dots);

                StackPanel names = new StackPanel { Margin = new Thickness(22, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(names, 1);
                names.Children.Add(Ui.Text(item.Name, 14.5, FontWeights.SemiBold, "Text"));
                string modeText = item.Mode == "one" ? "One color" : item.Mode == "advanced" ? "Advanced" : "Two colors";
                names.Children.Add(Ui.Text(modeText, 12, FontWeights.Medium, "TextMute"));
                grid.Children.Add(names);

                StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(actions, 2);

                FxButton use = new FxButton("Apply", null, BtnKind.Secondary, 36) { Margin = new Thickness(0, 0, 6, 0) };
                use.Click += b => ApplyCustomTheme(item);
                FxButton edit = new FxButton("Edit", null, BtnKind.Secondary, 36) { Margin = new Thickness(0, 0, 6, 0) };
                edit.Click += b => OpenThemeStudio(item);
                FxButton share = new FxButton("", "folder", BtnKind.Ghost, 36, "TextMute", 16) { ToolTip = "Show the .json file to share it", Margin = new Thickness(0, 0, 4, 0) };
                share.Click += b => RevealTheme(item);
                bool armed = false;
                DispatcherTimer reset = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                reset.Tick += (s, e) =>
                {
                    reset.Stop();
                    armed = false;
                };
                FxButton delete = new FxButton("", "trash", BtnKind.Ghost, 36, "Danger", 16) { ToolTip = "Delete theme" };
                delete.Click += b =>
                {
                    if (!armed)
                    {
                        armed = true;
                        reset.Start();
                        Toasts.Show("Click the trash icon again to delete " + item.Name + ".");
                        return;
                    }
                    reset.Stop();
                    ThemeStore.Delete(item.Name);
                    if (string.Equals(UiSettings.Current.BaseTheme, ThemeStore.Prefix + item.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        UiSettings.Current.BaseTheme = "Dark";
                        baseSelector.Select("Dark", true);
                        ApplyTheme();
                    }
                    RefreshThemeLists();
                };

                actions.Children.Add(use);
                actions.Children.Add(edit);
                actions.Children.Add(share);
                actions.Children.Add(delete);
                grid.Children.Add(actions);

                row.Child = grid;
                customThemeList.Children.Add(row);
            }
        }

        private void RefreshThemeLists()
        {
            RebuildCustomThemes();
            RebuildPresets();
            RebuildSwatches();
        }

        private void OpenThemeStudio(CustomTheme existing)
        {
            shell.Window.ShowThemeStudio(existing,
                theme => RefreshThemeLists(),
                theme =>
                {
                    ApplyCustomTheme(theme);
                    RefreshThemeLists();
                    Toasts.Show("Theme '" + theme.Name + "' applied.");
                });
        }

        private void ApplyCustomTheme(CustomTheme theme)
        {
            UiSettings.Current.BaseTheme = ThemeStore.Prefix + theme.Name;
            UiSettings.Current.Accent = theme.Accent;
            baseSelector.Select("", true);
            MarkSwatches(true);
            ApplyTheme();
        }

        private void ImportTheme()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Import a theme",
                Filter = "Project OLDR theme|*.json|All files|*.*"
            };
            if (dialog.ShowDialog() != true) return;

            string error;
            CustomTheme imported = ThemeStore.Import(dialog.FileName, out error);
            if (imported == null)
            {
                Toasts.Show(error, false);
                return;
            }

            RefreshThemeLists();
            Toasts.Show("Theme '" + imported.Name + "' imported.");
        }

        private void OpenThemesFolder()
        {
            try
            {
                Directory.CreateDirectory(ThemeStore.Folder);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + ThemeStore.Folder + "\"") { UseShellExecute = true });
            }
            catch
            {
            }
        }

        private void RevealTheme(CustomTheme theme)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + ThemeStore.FilePath(theme.Name) + "\"") { UseShellExecute = true });
            }
            catch
            {
            }
        }

        private void ApplyPreset(string baseName, string accent)
        {
            UiSettings.Current.BaseTheme = baseName;
            UiSettings.Current.Accent = accent;
            baseSelector.Select(baseName, true);
            MarkSwatches(true);
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            UiSettings.Current.Save();
            Theme.Apply(UiSettings.Current, true);
            shell.Window.Aurora.Refresh();
        }

        private void SaveAndRefresh()
        {
            UiSettings.Current.Save();
            shell.Window.Aurora.Refresh();
        }

        private void SetAccent(string hex)
        {
            UiSettings.Current.Accent = hex;
            MarkSwatches(true);
            ApplyTheme();
        }

        private void MarkSwatches(bool animate)
        {
            Color current = Theme.Parse(UiSettings.Current.Accent, Theme.AccentColor);
            foreach (Swatch swatch in swatches)
            {
                bool on = Theme.Parse(swatch.Hex, Colors.Black) == current;
                swatch.Mark(on, animate);
            }
        }

        private void ApplyCustom()
        {
            string hex = customField.Value.Trim();
            if (!hex.StartsWith("#")) hex = "#" + hex;
            if (hex.Length != 7)
            {
                Toasts.Show("Use a color like #8B5CF6.", false);
                return;
            }
            try
            {
                ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                Toasts.Show("That color is not valid.", false);
                return;
            }
            SetAccent(hex.ToUpperInvariant());
        }

        private void OpenDataFolder()
        {
            try
            {
                string path = VersionManager.RootFolder;
                Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Toasts.Show(ex.Message, false);
            }
        }

        private async System.Threading.Tasks.Task CheckUpdateAsync(FxButton button)
        {
            button.IsEnabled = false;
            updateStatus.Text = "Checking for updates...";
            Ui.Tint(updateStatus, "TextMute");
            try
            {
                UpdateInfo info = await Updater.CheckAsync();
                if (info != null && info.HasUpdate)
                {
                    updateStatus.Text = "Release " + info.Tag + " is available.";
                    Ui.Tint(updateStatus, "Warn");
                    shell.Window.ShowUpdate(info);
                }
                else if (info != null && !string.IsNullOrEmpty(info.Error))
                {
                    updateStatus.Text = "Could not check: " + info.Error;
                    Ui.Tint(updateStatus, "Danger");
                }
                else
                {
                    updateStatus.Text = "You are up to date.";
                    Ui.Tint(updateStatus, "Success");
                }
            }
            catch (Exception ex)
            {
                updateStatus.Text = "Could not check: " + ex.Message;
                Ui.Tint(updateStatus, "Danger");
            }
            button.IsEnabled = true;
        }

        private void PickPhoto()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*"
            };
            if (dialog.ShowDialog(shell.Window) != true) return;
            long fileSize = new FileInfo(dialog.FileName).Length;
            if (fileSize > 3L * 1024L * 1024L)
            {
                string message = "You can't put your image because your image needs to be under 3 MB and your image is " + Ui.FormatSize(fileSize) + ".";
                SetProfileStatus(message, "Danger");
                Toasts.Show(message, false);
                return;
            }
            try
            {
                pendingAvatar = CreateAvatarData(dialog.FileName);
                avatarChanged = true;
                avatarPreview.SetData(pendingAvatar, Initial());
                SetProfileStatus("Photo ready. Save to apply.", "TextMute");
            }
            catch (Exception ex)
            {
                SetProfileStatus(ex.Message, "Danger");
            }
        }

        private static string CreateAvatarData(string path)
        {
            BitmapImage source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            source.UriSource = new Uri(path);
            source.EndInit();

            if (source.PixelWidth > 8000 || source.PixelHeight > 8000)
                throw new InvalidOperationException("Image dimensions are too large.");

            int side = Math.Min(source.PixelWidth, source.PixelHeight);
            CroppedBitmap crop = new CroppedBitmap(source, new Int32Rect((source.PixelWidth - side) / 2, (source.PixelHeight - side) / 2, side, side));
            double scale = 192.0 / side;
            TransformedBitmap scaled = new TransformedBitmap(crop, new ScaleTransform(scale, scale));

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(scaled));
            using (MemoryStream stream = new MemoryStream())
            {
                encoder.Save(stream);
                byte[] bytes = stream.ToArray();
                if (bytes.Length > 512L * 1024L)
                    throw new InvalidOperationException("Image is too large after processing.");
                return "data:image/png;base64," + Convert.ToBase64String(bytes);
            }
        }

        private async void SaveProfile()
        {
            string displayName = nameField.Value.Trim();
            string bio = bioField.Value.Trim();
            LauncherProfile updated = new LauncherProfile
            {
                Username = shell.Username,
                DisplayName = displayName,
                Bio = bio,
                AvatarData = avatarChanged ? pendingAvatar : (shell.Profile == null ? "" : shell.Profile.AvatarData)
            };

            saveButton.IsEnabled = false;
            SetProfileStatus("Saving...", "Warn");
            ProfileSaveResult result = await ProfileStore.SaveAsync(updated, shell.Password);
            saveButton.IsEnabled = true;

            if (!result.Success)
            {
                SetProfileStatus(result.Message, "Danger");
                return;
            }

            avatarChanged = false;
            SetProfileStatus(result.Message, result.Synced ? "Success" : "Warn");
            Toasts.Show(result.Message, result.Synced);
            await shell.RefreshProfileAsync();
        }
    }
}
