using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Data_Package_Tool.Helpers;

namespace Data_Package_Tool
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new Main();
            }

            Dispatcher.UIThread.UnhandledException += async (s, e) =>
            {
                e.Handled = true;
                await Util.MsgBoxErr(e.Exception.Message);
            };

            base.OnFrameworkInitializationCompleted();
        }
    }
}
