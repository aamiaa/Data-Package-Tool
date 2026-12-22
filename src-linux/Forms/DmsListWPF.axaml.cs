using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Data_Package_Tool.Forms
{
    public partial class DmsListWPF : UserControl
    {
        public class DmsListEntry : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;
            private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }

            private string UserIdValue;
            public string UserId
            {
                get => this.UserIdValue;
                set
                {
                    this.UserIdValue = value;
                    NotifyPropertyChanged();
                }
            }

            public string ChannelId { get; set; }

            private string UsernameValue;
            public string Username
            {
                get => this.UsernameValue;
                set
                {
                    this.UsernameValue = value;
                    NotifyPropertyChanged();
                }
            }

            private Avalonia.Media.Imaging.Bitmap AvatarValue;
            public Avalonia.Media.Imaging.Bitmap Avatar
            {
                get => this.AvatarValue;
                set
                {
                    this.AvatarValue = value;
                    NotifyPropertyChanged();
                }
            }

            public string Date { get; set; }
            public int MessagesCount { get; set; }

            private string NoteValue;
            public string Note
            {
                get => this.NoteValue;
                set
                {
                    this.NoteValue = value;
                    NotifyPropertyChanged();
                }
            }

            private bool CanFetchValue;
            public bool CanFetch
            {
                get => this.CanFetchValue;
                set
                {
                    this.CanFetchValue = value;
                    NotifyPropertyChanged();
                }
            }

            private bool UnknownIdValue;
            public bool UnknownId
            {
                get => this.UnknownIdValue;
                set
                {
                    this.UnknownIdValue = value;
                    NotifyPropertyChanged();
                }
            }
        }

        public ObservableCollection<DmsListEntry> DirectMessages { get; set; } = new ObservableCollection<DmsListEntry>();

        private ListBox mainList;

        public DmsListWPF()
        {
            InitializeComponent();
            this.DataContext = this;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            mainList = this.FindControl<ListBox>("MainList");
        }

        public void DisplayMessages(DUser user, List<DChannel> channels)
        {
            DirectMessages.Clear();

            foreach (var channel in channels)
            {
                var recipientId = channel.DMRecipientId;
                Main.DataPackage.UsersMap.TryGetValue(recipientId, out var recipientUser);

                var avatar = recipientUser != null
                    ? recipientUser.GetDefaultAvatarBitmapImage()
                    : new DUser { Id = recipientId, Discriminator = "0" }.GetDefaultAvatarBitmapImage();

                bool isDeletedUser = recipientId == Consts.DeletedUserId;

                // Get saved id, if exists
                if (isDeletedUser)
                {
                    int idx = Properties.Settings.Default.ResolvedDeletedUsers.IndexOf(channel.Id);
                    if (idx != -1)
                    {
                        recipientId = Properties.Settings.Default.ResolvedDeletedUsers[idx + 1];
                        isDeletedUser = false;
                    }
                }

                var entry = new DmsListEntry
                {
                    UserId = isDeletedUser ? "???" : recipientId,
                    ChannelId = channel.Id,
                    Username = isDeletedUser ? "(Deleted User)" : recipientUser != null ? recipientUser.Tag : "(Unknown User)",
                    Avatar = avatar,
                    Date = Discord.SnowflakeToTimestap(channel.Id).ToShortDateString(),
                    MessagesCount = channel.Messages.Count,
                    Note = user.Notes != null && user.Notes.ContainsKey(recipientId) ? user.Notes[recipientId] : "",
                    CanFetch = true,
                    UnknownId = isDeletedUser
                };

                DirectMessages.Add(entry);

                // Load the real avatar asynchronously, if the user has one.
                if (recipientUser != null && recipientUser.AvatarHash != null)
                {
                    var userUrl = recipientUser.AvatarURL;
                    _ = LoadAvatarAsync(entry, userUrl);
                }
            }
        }

        private static async Task LoadAvatarAsync(DmsListEntry entry, string url)
        {
            try
            {
                entry.Avatar = await ImageLoader.LoadAsync(url);
            }
            catch (Exception) { }
        }

        private int currentColumn = 1;

        private void NameLb_PointerPressed(object sender, Avalonia.Input.PointerPressedEventArgs e)
        {
            if (currentColumn != 0)
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.OrderBy(x => x.Username));
            }
            else
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.Reverse());
            }

            currentColumn = 0;
            mainList.ItemsSource = DirectMessages;
        }

        private void FirstDmDateLb_PointerPressed(object sender, Avalonia.Input.PointerPressedEventArgs e)
        {
            if(currentColumn != 1)
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.OrderByDescending(x => Int64.Parse(x.ChannelId)));
            } else
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.Reverse());
            }

            currentColumn = 1;
            mainList.ItemsSource = DirectMessages;
        }

        private void YourMessagesLb_PointerPressed(object sender, Avalonia.Input.PointerPressedEventArgs e)
        {
            if (currentColumn != 2)
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.OrderByDescending(x => x.MessagesCount));
            }
            else
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages.Reverse());
            }

            currentColumn = 2;
            mainList.ItemsSource = DirectMessages;
        }

        private void NoteLb_PointerPressed(object sender, Avalonia.Input.PointerPressedEventArgs e)
        {
            if (currentColumn != 3)
            {
                // Grab the ones which contain notes -> sort them -> append the ones which don't contain notes
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages
                    .Where(x => x.Note != "")
                    .OrderBy(x => x.Note)
                    .Concat(DirectMessages
                        .Where(x => x.Note == "")
                        .OrderByDescending(x => Int64.Parse(x.ChannelId)) // Reset the order of the rest to default
                    )
                );
            }
            else
            {
                DirectMessages = new ObservableCollection<DmsListEntry>(DirectMessages
                    .Where(x => x.Note != "")
                    .Reverse()
                    .Concat(DirectMessages.Where(x => x.Note == ""))
                );
            }

            currentColumn = 3;
            mainList.ItemsSource = DirectMessages;
        }
    }
}
