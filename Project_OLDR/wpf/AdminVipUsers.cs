using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ProjectOLDR.Wpf
{
    internal sealed class AdminVipSection
    {
        private readonly AdminSession session;
        private readonly StackPanel itemList = new StackPanel();
        private readonly StackPanel memberList = new StackPanel();
        private readonly Grid activeHost = new Grid();
        private TextBlock composerTitle;
        private Field itemTitle;
        private Field itemDescription;
        private Field itemUrl;
        private Field itemButton;
        private Field itemSort;
        private Field memberName;
        private Segmented categorySelector;
        private FxButton saveItem;
        private FxButton cancelEdit;
        private string category = "Tool";
        private string editingId;
        private bool active = true;
        private bool loaded;

        public AdminVipSection(AdminSession session)
        {
            this.session = session;
        }

        public void OnSelected()
        {
            if (!loaded) _ = LoadAsync();
        }

        public UIElement Build()
        {
            StackPanel stack = new StackPanel();

            GlowSurface composer = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18), FillKey = "SurfaceHi" };
            StackPanel form = new StackPanel();
            composerTitle = Ui.Text("Add VIP content", 15, FontWeights.SemiBold, "Text", true);
            composerTitle.Margin = new Thickness(0, 0, 0, 14);
            form.Children.Add(composerTitle);

            itemTitle = new Field("sparkle", "Title");
            itemTitle.Limit(80);
            form.Children.Add(AdminUi.Labeled("TITLE", itemTitle));

            itemDescription = new Field(null, "Describe this tool or service", false, 90, true);
            itemDescription.Limit(400);
            form.Children.Add(AdminUi.Labeled("DESCRIPTION", itemDescription));

            categorySelector = new Segmented(new string[] { "Tool", "Service", "Other" }, new string[] { "Tool", "Service", "Other" }, "Tool", value => category = value, 34, 12.5);
            form.Children.Add(AdminUi.Labeled("CATEGORY", categorySelector));

            itemUrl = new Field("download", "Link or download URL");
            form.Children.Add(AdminUi.Labeled("LINK", itemUrl));

            itemButton = new Field("arrow", "Button label, optional");
            itemButton.Limit(24);
            form.Children.Add(AdminUi.Labeled("BUTTON LABEL", itemButton));

            itemSort = new Field("sliders", "Sort order, lower comes first");
            itemSort.Limit(6);
            itemSort.Value = "0";
            form.Children.Add(AdminUi.Labeled("SORT ORDER", itemSort));

            Grid activeRow = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            activeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            activeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            activeRow.Children.Add(Ui.Text("Visible to VIP members", 14, FontWeights.SemiBold, "Text"));
            Grid.SetColumn(activeHost, 1);
            activeRow.Children.Add(activeHost);
            SetActiveSwitch(true);
            form.Children.Add(activeRow);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal };
            saveItem = new FxButton("Save item", "check", BtnKind.Primary, 44, null, 16);
            saveItem.Click += b => _ = SaveItemAsync();
            cancelEdit = new FxButton("Cancel edit", null, BtnKind.Secondary, 44) { Margin = new Thickness(10, 0, 0, 0), Visibility = Visibility.Collapsed };
            cancelEdit.Click += b => ResetComposer();
            buttons.Children.Add(saveItem);
            buttons.Children.Add(cancelEdit);
            form.Children.Add(buttons);
            composer.Child = form;
            stack.Children.Add(composer);
            stack.Children.Add(itemList);

            TextBlock membersTitle = Ui.Text("VIP MEMBERS", 11, FontWeights.SemiBold, "TextMute");
            membersTitle.Margin = new Thickness(4, 22, 0, 10);
            stack.Children.Add(membersTitle);

            GlowSurface memberComposer = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 14), FillKey = "SurfaceHi" };
            StackPanel memberForm = new StackPanel();
            memberName = new Field("user", "Launcher username");
            memberName.Limit(32);
            memberName.Submit += () => _ = AddMemberAsync();
            memberForm.Children.Add(AdminUi.Labeled("GIVE VIP TO A PLAYER", memberName));
            FxButton addMember = new FxButton("Add VIP member", "plus", BtnKind.Primary, 44, null, 16) { HorizontalAlignment = HorizontalAlignment.Left };
            addMember.Click += b => _ = AddMemberAsync();
            memberForm.Children.Add(addMember);
            memberComposer.Child = memberForm;
            stack.Children.Add(memberComposer);
            stack.Children.Add(memberList);

            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 42, "TextDim", 17) { ToolTip = "Refresh" };
            refresh.Click += b => _ = LoadAsync();

            ScrollViewer scroller = Ui.Scroller(stack);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            return AdminUi.Panel("VIP", "Add tools and services for VIP members and manage who has VIP.", new FrameworkElement[] { refresh }, scroller);
        }

        private void SetActiveSwitch(bool value)
        {
            active = value;
            activeHost.Children.Clear();
            FxSwitch toggle = new FxSwitch(value);
            toggle.Toggled += v => active = v;
            activeHost.Children.Add(toggle);
        }

        private void ResetComposer()
        {
            editingId = null;
            composerTitle.Text = "Add VIP content";
            itemTitle.Value = "";
            itemDescription.Value = "";
            itemUrl.Value = "";
            itemButton.Value = "";
            itemSort.Value = "0";
            category = "Tool";
            categorySelector.Select("Tool", true);
            SetActiveSwitch(true);
            cancelEdit.Visibility = Visibility.Collapsed;
        }

        private void BeginEdit(VipItem item)
        {
            editingId = item.Id;
            composerTitle.Text = "Edit VIP content";
            itemTitle.Value = item.Title ?? "";
            itemDescription.Value = item.Description ?? "";
            itemUrl.Value = item.Url ?? "";
            itemButton.Value = item.ButtonLabel ?? "";
            itemSort.Value = item.SortOrder.ToString();
            category = item.DisplayCategory.Equals("Tool", StringComparison.OrdinalIgnoreCase) ? "Tool" : item.DisplayCategory.Equals("Service", StringComparison.OrdinalIgnoreCase) ? "Service" : "Other";
            categorySelector.Select(category, true);
            SetActiveSwitch(item.IsActive);
            cancelEdit.Visibility = Visibility.Visible;
        }

        private async Task SaveItemAsync()
        {
            string title = itemTitle.Value.Trim();
            string url = itemUrl.Value.Trim();
            if (title.Length == 0)
            {
                Toasts.Show("A title is required.", false);
                return;
            }
            if (url.Length > 0 && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Toasts.Show("The link must start with http:// or https://", false);
                return;
            }

            int sort;
            if (!int.TryParse(itemSort.Value.Trim(), out sort)) sort = 0;

            VipItem item = new VipItem
            {
                Id = editingId ?? "",
                Title = title,
                Description = itemDescription.Value.Trim(),
                Category = category,
                Url = url,
                ButtonLabel = itemButton.Value.Trim(),
                SortOrder = sort,
                IsActive = active
            };

            saveItem.IsEnabled = false;
            ApiResult result = await SupabaseApi.AdminSaveVipItemAsync(session, item);
            saveItem.IsEnabled = true;
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }

            Toasts.Show("VIP content saved.");
            ResetComposer();
            await LoadAsync();
        }

        private async Task AddMemberAsync()
        {
            string target = memberName.Value.Trim();
            if (target.Length == 0)
            {
                Toasts.Show("Enter a launcher username.", false);
                return;
            }

            ApiResult result = await SupabaseApi.AdminSetVipAsync(session, target, true);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }

            memberName.Value = "";
            Toasts.Show(target + " is now VIP.");
            await LoadAsync();
        }

        private async Task RemoveMemberAsync(VipMember member)
        {
            ApiResult result = await SupabaseApi.AdminSetVipAsync(session, member.Username, false);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("VIP removed from " + member.Username + ".");
            await LoadAsync();
        }

        private async Task DeleteItemAsync(VipItem item)
        {
            ApiResult result = await SupabaseApi.AdminDeleteVipItemAsync(session, item.Id);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("VIP content deleted.");
            if (editingId == item.Id) ResetComposer();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                ApiResult itemsResult = await SupabaseApi.AdminListVipItemsAsync(session);
                ApiResult membersResult = await SupabaseApi.AdminListVipMembersAsync(session);
                loaded = true;

                itemList.Children.Clear();
                memberList.Children.Clear();

                if (!itemsResult.Success)
                {
                    itemList.Children.Add(Ui.Empty("crown", "Could not load VIP content", itemsResult.Message));
                }
                else
                {
                    List<VipItem> items = JsonConvert.DeserializeObject<List<VipItem>>(itemsResult.Data ?? "[]") ?? new List<VipItem>();
                    if (items.Count == 0) itemList.Children.Add(Ui.Empty("crown", "No VIP content yet", "Use the form above to add the first tool or service."));
                    for (int i = 0; i < items.Count; i++) itemList.Children.Add(BuildItemRow(items[i], i));
                }

                if (!membersResult.Success)
                {
                    memberList.Children.Add(Ui.Empty("users", "Could not load VIP members", membersResult.Message));
                }
                else
                {
                    List<VipMember> members = JsonConvert.DeserializeObject<List<VipMember>>(membersResult.Data ?? "[]") ?? new List<VipMember>();
                    if (members.Count == 0) memberList.Children.Add(Ui.Empty("users", "No VIP members yet", "Players who buy the gamepass appear here."));
                    for (int i = 0; i < members.Count; i++) memberList.Children.Add(BuildMemberRow(members[i], i));
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load VIP: " + ex.Message, false);
            }
        }

        private GlowSurface BuildItemRow(VipItem item, int index)
        {
            GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 12) };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel info = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(Ui.Text(item.Title, 16, FontWeights.Bold, "Text", true));
            Border pill = Ui.Pill(item.DisplayCategory, "Accent");
            pill.Margin = new Thickness(10, 1, 0, 0);
            titleRow.Children.Add(pill);
            if (!item.IsActive)
            {
                Border hidden = Ui.Pill("Hidden", "Warn");
                hidden.Margin = new Thickness(8, 1, 0, 0);
                titleRow.Children.Add(hidden);
            }
            info.Children.Add(titleRow);
            if (!string.IsNullOrWhiteSpace(item.Url))
            {
                TextBlock url = Ui.Text(item.Url, 12, FontWeights.Normal, "TextMute");
                url.Margin = new Thickness(0, 6, 0, 0);
                info.Children.Add(url);
            }
            grid.Children.Add(info);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            FxButton edit = new FxButton("Edit", null, BtnKind.Secondary, 40) { Margin = new Thickness(0, 0, 8, 0) };
            edit.Click += b => BeginEdit(item);
            FxButton delete = AdminUi.ConfirmDelete("Delete", () => _ = DeleteItemAsync(item));
            buttons.Children.Add(edit);
            buttons.Children.Add(delete);
            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);

            row.Child = grid;
            Fx.Reveal(row, Math.Min(index, 8) * 40, 14);
            return row;
        }

        private GlowSurface BuildMemberRow(VipMember member, int index)
        {
            GlowSurface row = new GlowSurface { Radius = 18, Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 10) };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel nameRow = new StackPanel { Orientation = Orientation.Horizontal };
            nameRow.Children.Add(Ui.Text("@" + member.Username, 14.5, FontWeights.SemiBold, "Text"));
            string source = (member.Source ?? "").ToLowerInvariant();
            Border sourcePill = Ui.Pill(source == "staff" ? "Staff" : source == "gamepass" ? "Gamepass" : source == "gift" ? "Gift" : "Admin", source == "staff" ? "Danger" : source == "gift" ? "Success" : "Accent");
            sourcePill.Margin = new Thickness(10, 0, 0, 0);
            nameRow.Children.Add(sourcePill);
            info.Children.Add(nameRow);
            if (!string.IsNullOrWhiteSpace(member.RobloxUsername))
            {
                TextBlock roblox = Ui.Text("Roblox: " + member.RobloxUsername, 12, FontWeights.Normal, "TextMute");
                roblox.Margin = new Thickness(0, 3, 0, 0);
                info.Children.Add(roblox);
            }
            DateTimeOffset? until = GiftStatus.ParseTime(member.ExpiresAt);
            if (until.HasValue)
            {
                TextBlock expires = Ui.Text("VIP until " + until.Value.ToLocalTime().ToString("MMM d, yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture), 12, FontWeights.Normal, "TextMute");
                expires.Margin = new Thickness(0, 3, 0, 0);
                info.Children.Add(expires);
            }
            grid.Children.Add(info);

            if (source != "staff")
            {
                FxButton remove = AdminUi.ConfirmDelete("Remove", () => _ = RemoveMemberAsync(member));
                remove.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(remove, 1);
                grid.Children.Add(remove);
            }

            row.Child = grid;
            Fx.Reveal(row, Math.Min(index, 8) * 30, 12);
            return row;
        }
    }

    internal sealed class AdminUsersSection
    {
        private readonly AdminSession session;
        private readonly Grid modalHost;
        private readonly StackPanel userList = new StackPanel();
        private Field searchField;
        private bool loaded;
        private int generation;

        public AdminUsersSection(AdminSession session, Grid modalHost)
        {
            this.session = session;
            this.modalHost = modalHost;
        }

        public void OnSelected()
        {
            if (!loaded) _ = LoadAsync();
        }

        public UIElement Build()
        {
            StackPanel stack = new StackPanel();
            searchField = new Field("search", "Search by username or display name", false, 46);
            searchField.Margin = new Thickness(0, 0, 0, 16);
            searchField.Submit += () => _ = LoadAsync();
            stack.Children.Add(searchField);
            stack.Children.Add(userList);

            FxButton search = new FxButton("Search", "search", BtnKind.Secondary, 42, "TextDim", 16);
            search.Click += b => _ = LoadAsync();
            FxButton refresh = new FxButton("", "refresh", BtnKind.Secondary, 42, "TextDim", 17) { ToolTip = "Refresh" };
            refresh.Click += b => _ = LoadAsync();

            ScrollViewer scroller = Ui.Scroller(stack);
            scroller.Padding = new Thickness(0, 0, 8, 0);
            return AdminUi.Panel("Users", "Search players, then temp ban, ban or unban them.", new FrameworkElement[] { search, refresh }, scroller);
        }

        private async Task LoadAsync()
        {
            int ticket = ++generation;
            try
            {
                string query = searchField.Value.Trim();
                ApiResult profilesResult = query.Length == 0 ? await SupabaseApi.ListProfilesAsync(60) : await SupabaseApi.SearchProfilesAsync(query);
                ApiResult bansResult = await SupabaseApi.AdminListBansAsync(session);
                ApiResult vipResult = await SupabaseApi.AdminListVipMembersAsync(session);
                if (ticket != generation) return;
                loaded = true;

                userList.Children.Clear();
                if (!profilesResult.Success)
                {
                    userList.Children.Add(Ui.Empty("users", "Could not load users", profilesResult.Message));
                    return;
                }

                Dictionary<string, BanRecord> bans = new Dictionary<string, BanRecord>(StringComparer.OrdinalIgnoreCase);
                string banNote = null;
                if (bansResult.Success)
                {
                    List<BanRecord> records = JsonConvert.DeserializeObject<List<BanRecord>>(bansResult.Data ?? "[]") ?? new List<BanRecord>();
                    foreach (BanRecord record in records)
                    {
                        if (record.IsActive && !string.IsNullOrWhiteSpace(record.Username)) bans[record.Username.Trim()] = record;
                    }
                }
                else
                {
                    banNote = bansResult.Message;
                }

                HashSet<string> vips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (vipResult.Success)
                {
                    List<VipMember> members = JsonConvert.DeserializeObject<List<VipMember>>(vipResult.Data ?? "[]") ?? new List<VipMember>();
                    foreach (VipMember member in members)
                    {
                        if (!string.IsNullOrWhiteSpace(member.Username)) vips.Add(member.Username.Trim());
                    }
                }

                if (banNote != null)
                {
                    TextBlock note = Ui.Text(banNote, 12.5, FontWeights.Medium, "Warn");
                    note.TextWrapping = TextWrapping.Wrap;
                    note.Margin = new Thickness(2, 0, 0, 12);
                    userList.Children.Add(note);
                }

                List<LauncherProfile> profiles = new List<LauncherProfile>();
                JArray rows = JArray.Parse(profilesResult.Data ?? "[]");
                foreach (JObject row in rows.OfType<JObject>()) profiles.Add(ProfileStore.FromJObject(row));

                if (profiles.Count == 0)
                {
                    userList.Children.Add(Ui.Empty("users", "No players found", "Try another name."));
                    return;
                }

                for (int i = 0; i < profiles.Count; i++)
                {
                    LauncherProfile profile = profiles[i];
                    BanRecord ban;
                    bans.TryGetValue(profile.Username ?? "", out ban);
                    userList.Children.Add(BuildRow(profile, ban, vips.Contains(profile.Username ?? ""), i));
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load users: " + ex.Message, false);
            }
        }

        private GlowSurface BuildRow(LauncherProfile profile, BanRecord ban, bool vip, int index)
        {
            GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 10) };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            AvatarView avatar = new AvatarView(44) { VerticalAlignment = VerticalAlignment.Center };
            avatar.SetProfile(profile);
            grid.Children.Add(avatar);

            StackPanel info = new StackPanel { Margin = new Thickness(14, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            StackPanel nameRow = new StackPanel { Orientation = Orientation.Horizontal };
            nameRow.Children.Add(Ui.Text(profile.DisplayLabel, 14.5, FontWeights.SemiBold, "Text"));
            if (vip)
            {
                Border vipPill = Ui.Pill("VIP", "Accent");
                vipPill.Margin = new Thickness(8, 0, 0, 0);
                nameRow.Children.Add(vipPill);
            }
            if (ban != null)
            {
                Border banPill = Ui.Pill(ban.IsPermanent ? "Banned" : "Temp banned", "Danger");
                banPill.Margin = new Thickness(8, 0, 0, 0);
                nameRow.Children.Add(banPill);
            }
            info.Children.Add(nameRow);
            string sub = "@" + profile.Username;
            if (ban != null) sub += "  -  " + ban.Summary + (string.IsNullOrWhiteSpace(ban.Reason) ? "" : "  -  " + ban.Reason);
            TextBlock subText = Ui.Text(sub, 12, FontWeights.Normal, "TextMute");
            subText.Margin = new Thickness(0, 3, 0, 0);
            info.Children.Add(subText);
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            string target = profile.Username;
            bool staff = AdminGate.IsAuthorized(target) || string.Equals(target, session.Username, StringComparison.OrdinalIgnoreCase);
            if (staff)
            {
                Border staffPill = Ui.Pill("Staff", "Danger");
                buttons.Children.Add(staffPill);
            }
            else if (ban != null)
            {
                FxButton unban = AdminUi.ConfirmAction("Unban", "check", BtnKind.Secondary, () => _ = UnbanAsync(target));
                buttons.Children.Add(unban);
            }
            else
            {
                FxButton temp = new FxButton("Temp ban", "clock", BtnKind.Secondary, 40, null, 16) { Margin = new Thickness(0, 0, 8, 0) };
                temp.Click += b => ShowBanDialog(profile, true);
                FxButton permanent = new FxButton("Ban", "ban", BtnKind.Danger, 40, null, 16);
                permanent.Click += b => ShowBanDialog(profile, false);
                buttons.Children.Add(temp);
                buttons.Children.Add(permanent);
            }
            Grid.SetColumn(buttons, 2);
            grid.Children.Add(buttons);

            row.Child = grid;
            Fx.Reveal(row, Math.Min(index, 10) * 30, 12);
            return row;
        }

        private async Task UnbanAsync(string target)
        {
            ApiResult result = await SupabaseApi.AdminUnbanUserAsync(session, target);
            if (!result.Success)
            {
                Toasts.Show(result.Message, false);
                return;
            }
            Toasts.Show("@" + target + " was unbanned.");
            await LoadAsync();
        }

        private void ShowBanDialog(LauncherProfile profile, bool temporary)
        {
            string target = profile.Username;
            int hours = 24;

            Grid overlay = new Grid { Background = new SolidColorBrush(AdminUi.DimColor) };
            GlowSurface card = new GlowSurface
            {
                Width = 520,
                Radius = 26,
                Padding = new Thickness(30, 28, 30, 26),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FillKey = "Surface"
            };

            StackPanel form = new StackPanel();
            TextBlock title = Ui.Text((temporary ? "Temp ban @" : "Ban @") + target, 22, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 0, 0, 6);
            form.Children.Add(title);
            TextBlock hint = Ui.Text(temporary ? "The player is signed out and cannot sign in until the ban ends." : "The player is signed out and can no longer sign in until you unban them.", 13, FontWeights.Normal, "TextDim");
            hint.TextWrapping = TextWrapping.Wrap;
            hint.TextTrimming = TextTrimming.None;
            hint.Margin = new Thickness(0, 0, 0, 20);
            form.Children.Add(hint);

            Field reason = new Field("info", "Reason shown to the player");
            reason.Limit(200);
            form.Children.Add(AdminUi.Labeled("REASON", reason));

            if (temporary)
            {
                Segmented duration = new Segmented(
                    new string[] { "1 hour", "6 hours", "1 day", "3 days", "7 days", "30 days" },
                    new string[] { "1", "6", "24", "72", "168", "720" },
                    "24",
                    value => hours = int.Parse(value),
                    34, 12);
                form.Children.Add(AdminUi.Labeled("DURATION", duration));
            }

            Grid buttons = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            FxButton confirm = new FxButton(temporary ? "Temp ban player" : "Ban player", temporary ? "clock" : "ban", BtnKind.Danger, 46);
            FxButton cancel = new FxButton("Cancel", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            Grid.SetColumn(cancel, 1);
            buttons.Children.Add(confirm);
            buttons.Children.Add(cancel);
            form.Children.Add(buttons);

            cancel.Click += b => modalHost.Children.Remove(overlay);
            confirm.Click += async b =>
            {
                string text = reason.Value.Trim();
                if (text.Length == 0)
                {
                    Toasts.Show("Write a reason first.", false);
                    Fx.Shake(card);
                    return;
                }

                confirm.IsEnabled = false;
                ApiResult result = await SupabaseApi.AdminBanUserAsync(session, target, text, temporary ? hours : 0);
                confirm.IsEnabled = true;
                if (!result.Success)
                {
                    Toasts.Show(result.Message, false);
                    return;
                }

                modalHost.Children.Remove(overlay);
                Toasts.Show("@" + target + (temporary ? " was temporarily banned." : " was banned."));
                await LoadAsync();
            };

            card.Child = form;
            overlay.Children.Add(card);
            modalHost.Children.Add(overlay);
            Fx.Reveal(card, 0, 20);
            if (Fx.On)
            {
                overlay.Opacity = 0;
                Fx.To(overlay, UIElement.OpacityProperty, 1, 200);
            }
        }
    }
}
