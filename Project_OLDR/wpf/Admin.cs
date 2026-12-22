using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ProjectOLDR.Wpf
{
    internal static class AdminUi
    {
        public static Color DimColor
        {
            get { return Color.FromArgb(190, 0, 0, 0); }
        }

        public static FrameworkElement Labeled(string caption, UIElement control)
        {
            StackPanel panel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            panel.Children.Add(Ui.Caption(caption));
            panel.Children.Add(control);
            return panel;
        }

        public static FxButton ConfirmDelete(string text, Action action)
        {
            return ConfirmAction(text, "trash", BtnKind.Danger, action);
        }

        public static FxButton ConfirmAction(string text, string icon, BtnKind kind, Action action)
        {
            FxButton button = new FxButton(text, icon, kind, 40, null, 16);
            bool armed = false;
            DispatcherTimer reset = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            reset.Tick += (s, e) =>
            {
                reset.Stop();
                armed = false;
                button.SetText(text);
            };
            button.Click += b =>
            {
                if (armed)
                {
                    reset.Stop();
                    action();
                    return;
                }
                armed = true;
                button.SetText("Confirm");
                reset.Start();
            };
            return button;
        }

        public static Border Thumb(GameVersion version, double size, double radius)
        {
            Color accent = Theme.Parse(version.ColorAccent, Theme.AccentColor);
            if (accent.R > 245 && accent.G > 245 && accent.B > 245) accent = Theme.AccentColor;
            Border thumb = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(radius),
                VerticalAlignment = VerticalAlignment.Center,
                Background = new LinearGradientBrush(accent, Theme.ShiftHue(accent, 38), 45)
            };
            ImageSource image = Ui.DecodeImage(version.ImageData);
            if (image != null) thumb.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            else thumb.Child = Icons.CreateColored("gamepad", size * 0.42, Brushes.White);
            return thumb;
        }

        public static Grid Panel(string title, string subtitle, FrameworkElement[] actions, UIElement body)
        {
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid head = new Grid { Margin = new Thickness(0, 0, 0, 20) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(Ui.Text(title, 26, FontWeights.Bold, "Text", true));
            TextBlock sub = Ui.Text(subtitle, 13, FontWeights.Normal, "TextMute");
            sub.Margin = new Thickness(0, 4, 0, 0);
            titles.Children.Add(sub);
            head.Children.Add(titles);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (FrameworkElement action in actions)
            {
                action.Margin = new Thickness(8, 0, 0, 0);
                buttons.Children.Add(action);
            }
            Grid.SetColumn(buttons, 1);
            head.Children.Add(buttons);
            grid.Children.Add(head);

            Grid.SetRow((UIElement)body, 1);
            grid.Children.Add(body);
            return grid;
        }
    }

    public sealed class AdminGate : Grid
    {
        private readonly Field userField;
        private readonly Field passField;
        private readonly FxButton unlock;
        private readonly TextBlock status;
        private readonly GlowSurface card;
        private readonly Action<AdminSession> granted;
        private readonly Action cancel;
        private bool busy;

        public AdminGate(Action<AdminSession> granted, Action cancel)
        {
            this.granted = granted;
            this.cancel = cancel;
            Background = new SolidColorBrush(AdminUi.DimColor);

            card = new GlowSurface
            {
                Width = 440,
                Radius = 26,
                Padding = new Thickness(32),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel body = new StackPanel();
            GlowSurface badge = new GlowSurface { Width = 52, Height = 52, Radius = 16, AccentFill = true, StrokeKey = null, HorizontalAlignment = HorizontalAlignment.Left };
            badge.Child = Icons.Create("shield", 24, "OnAccent");
            body.Children.Add(badge);

            TextBlock title = Ui.Text("Admin access", 24, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 20, 0, 4);
            body.Children.Add(title);

            TextBlock sub = Ui.Text("Sign in with an authorized staff account.", 13.5, FontWeights.Normal, "TextDim");
            sub.Margin = new Thickness(0, 0, 0, 22);
            body.Children.Add(sub);

            userField = new Field("user", "Username");
            userField.Margin = new Thickness(0, 0, 0, 12);
            passField = new Field("lock", "Password", true);
            userField.Submit += () => passField.Focus2();
            passField.Submit += Unlock;
            body.Children.Add(userField);
            body.Children.Add(passField);

            status = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            status.Margin = new Thickness(0, 14, 0, 0);
            status.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(status);

            Grid buttons = new Grid { Margin = new Thickness(0, 22, 0, 0) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            unlock = new FxButton("Unlock", "lock", BtnKind.Primary, 46);
            unlock.Click += b => Unlock();
            FxButton back = new FxButton("Cancel", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            back.Click += b => this.cancel();
            Grid.SetColumn(back, 1);
            buttons.Children.Add(unlock);
            buttons.Children.Add(back);
            body.Children.Add(buttons);

            card.Child = body;
            Children.Add(card);
            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 220);
            }
            Loaded += (s, e) => userField.Focus2();
        }

        internal static bool IsAuthorized(string username)
        {
            string configured = ConfigLoader.Get("AdminUsernames");
            if (string.IsNullOrWhiteSpace(configured)) configured = "Nexoz;ryze";
            return configured.Split(';').Any(name => string.Equals(name.Trim(), username.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private async void Unlock()
        {
            if (busy) return;
            string username = userField.Value.Trim();
            string password = passField.Value;
            if (username.Length == 0 || password.Length == 0)
            {
                status.Text = "Enter both fields.";
                Ui.Tint(status, "Warn");
                return;
            }

            busy = true;
            unlock.IsEnabled = false;
            status.Text = "Checking credentials...";
            Ui.Tint(status, "TextMute");

            ApiResult result = await SupabaseApi.ValidateAdminAsync(username, password);
            busy = false;
            unlock.IsEnabled = true;

            if (!result.Success || !IsAuthorized(username))
            {
                status.Text = "Access denied.";
                Ui.Tint(status, "Danger");
                Fx.Shake(card);
                return;
            }

            granted(new AdminSession { Username = username, Password = password });
        }
    }

    public sealed class AdminConsole : Grid
    {
        private readonly AdminSession session;
        private readonly Action close;
        private readonly Action versionsChanged;
        private readonly List<NavItem> tabs = new List<NavItem>();
        private readonly List<UIElement> panels = new List<UIElement>();
        private readonly Grid modalHost = new Grid();
        private readonly StackPanel versionList = new StackPanel();
        private readonly StackPanel announcementList = new StackPanel();
        private readonly StackPanel pollList = new StackPanel();
        private readonly StackPanel optionFields = new StackPanel();
        private readonly List<Field> optionBoxes = new List<Field>();
        private Field announcementTitle;
        private Field announcementBody;
        private Field pollQuestion;
        private Field accountUser;
        private Field accountPass;
        private AdminVipSection vipSection;
        private AdminUsersSection usersSection;
        private FxButton addOption;
        private bool announcementsLoaded;
        private bool pollsLoaded;

        public AdminConsole(AdminSession session, Action close, Action versionsChanged)
        {
            this.session = session;
            this.close = close;
            this.versionsChanged = versionsChanged;
            Background = new SolidColorBrush(AdminUi.DimColor);

            GlowSurface card = new GlowSurface { Radius = 28, Margin = new Thickness(40, 56, 40, 32) };
            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            layout.Children.Add(BuildSidebar());

            Grid content = new Grid { Margin = new Thickness(8, 28, 32, 28) };
            panels.Add(BuildVersionsPanel());
            panels.Add(BuildAnnouncementsPanel());
            panels.Add(BuildPollsPanel());
            panels.Add(BuildAccountsPanel());
            vipSection = new AdminVipSection(session);
            usersSection = new AdminUsersSection(session, modalHost);
            panels.Add(vipSection.Build());
            panels.Add(usersSection.Build());
            foreach (UIElement panel in panels) content.Children.Add(panel);
            Grid.SetColumn(content, 1);
            layout.Children.Add(content);

            card.Child = layout;
            Children.Add(card);
            Children.Add(modalHost);

            Select(0);
            _ = LoadVersionsAsync();

            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 220);
            }
        }

        public bool HandleEscape()
        {
            if (modalHost.Children.Count > 0)
            {
                modalHost.Children.RemoveAt(modalHost.Children.Count - 1);
                return true;
            }
            close();
            return true;
        }

        private UIElement BuildSidebar()
        {
            StackPanel side = new StackPanel { Margin = new Thickness(20, 28, 12, 20) };

            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 6) };
            GlowSurface badge = new GlowSurface { Width = 42, Height = 42, Radius = 13, AccentFill = true, StrokeKey = null };
            badge.Child = Icons.Create("shield", 22, "OnAccent");
            StackPanel names = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(Ui.Text("ADMIN CONSOLE", 14, FontWeights.Bold, "Text", true));
            names.Children.Add(Ui.Text(session.Username, 11.5, FontWeights.Medium, "TextMute"));
            brand.Children.Add(badge);
            brand.Children.Add(names);
            side.Children.Add(brand);

            TextBlock spacer = Ui.Text("", 1);
            spacer.Margin = new Thickness(0, 0, 0, 22);
            side.Children.Add(spacer);

            string[][] items = new string[][]
            {
                new string[] { "library", "Versions" },
                new string[] { "news", "Announcements" },
                new string[] { "chart", "Votes" },
                new string[] { "user", "Accounts" },
                new string[] { "crown", "VIP" },
                new string[] { "users", "Users" }
            };
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                NavItem item = new NavItem(items[i][0], items[i][1]);
                item.Click += n => Select(index);
                tabs.Add(item);
                side.Children.Add(item);
            }

            FxButton closeButton = new FxButton("Close console", "close", BtnKind.Secondary, 44, "TextDim", 16) { Margin = new Thickness(0, 28, 0, 0) };
            closeButton.Click += b => close();
            side.Children.Add(closeButton);

            TextBlock hint = Ui.Text("Changes are stored in Supabase and apply to every player.", 11.5, FontWeights.Normal, "TextMute");
            hint.TextWrapping = TextWrapping.Wrap;
            hint.Margin = new Thickness(6, 16, 0, 0);
            side.Children.Add(hint);
            return side;
        }

        private void Select(int index)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].Mark(i == index);
                panels[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            }
            if (index == 1 && !announcementsLoaded) _ = LoadAnnouncementsAsync();
            if (index == 2 && !pollsLoaded) _ = LoadPollsAsync();
            if (index == 4) vipSection.OnSelected();
            if (index == 5) usersSection.OnSelected();
            Fx.Reveal(panels[index], 0, 12);
        }

        private UIElement BuildVersionsPanel()
        {
            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 42, "TextDim", 17) { ToolTip = "Refresh" };
            refresh.Click += b => _ = LoadVersionsAsync();
            FxButton add = new FxButton("Add version", "plus", BtnKind.Primary, 42, null, 16);
            add.Click += b => ShowEditor(null);

            ScrollViewer scroller = Ui.Scroller(versionList);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            return AdminUi.Panel("Version library", "Publish download links, notes and the game image for every version.", new FrameworkElement[] { refresh, add }, scroller);
        }

        private async Task LoadVersionsAsync()
        {
            try
            {
                VersionFetchResult result = await SupabaseApi.GetVersionsAsync();
                versionList.Children.Clear();

                if (!result.Success)
                {
                    versionList.Children.Add(Ui.Empty("library", "Could not load versions", result.SetupNeeded ? "The versions table is missing in Supabase." : result.Message));
                    return;
                }

                if (result.Versions.Count == 0)
                {
                    versionList.Children.Add(Ui.Empty("library", "No versions yet", "Use Add version to publish the first one."));
                    return;
                }

                for (int i = 0; i < result.Versions.Count; i++)
                {
                    GameVersion version = result.Versions[i];
                    GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(16), Margin = new Thickness(0, 0, 0, 12), LiftAmount = 1 };
                    Grid grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    grid.Children.Add(AdminUi.Thumb(version, 64, 18));

                    StackPanel info = new StackPanel { Margin = new Thickness(18, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
                    StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
                    titleRow.Children.Add(Ui.Text(version.Name, 17, FontWeights.Bold, "Text", true));
                    Border tag = Ui.Pill(version.DisplayTag, "Accent");
                    tag.Margin = new Thickness(10, 1, 0, 0);
                    titleRow.Children.Add(tag);
                    info.Children.Add(titleRow);
                    TextBlock url = Ui.Text(version.DownloadUrl, 12, FontWeights.Normal, "TextMute");
                    url.Margin = new Thickness(0, 6, 0, 0);
                    url.TextTrimming = TextTrimming.CharacterEllipsis;
                    info.Children.Add(url);
                    Grid.SetColumn(info, 1);
                    grid.Children.Add(info);

                    StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    FxButton edit = new FxButton("Edit", null, BtnKind.Secondary, 40) { Margin = new Thickness(0, 0, 8, 0) };
                    edit.Click += b => ShowEditor(version);
                    FxButton delete = AdminUi.ConfirmDelete("Delete", () => _ = DeleteVersionAsync(version));
                    buttons.Children.Add(edit);
                    buttons.Children.Add(delete);
                    Grid.SetColumn(buttons, 2);
                    grid.Children.Add(buttons);

                    row.Child = grid;
                    versionList.Children.Add(row);
                    Fx.Reveal(row, Math.Min(i, 8) * 40, 14);
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load versions: " + ex.Message, false);
            }
        }

        private async Task DeleteVersionAsync(GameVersion version)
        {
            ApiResult result = await SupabaseApi.DeleteVersionAsync(session, version.Id);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("Version deleted.");
            await LoadVersionsAsync();
            versionsChanged();
        }

        private void ShowEditor(GameVersion existing)
        {
            GameVersion draft = existing == null ? new GameVersion { ColorAccent = "#8B5CF6", HasQuality = false } : existing.Clone();
            string imageData = draft.ImageData ?? "";

            Grid overlay = new Grid { Background = new SolidColorBrush(AdminUi.DimColor) };
            GlowSurface card = new GlowSurface
            {
                Width = 660,
                Radius = 26,
                Padding = new Thickness(30, 28, 30, 26),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 40, 0, 40),
                FillKey = "Surface"
            };

            Grid layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock title = Ui.Text(existing == null ? "Add version" : "Edit version", 22, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 0, 0, 18);
            layout.Children.Add(title);

            StackPanel form = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };

            Border preview = new Border { Width = 96, Height = 96, CornerRadius = new CornerRadius(22), VerticalAlignment = VerticalAlignment.Center };
            Action refreshPreview = () =>
            {
                ImageSource image = Ui.DecodeImage(imageData);
                preview.Child = null;
                if (image != null) preview.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
                else
                {
                    preview.SetResourceReference(Border.BackgroundProperty, "SurfaceHi");
                    preview.Child = Icons.Create("image", 34, "TextMute");
                }
            };
            refreshPreview();

            StackPanel imageRow = new StackPanel { Orientation = Orientation.Horizontal };
            imageRow.Children.Add(preview);
            StackPanel imageButtons = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            FxButton choose = new FxButton("Choose game image", "image", BtnKind.Secondary, 40, null, 16);
            choose.Click += b =>
            {
                Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Choose the game image",
                    Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All files|*.*"
                };
                if (dialog.ShowDialog() != true) return;
                try
                {
                    imageData = Ui.EncodeImageFile(dialog.FileName, 768);
                    refreshPreview();
                }
                catch (Exception ex)
                {
                    Toasts.Show("Could not read this image: " + ex.Message, false);
                }
            };
            FxButton remove = new FxButton("Remove image", "trash", BtnKind.Ghost, 36, "TextMute", 15) { Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            remove.Click += b =>
            {
                imageData = "";
                refreshPreview();
            };
            imageButtons.Children.Add(choose);
            imageButtons.Children.Add(remove);
            imageRow.Children.Add(imageButtons);
            form.Children.Add(AdminUi.Labeled("GAME IMAGE", imageRow));

            Field name = new Field("library", "Game name");
            name.Value = draft.Name ?? "";
            name.Limit(80);
            form.Children.Add(AdminUi.Labeled("NAME", name));

            Field tag = new Field("sparkle", "Version tag, for example 1.0.0");
            tag.Value = draft.VersionTag ?? "";
            tag.Limit(40);
            form.Children.Add(AdminUi.Labeled("VERSION TAG", tag));

            Field url = new Field("download", "Direct download link");
            url.Value = draft.DownloadUrl ?? "";
            form.Children.Add(AdminUi.Labeled("DOWNLOAD URL", url));

            Field fileName = new Field("folder", "Game .exe name, for example Game.exe");
            fileName.Value = draft.FileName ?? "";
            fileName.Limit(100);
            TextBlock exeHint = Ui.Text("The .exe that starts the game for everyone. Verify checks inside %appdata%\\Nexoz\\SN ProjectOLDR without downloading. Leave it empty to let the launcher pick automatically.", 12, FontWeights.Normal, "TextMute");
            exeHint.TextWrapping = TextWrapping.Wrap;
            exeHint.Margin = new Thickness(2, 8, 0, 0);
            TextBlock exeStatus = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            exeStatus.TextWrapping = TextWrapping.Wrap;
            exeStatus.Margin = new Thickness(2, 8, 0, 0);
            FxButton verifyExe = new FxButton("Verify .exe", "check", BtnKind.Secondary, 38, null, 15) { Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            StackPanel exeBlock = new StackPanel();
            exeBlock.Children.Add(fileName);
            exeBlock.Children.Add(exeHint);
            exeBlock.Children.Add(verifyExe);
            exeBlock.Children.Add(exeStatus);
            form.Children.Add(AdminUi.Labeled("EXECUTABLE NAME (.EXE)", exeBlock));

            Field archivePassword = new Field("lock", "Archive password, optional");
            archivePassword.Value = draft.ArchivePassword ?? "";
            form.Children.Add(AdminUi.Labeled("ARCHIVE PASSWORD", archivePassword));

            Field notes = new Field(null, "Release notes", false, 110, true);
            notes.Value = draft.Notes ?? "";
            form.Children.Add(AdminUi.Labeled("NOTES", notes));

            Field color = new Field("palette", "#8B5CF6");
            color.Value = draft.ColorAccent ?? "#8B5CF6";
            color.Limit(9);
            WrapPanel presets = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            foreach (string[] preset in Theme.AccentPresets)
            {
                Chip chip = new Chip(preset[0], preset[1], 28, 11.5) { Margin = new Thickness(0, 0, 6, 6) };
                chip.Picked += c => color.Value = c.Value;
                presets.Children.Add(chip);
            }
            StackPanel colorBlock = new StackPanel();
            colorBlock.Children.Add(color);
            colorBlock.Children.Add(presets);
            form.Children.Add(AdminUi.Labeled("ACCENT COLOR", colorBlock));

            Field sort = new Field("sliders", "Sort order, lower comes first");
            sort.Value = draft.SortOrder.ToString();
            sort.Limit(6);
            form.Children.Add(AdminUi.Labeled("SORT ORDER", sort));

            Grid activeRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            activeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            activeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            activeRow.Children.Add(Ui.Text("Visible in the launcher", 14, FontWeights.SemiBold, "Text"));
            bool active = draft.IsActive;
            FxSwitch activeSwitch = new FxSwitch(active);
            activeSwitch.Toggled += value => active = value;
            Grid.SetColumn(activeSwitch, 1);
            activeRow.Children.Add(activeSwitch);
            form.Children.Add(activeRow);

            Grid qualityRow = new Grid { Margin = new Thickness(0, 14, 0, 4) };
            qualityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qualityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel qualityText = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            qualityText.Children.Add(Ui.Text("Quality selector (optional)", 14, FontWeights.SemiBold, "Text"));
            TextBlock qualityHint = Ui.Text("Shows Original, Max and Ultra on the card. Leave it off if the game has a single executable.", 12, FontWeights.Normal, "TextMute");
            qualityHint.TextWrapping = TextWrapping.Wrap;
            qualityText.Children.Add(qualityHint);
            qualityRow.Children.Add(qualityText);
            bool hasQuality = draft.HasQuality;
            FxSwitch qualitySwitch = new FxSwitch(hasQuality);
            qualitySwitch.Toggled += value => hasQuality = value;
            Grid.SetColumn(qualitySwitch, 1);
            qualityRow.Children.Add(qualitySwitch);
            form.Children.Add(qualityRow);

            ScrollViewer scroller = Ui.Scroller(form);
            Grid.SetRow(scroller, 1);
            layout.Children.Add(scroller);

            Grid buttons = new Grid { Margin = new Thickness(0, 20, 0, 0) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            FxButton save = new FxButton("Save version", "check", BtnKind.Primary, 46);
            FxButton cancel = new FxButton("Cancel", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            Grid.SetColumn(cancel, 1);
            buttons.Children.Add(save);
            buttons.Children.Add(cancel);
            Grid.SetRow(buttons, 2);
            layout.Children.Add(buttons);

            string verifiedKey = existing != null && !string.IsNullOrWhiteSpace(existing.FileName)
                ? ((existing.Name ?? "").Trim() + "|" + (existing.VersionTag ?? "").Trim() + "|" + existing.FileName.Trim()).ToLowerInvariant()
                : "";
            CancellationTokenSource checkSource = null;
            bool checking = false;

            Action<string, string> setExeStatus = (text, key) =>
            {
                exeStatus.Text = text;
                Ui.Tint(exeStatus, key);
            };

            Func<Task<bool>> runCheck = async () =>
            {
                string exe = fileName.Value.Trim();
                string problem = ExeVerifier.ValidateName(exe);
                if (problem != null)
                {
                    setExeStatus(problem, "Danger");
                    return false;
                }
                if (exe.Length == 0)
                {
                    setExeStatus("", "TextMute");
                    return true;
                }
                if (name.Value.Trim().Length == 0)
                {
                    setExeStatus("Enter the version name first.", "Danger");
                    return false;
                }

                string key = (name.Value.Trim() + "|" + tag.Value.Trim() + "|" + exe).ToLowerInvariant();
                if (key == verifiedKey) return true;
                if (checking) return false;

                checking = true;
                verifyExe.IsEnabled = false;
                save.IsEnabled = false;
                checkSource = new CancellationTokenSource();
                IProgress<string> progress = new Progress<string>(text => setExeStatus(text, "Warn"));
                setExeStatus("Checking local folder...", "Warn");

                try
                {
                    ExeCheckResult check = await ExeVerifier.VerifyAsync(name.Value.Trim(), tag.Value.Trim(), exe, progress, checkSource.Token);
                    if (check.Ok)
                    {
                        verifiedKey = key;
                        setExeStatus(check.Message, "Success");
                        return true;
                    }
                    setExeStatus(check.Message, "Danger");
                    return false;
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
                catch (Exception ex)
                {
                    setExeStatus("Could not check the local folder: " + ex.Message, "Danger");
                    return false;
                }
                finally
                {
                    checking = false;
                    verifyExe.IsEnabled = true;
                    save.IsEnabled = true;
                }
            };

            verifyExe.Click += async b => await runCheck();
            cancel.Click += b =>
            {
                if (checkSource != null) checkSource.Cancel();
                modalHost.Children.Remove(overlay);
            };
            save.Click += async b =>
            {
                if (name.Value.Trim().Length == 0 || url.Value.Trim().Length == 0)
                {
                    Toasts.Show("Name and download URL are required.", false);
                    Fx.Shake(card);
                    return;
                }

                if (!await runCheck())
                {
                    Toasts.Show("Fix the executable name before saving.", false);
                    Fx.Shake(card);
                    return;
                }

                int sortOrder;
                if (!int.TryParse(sort.Value.Trim(), out sortOrder)) sortOrder = 0;

                draft.Name = name.Value.Trim();
                draft.VersionTag = tag.Value.Trim();
                draft.DownloadUrl = url.Value.Trim();
                draft.FileName = fileName.Value.Trim();
                draft.ArchivePassword = archivePassword.Value.Trim();
                draft.Notes = notes.Value.Trim();
                draft.ColorAccent = color.Value.Trim().Length == 0 ? "#FFFFFF" : color.Value.Trim();
                draft.SortOrder = sortOrder;
                draft.IsActive = active;
                draft.ImageData = imageData;
                draft.HasQuality = hasQuality;

                save.IsEnabled = false;
                ApiResult result = await SupabaseApi.SaveVersionAsync(session, draft);
                save.IsEnabled = true;
                if (!result.Success)
                {
                    Toasts.Show(result.Message, false);
                    return;
                }

                modalHost.Children.Remove(overlay);
                Toasts.Show("Version saved.");
                await LoadVersionsAsync();
                versionsChanged();
            };

            card.Child = layout;
            overlay.Children.Add(card);
            modalHost.Children.Add(overlay);
            Fx.Reveal(card, 0, 20);
            if (Fx.On)
            {
                overlay.Opacity = 0;
                Fx.To(overlay, OpacityProperty, 1, 200);
            }
        }

        private UIElement BuildAnnouncementsPanel()
        {
            StackPanel stack = new StackPanel();

            GlowSurface composer = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18), FillKey = "SurfaceHi" };
            StackPanel form = new StackPanel();
            announcementTitle = new Field("news", "Announcement title");
            announcementTitle.Limit(120);
            announcementBody = new Field(null, "Write your announcement", false, 120, true);
            form.Children.Add(AdminUi.Labeled("TITLE", announcementTitle));
            form.Children.Add(AdminUi.Labeled("MESSAGE", announcementBody));
            FxButton publish = new FxButton("Publish announcement", "news", BtnKind.Primary, 44, null, 17) { HorizontalAlignment = HorizontalAlignment.Left };
            publish.Click += b => _ = PublishAnnouncementAsync(publish);
            form.Children.Add(publish);
            composer.Child = form;
            stack.Children.Add(composer);
            stack.Children.Add(announcementList);

            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 42, "TextDim", 17) { ToolTip = "Refresh" };
            refresh.Click += b => _ = LoadAnnouncementsAsync();

            ScrollViewer scroller = Ui.Scroller(stack);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            return AdminUi.Panel("Announcements", "Post news that every player sees in the News tab.", new FrameworkElement[] { refresh }, scroller);
        }

        private async Task PublishAnnouncementAsync(FxButton button)
        {
            string title = announcementTitle.Value.Trim();
            string body = announcementBody.Value.Trim();
            if (title.Length == 0 || body.Length == 0)
            {
                Toasts.Show("Title and message are required.", false);
                return;
            }

            button.IsEnabled = false;
            ApiResult result = await SupabaseApi.SaveAnnouncementAsync(session, title, body);
            button.IsEnabled = true;
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }

            announcementTitle.Value = "";
            announcementBody.Value = "";
            Toasts.Show("Announcement published.");
            await LoadAnnouncementsAsync();
        }

        private async Task LoadAnnouncementsAsync()
        {
            try
            {
                List<AnnouncementItem> items = await SupabaseApi.GetAnnouncementsAsync();
                announcementsLoaded = true;
                announcementList.Children.Clear();
                if (items == null || items.Count == 0)
                {
                    announcementList.Children.Add(Ui.Empty("news", "No announcements yet", "Published announcements will be listed here."));
                    return;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    AnnouncementItem item = items[i];
                    GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 12) };
                    Grid grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    StackPanel info = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
                    info.Children.Add(Ui.Text(item.Title, 16, FontWeights.Bold, "Text", true));
                    string meta = (string.IsNullOrWhiteSpace(item.Author) ? "OLDR Team" : item.Author) + "  -  " + Ui.FormatDate(item.CreatedAt);
                    TextBlock metaText = Ui.Text(meta, 11.5, FontWeights.Medium, "TextMute");
                    metaText.Margin = new Thickness(0, 3, 0, 8);
                    info.Children.Add(metaText);
                    TextBlock body = Ui.Text(item.Body, 13, FontWeights.Normal, "TextDim");
                    body.TextWrapping = TextWrapping.Wrap;
                    body.TextTrimming = TextTrimming.CharacterEllipsis;
                    body.MaxHeight = 60;
                    info.Children.Add(body);
                    grid.Children.Add(info);

                    FxButton delete = AdminUi.ConfirmDelete("Delete", () => _ = DeleteAnnouncementAsync(item));
                    delete.VerticalAlignment = VerticalAlignment.Top;
                    Grid.SetColumn(delete, 1);
                    grid.Children.Add(delete);

                    row.Child = grid;
                    announcementList.Children.Add(row);
                    Fx.Reveal(row, Math.Min(i, 8) * 40, 14);
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load announcements: " + ex.Message, false);
            }
        }

        private async Task DeleteAnnouncementAsync(AnnouncementItem item)
        {
            ApiResult result = await SupabaseApi.DeleteAnnouncementAsync(session, item.Id);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("Announcement deleted.");
            await LoadAnnouncementsAsync();
        }

        private UIElement BuildPollsPanel()
        {
            StackPanel stack = new StackPanel();

            GlowSurface composer = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18), FillKey = "SurfaceHi" };
            StackPanel form = new StackPanel();
            pollQuestion = new Field("chart", "What should players vote on?");
            pollQuestion.Limit(200);
            form.Children.Add(AdminUi.Labeled("QUESTION", pollQuestion));

            form.Children.Add(Ui.Caption("OPTIONS"));
            form.Children.Add(optionFields);
            AddOptionField();
            AddOptionField();

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            addOption = new FxButton("Add option", "plus", BtnKind.Secondary, 42, "TextDim", 16) { Margin = new Thickness(0, 0, 10, 0) };
            addOption.Click += b => AddOptionField();
            FxButton create = new FxButton("Create poll", "check", BtnKind.Primary, 42, null, 16);
            create.Click += b => _ = CreatePollAsync(create);
            buttons.Children.Add(addOption);
            buttons.Children.Add(create);
            form.Children.Add(buttons);
            composer.Child = form;
            stack.Children.Add(composer);
            stack.Children.Add(pollList);

            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 42, "TextDim", 17) { ToolTip = "Refresh" };
            refresh.Click += b => _ = LoadPollsAsync();

            ScrollViewer scroller = Ui.Scroller(stack);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            return AdminUi.Panel("Votes", "Create polls and follow the results live.", new FrameworkElement[] { refresh }, scroller);
        }

        private void AddOptionField()
        {
            if (optionBoxes.Count >= 6) return;
            Field box = new Field(null, "Option " + (optionBoxes.Count + 1));
            box.Limit(80);
            box.Margin = new Thickness(0, 0, 0, 10);
            optionBoxes.Add(box);
            optionFields.Children.Add(box);
            if (optionBoxes.Count >= 6 && addOption != null) addOption.Visibility = Visibility.Collapsed;
        }

        private async Task CreatePollAsync(FxButton button)
        {
            string question = pollQuestion.Value.Trim();
            List<string> options = optionBoxes.Select(f => f.Value.Trim()).Where(v => v.Length > 0).ToList();
            if (question.Length == 0 || options.Count < 2)
            {
                Toasts.Show("Write a question and at least two options.", false);
                return;
            }

            button.IsEnabled = false;
            ApiResult result = await SupabaseApi.CreatePollAsync(session, question, options);
            button.IsEnabled = true;
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }

            pollQuestion.Value = "";
            foreach (Field box in optionBoxes) box.Value = "";
            Toasts.Show("Poll created.");
            await LoadPollsAsync();
        }

        private async Task LoadPollsAsync()
        {
            try
            {
                List<VotePoll> polls = await SupabaseApi.GetVotesAsync(session.Username);
                pollsLoaded = true;
                pollList.Children.Clear();
                if (polls == null || polls.Count == 0)
                {
                    pollList.Children.Add(Ui.Empty("chart", "No polls yet", "Created polls and their results will be listed here."));
                    return;
                }

                for (int i = 0; i < polls.Count; i++)
                {
                    VotePoll poll = polls[i];
                    int total = poll.Options.Sum(o => o.Votes);
                    GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 12) };
                    Grid grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    StackPanel info = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
                    TextBlock question = Ui.Text(poll.Question, 16, FontWeights.Bold, "Text", true);
                    question.TextWrapping = TextWrapping.Wrap;
                    info.Children.Add(question);
                    TextBlock meta = Ui.Text(total + " vote(s)  -  " + Ui.FormatDate(poll.CreatedAt) + (poll.Ended ? "  -  Ended" : "  -  Open"), 11.5, FontWeights.Medium, "TextMute");
                    meta.Margin = new Thickness(0, 3, 0, 10);
                    info.Children.Add(meta);
                    foreach (VoteOption option in poll.Options)
                    {
                        double percent = total == 0 ? 0 : option.Votes * 100.0 / total;
                        TextBlock line = Ui.Text(option.Label + "  -  " + option.Votes + " (" + Math.Round(percent) + "%)", 13, FontWeights.Normal, "TextDim");
                        line.Margin = new Thickness(0, 0, 0, 3);
                        info.Children.Add(line);
                    }
                    grid.Children.Add(info);

                    StackPanel pollButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
                    if (poll.Ended)
                    {
                        Border endedPill = Ui.Pill("Vote ended", "Danger");
                        endedPill.Margin = new Thickness(0, 0, 10, 0);
                        pollButtons.Children.Add(endedPill);
                    }
                    else
                    {
                        FxButton endVote = AdminUi.ConfirmAction("End vote", "lock", BtnKind.Secondary, () => _ = EndPollAsync(poll));
                        endVote.Margin = new Thickness(0, 0, 8, 0);
                        pollButtons.Children.Add(endVote);
                    }
                    FxButton delete = AdminUi.ConfirmDelete("Delete", () => _ = DeletePollAsync(poll));
                    pollButtons.Children.Add(delete);
                    Grid.SetColumn(pollButtons, 1);
                    grid.Children.Add(pollButtons);

                    row.Child = grid;
                    pollList.Children.Add(row);
                    Fx.Reveal(row, Math.Min(i, 8) * 40, 14);
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load polls: " + ex.Message, false);
            }
        }

        private async Task EndPollAsync(VotePoll poll)
        {
            ApiResult result = await SupabaseApi.EndPollAsync(session, poll.Id);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("Vote ended. Players can no longer vote.");
            await LoadPollsAsync();
        }

        private async Task DeletePollAsync(VotePoll poll)
        {
            ApiResult result = await SupabaseApi.DeletePollAsync(session, poll.Id);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("Poll deleted.");
            await LoadPollsAsync();
        }

        private UIElement BuildAccountsPanel()
        {
            GlowSurface card = new GlowSurface { Radius = 20, Padding = new Thickness(24), MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left, FillKey = "SurfaceHi" };
            StackPanel form = new StackPanel();
            accountUser = new Field("user", "Username");
            accountUser.Limit(32);
            accountPass = new Field("lock", "Password", true);
            accountPass.Limit(128);
            form.Children.Add(AdminUi.Labeled("USERNAME", accountUser));
            form.Children.Add(AdminUi.Labeled("PASSWORD", accountPass));
            FxButton create = new FxButton("Create account", "plus", BtnKind.Primary, 44, null, 16) { HorizontalAlignment = HorizontalAlignment.Left };
            create.Click += b => _ = CreateAccountAsync(create);
            form.Children.Add(create);
            card.Child = form;
            return AdminUi.Panel("Accounts", "New users can sign in with the credentials you set here.", new FrameworkElement[0], card);
        }

        private async Task CreateAccountAsync(FxButton button)
        {
            string username = accountUser.Value.Trim();
            string password = accountPass.Value;
            if (username.Length == 0 || password.Length == 0)
            {
                Toasts.Show("Fill both fields.", false);
                return;
            }

            button.IsEnabled = false;
            ApiResult result = await SupabaseApi.RegisterAsync(username, password);
            button.IsEnabled = true;
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }

            accountUser.Value = "";
            accountPass.Value = "";
            Toasts.Show("Account '" + username + "' created.");
        }
    }
}
