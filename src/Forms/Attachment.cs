using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Security.Policy;
using System.Threading.Tasks;
using System.Windows.Forms;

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
                copyUserIdToolStripMenuItem.Enabled = true;
                viewUserToolStripMenuItem.Enabled = true;
                openDmSELFBOTToolStripMenuItem.Enabled = true;
            }

            if(SelectedAttachment.Message.Channel.Guild != null)
            {
                copyGuildIdToolStripMenuItem.Enabled = true;
            }
        }

        public async Task LoadImageAsync()
        {
            var client = new HttpClient();
            try
            {
                /*
                 * Apparently to load a remote PictureBox image the proper way, first
                 * you have to turn its bytes into a memory stream, then turn the
                 * memory stream into an image, and then keep a copy of it via new Bitmap()
                 * since otherwise the stream would have to be kept open.
                 * Amazing language.
                 */
                var bytes = await client.GetByteArrayAsync(this.SelectedAttachment.Url);
                using var ms = new MemoryStream(bytes);
                using var img = Image.FromStream(ms);
                imagePb.Image?.Dispose();
                imagePb.Image = new Bitmap(img);
            } catch (Exception)
            {
                imagePb.Image = imagePb.ErrorImage;
            }
        }

        private void imagePb_Click(object sender, EventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = SelectedAttachment.Url,
                UseShellExecute = true
            });
        }

        private void jumpToMessageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                var link = SelectedAttachment.Message.GetMessageLink();
                Discord.LaunchDiscordProtocol($"channels/{link}");
            }
            catch (Exception ex)
            {
                Util.MsgBoxErr(ex.Message);
            }
        }

        private void copyChannelIdToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Clipboard.SetText(SelectedAttachment.Message.Channel.Id);
        }

        private void copyGuildIdToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Clipboard.SetText(SelectedAttachment.Message.Channel.Guild.Id);
        }

        private void copyUserIdToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Clipboard.SetText(SelectedAttachment.Message.Channel.DMRecipientId);
        }

        private void viewUserToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                Discord.LaunchDiscordProtocol($"users/{SelectedAttachment.Message.Channel.DMRecipientId}");
            } catch(Exception ex)
            {
                Util.MsgBoxErr(ex.Message);
            }
        }

        private async void openDmSELFBOTToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string userId = SelectedAttachment.Message.Channel.DMRecipientId;
            string channelId = SelectedAttachment.Message.Channel.Id;
            if (Main.DataPackage.ChannelsMap[channelId].HasDuplicates)
            {
                Util.MsgBoxWarn(Consts.DuplicateDMWarning);
            }

            if(await Discord.OpenDMFlowAsync(userId, SelectedAttachment.Message.Channel.Id))
            {
                Discord.LaunchDiscordProtocol($"channels/@me/{channelId}");
            }
        }
    }
}
