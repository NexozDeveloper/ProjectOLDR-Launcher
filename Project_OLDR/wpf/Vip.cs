using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Newtonsoft.Json;

namespace ProjectOLDR.Wpf
{
    internal static class VipLinks
    {
        public const string GamepassUrl = "https://www.roblox.com/fr/game-pass/2122404245/ProjectOLDR-VIP";

        public static bool Open(string url)
        {
            Uri uri;
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string IconFor(string category)
        {
            string value = (category ?? "").ToLowerInvariant();
            if (value.Contains("tool")) return "download";
            if (value.Contains("service")) return "bolt";
            return "sparkle";
        }
    }

    public sealed class VipView : View
    {
        private static readonly Regex RobloxName = new Regex("^[A-Za-z0-9_]{3,20}$");

        private readonly ShellView shell;
        private readonly Grid stage = new Grid();
        private Field robloxField;
        private FxButton continueButton;
        private TextBlock lockStatus;
        private GlowSurface lockCard;
        private int generation;
        private bool busy;

        public VipView(ShellView shell)
        {
            this.shell = shell;
            Children.Add(stage);
        }

        public override void OnShown()
        {
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            int ticket = ++generation;
            try
            {
                VipInfo info = await SupabaseApi.GetVipInfoAsync(shell.Username);
                if (ticket != generation) return;
                if (!info.Vip)
                {
                    ShowLocked();
                    return;
                }

                ApiResult result = await SupabaseApi.GetVipItemsAsync(shell.Username, shell.Password);
                if (ticket != generation) return;
                ShowMember(result, info);
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load VIP: " + ex.Message, false);
            }
        }

        private static Grid BuildPreview()
        {
            Grid preview = new Grid { Margin = new Thickness(0, 0, 6, 0), IsHitTestVisible = false };
            StackPanel list = new StackPanel();
            string[][] fakes = new string[][]
            {
                new string[] { "download", "Roblox Tool Pack", "Exclusive tools made for VIP members." },
                new string[] { "bolt", "Priority Service", "Faster help and early access to new features." },
                new string[] { "sparkle", "Exclusive Downloads", "Files and extras you cannot find anywhere else." },
                new string[] { "download", "Early Access Builds", "Try new builds before everyone else." },
                new string[] { "bolt", "Member Perks", "More perks are added by the team over time." }
            };
            foreach (string[] fake in fakes)
            {
                GlowSurface row = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 12) };
                StackPanel line = new StackPanel { Orientation = Orientation.Horizontal };
                GlowSurface badge = new GlowSurface { Width = 46, Height = 46, Radius = 14, AccentFill = true, StrokeKey = null };
                badge.Child = Icons.Create(fake[0], 22, "OnAccent");
                line.Children.Add(badge);
                StackPanel texts = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                texts.Children.Add(Ui.Text(fake[1], 16, FontWeights.Bold, "Text", true));
                texts.Children.Add(Ui.Text(fake[2], 13, FontWeights.Normal, "TextDim"));
                line.Children.Add(texts);
                row.Child = line;
                list.Children.Add(row);
            }
            preview.Children.Add(list);
            preview.Effect = new BlurEffect { Radius = 18, KernelType = KernelType.Gaussian };
            return preview;
        }

        private void ShowLocked()
        {
            stage.Children.Clear();
            stage.Children.Add(BuildPreview());

            lockCard = new GlowSurface
            {
                Width = 520,
                Radius = 28,
                Padding = new Thickness(34, 30, 34, 30),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                GlowSize = 420
            };

            StackPanel body = new StackPanel();
            GlowSurface badge = new GlowSurface { Width = 56, Height = 56, Radius = 18, AccentFill = true, StrokeKey = null, HorizontalAlignment = HorizontalAlignment.Center };
            badge.Child = Icons.Create("crown", 26, "OnAccent");
            body.Children.Add(badge);

            TextBlock title = Ui.Text("VIP", 26, FontWeights.Bold, "Text", true);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.Margin = new Thickness(0, 16, 0, 6);
            body.Children.Add(title);

            TextBlock info = Ui.Text("VIP Is Obtainable By Buying This Roblox Gamepass", 15, FontWeights.SemiBold, "TextDim");
            info.TextWrapping = TextWrapping.Wrap;
            info.TextTrimming = TextTrimming.None;
            info.TextAlignment = TextAlignment.Center;
            info.HorizontalAlignment = HorizontalAlignment.Center;
            body.Children.Add(info);

            FxButton gamepass = new FxButton("VIP Gamepass", "arrow", BtnKind.Primary, 46) { Margin = new Thickness(0, 22, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, MinWidth = 220 };
            gamepass.Click += b =>
            {
                if (!VipLinks.Open(VipLinks.GamepassUrl)) Toasts.Show("Could not open the gamepass page.", false);
            };
            body.Children.Add(gamepass);

            TextBlock remark = Ui.Text("Remark: You need to be 16 years old or older to obtain this gamepass", 12, FontWeights.Medium, "TextMute");
            remark.TextWrapping = TextWrapping.Wrap;
            remark.TextTrimming = TextTrimming.None;
            remark.TextAlignment = TextAlignment.Center;
            remark.HorizontalAlignment = HorizontalAlignment.Center;
            remark.Margin = new Thickness(0, 12, 0, 0);
            body.Children.Add(remark);

            if (Festive.EventActive)
            {
                TextBlock free = Ui.Text("Christmas event: open free gifts in the Gift tab to get VIP time.", 12.5, FontWeights.SemiBold, "Accent");
                free.TextWrapping = TextWrapping.Wrap;
                free.TextTrimming = TextTrimming.None;
                free.TextAlignment = TextAlignment.Center;
                free.HorizontalAlignment = HorizontalAlignment.Center;
                free.Margin = new Thickness(0, 14, 0, 0);
                body.Children.Add(free);
            }

            TextBlock already = Ui.Text("ALREADY BOUGHT IT? ENTER YOUR ROBLOX USERNAME", 11, FontWeights.SemiBold, "TextMute");
            already.Margin = new Thickness(2, 26, 0, 8);
            body.Children.Add(already);

            robloxField = new Field("user", "Roblox username");
            robloxField.Limit(20);
            robloxField.Submit += () => _ = ContinueAsync();
            body.Children.Add(robloxField);

            lockStatus = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            lockStatus.TextWrapping = TextWrapping.Wrap;
            lockStatus.TextTrimming = TextTrimming.None;
            lockStatus.Margin = new Thickness(2, 12, 0, 0);
            body.Children.Add(lockStatus);

            continueButton = new FxButton("Continue", "check", BtnKind.Secondary, 46) { Margin = new Thickness(0, 16, 0, 0) };
            continueButton.Click += b => _ = ContinueAsync();
            body.Children.Add(continueButton);

            lockCard.Child = body;
            stage.Children.Add(lockCard);
            Fx.Reveal(lockCard, 0, 20);
        }

        private void SetLockStatus(string text, string key)
        {
            if (lockStatus == null) return;
            lockStatus.Text = text;
            Ui.Tint(lockStatus, key);
        }

        private async Task ContinueAsync()
        {
            if (busy || robloxField == null) return;
            string roblox = robloxField.Value.Trim();
            if (!RobloxName.IsMatch(roblox))
            {
                SetLockStatus("Enter a valid Roblox username (3 to 20 letters, numbers or underscores).", "Warn");
                Fx.Shake(lockCard);
                return;
            }

            busy = true;
            continueButton.IsEnabled = false;
            SetLockStatus("Checking your gamepass with Roblox...", "TextMute");
            ApiResult result = await SupabaseApi.ClaimVipAsync(shell.Username, shell.Password, roblox);
            busy = false;
            continueButton.IsEnabled = true;

            if (!result.Success)
            {
                SetLockStatus(result.Message, "Danger");
                Fx.Shake(lockCard);
                return;
            }

            Toasts.Show("VIP unlocked. Thank you for your support!");
            await LoadAsync();
        }

        private static string VipNote(VipInfo info)
        {
            if (info.Permanent) return "Your VIP is permanent. Thank you for supporting Project OLDR.";
            DateTimeOffset? until = GiftStatus.ParseTime(info.ExpiresAt);
            if (!until.HasValue) return "Your VIP is active.";
            return "Your VIP is active until " + until.Value.ToLocalTime().ToString("MMM d, yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) + ". Get more free time in the Gift tab.";
        }

        private void ShowMember(ApiResult result, VipInfo info)
        {
            stage.Children.Clear();
            StackPanel page = new StackPanel();

            GlowSurface banner = new GlowSurface { Radius = 22, Padding = new Thickness(24), Margin = new Thickness(0, 0, 0, 18) };
            StackPanel bannerRow = new StackPanel { Orientation = Orientation.Horizontal };
            GlowSurface crown = new GlowSurface { Width = 50, Height = 50, Radius = 16, AccentFill = true, StrokeKey = null };
            crown.Child = Icons.Create("crown", 24, "OnAccent");
            bannerRow.Children.Add(crown);
            StackPanel bannerText = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            bannerText.Children.Add(Ui.Text("VIP Member", 20, FontWeights.Bold, "Text", true));
            bannerText.Children.Add(Ui.Text(VipNote(info), 13, FontWeights.Normal, "TextDim"));
            bannerRow.Children.Add(bannerText);
            banner.Child = bannerRow;
            page.Children.Add(banner);

            if (!result.Success)
            {
                page.Children.Add(Ui.Empty("info", "Could not load VIP content", result.Message));
            }
            else
            {
                List<VipItem> items;
                try
                {
                    items = JsonConvert.DeserializeObject<List<VipItem>>(result.Data ?? "[]") ?? new List<VipItem>();
                }
                catch
                {
                    items = new List<VipItem>();
                }

                if (items.Count == 0)
                {
                    page.Children.Add(Ui.Empty("crown", "No VIP content yet", "Tools and services for VIP members will show up here."));
                }
                else
                {
                    int index = 0;
                    foreach (IGrouping<string, VipItem> group in items.OrderBy(i => i.SortOrder).GroupBy(i => i.DisplayCategory, StringComparer.OrdinalIgnoreCase))
                    {
                        TextBlock caption = Ui.Text(group.Key.ToUpperInvariant(), 11, FontWeights.SemiBold, "TextMute");
                        caption.Margin = new Thickness(4, 6, 0, 10);
                        page.Children.Add(caption);
                        foreach (VipItem item in group)
                        {
                            GlowSurface card = BuildItemCard(item);
                            page.Children.Add(card);
                            Fx.Reveal(card, Math.Min(index, 8) * 50, 14);
                            index++;
                        }
                    }
                }
            }

            ScrollViewer scroller = Ui.Scroller(page);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            stage.Children.Add(scroller);
            Fx.Reveal(banner, 0, 12);
        }

        private static GlowSurface BuildItemCard(VipItem item)
        {
            GlowSurface card = new GlowSurface { Radius = 20, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 12), LiftAmount = 1 };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            GlowSurface badge = new GlowSurface { Width = 46, Height = 46, Radius = 14, AccentFill = true, StrokeKey = null, VerticalAlignment = VerticalAlignment.Top };
            badge.Child = Icons.Create(VipLinks.IconFor(item.Category), 22, "OnAccent");
            grid.Children.Add(badge);

            StackPanel texts = new StackPanel { Margin = new Thickness(16, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(Ui.Text(item.Title, 16, FontWeights.Bold, "Text", true));
            Border pill = Ui.Pill(item.DisplayCategory, "Accent");
            pill.Margin = new Thickness(10, 1, 0, 0);
            titleRow.Children.Add(pill);
            texts.Children.Add(titleRow);
            if (!string.IsNullOrWhiteSpace(item.Description))
            {
                TextBlock description = Ui.Text(item.Description, 13, FontWeights.Normal, "TextDim");
                description.TextWrapping = TextWrapping.Wrap;
                description.TextTrimming = TextTrimming.None;
                description.Margin = new Thickness(0, 6, 0, 0);
                texts.Children.Add(description);
            }
            Grid.SetColumn(texts, 1);
            grid.Children.Add(texts);

            if (!string.IsNullOrWhiteSpace(item.Url))
            {
                string label = string.IsNullOrWhiteSpace(item.ButtonLabel) ? "Open" : item.ButtonLabel.Trim();
                FxButton open = new FxButton(label, VipLinks.IconFor(item.Category) == "download" ? "download" : "arrow", BtnKind.Primary, 42, null, 16) { VerticalAlignment = VerticalAlignment.Center };
                string url = item.Url;
                open.Click += b =>
                {
                    if (!VipLinks.Open(url)) Toasts.Show("This link could not be opened.", false);
                };
                Grid.SetColumn(open, 2);
                grid.Children.Add(open);
            }

            card.Child = grid;
            return card;
        }
    }
}
