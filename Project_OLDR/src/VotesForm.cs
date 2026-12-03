using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using ProjectOLDR.UI;

namespace ProjectOLDR
{
    public class VotesForm : Form
    {
        private sealed class VoteOptionButton : Button
        {
            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool Selected { get; set; }

            public VoteOptionButton(string text, int x, int y, int width, int height)
            {
                Text = text;
                Location = new Point(x, y);
                Size = new Size(width, height);
                Font = MainUi.Small;
                FlatStyle = FlatStyle.Flat;
                BackColor = Color.Transparent;
                ForeColor = MainUi.TextPrimary;
                Cursor = Cursors.Hand;
                FlatAppearance.BorderSize = 0;
                FlatAppearance.MouseDownBackColor = Color.Transparent;
                FlatAppearance.MouseOverBackColor = Color.Transparent;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

                Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                    Color fill = Selected ? MainUi.Success : MainUi.SurfaceHighlight;
                    Color border = Selected ? MainUi.Success : MainUi.BorderColor;
                    Color textColor = Selected ? Color.FromArgb(10, 10, 10) : MainUi.TextPrimary;

                    using (GraphicsPath path = MainUi.GetRoundedPath(rect, 6))
                    using (SolidBrush brush = new SolidBrush(fill))
                    {
                        e.Graphics.FillPath(brush, path);
                        using (Pen pen = new Pen(border, 1f))
                        {
                            e.Graphics.DrawPath(pen, path);
                        }
                    }

                    TextRenderer.DrawText(e.Graphics, Text, Font,
                        new Rectangle(10, 0, Width - 20, Height), textColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                };
            }
        }

        private readonly string username;
        private readonly string password;
        private FlowLayoutPanel listFlow;
        private Label statusLabel;
        private System.Windows.Forms.Timer refreshTimer;
        private bool refreshing;

        public VotesForm(string currentUsername, string currentPassword)
        {
            username = currentUsername ?? "";
            password = currentPassword ?? "";
            BuildUI();

            Shown += async (s, e) =>
            {
                await RefreshAsync();
                refreshTimer = new System.Windows.Forms.Timer { Interval = 12000 };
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
            MainUi.SetupForm(this, "Project OLDR - Votes", new Size(720, 620));
            Controls.Add(MainUi.CreateTitleBar(this, "Votes"));

            Panel card = MainUi.CreateContainer(20, 68, 680, 520);
            card.Controls.Add(MainUi.CreateLabel("SERVER VOTES", 16, 16, 648, 20, MainUi.Small, MainUi.TextMuted));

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

            statusLabel = MainUi.CreateLabel("Loading votes...", 16, 492, 648, 20, MainUi.Caption, MainUi.TextMuted);
            card.Controls.Add(statusLabel);

            Controls.Add(card);
        }

        private async Task RefreshAsync()
        {
            if (refreshing || IsDisposed) return;
            refreshing = true;
            try
            {
                List<VotePoll> polls = await SupabaseApi.GetVotesAsync(username);
                if (IsDisposed) return;
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => Render(polls)));
                    return;
                }
                Render(polls);
            }
            finally
            {
                refreshing = false;
            }
        }

        private void Render(List<VotePoll> polls)
        {
            listFlow.Controls.Clear();
            if (polls.Count == 0)
            {
                Panel empty = MainUi.CreateCard(630, 90);
                empty.Location = new Point(0, 0);
                empty.Controls.Add(MainUi.CreateLabel("No server votes yet.", 16, 34, 598, 24, MainUi.Regular, MainUi.TextMuted));
                listFlow.Controls.Add(empty);
                SetStatus("0 vote(s)", MainUi.TextMuted);
                return;
            }

            foreach (VotePoll poll in polls)
            {
                int optionCount = Math.Max(1, poll.Options.Count);
                int height = 62 + optionCount * 38 + 12;
                Panel row = MainUi.CreateCard(630, height);
                row.Margin = new Padding(0, 0, 0, 10);
                row.Controls.Add(MainUi.CreateLabel(poll.Question, 16, 12, 598, 26, MainUi.BodyStrong, MainUi.TextPrimary));

                string meta = (poll.Author ?? "").ToUpperInvariant() + "  -  " + FormatDate(poll.CreatedAt);
                row.Controls.Add(MainUi.CreateLabel(meta, 16, 38, 598, 18, MainUi.Small, MainUi.TextMuted));

                int y = 62;
                foreach (VoteOption option in poll.Options)
                {
                    VoteOptionButton optionButton = new VoteOptionButton(
                        option.Label + "    " + option.Votes + " vote" + (option.Votes == 1 ? "" : "s"),
                        16, y, 598, 32)
                    {
                        Selected = option.Index == poll.MyVote
                    };
                    string pollId = poll.Id;
                    int optionIndex = option.Index;
                    optionButton.Click += async (s, e) => await CastAsync(pollId, optionIndex);
                    row.Controls.Add(optionButton);
                    y += 38;
                }

                listFlow.Controls.Add(row);
            }

            SetStatus(polls.Count + " vote(s)", MainUi.TextMuted);
        }

        private async Task CastAsync(string pollId, int optionIndex)
        {
            ApiResult result = await SupabaseApi.CastVoteAsync(username, password, pollId, optionIndex);
            if (!result.Success)
            {
                SetStatus(result.Message, MainUi.Danger);
                return;
            }
            await RefreshAsync();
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
