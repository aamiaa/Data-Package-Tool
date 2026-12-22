using Avalonia.Controls;
using Data_Package_Tool.Forms;
using System;
using System.Threading.Tasks;

namespace Data_Package_Tool.Helpers
{
    public enum MsgBoxButtons
    {
        OK,
        OKCancel,
        YesNo,
        YesNoCancel
    }

    public enum MsgBoxResult
    {
        None,
        OK,
        Cancel,
        Yes,
        No
    }

    public enum MsgBoxKind
    {
        Info,
        Warning,
        Error,
        Question
    }

    public class Util
    {
        public static async Task<MsgBoxResult> MsgBoxAsync(string msg, string title = "Data Package Tool", MsgBoxButtons btns = MsgBoxButtons.OK, MsgBoxKind kind = MsgBoxKind.Info)
        {
            var window = new MsgBoxWindow(msg, title, btns, kind);
            var owner = App.MainWindow;

            if (owner != null && owner.IsVisible)
            {
                return await window.ShowDialog<MsgBoxResult>(owner);
            }

            window.Show();
            return await window.Result;
        }

        public static Task<MsgBoxResult> MsgBoxInfoAsync(string msg, string title = "Information", MsgBoxButtons btns = MsgBoxButtons.OK)
            => MsgBoxAsync(msg, title, btns, MsgBoxKind.Info);

        public static Task<MsgBoxResult> MsgBoxWarnAsync(string msg, string title = "Warning", MsgBoxButtons btns = MsgBoxButtons.OK)
            => MsgBoxAsync(msg, title, btns, MsgBoxKind.Warning);

        public static Task<MsgBoxResult> MsgBoxErrAsync(string msg, string title = "Error", MsgBoxButtons btns = MsgBoxButtons.OK)
            => MsgBoxAsync(msg, title, btns, MsgBoxKind.Error);

        public static async Task<string> InputBoxAsync(string prompt, string title = "Prompt")
        {
            var window = new InputBoxWindow(prompt, title);
            var owner = App.MainWindow;

            if (owner != null && owner.IsVisible)
            {
                return await window.ShowDialog<string>(owner);
            }

            window.Show();
            return await window.Result;
        }

        public static void SetClipboard(string text)
        {
            var clipboard = App.MainWindow?.Clipboard;
            if (clipboard != null)
            {
                _ = clipboard.SetTextAsync(text);
            }
        }

        public static void OpenUrl(string url)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
                }
                else if (OperatingSystem.IsMacOS())
                {
                    System.Diagnostics.Process.Start("open", url);
                }
                else
                {
                    System.Diagnostics.Process.Start("xdg-open", url);
                }
            }
            catch (Exception ex)
            {
                _ = MsgBoxErrAsync($"Couldn't open link:\n{ex.Message}");
            }
        }

        // https://stackoverflow.com/a/14488941
        static readonly string[] SizeSuffixes = { "bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB" };
        public static string SizeSuffix(Int64 value, int decimalPlaces = 1)
        {
            if (decimalPlaces < 0) { throw new ArgumentOutOfRangeException("decimalPlaces"); }
            if (value < 0) { return "-" + SizeSuffix(-value, decimalPlaces); }
            if (value == 0) { return string.Format("{0:n" + decimalPlaces + "} bytes", 0); }

            int mag = (int)Math.Log(value, 1024);
            decimal adjustedSize = (decimal)value / (1L << (mag * 10));

            if (Math.Round(adjustedSize, decimalPlaces) >= 1000)
            {
                mag += 1;
                adjustedSize /= 1024;
            }

            return string.Format("{0:n" + decimalPlaces + "} {1}",
                adjustedSize,
                SizeSuffixes[mag]);
        }
    }
}
