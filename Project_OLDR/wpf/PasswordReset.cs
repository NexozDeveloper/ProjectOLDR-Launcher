using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ProjectOLDR.Wpf
{
    public sealed class PasswordResetOverlay : Grid
    {
        private readonly string username;
        private readonly Field currentField;
        private readonly Field newField;
        private readonly Field confirmField;
        private readonly TextBlock status;
        private readonly FxButton continueButton;
        private readonly GlowSurface card;
        private readonly Action close;
        private readonly Action done;
        private bool busy;

        public PasswordResetOverlay(string username, Action close, Action done)
        {
            this.username = username;
            this.close = close;
            this.done = done;
            Background = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0));

            card = new GlowSurface
            {
                Width = 460,
                Radius = 26,
                Padding = new Thickness(32),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel body = new StackPanel();
            GlowSurface badge = new GlowSurface { Width = 52, Height = 52, Radius = 16, AccentFill = true, StrokeKey = null, HorizontalAlignment = HorizontalAlignment.Left };
            badge.Child = Icons.Create("lock", 24, "OnAccent");
            body.Children.Add(badge);

            TextBlock title = Ui.Text("Reset password", 24, FontWeights.Bold, "Text", true);
            title.Margin = new Thickness(0, 20, 0, 4);
            body.Children.Add(title);

            TextBlock sub = Ui.Text("Enter your current password, then choose a new one. You will be signed out and will need to sign in again.", 13.5, FontWeights.Normal, "TextDim");
            sub.TextWrapping = TextWrapping.Wrap;
            sub.Margin = new Thickness(0, 0, 0, 22);
            body.Children.Add(sub);

            currentField = new Field("lock", "Current password", true);
            newField = new Field("lock", "New password", true);
            confirmField = new Field("lock", "Confirm new password", true);
            currentField.Limit(128);
            newField.Limit(128);
            confirmField.Limit(128);
            body.Children.Add(AdminUi.Labeled("CURRENT PASSWORD", currentField));
            body.Children.Add(AdminUi.Labeled("NEW PASSWORD", newField));
            body.Children.Add(AdminUi.Labeled("CONFIRM NEW PASSWORD", confirmField));

            currentField.Submit += () => newField.Focus2();
            newField.Submit += () => confirmField.Focus2();
            confirmField.Submit += Submit;

            status = Ui.Text("", 12.5, FontWeights.Medium, "TextMute");
            status.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(status);

            Grid buttons = new Grid { Margin = new Thickness(0, 20, 0, 0) };
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            continueButton = new FxButton("Continue", "arrow", BtnKind.Primary, 46);
            continueButton.Click += b => Submit();
            FxButton cancel = new FxButton("Cancel", null, BtnKind.Secondary, 46) { Margin = new Thickness(12, 0, 0, 0) };
            cancel.Click += b => this.close();
            Grid.SetColumn(cancel, 1);
            buttons.Children.Add(continueButton);
            buttons.Children.Add(cancel);
            body.Children.Add(buttons);

            card.Child = body;
            Children.Add(card);
            Fx.Reveal(card, 0, 24);
            if (Fx.On)
            {
                Opacity = 0;
                Fx.To(this, OpacityProperty, 1, 200);
            }
            Loaded += (s, e) => currentField.Focus2();
        }

        private void Fail(string message)
        {
            status.Text = message;
            Ui.Tint(status, "Danger");
            Fx.Shake(card);
        }

        private async void Submit()
        {
            if (busy) return;

            string current = currentField.Value;
            string next = newField.Value;
            string confirm = confirmField.Value;

            if (current.Length == 0)
            {
                Fail("Enter your current password.");
                return;
            }
            if (next.Length < 6 || next.Length > 128)
            {
                Fail("The new password must contain between 6 and 128 characters.");
                return;
            }
            if (next != confirm)
            {
                Fail("The new passwords do not match.");
                return;
            }
            if (next == current)
            {
                Fail("The new password must be different from the current one.");
                return;
            }

            busy = true;
            continueButton.IsEnabled = false;
            status.Text = "Updating your password...";
            Ui.Tint(status, "Warn");

            ApiResult result = await SupabaseApi.ChangePasswordAsync(username, current, next);

            busy = false;
            continueButton.IsEnabled = true;

            if (!result.Success)
            {
                Fail(result.Message);
                return;
            }

            done();
        }
    }
}
