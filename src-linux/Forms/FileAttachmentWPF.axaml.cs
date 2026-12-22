using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace Data_Package_Tool.Forms
{
    public partial class FileAttachmentWPF : UserControl
    {
        private readonly DAttachment attachment;
        private Image iconImg;
        private TextBlock fileNameLb;
        private TextBlock fileSizeLb;

        public FileAttachmentWPF() : this(null)
        {
        }

        public FileAttachmentWPF(DAttachment attachment)
        {
            this.attachment = attachment;
            DataContext = attachment;
            InitializeComponent();

            if (attachment != null)
            {
                fileNameLb.Text = attachment.FileName;
                _ = LoadFileSizeAsync();
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            iconImg = this.FindControl<Image>("IconImg");
            fileNameLb = this.FindControl<TextBlock>("FileNameLb");
            fileSizeLb = this.FindControl<TextBlock>("FileSizeLb");
            iconImg.Source = Assets.FileIcon;
        }

        private async Task LoadFileSizeAsync()
        {
            string fileSize = "Unknown size";
            bool isDeleted = false;

            try
            {
                var res = await DRequest.RequestAsync(HttpMethod.Head, attachment.Url, null, null, false);
                switch (res.response.StatusCode)
                {
                    case HttpStatusCode.OK:
                        long size = res.response.Content.Headers.ContentLength ?? 0;
                        fileSize = Util.SizeSuffix(size, 2);
                        break;
                    case HttpStatusCode.NotFound:
                        isDeleted = true;
                        fileSize = "Attachment deleted";
                        break;
                }
            }
            catch (Exception) { }

            fileSizeLb.Text = fileSize;
            if (isDeleted)
            {
                fileNameLb.Foreground = Avalonia.Media.Brushes.IndianRed;
            }
        }

        private void FileNameLb_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (attachment != null)
            {
                Util.OpenUrl(attachment.Url);
            }
        }
    }
}
