using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Helpers;
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;

namespace Data_Package_Tool.Forms
{
    /// <summary>
    /// Interaction logic for FileAttachmentWPF.axaml
    /// </summary>
    public partial class FileAttachmentWPF : UserControl
    {
        public string FileName
        {
            get { return fileNameLb.Text; }
            set { fileNameLb.Text = value; }
        }
        public string Url { get; set; }

        public FileAttachmentWPF()
        {
            InitializeComponent();
        }

        private void fileNameLb_Tapped(object sender, TappedEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = this.Url,
                UseShellExecute = true
            });
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            string fileSize = "Unknown size";

            try
            {
                var res = await DRequest.RequestAsync(HttpMethod.Head, this.Url, null, null, false);
                switch(res.response.StatusCode)
                {
                    case HttpStatusCode.OK:
                        long size = (long)res.response.Content.Headers.ContentLength;
                        fileSize = Util.SizeSuffix(size, 2);
                        break;
                    case HttpStatusCode.NotFound:
                        fileSize = "Attachment deleted";
                        fileNameLb.Foreground = new SolidColorBrush(Color.FromArgb(255, 190, 53, 53));
                        break;
                    default:
                        break;
                }
            }
            catch (Exception) { }

            fileSizeLb.Text = fileSize;
        }
    }
}
