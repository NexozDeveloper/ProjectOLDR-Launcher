using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ProjectOLDR.Wpf
{
    public sealed class NewsView : View
    {
        private readonly StackPanel list = new StackPanel();
        private bool loaded;

        public NewsView()
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            FxButton refresh = new FxButton("Refresh", "refresh", BtnKind.Secondary, 42, "Text", 17) { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 6, 16) };
            refresh.Click += b => _ = LoadAsync();
            Children.Add(refresh);

            ScrollViewer scroller = Ui.Scroller(list);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            Grid.SetRow(scroller, 1);
            Children.Add(scroller);
        }

        public override void OnShown()
        {
            if (!loaded) _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                List<AnnouncementItem> items = await SupabaseApi.GetAnnouncementsAsync();
                loaded = true;
                list.Children.Clear();
                if (items == null || items.Count == 0)
                {
                    list.Children.Add(Ui.Empty("news", "Nothing here yet", "New announcements from the team will appear here."));
                    return;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    AnnouncementItem item = items[i];
                    GlowSurface card = new GlowSurface { Radius = 22, Padding = new Thickness(26), Margin = new Thickness(0, 0, 0, 14), LiftAmount = 2 };
                    StackPanel body = new StackPanel();

                    StackPanel head = new StackPanel { Orientation = Orientation.Horizontal };
                    GlowSurface badge = new GlowSurface { Width = 40, Height = 40, Radius = 13, AccentFill = true, StrokeKey = null };
                    badge.Child = Icons.Create("news", 20, "OnAccent");
                    head.Children.Add(badge);
                    StackPanel titles = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    titles.Children.Add(Ui.Text(item.Title, 18, FontWeights.Bold, "Text", true));
                    string meta = (string.IsNullOrWhiteSpace(item.Author) ? "OLDR Team" : item.Author) + "  -  " + Ui.FormatDate(item.CreatedAt);
                    titles.Children.Add(Ui.Text(meta, 12, FontWeights.Medium, "TextMute"));
                    head.Children.Add(titles);
                    body.Children.Add(head);

                    TextBlock text = Ui.Text(item.Body, 14, FontWeights.Normal, "TextDim");
                    text.TextWrapping = TextWrapping.Wrap;
                    text.TextTrimming = TextTrimming.None;
                    text.LineHeight = 22;
                    text.Margin = new Thickness(0, 16, 0, 0);
                    body.Children.Add(text);

                    card.Child = body;
                    list.Children.Add(card);
                    Fx.Reveal(card, Math.Min(i, 8) * 60, 18);
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load news: " + ex.Message, false);
            }
        }
    }

    public sealed class OptionRow : GlowSurface
    {
        public static readonly DependencyProperty FractionProperty = DependencyProperty.Register("Fraction", typeof(double), typeof(OptionRow),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly bool mine;
        private readonly bool allowed;
        private readonly double target;

        public event Action Picked;

        public OptionRow(string label, int votes, double fraction, bool mine, bool canVote)
        {
            this.mine = mine;
            allowed = canVote;
            target = fraction;
            Radius = 14;
            FillKey = "SurfaceHi";
            Height = 52;
            Padding = new Thickness(18, 0, 18, 0);
            Margin = new Thickness(0, 0, 0, 10);
            if (canVote)
            {
                Cursor = Cursors.Hand;
                LiftAmount = 1;
            }

            Grid row = new Grid { VerticalAlignment = VerticalAlignment.Center };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            if (mine)
            {
                FrameworkElement check = Icons.Create("check", 18, "Accent");
                check.Margin = new Thickness(0, 0, 10, 0);
                left.Children.Add(check);
            }
            left.Children.Add(Ui.Text(label, 14, mine ? FontWeights.Bold : FontWeights.Medium, "Text"));
            row.Children.Add(left);
            TextBlock count = Ui.Text(votes + (votes == 1 ? " vote" : " votes") + "  -  " + (int)Math.Round(fraction * 100) + "%", 12.5, FontWeights.SemiBold, "TextDim");
            Grid.SetColumn(count, 1);
            row.Children.Add(count);
            Child = row;

            Loaded += (s, e) => Fx.To(this, FractionProperty, target, 800, Fx.Out, 120);
            if (!Fx.On) SetValue(FractionProperty, target);
        }

        protected override void Overlay(DrawingContext dc, Rect rect)
        {
            double f = (double)GetValue(FractionProperty);
            if (f > 0.001)
            {
                Color a = Theme.AccentColor;
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(mine ? 96 : 48), a.R, a.G, a.B)), null, new Rect(rect.X, rect.Y, rect.Width * f, rect.Height));
            }
            base.Overlay(dc, rect);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!allowed) return;
            Action handler = Picked;
            if (handler != null) handler();
        }
    }

    public sealed class VotesView : View
    {
        private readonly ShellView shell;
        private readonly StackPanel list = new StackPanel();
        private bool loaded;
        private bool voting;

        public VotesView(ShellView shell)
        {
            this.shell = shell;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            FxButton refresh = new FxButton("Refresh", "refresh", BtnKind.Secondary, 42, "Text", 17) { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 6, 16) };
            refresh.Click += b => _ = LoadAsync();
            Children.Add(refresh);

            ScrollViewer scroller = Ui.Scroller(list);
            scroller.Padding = new Thickness(0, 0, 6, 0);
            Grid.SetRow(scroller, 1);
            Children.Add(scroller);
        }

        public override void OnShown()
        {
            if (!loaded) _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                List<VotePoll> polls = await SupabaseApi.GetVotesAsync(shell.Username);
                loaded = true;
                list.Children.Clear();
                if (polls == null || polls.Count == 0)
                {
                    list.Children.Add(Ui.Empty("chart", "No open votes", "Community polls will show up here."));
                    return;
                }

                for (int i = 0; i < polls.Count; i++)
                {
                    VotePoll poll = polls[i];
                    GlowSurface card = new GlowSurface { Radius = 22, Padding = new Thickness(26), Margin = new Thickness(0, 0, 0, 16) };
                    StackPanel body = new StackPanel();
                    Grid header = new Grid();
                    header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    TextBlock question = Ui.Text(poll.Question, 19, FontWeights.Bold, "Text", true);
                    question.TextWrapping = TextWrapping.Wrap;
                    question.TextTrimming = TextTrimming.None;
                    header.Children.Add(question);
                    if (poll.Ended)
                    {
                        Border endedPill = Ui.Pill("Vote ended", "Danger");
                        endedPill.Margin = new Thickness(14, 2, 0, 0);
                        endedPill.VerticalAlignment = VerticalAlignment.Top;
                        Grid.SetColumn(endedPill, 1);
                        header.Children.Add(endedPill);
                    }
                    body.Children.Add(header);
                    string status = poll.Ended ? (poll.MyVote >= 0 ? "  -  Vote ended  -  You voted" : "  -  Vote ended") : (poll.MyVote >= 0 ? "  -  You voted" : "  -  Tap an option to vote");
                    string meta = (string.IsNullOrWhiteSpace(poll.Author) ? "OLDR Team" : poll.Author) + "  -  " + Ui.FormatDate(poll.CreatedAt) + status;
                    TextBlock metaText = Ui.Text(meta, 12, FontWeights.Medium, "TextMute");
                    metaText.Margin = new Thickness(0, 5, 0, 18);
                    body.Children.Add(metaText);

                    int total = poll.Options.Sum(o => o.Votes);
                    bool canVote = poll.MyVote < 0 && !poll.Ended;
                    foreach (VoteOption option in poll.Options)
                    {
                        VoteOption captured = option;
                        double fraction = total == 0 ? 0 : (double)option.Votes / total;
                        OptionRow row = new OptionRow(option.Label, option.Votes, fraction, poll.MyVote == option.Index, canVote);
                        row.Picked += async () => await CastAsync(poll, captured);
                        body.Children.Add(row);
                    }

                    card.Child = body;
                    list.Children.Add(card);
                    Fx.Reveal(card, Math.Min(i, 6) * 70, 18);
                }
            }
            catch (Exception ex)
            {
                Toasts.Show("Could not load votes: " + ex.Message, false);
            }
        }

        private async Task CastAsync(VotePoll poll, VoteOption option)
        {
            if (voting) return;
            voting = true;
            try
            {
                ApiResult result = await SupabaseApi.CastVoteAsync(shell.Username, shell.Password, poll.Id, option.Index);
                Toasts.Show(result.Success ? "Vote recorded." : result.Message, result.Success);
                await LoadAsync();
            }
            finally
            {
                voting = false;
            }
        }
    }
}
