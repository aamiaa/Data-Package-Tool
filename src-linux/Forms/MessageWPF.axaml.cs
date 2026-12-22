using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Forms;
using Data_Package_Tool.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class MessageWPF : UserControl
    {
        private DUser Recipient;
        private DMessage Message;

        private Border rootGrid;
        private Image avatarImg;
        private TextBlock usernameLb;
        private TextBlock dateLb;
        private TextBlock metadataLb;
        private SelectableTextBlock contentLb;
        private StackPanel attachmentsPanel;

        private MenuItem goToMessageMi;
        private MenuItem viewUserMi;
        private MenuItem openDMMi;
        private MenuItem copyMessageMi;
        private MenuItem copyUserIdMi;
        private MenuItem copyMessageIdMi;
        private MenuItem copyChannelIdMi;
        private MenuItem copyGuildIdMi;
        private MenuItem viewInGuildsTab;
        private MenuItem deleteMessageMi;
        private MenuItem fetchInfoMi;

        public MessageWPF()
        {
            InitializeComponent();

            this.DataContextChanged += (_, _) =>
            {
                if (this.DataContext is DMessage message)
                {
                    LoadMessageData(message);
                }
            };
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);

            rootGrid = this.FindControl<Border>("RootGrid");
            avatarImg = this.FindControl<Image>("AvatarImg");
            usernameLb = this.FindControl<TextBlock>("UsernameLb");
            dateLb = this.FindControl<TextBlock>("DateLb");
            metadataLb = this.FindControl<TextBlock>("MetadataLb");
            contentLb = this.FindControl<SelectableTextBlock>("ContentLb");
            attachmentsPanel = this.FindControl<StackPanel>("AttachmentsPanel");

            goToMessageMi = this.FindControl<MenuItem>("GoToMessageMi");
            viewUserMi = this.FindControl<MenuItem>("ViewUserMi");
            openDMMi = this.FindControl<MenuItem>("OpenDMMi");
            copyMessageMi = this.FindControl<MenuItem>("CopyMessageMi");
            copyUserIdMi = this.FindControl<MenuItem>("CopyUserIdMi");
            copyMessageIdMi = this.FindControl<MenuItem>("CopyMessageIdMi");
            copyChannelIdMi = this.FindControl<MenuItem>("CopyChannelIdMi");
            copyGuildIdMi = this.FindControl<MenuItem>("CopyGuildIdMi");
            viewInGuildsTab = this.FindControl<MenuItem>("ViewInGuildsTab");
            deleteMessageMi = this.FindControl<MenuItem>("DeleteMessageMi");
            fetchInfoMi = this.FindControl<MenuItem>("FetchInfoMi");
        }

        private void ResetProperties()
        {
            viewUserMi.IsEnabled = false;
            openDMMi.IsEnabled = false;
            copyUserIdMi.IsEnabled = false;
            copyGuildIdMi.IsEnabled = false;
            fetchInfoMi.IsVisible = false;
        }

        private void UpdateMetadata()
        {
            var channel = this.Message.Channel;
            string metadata = "Channel: ";
            if (channel.Name != null)
            {
                if (channel.IsDM() || channel.IsGroupDM() || channel.IsVoice())
                {
                    metadata += channel.Name;
                }
                else
                {
                    metadata += $"#{channel.Name}";
                }
            }
            else if (channel.IsDM())
            {
                viewUserMi.IsEnabled = true;
                openDMMi.IsEnabled = true;
                copyUserIdMi.IsEnabled = true;

                if (this.Recipient.Username != null)
                {
                    metadata += $"DMs with {this.Recipient.Tag}";
                }
                else if (this.Recipient.IsDeletedUser)
                {
                    fetchInfoMi.IsVisible = true;
                    metadata += $"DMs with Unknown Deleted User (channel {channel.Id})";
                }
                else
                {
                    metadata += $"DMs with {this.Recipient.Id}";
                }
            }
            else if(channel.FallbackName != null)
            {
                metadata += $"{channel.FallbackName} ({channel.Id})";
            }
            else
            {
                metadata += $"unknown ({channel.Id}, {(channel.IsGroupDM() ? "Group DM" : channel.IsDM() ? "DM" : "Text Channel")})";
            }

            if (channel.Guild != null)
            {
                copyGuildIdMi.IsEnabled = true;
                viewInGuildsTab.IsEnabled = true;

                metadata += ", Guild: ";
                if (channel.Guild.Name != null)
                {
                    metadata += channel.Guild.Name;
                }
                else
                {
                    metadata += $"unknown ({channel.Guild.Id})";
                }
            }

            if (this.Message.Attachments.Count > 0)
            {
                metadata += $", {this.Message.Attachments.Count} attachments";
            }

            metadataLb.Text = metadata;
        }

        public void LoadMessageData(DMessage message)
        {
            this.Message = message;
            ResetProperties();

            if (message.Channel.IsDM())
            {
                string recipientId = message.Channel.DMRecipientId;
                Main.DataPackage.UsersMap.TryGetValue(recipientId, out this.Recipient);

                if (this.Recipient == null)
                {
                    this.Recipient = new DUser
                    {
                        Id = recipientId
                    };
                }

                if(this.Recipient.IsDeletedUser)
                {
                    int idx = Properties.Settings.Default.ResolvedDeletedUsers.IndexOf(message.Channel.Id);
                    if(idx != -1)
                    {
                        this.Recipient.Id = Properties.Settings.Default.ResolvedDeletedUsers[idx + 1];
                    }
                }
            }

            // Set username
            usernameLb.Text = Main.DataPackage.User.DisplayName ?? Main.DataPackage.User.Tag;

            // Set avatar
            avatarImg.Source = Main.DataPackage.User.AvatarImage;

            // Set metadata
            UpdateMetadata();

            // Set content and timestamp
            ParseAndSet(message.Content);
            dateLb.Text = message.Timestamp.ToShortDateString() + " " + message.Timestamp.ToShortTimeString();

            deleteMessageMi.IsEnabled = !message.IsDeleted;
            SetDeletedClass(message.IsDeleted);
        }

        private void ParseAndSet(string content)
        {
            contentLb.Text = content ?? "";
            attachmentsPanel.Children.Clear();

            if (Message.Attachments.Count == 0) return;

            foreach (var attachment in Message.Attachments)
            {
                if (attachment.IsImage)
                {
                    var img = new Image
                    {
                        MaxWidth = 400,
                        MaxHeight = 300,
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                        Cursor = new Cursor(StandardCursorType.Hand),
                        Source = Discord.LoadingAnim
                    };

                    img.PointerPressed += (s, e) =>
                    {
                        Util.OpenUrl(attachment.Url);
                    };

                    attachmentsPanel.Children.Add(img);
                    _ = LoadAttachmentImageAsync(img, attachment);
                }
                else
                {
                    attachmentsPanel.Children.Add(new FileAttachmentWPF(attachment));
                }
            }
        }

        private static async Task LoadAttachmentImageAsync(Image img, DAttachment attachment)
        {
            if (Discord.AttachmentsCache.ContainsKey(attachment.Id))
            {
                img.Source = Discord.AttachmentsCache[attachment.Id];
                return;
            }

            try
            {
                var bitmap = await ImageLoader.LoadAsync(attachment.Url);
                Discord.AttachmentsCache[attachment.Id] = bitmap;
                img.Source = bitmap;
            }
            catch (Exception) { }
        }

        private void GoToMessageMi_Click(object sender, RoutedEventArgs e)
        {
            if(this.Message.Channel.HasDuplicates)
            {
                _ = Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            try
            {
                var link = this.Message.GetMessageLink();
                Discord.LaunchDiscordProtocol($"channels/{link}");
            }
            catch (Exception ex)
            {
                _ = Util.MsgBoxErrAsync(ex.Message);
            }
        }

        private void ViewUserMi_Click(object sender, RoutedEventArgs e)
        {
            if(this.Recipient.IsDeletedUser)
            {
                _ = Util.MsgBoxErrAsync(Consts.UnknownDeletedUserId);
                return;
            }
            if (this.Message.Channel.HasDuplicates)
            {
                _ = Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            try
            {
                Discord.LaunchDiscordProtocol($"users/{this.Recipient.Id}");
            }
            catch (Exception ex)
            {
                _ = Util.MsgBoxErrAsync(ex.Message);
            }
        }

        private void CopyMessageMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(this.Message.Content ?? "");
        }

        private void CopyChannelIdMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(this.Message.Channel.Id);
        }

        private void CopyUserIdMi_Click(object sender, RoutedEventArgs e)
        {
            if (this.Recipient.IsDeletedUser)
            {
                _ = Util.MsgBoxErrAsync(Consts.UnknownDeletedUserId);
                return;
            }

            Util.SetClipboard(this.Recipient.Id);
        }

        private void CopyGuildIdMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(this.Message.Channel.Guild.Id);
        }

        private async void OpenDMMi_Click(object sender, RoutedEventArgs e)
        {
            if (this.Recipient.IsDeletedUser)
            {
                await Util.MsgBoxErrAsync(Consts.UnknownDeletedUserId);
                return;
            }
            if (this.Message.Channel.HasDuplicates)
            {
                await Util.MsgBoxWarnAsync(Consts.DuplicateDMWarning);
            }

            string userId = this.Recipient.Id;
            if (await Discord.OpenDMFlowAsync(userId, this.Message.Channel.Id))
            {
                GoToMessageMi_Click(sender, e);
            }
        }

        private async void DeleteMessageMi_Click(object sender, RoutedEventArgs e)
        {
            if (await Discord.DeleteMessageFlowAsync(this.Message))
            {
                deleteMessageMi.IsEnabled = false;
                SetDeletedClass(true);
            }
        }

        private void SetDeletedClass(bool value)
        {
            if (value) rootGrid.Classes.Add("deleted");
            else rootGrid.Classes.Remove("deleted");
        }

        private void ViewInGuildsTab_Click(object sender, RoutedEventArgs e)
        {
            App.MainWindow?.JumpToGuild(this.Message.Channel.Guild.Id);
        }

        private async void FetchInfoMi_Click(object sender, RoutedEventArgs e)
        {
            if (Discord.UserToken == null)
            {
                await Util.MsgBoxErrAsync(Consts.MissingTokenError);
                return;
            }
            if (!Discord.ValidateToken(Discord.UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErrAsync(Consts.InvalidTokenError);
                return;
            }
            await DHeaders.Init();

            var res = await DRequest.RequestAsync(HttpMethod.Get, $"https://discord.com/api/v9/channels/{this.Message.Channel.Id}", new Dictionary<string, string>
            {
                {"Authorization", Discord.UserToken}
            });

            if (res.response.StatusCode == HttpStatusCode.OK)
            {
                DUser recipient = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(res.body).recipients[0].ToObject<DUser>();
                this.Recipient = recipient;
                UpdateMetadata();

                Properties.Settings.Default.ResolvedDeletedUsers.AddRange(new string[] { this.Message.Channel.Id, recipient.Id });
                Properties.Settings.Default.Save();
            }
            else
            {
                await Util.MsgBoxErrAsync($"Status code {res.response.StatusCode} - {res.body}");
                return;
            }
        }

        private void CopyMessageIdMi_Click(object sender, RoutedEventArgs e)
        {
            Util.SetClipboard(this.Message.Id);
        }
    }
}
