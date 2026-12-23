using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using static Data_Package_Tool.Forms.DmsListWPF;

namespace Data_Package_Tool.Forms
{
    /// <summary>
    /// Interaction logic for DmWPF.axaml
    /// </summary>
    public partial class DmWPF : UserControl
    {
        public string UserId
        {
            get { return GetValue(UserIdProperty); }
            set { SetValue(UserIdProperty, value); }
        }

        public static readonly StyledProperty<string> UserIdProperty =
            AvaloniaProperty.Register<DmWPF, string>(nameof(UserId));

        public string ChannelId
        {
            get { return GetValue(ChannelIdProperty); }
            set { SetValue(ChannelIdProperty, value); }
        }

        public static readonly StyledProperty<string> ChannelIdProperty =
            AvaloniaProperty.Register<DmWPF, string>(nameof(ChannelId));

        public string Note
        {
            get { return GetValue(NoteProperty); }
            set { SetValue(NoteProperty, value); }
        }

        public static readonly StyledProperty<string> NoteProperty =
            AvaloniaProperty.Register<DmWPF, string>(nameof(Note));

        public bool UnknownId
        {
            get { return GetValue(UnknownIdProperty); }
            set { SetValue(UnknownIdProperty, value); }
        }

        public static readonly StyledProperty<bool> UnknownIdProperty =
            AvaloniaProperty.Register<DmWPF, bool>(nameof(UnknownId));

        public DmWPF()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (this.DataContext is DmsListEntry entry)
            {
                _ = entry.LoadAvatarAsync();
            }
        }

        private async Task<DUser> FetchUserFromChannel(string channelId)
        {
            if (Discord.UserToken == null)
            {
                await Util.MsgBoxErr(Consts.MissingTokenError);
                return null;
            }
            if (!Discord.ValidateToken(Discord.UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.InvalidTokenError);
                return null;
            }

            await DHeaders.Init();

            var res = await DRequest.RequestAsync(HttpMethod.Get, $"https://discord.com/api/v9/channels/{channelId}", new Dictionary<string, string>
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
                await Util.MsgBoxErr($"Status code {res.response.StatusCode} - {res.body}");
                return null;
            }
        }

        private async Task<DUser> FetchUserFromLookup(string userId)
        {
            if (Discord.BotToken == null)
            {
                await Util.MsgBoxErr(Consts.MissingBotTokenError);
                return null;
            }
            if (!Discord.ValidateToken(Discord.BotToken))
            {
                await Util.MsgBoxErr(Consts.InvalidBotTokenError);
                return null;
            }
            if (Discord.ValidateToken(Discord.BotToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.WrongTokenType);
                return null;
            }

            var res = await DRequest.RequestAsync(HttpMethod.Get, $"https://discord.com/api/v9/users/{userId}", new Dictionary<string, string>
            {
                {"Authorization", $"Bot {Discord.BotToken}"}
            }, null, false);

            if (res.response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                DUser recipient = Newtonsoft.Json.JsonConvert.DeserializeObject<DUser>(res.body);
                return recipient;
            } else
            {
                await Util.MsgBoxErr($"Status code {res.response.StatusCode} - {res.body}");
                return null;
            }
        }

        private async void fetchBtn_Click(object sender, RoutedEventArgs e)
        {
            DmsListEntry DataContext = this.DataContext as DmsListEntry;
            DUser recipient;
               
            if(this.UnknownId)
            {
                recipient = await FetchUserFromChannel(this.ChannelId);
            } else
            {
                recipient = await FetchUserFromLookup(this.UserId);
            }

            if (recipient != null)
            {
                DataContext.UserId = recipient.Id;
                DataContext.Username = recipient.Tag;
                if (recipient.AvatarHash != null)
                {
                    DataContext.AvatarURL = recipient.AvatarURL;
                    _ = DataContext.LoadAvatarAsync();
                } else
                {
                    DataContext.Avatar = new DUser() { Id = recipient.Id, Discriminator = "0" }.GetDefaultAvatarBitmap();
                }
                DataContext.CanFetch = false;

                // Now that we know the id, do what we couldn't do before
                if(this.UnknownId)
                {
                    // Check if there's a note
                    DataContext.Note = Main.DataPackage.User.Notes.ContainsKey(recipient.Id) ? Main.DataPackage.User.Notes[recipient.Id] : "";

                    // Perform the duplicate channels check
                    var dmChannels = Main.DataPackage.Channels.Where(x => x.IsDM()).OrderByDescending(o => Int64.Parse(o.Id)).ToList();
                    foreach (var dmChannel in dmChannels)
                    {
                        if (dmChannel.Id == this.ChannelId) continue; // Don't count self as a duplicate

                        string recipientId = dmChannel.DMRecipientId;
                        if(recipientId == this.UserId)
                        {
                            dmChannel.HasDuplicates = true;
                            Main.DataPackage.ChannelsMap[this.ChannelId].HasDuplicates = true;
                        }
                    }

                    // Save the user id in settings for reuse
                    Properties.Settings.Default.ResolvedDeletedUsers.AddRange(new string[] {this.ChannelId, recipient.Id});
                    Properties.Settings.Default.Save();

                    DataContext.UnknownId = false;
                }
            }
        }

        private async void openDmBtn_Click(object sender, RoutedEventArgs e)
        {
            if(this.UnknownId)
            {
                await Util.MsgBoxErr(Consts.UnknownDeletedUserId);
                return;
            }

            if (Main.DataPackage.ChannelsMap[this.ChannelId].HasDuplicates)
            {
                await Util.MsgBoxWarn(Consts.DuplicateDMWarning);
            }

            if (await Discord.OpenDMFlowAsync(this.UserId, this.ChannelId))
            {
                Discord.LaunchDiscordProtocol($"channels/@me/{this.ChannelId}");
            }
        }

        private async void copyUserIdMi_Click(object sender, RoutedEventArgs e)
        {
            if (this.UnknownId)
            {
                await Util.MsgBoxErr(Consts.UnknownDeletedUserId);
                return;
            }

            await Util.CopyText(this.UserId);
        }

        private async void copyChannelIdMi_Click(object sender, RoutedEventArgs e)
        {
            await Util.CopyText(this.ChannelId);
        }

        private async void copyNoteMi_Click(object sender, RoutedEventArgs e)
        {
            await Util.CopyText(this.Note);
        }

        private async void viewUserMi_Click(object sender, RoutedEventArgs e)
        {
            if (Main.DataPackage.ChannelsMap[this.ChannelId].HasDuplicates)
            {
                await Util.MsgBoxWarn(Consts.DuplicateDMWarning);
            }

            try
            {
                Discord.LaunchDiscordProtocol($"users/{this.UserId}");
            }
            catch (Exception ex)
            {
                await Util.MsgBoxErr(ex.Message);
            }
        }
    }
}
