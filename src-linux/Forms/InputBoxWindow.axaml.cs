using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using System.Threading.Tasks;

namespace Data_Package_Tool.Forms
{
    public partial class InputBoxWindow : Window
    {
        private readonly TaskCompletionSource<string> _tcs = new();

        private TextBlock promptText;
        private TextBox inputText;

        public Task<string> Result => _tcs.Task;

        public string WindowTitle { get; }

        public InputBoxWindow() : this("", "Prompt")
        {
        }

        public InputBoxWindow(string prompt, string title)
        {
            WindowTitle = title;
            DataContext = this;
            InitializeComponent();
            Title = title;
            promptText.Text = prompt;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            promptText = this.FindControl<TextBlock>("PromptText");
            inputText = this.FindControl<TextBox>("InputText");
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            var value = inputText.Text ?? "";
            _tcs.TrySetResult(value);
            Close(value);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            _tcs.TrySetResult(null);
            Close(null);
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _tcs.TrySetResult(null);
            base.OnClosed(e);
        }
    }
}
