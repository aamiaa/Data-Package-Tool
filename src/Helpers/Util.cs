using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Data_Package_Tool.Classes;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Data_Package_Tool.Helpers
{
    public class Util
    {
        public static Window ActiveWindow
        {
            get => Application.Current.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop ? desktop.Windows[^1] : null;
        }

        public static Task CopyText(string text)
        {
            return ActiveWindow.Clipboard.SetTextAsync(text);
        }

        public static async Task<Bitmap> DownloadImageAsync(string url, int? height = null)
        {
            var bytes = await DRequest.client.GetByteArrayAsync(url);
            return await Task.Run(() =>
            {
                using var stream = new MemoryStream(bytes);
                return height == null ? new Bitmap(stream) : Bitmap.DecodeToHeight(stream, (int)height);
            });
        }

        public static Task<DialogResult> MsgBox(string msg, string title = "Data Package Tool", MessageBoxButtons btns = MessageBoxButtons.OK)
        {
            return MessageBox.Show(msg, title, btns);
        }

        public static Task<DialogResult> MsgBoxInfo(string msg, string title = "Information", MessageBoxButtons btns = MessageBoxButtons.OK)
        {
            return MessageBox.Show(msg, title, btns);
        }

        public static Task<DialogResult> MsgBoxWarn(string msg, string title = "Warning", MessageBoxButtons btns = MessageBoxButtons.OK)
        {
            return MessageBox.Show(msg, title, btns);
        }

        public static Task<DialogResult> MsgBoxErr(string msg, string title = "Error", MessageBoxButtons btns = MessageBoxButtons.OK)
        {
            return MessageBox.Show(msg, title, btns);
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
