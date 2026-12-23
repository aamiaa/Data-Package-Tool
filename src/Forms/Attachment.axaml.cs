using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class Attachment : UserControl
    {
        private DAttachment SelectedAttachment;
        public Attachment(DAttachment attachment)
        {
            InitializeComponent();
            SelectedAttachment = attachment;

            if(SelectedAttachment.Message.Channel.IsDM())
            {
                copyUserIdToolStripMenuItem.IsEnabled = true;
                viewUserToolStripMenuItem.IsEnabled = true;
                openDmSELFBOTToolStripMenuItem.IsEnabled = true;
            }

            if(SelectedAttachment.Message.Channel.Guild != null)
            {
                copyGuildIdToolStripMenuItem.IsEnabled = true;
            }
        }

        public async Task LoadImageAsync()
        {
            try
            {
                imagePb.Source = await Util.DownloadImageAsync(this.SelectedAttachment.Url, 400);
            } catch (Exception)
            {
                errorLb.IsVisible = true;
            }
        }

        private void imagePb_Click(object sender, TappedEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = SelectedAttachment.Url,
                UseShellExecute = true
            });
        }

        private async void jumpToMessageToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var link = SelectedAttachment.Message.GetMessageLink();
                Discord.LaunchDiscordProtocol($"channels/{link}");
            }
            catch (Exception ex)
            {
                await Util.MsgBoxErr(ex.Message);
            }
        }

        private async void copyChannelIdToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await Util.CopyText(SelectedAttachment.Message.Channel.Id);
        }

        private async void copyGuildIdToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await Util.CopyText(SelectedAttachment.Message.Channel.Guild.Id);
        }

        private async void copyUserIdToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await Util.CopyText(SelectedAttachment.Message.Channel.DMRecipientId);
        }

        private async void viewUserToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Discord.LaunchDiscordProtocol($"users/{SelectedAttachment.Message.Channel.DMRecipientId}");
            } catch(Exception ex)
            {
                await Util.MsgBoxErr(ex.Message);
            }
        }

        private async void openDmSELFBOTToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            string userId = SelectedAttachment.Message.Channel.DMRecipientId;
            string channelId = SelectedAttachment.Message.Channel.Id;
            if (Main.DataPackage.ChannelsMap[channelId].HasDuplicates)
            {
                await Util.MsgBoxWarn(Consts.DuplicateDMWarning);
            }

            if(await Discord.OpenDMFlowAsync(userId, SelectedAttachment.Message.Channel.Id))
            {
                Discord.LaunchDiscordProtocol($"channels/@me/{channelId}");
            }
        }
    }
}
