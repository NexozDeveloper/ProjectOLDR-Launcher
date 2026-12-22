using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using ProjectOLDR.UI;

namespace ProjectOLDR
{
    public class AnnouncementsForm : Form
    {
        private FlowLayoutPanel listFlow;
        private Label statusLabel;
        private System.Windows.Forms.Timer refreshTimer;
        private bool refreshing;

        public AnnouncementsForm()
        {
            BuildUI();

            Shown += async (s, e) =>
            {
                await RefreshAsync();
                refreshTimer = new System.Windows.Forms.Timer { Interval = 10000 };
                refreshTimer.Tick += async (ts, te) => await RefreshAsync();
                refreshTimer.Start();
            };

            FormClosed += (s, e) =>
            {
                if (refreshTimer == null) return;
                refreshTimer.Stop();
                refreshTimer.Dispose();
            };
        }

        private void BuildUI()
        {
            MainUi.SetupForm(this, "Project OLDR - Announcements", new Size(720, 620));
            Controls.Add(MainUi.CreateTitleBar(this, "Announcements"));

            Panel card = MainUi.CreateContainer(20, 68, 680, 520);
            card.Controls.Add(MainUi.CreateLabel("SERVER ANNOUNCEMENTS", 16, 16, 648, 20, MainUi.Small, MainUi.TextMuted));

            listFlow = new FlowLayoutPanel
            {
                Location = new Point(16, 44),
                Size = new Size(648, 438),
                BackColor = Color.Transparent,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            card.Controls.Add(listFlow);

            statusLabel = MainUi.CreateLabel("Loading announcements...", 16, 492, 648, 20, MainUi.Caption, MainUi.TextMuted);
            card.Controls.Add(statusLabel);

            Controls.Add(card);
        }

        private async Task RefreshAsync()
        {
            if (refreshing || IsDisposed) return;
            refreshing = true;
            try
            {
                List<AnnouncementItem> items = await SupabaseApi.GetAnnouncementsAsync();
                if (IsDisposed) return;
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => Render(items)));
                    return;
                }
                Render(items);
            }
            finally
            {
                refreshing = false;
            }
        }

        private void Render(List<AnnouncementItem> items)
        {
            listFlow.Controls.Clear();
            if (items.Count == 0)
            {
                Panel empty = MainUi.CreateCard(630, 90);
                empty.Location = new Point(0, 0);
                empty.Controls.Add(MainUi.CreateLabel("No announcements yet.", 16, 34, 598, 24, MainUi.Regular, MainUi.TextMuted));
                listFlow.Controls.Add(empty);
                SetStatus("0 announcement(s)", MainUi.TextMuted);
                return;
            }

            foreach (AnnouncementItem item in items)
            {
                Panel row = MainUi.CreateCard(630, 118);
                row.Margin = new Padding(0, 0, 0, 10);
                row.Controls.Add(MainUi.CreateLabel(item.Title, 16, 12, 598, 26, MainUi.BodyStrong, MainUi.TextPrimary));

                string meta = (item.Author ?? "").ToUpperInvariant() + "  -  " + FormatDate(item.CreatedAt);
                row.Controls.Add(MainUi.CreateLabel(meta, 16, 38, 598, 18, MainUi.Small, MainUi.TextMuted));

                string body = string.IsNullOrWhiteSpace(item.Body) ? "No message." : item.Body;
                row.Controls.Add(MainUi.CreateLabel(body, 16, 62, 598, 44, MainUi.Caption, MainUi.TextSecondary));
                listFlow.Controls.Add(row);
            }

            SetStatus(items.Count + " announcement(s)", MainUi.TextMuted);
        }

        private static string FormatDate(string raw)
        {
            DateTime value;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out value))
                return value.ToLocalTime().ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);
            return raw ?? "";
        }

        private void SetStatus(string text, Color color)
        {
            if (statusLabel == null || IsDisposed) return;
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }
    }
}
