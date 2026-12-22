using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using static Data_Package_Tool.Forms.DmsListWPF;

namespace Data_Package_Tool.Forms
{
    public partial class DmWPF : UserControl
    {
        public DmWPF()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private DmsListEntry Entry => this.DataContext as DmsListEntry;

        private async Task<DUser> FetchUserFromChannel(string channelId)
        {
            if (Discord.UserToken == null)
            {
                await Util.MsgBoxErrAsync(Consts.MissingTokenError);
                return null;
            }
            if (!Discord.ValidateToken(Discord.UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErrAsync(Consts.InvalidTokenError);
                return null;
            }

            await DHeaders.Init();

            var res = await DRequest.RequestAsync(HttpMethod.Get, $"https://discord.com/api/v9/channels/{channelId}", new System.Collections.Generic.Dictionary<string, string>
            {
                {"Authorization", Discord.UserToken}
            });

            if (res.response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                DUser recipient = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(res.body).recipients[0].ToObject<DUser>();
                return recipient;
            }
            else
            {
                await Util.MsgBoxErrAsync($"Status code {res.response.StatusCode} - {res.body}");
                return null;
            }
        }

        private async Task<DUser> FetchUserFromLookup(string userId)
        {
            if (Discord.BotToken == null)
            {
                await Util.MsgBoxErrAsync(Consts.MissingBotTokenError);
                return null;
            }
            if (!Discord.ValidateToken(Discord.BotToken))
            {
                await Util.MsgBoxErrAsync(Consts.InvalidBotTokenError);
                return null;
            }
            if (Discord.ValidateToken(Discord.BotToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErrAsync(Consts.WrongTokenType);
                return null;
            }

            var res = await DRequest.RequestAsync(HttpMethod.Get, $"https://discord.com/api/v9/users/{userId}", new System.Collections.Generic.Dictionary<string, string>
            {
                {"Authorization", $"Bot {Discord.BotToken}"}
            }, null, false);

            if (res.response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                DUser recipient = Newtonsoft.Json.JsonConvert.DeserializeObject<DUser>(res.body);
                return recipient;
            } else
            {
                await Util.MsgBoxErrAsync($"Status code {res.response.StatusCode} - {res.body}");
                return null;
            }
        }

        private async void FetchBtn_Click(object sender, RoutedEventArgs e)
        {
            var entry = Entry;
            DUser recipient;

            if (this.UnknownId)
            {
                recipient = await FetchUserFromChannel(entry.ChannelId);
            } else
            {
                recipient = await FetchUserFromLookup(entry.UserId);
            }

            if (recipient != null)
            {
                entry.UserId = recipient.Id;
                entry.Username = recipient.Tag;
                if (recipient.AvatarHash != null)
                {
                    entry.Avatar = await ImageLoader.LoadAsync(recipient.AvatarURL);
                } else
                {
                    entry.Avatar = recipient.GetDefaultAvatarBitmapImage();
                }
                entry.CanFetch = false;

                // Now that we know the id, do what we couldn't do before
                if (this.UnknownId)
                {
                    // Check if there's a note
                    entry.Note = Main.DataPackage.User.Notes != null && Main.DataPackage.User.Notes.ContainsKey(recipient.Id)
                        ? Main.DataPackage.User.Notes[recipient.Id]
                        : "";

                    // Perform the duplicate channels check
                    var dmChannels = Main.DataPackage.Channels.Where(x => x.IsDM()).OrderByDescending(o => Int64.Parse(o.Id)).ToList();
                    foreach (var dmChannel in dmChannels)
                    {
                        if (dmChannel.Id == entry.ChannelId) continue; // Don't count self as a duplicate

                        string recipientId = dmChannel.DMRecipientId;
                        if (recipientId == entry.UserId)
                        {
                            dmChannel.HasDuplicates = true;
                            Main.DataPackage.ChannelsMap[entry.ChannelId].HasDuplicates = true;
                        }
                    }

                    // Save the user id in settings for reuse
                    Properties.Settings.Default.ResolvedDeletedUsers.AddRange(new string[] { entry.ChannelId, recipient.Id });
                    Properties.Settings.Default.Save();

                    entry.UnknownId = false;
                }
            }
        }

        private bool UnknownId => Entry != null && Entry.UnknownId;

        private async void OpenDmBtn_Click(object sender, RoutedEventArgs e)
        {
            var entry = Entry;
            if (entry.UnknownId)
            {
                await Util.MsgBoxErrAsync(Consts.UnknownDeletedUserId);
                return;
            }

            if (Main.DataPackage.ChannelsMap[entry.ChannelId].HasDuplicates)
            {
                await Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            if (await Discord.OpenDMFlowAsync(entry.UserId, entry.ChannelId))
            {
                Discord.LaunchDiscordProtocol($"channels/@me/{entry.ChannelId}");
            }
        }

        private void CopyUserIdMi_Click(object sender, RoutedEventArgs e)
        {
            if (Entry.UnknownId)
            {
                _ = Util.MsgBoxErrAsync(Consts.UnknownDeletedUserId);
                return;
            }

            Util.SetClipboard(Entry.UserId);
        }

        private void CopyChannelIdMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(Entry.ChannelId);
        }

        private void CopyNoteMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(Entry.Note ?? "");
        }

        private void ViewUserMi_Click(object sender, RoutedEventArgs e)
        {
            if (Main.DataPackage.ChannelsMap[Entry.ChannelId].HasDuplicates)
            {
                _ = Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            try
            {
                Discord.LaunchDiscordProtocol($"users/{Entry.UserId}");
            }
            catch (Exception ex)
            {
                _ = Util.MsgBoxErrAsync(ex.Message);
            }
        }
    }
}
