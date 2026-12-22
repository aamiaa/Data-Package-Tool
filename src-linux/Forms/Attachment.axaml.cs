using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class Attachment : UserControl
    {
        private readonly DAttachment SelectedAttachment;
        private MenuItem copyUserIdMi;
        private MenuItem viewUserMi;
        private MenuItem openDmMi;
        private MenuItem copyGuildIdMi;
        private Image imagePb;

        public Attachment() : this(null)
        {
        }

        public Attachment(DAttachment attachment)
        {
            SelectedAttachment = attachment;
            DataContext = attachment;
            InitializeComponent();

            if (attachment == null) return;

            if (SelectedAttachment.Message.Channel.IsDM())
            {
                copyUserIdMi.IsEnabled = true;
                viewUserMi.IsEnabled = true;
                openDmMi.IsEnabled = true;
            }

            if (SelectedAttachment.Message.Channel.Guild != null)
            {
                copyGuildIdMi.IsEnabled = true;
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            imagePb = this.FindControl<Image>("ImagePb");
            copyUserIdMi = this.FindControl<MenuItem>("CopyUserIdMi");
            viewUserMi = this.FindControl<MenuItem>("ViewUserMi");
            openDmMi = this.FindControl<MenuItem>("OpenDmMi");
            copyGuildIdMi = this.FindControl<MenuItem>("CopyGuildIdMi");
        }

        public async Task LoadImageAsync()
        {
            if (SelectedAttachment == null) return;

            try
            {
                imagePb.Source = await ImageLoader.LoadAsync(SelectedAttachment.Url);
            }
            catch (Exception)
            {
            }
        }

        private void ImagePb_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (SelectedAttachment != null)
            {
                Util.OpenUrl(SelectedAttachment.Url);
            }
        }

        private void JumpToMessageMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            try
            {
                var link = SelectedAttachment.Message.GetMessageLink();
                Discord.LaunchDiscordProtocol($"channels/{link}");
            }
            catch (Exception ex)
            {
                _ = Util.MsgBoxErrAsync(ex.Message);
            }
        }

        private void CopyChannelIdMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            Util.SetClipboard(SelectedAttachment.Message.Channel.Id);
        }

        private void CopyGuildIdMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            Util.SetClipboard(SelectedAttachment.Message.Channel.Guild.Id);
        }

        private void CopyUserIdMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            Util.SetClipboard(SelectedAttachment.Message.Channel.DMRecipientId);
        }

        private void ViewUserMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            try
            {
                Discord.LaunchDiscordProtocol($"users/{SelectedAttachment.Message.Channel.DMRecipientId}");
            }
            catch (Exception ex)
            {
                _ = Util.MsgBoxErrAsync(ex.Message);
            }
        }

        private async void OpenDmMi_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            string userId = SelectedAttachment.Message.Channel.DMRecipientId;
            string channelId = SelectedAttachment.Message.Channel.Id;
            if (Main.DataPackage.ChannelsMap[channelId].HasDuplicates)
            {
                await Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            if (await Discord.OpenDMFlowAsync(userId, SelectedAttachment.Message.Channel.Id))
            {
                Discord.LaunchDiscordProtocol($"channels/@me/{channelId}");
            }
        }
    }
}
