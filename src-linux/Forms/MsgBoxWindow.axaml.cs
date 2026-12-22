using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Helpers;
using System.Threading.Tasks;

namespace Data_Package_Tool.Forms
{
    public partial class MsgBoxWindow : Window
    {
        private readonly TaskCompletionSource<MsgBoxResult> _tcs = new();

        private TextBlock messageText;
        private TextBlock iconText;
        private Button okButton;
        private Button cancelButton;
        private Button yesButton;
        private Button noButton;

        public Task<MsgBoxResult> Result => _tcs.Task;

        public string WindowTitle { get; }

        public MsgBoxWindow() : this("", "Data Package Tool", MsgBoxButtons.OK, MsgBoxKind.Info)
        {
        }

        public MsgBoxWindow(string message, string title, MsgBoxButtons buttons, MsgBoxKind kind)
        {
            WindowTitle = title;
            DataContext = this;
            InitializeComponent();
            Title = title;
            messageText.Text = message;

            switch (kind)
            {
                case MsgBoxKind.Warning:
                    iconText.Text = "⚠";
                    iconText.Foreground = Avalonia.Media.Brushes.Gold;
                    break;
                case MsgBoxKind.Error:
                    iconText.Text = "✖";
                    iconText.Foreground = Avalonia.Media.Brushes.IndianRed;
                    break;
                case MsgBoxKind.Question:
                    iconText.Text = "?";
                    iconText.Foreground = Avalonia.Media.Brushes.CornflowerBlue;
                    break;
                default:
                    iconText.Text = "ℹ";
                    iconText.Foreground = Avalonia.Media.Brushes.CornflowerBlue;
                    break;
            }

            switch (buttons)
            {
                case MsgBoxButtons.OKCancel:
                    okButton.IsVisible = true;
                    cancelButton.IsVisible = true;
                    break;
                case MsgBoxButtons.YesNo:
                    yesButton.IsVisible = true;
                    noButton.IsVisible = true;
                    okButton.IsVisible = false;
                    break;
                case MsgBoxButtons.YesNoCancel:
                    yesButton.IsVisible = true;
                    noButton.IsVisible = true;
                    cancelButton.IsVisible = true;
                    okButton.IsVisible = false;
                    break;
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            messageText = this.FindControl<TextBlock>("MessageText");
            iconText = this.FindControl<TextBlock>("IconText");
            okButton = this.FindControl<Button>("OkButton");
            cancelButton = this.FindControl<Button>("CancelButton");
            yesButton = this.FindControl<Button>("YesButton");
            noButton = this.FindControl<Button>("NoButton");
        }

        private void OkButton_Click(object sender, RoutedEventArgs e) => CloseResult(MsgBoxResult.OK);
        private void CancelButton_Click(object sender, RoutedEventArgs e) => CloseResult(MsgBoxResult.Cancel);
        private void YesButton_Click(object sender, RoutedEventArgs e) => CloseResult(MsgBoxResult.Yes);
        private void NoButton_Click(object sender, RoutedEventArgs e) => CloseResult(MsgBoxResult.No);

        private void CloseResult(MsgBoxResult result)
        {
            _tcs.TrySetResult(result);
            Close(result);
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _tcs.TrySetResult(MsgBoxResult.None);
            base.OnClosed(e);
        }
    }
}
