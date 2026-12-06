using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class Confirm : ChromelessWindow
    {
        public Confirm()
        {
            InitializeComponent();
        }

        public void SetData(string message, Models.ConfirmButtonType buttonType)
        {
            Message.Text = message;

            switch (buttonType)
            {
                case Models.ConfirmButtonType.OkCancel:
                    BtnYes.Content = "OK";
                    BtnNo.Content = "CANCEL";
                    break;
                case Models.ConfirmButtonType.YesNo:
                    BtnYes.Content = "YES";
                    BtnNo.Content = "NO";
                    break;
            }
        }

        public void SetWarning(string message)
        {
            Message.Text = message;
            BtnYes.IsVisible = false;
            BtnNo.Content = "OK";
        }

        private void Sure(object _1, RoutedEventArgs _2)
        {
            Close(true);
        }

        private void CloseWindow(object _1, RoutedEventArgs _2)
        {
            Close(false);
        }
    }
}
