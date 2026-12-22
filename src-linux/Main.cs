using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Forms;
using Data_Package_Tool.Helpers;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class Main : Window
    {
        public static DataPackage DataPackage = new DataPackage();

        private static readonly int MaxSearchResults = 500;

        private TabControl tabControl1;
        private TabItem loadTb, messagesTab, imagesTab, serversTab, dmsTab, settingsTab;
        private TextBlock loadingLb;
        private Button loadFileBtn;
        private ProgressBar progressBar1;
        private TextBox searchTb;
        private Button searchBtn, searchOptionsBtn, messagesPrevBtn, messagesNextBtn, massDeleteBtn;
        private TextBlock resultsCountLb;
        private MessageListWPF messageList;
        private Button imagesPrevBtn, imagesNextBtn;
        private TextBlock imagesCountLb;
        private WrapPanel imagesPanel;
        private ListBox serversLv;
        private StackPanel serversStatusPanel;
        private TextBlock serversStatusLb;
        private ProgressBar serversPb;
        private DmsListWPF dmsList;
        private RadioButton defaultRb, stableRb, ptbRb, canaryRb, developmentRb, phoenixRb, webStableRb, webPtbRb, webCanaryRb;
        private TextBox userTokenTb, botTokenTb;
        private CheckBox checkForUpdatesCb;

        private DispatcherTimer loadTimer;
        private DispatcherTimer searchTimer;
        private DispatcherTimer massDeleteTimer;

        private sealed class ServerRow
        {
            public string Date { get; set; }
            public string Id { get; set; }
            public string Name { get; set; }
            public string JoinType { get; set; }
            public string Location { get; set; }
            public string Invites { get; set; }
        }

        private List<ServerRow> serverRows = new();

        public Main()
        {
            InitializeComponent();

            loadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            loadTimer.Tick += LoadTimer_Tick;

            searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            searchTimer.Tick += SearchTimer_Tick;

            massDeleteTimer = new DispatcherTimer();
            massDeleteTimer.Tick += MassDeleteTimer_Tick;

            for (int i = 0; i <= 5; i++)
            {
                Discord.DefaultAvatars.Add(Assets.Load($"{i}.png"));
            }
            Discord.LoadingAnim = Assets.LoadingAnim;

            var settings = Properties.Settings.Default;

            switch (settings.UseDiscordInstance)
            {
                case "default": defaultRb.IsChecked = true; break;
                case "stable": stableRb.IsChecked = true; break;
                case "ptb": ptbRb.IsChecked = true; break;
                case "canary": canaryRb.IsChecked = true; break;
                case "development": developmentRb.IsChecked = true; break;
                case "phoenix": phoenixRb.IsChecked = true; break;
                case "web_stable": webStableRb.IsChecked = true; break;
                case "web_ptb": webPtbRb.IsChecked = true; break;
                case "web_canary": webCanaryRb.IsChecked = true; break;
            }

            checkForUpdatesCb.IsChecked = settings.CheckForUpdates;

            Opened += Main_Opened;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);

            tabControl1 = this.FindControl<TabControl>("TabControl1");
            loadTb = this.FindControl<TabItem>("LoadTb");
            messagesTab = this.FindControl<TabItem>("MessagesTab");
            imagesTab = this.FindControl<TabItem>("ImagesTab");
            serversTab = this.FindControl<TabItem>("ServersTab");
            dmsTab = this.FindControl<TabItem>("DmsTab");
            settingsTab = this.FindControl<TabItem>("SettingsTab");

            loadingLb = this.FindControl<TextBlock>("LoadingLb");
            loadFileBtn = this.FindControl<Button>("LoadFileBtn");
            progressBar1 = this.FindControl<ProgressBar>("ProgressBar1");

            searchTb = this.FindControl<TextBox>("SearchTb");
            searchBtn = this.FindControl<Button>("SearchBtn");
            searchOptionsBtn = this.FindControl<Button>("SearchOptionsBtn");
            messagesPrevBtn = this.FindControl<Button>("MessagesPrevBtn");
            messagesNextBtn = this.FindControl<Button>("MessagesNextBtn");
            massDeleteBtn = this.FindControl<Button>("MassDeleteBtn");
            resultsCountLb = this.FindControl<TextBlock>("ResultsCountLb");
            messageList = this.FindControl<MessageListWPF>("MessageList");

            imagesPrevBtn = this.FindControl<Button>("ImagesPrevBtn");
            imagesNextBtn = this.FindControl<Button>("ImagesNextBtn");
            imagesCountLb = this.FindControl<TextBlock>("ImagesCountLb");
            imagesPanel = this.FindControl<WrapPanel>("ImagesPanel");

            serversLv = this.FindControl<ListBox>("ServersLv");
            serversStatusPanel = this.FindControl<StackPanel>("ServersStatusPanel");
            serversStatusLb = this.FindControl<TextBlock>("ServersStatusLb");
            serversPb = this.FindControl<ProgressBar>("ServersPb");

            dmsList = this.FindControl<DmsListWPF>("DmsList");

            defaultRb = this.FindControl<RadioButton>("DefaultRb");
            stableRb = this.FindControl<RadioButton>("StableRb");
            ptbRb = this.FindControl<RadioButton>("PtbRb");
            canaryRb = this.FindControl<RadioButton>("CanaryRb");
            developmentRb = this.FindControl<RadioButton>("DevelopmentRb");
            phoenixRb = this.FindControl<RadioButton>("PhoenixRb");
            webStableRb = this.FindControl<RadioButton>("WebStableRb");
            webPtbRb = this.FindControl<RadioButton>("WebPtbRb");
            webCanaryRb = this.FindControl<RadioButton>("WebCanaryRb");

            userTokenTb = this.FindControl<TextBox>("UserTokenTb");
            botTokenTb = this.FindControl<TextBox>("BotTokenTb");
            checkForUpdatesCb = this.FindControl<CheckBox>("CheckForUpdatesCb");
        }

        private async void Main_Opened(object sender, EventArgs e)
        {
            Title += " v" + Program.Version;

            var startupFile = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();
            if (startupFile != null && System.IO.File.Exists(startupFile))
            {
                await LoadPackageAsync(startupFile);
            }

            if (Properties.Settings.Default.CheckForUpdates)
            {
                try
                {
                    if (await Program.CheckForUpdates())
                    {
                        Title += " (Update Available)";

                        var result = await Util.MsgBoxInfoAsync("A new version is available. Would you like to open the download page now?", "Data Package Tool", MsgBoxButtons.YesNo);
                        if (result == MsgBoxResult.Yes)
                        {
                            Util.OpenUrl("https://github.com/aamiaa/Data-Package-Tool/releases/latest");
                        }
                    }
                }
                catch (Exception) { }
            }
        }

        private void LoadDMChannels()
        {
            var dmChannels = DataPackage.Channels.Where(x => x.IsDM()).OrderByDescending(o => Int64.Parse(o.Id)).ToList();
            var duplicateChannelsMap = new Dictionary<string, DChannel>();

            dmsTab.Header = $"Direct Messages - {dmChannels.Count}";

            foreach (var dmChannel in dmChannels)
            {
                string recipientId = dmChannel.DMRecipientId;
                if (recipientId == Consts.DeletedUserId) continue; // Don't mark the fake deleted user id as duplicate

                if (duplicateChannelsMap.ContainsKey(recipientId)) // Optimization. Calling Find() every time would be slow
                {
                    duplicateChannelsMap[recipientId].HasDuplicates = true;
                    dmChannel.HasDuplicates = true;
                }
                duplicateChannelsMap[recipientId] = dmChannel;
            }

            dmsList.DisplayMessages(DataPackage.User, dmChannels);
        }

        private void LoadJoinedGuilds()
        {
            var isMissingData = DataPackage.ActivityDataStatus.MissingData == true;
            serversTab.Header = $"Servers - {DataPackage.JoinedGuilds.Count}{(isMissingData ? "+" : "")}";

            serverRows = DataPackage.JoinedGuilds.Select(guild => new ServerRow
            {
                Date = guild.Timestamp.ToShortDateString(),
                Id = guild.Id,
                Name = DataPackage.GuildNamesMap.ContainsKey(guild.Id) ? DataPackage.GuildNamesMap[guild.Id] : "",
                JoinType = guild.JoinType,
                Location = guild.Location,
                Invites = string.Join(", ", guild.Invites)
            }).ToList();

            serversLv.ItemsSource = serverRows;

            if (isMissingData && tabControl1.SelectedIndex == 3 && !AnalyticsWarningShown)
            {
                _ = ShowMissingAnalyticsDataWarningAsync();
            }
        }

        public void JumpToGuild(string guildId)
        {
            var row = serverRows.FirstOrDefault(x => x.Id == guildId);
            if (row != null)
            {
                tabControl1.SelectedIndex = 3;
                serversLv.SelectedItem = row;
                return;
            }

            _ = Util.MsgBoxErrAsync("Server could not be found in your joined servers list (bug?)");
        }

        private void ToggleSearchOptions(bool enabled)
        {
            searchBtn.IsEnabled = enabled;
            searchTb.IsEnabled = enabled;
            searchOptionsBtn.IsEnabled = enabled;
            messagesPrevBtn.IsEnabled = enabled;
            messagesNextBtn.IsEnabled = enabled;
        }

        private async void LoadFileBtn_Click(object sender, RoutedEventArgs e)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select a Discord data package",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("Discord Package files") { Patterns = new[] { "*.zip" } } }
            });

            if (files.Count == 0) return;

            string fileName = files[0].TryGetLocalPath();
            if (string.IsNullOrEmpty(fileName)) return;

            await LoadPackageAsync(fileName);
        }

        private async Task LoadPackageAsync(string fileName)
        {
            loadFileBtn.IsVisible = false;
            progressBar1.IsVisible = true;

            try
            {
                await Task.Run(() => DataPackage.Load(fileName));
            }
            catch (Exception ex)
            {
                loadFileBtn.IsVisible = true;
                progressBar1.IsVisible = false;

                await Util.MsgBoxErrAsync($"An error occurred:\n\n{ex}");
                return;
            }

            foreach (var messageId in Properties.Settings.Default.DeletedMessageIDs)
            {
                if (DataPackage.MessagesMap.ContainsKey(messageId)) DataPackage.MessagesMap[messageId].IsDeleted = true;
            }

            LoadDMChannels();

            loadingLb.Text = DataPackage.LoadStatus.Status;
            progressBar1.Value = progressBar1.Maximum;

            searchBtn.IsEnabled = true;
            messagesPrevBtn.IsEnabled = true;
            messagesNextBtn.IsEnabled = true;

            if (DataPackage.UsesUnsignedCDNLinks)
            {
                await Util.MsgBoxWarnAsync("This data package was created before Discord's attachment url signing!\n\nIf you want to be able to view images and other attachments, please enter a bot token in the settings tab.");
            }

            loadTimer.Start();
            _ = LoadGuildsAsync(fileName);
        }

        private async Task LoadGuildsAsync(string fileName)
        {
            serversStatusPanel.IsVisible = true;
            try
            {
                await Task.Run(() => DataPackage.LoadGuilds(fileName));
                LoadJoinedGuilds();
            }
            catch (Exception ex)
            {
                await Util.MsgBoxErrAsync($"An error occurred while reading the servers: {ex.Message}");
            }
            finally
            {
                serversStatusPanel.IsVisible = false;
            }
        }

        private void LoadTimer_Tick(object sender, EventArgs e)
        {
            if (DataPackage.LoadStatus.Finished && DataPackage.GuildsLoadStatus.Finished)
            {
                loadTimer.Stop();
            }

            loadingLb.Text = DataPackage.LoadStatus.Status;
            progressBar1.Maximum = Math.Max(1, DataPackage.LoadStatus.Max);
            progressBar1.Value = DataPackage.LoadStatus.Progress;
            serversPb.Value = DataPackage.GuildsLoadStatus.Progress;
        }

        private List<DMessage> LastSearchResults;
        private int SearchResultsOffset = 0;

        private async Task LoadSearchResults()
        {
            if (LastSearchResults == null || LastSearchResults.Count == 0) return;

            ToggleSearchOptions(false);

            // Clear images cache to free up RAM
            Discord.AttachmentsCache.Clear();
            GC.Collect();

            messageList.Clear();
            var msgsToShow = LastSearchResults.Skip(SearchResultsOffset).Take(MaxSearchResults).ToList();

            // Refresh attachments on the current page, if possible
            if (DataPackage.UsesUnsignedCDNLinks)
            {
                var needRefreshing = new List<DAttachment>();
                foreach (var msg in msgsToShow)
                {
                    foreach (var attachment in msg.Attachments)
                    {
                        if (!attachment.IsSigned)
                        {
                            needRefreshing.Add(attachment);
                        }
                    }
                }

                if (needRefreshing.Count > 0)
                {
                    resultsCountLb.Text = $"Refreshing {needRefreshing.Count} attachments...";
                    await Discord.RefreshAttachmentsAsync(needRefreshing);
                }
            }

            messageList.DisplayMessages(msgsToShow);
            resultsCountLb.Text = $"{SearchResultsOffset + 1}-{Math.Min(SearchResultsOffset + MaxSearchResults, LastSearchResults.Count)} of {LastSearchResults.Count}";

            ToggleSearchOptions(true);
        }

        private async void SearchBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Properties.Settings.Default.SearchMode == "regex")
            {
                try
                {
                    new Regex(searchTb.Text ?? "");
                }
                catch (Exception ex)
                {
                    await Util.MsgBoxErrAsync($"Invalid regex: {ex.Message}");
                    return;
                }
            }

            ToggleSearchOptions(false);
            messageList.Clear();

            LastSearchResults = new List<DMessage>();
            SearchResultsOffset = 0;

            // Clear images cache to free up RAM
            Discord.AttachmentsCache.Clear();
            GC.Collect();

            searchTimer.Start();
            var searchText = searchTb.Text ?? "";
            await Task.Run(() => PerformSearch(searchText));
            searchTimer.Stop();

            if (LastSearchResults.Count > 0)
            {
                await LoadSearchResults();

                if (LastSearchResults.Count >= MaxSearchResults)
                {
                    resultsCountLb.Text = $"{SearchResultsOffset + 1}-{SearchResultsOffset + MaxSearchResults} of {LastSearchResults.Count}";
                }
                else
                {
                    resultsCountLb.Text = $"{SearchResultsOffset + 1}-{LastSearchResults.Count} of {LastSearchResults.Count}";
                }
            }
            else
            {
                resultsCountLb.Text = "No results";
                ToggleSearchOptions(true);
            }
        }

        private void PerformSearch(string searchText)
        {
            int count = 0;

            // Optimization - precompile regex and reuse it
            Regex compiledRegex = null;
            var regexOptions = Properties.Settings.Default.SearchCaseSensitive ? RegexOptions.Compiled : RegexOptions.Compiled | RegexOptions.IgnoreCase;
            if (Properties.Settings.Default.SearchMode == "words")
            {
                compiledRegex = new Regex($"^{String.Join("", searchText.Split(' ').Select(x => $"(?=.*?\\b{Regex.Escape(x)}\\b)").ToArray())}", regexOptions); // https://stackoverflow.com/a/70484431
            }
            else if (Properties.Settings.Default.SearchMode == "regex")
            {
                compiledRegex = new Regex(searchText, regexOptions);
            }

            // Optimization - do this once instead of a possible if statement every time
            StringComparison stringComp = Properties.Settings.Default.SearchCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            foreach (var channel in DataPackage.Channels)
            {
                // Filters
                if (channel.IsDM() && Properties.Settings.Default.SearchExcludeDMs) continue;
                if (channel.IsGroupDM() && Properties.Settings.Default.SearchExcludeGDMs) continue;
                if (!channel.IsDM() && !channel.IsGroupDM() && Properties.Settings.Default.SearchExcludeGuilds) continue;
                if (Properties.Settings.Default.SearchExcludeIDs != null)
                {
                    if (Properties.Settings.Default.SearchExcludeIDs.Contains(channel.Id)) continue;
                    if (channel.Guild != null && channel.Guild.Id != null && Properties.Settings.Default.SearchExcludeIDs.Contains(channel.Guild.Id)) continue;
                }
                if (Properties.Settings.Default.SearchWhitelistIDs != null && Properties.Settings.Default.SearchWhitelistIDs.Count > 0)
                {
                    if (!Properties.Settings.Default.SearchWhitelistIDs.Contains(channel.Id) && !(channel.Guild != null && channel.Guild.Id != null && Properties.Settings.Default.SearchWhitelistIDs.Contains(channel.Guild.Id))) continue;
                }

                // Search modes
                // Optimization - single condition which picks the function, rather than running the condition on every iteration
                if (searchText == "")
                {
                    count += SearchNoText(channel);
                }
                else if (Properties.Settings.Default.SearchMode == "exact")
                {
                    count += SearchExact(searchText, stringComp, channel);
                }
                else if (Properties.Settings.Default.SearchMode == "words")
                {
                    count += SearchRegex(searchText, compiledRegex, channel);
                }
                else if (Properties.Settings.Default.SearchMode == "regex")
                {
                    count += SearchRegex(searchText, compiledRegex, channel);
                }
            }

            if (Properties.Settings.Default.SortMode == "asc")
            {
                LastSearchResults = LastSearchResults.OrderBy(o => Int64.Parse(o.Id)).ToList();
            }
            else
            {
                LastSearchResults = LastSearchResults.OrderByDescending(o => Int64.Parse(o.Id)).ToList();
            }
        }

        private void SearchTimer_Tick(object sender, EventArgs e)
        {
            if (LastSearchResults == null) return;

            if (LastSearchResults.Count > 0)
            {
                if (LastSearchResults.Count >= MaxSearchResults)
                {
                    resultsCountLb.Text = $"{SearchResultsOffset + 1}-{SearchResultsOffset + MaxSearchResults} of {LastSearchResults.Count}";
                }
                else
                {
                    resultsCountLb.Text = $"{SearchResultsOffset + 1}-{LastSearchResults.Count} of {LastSearchResults.Count}";
                }
            }
        }

        private List<DMessage> FilterMessages(List<DMessage> messages)
        {
            IEnumerable<DMessage> m = messages;
            if(Properties.Settings.Default.SearchExcludeDeleted)
            {
                m = m.Where(x => x.IsDeleted == false);
            }

            if (Properties.Settings.Default.SearchHasImage || Properties.Settings.Default.SearchHasVideo || Properties.Settings.Default.SearchHasFile)
            {
                m = m.Where(x =>
                {
                    if (x.Attachments.Count == 0) return false;

                    if (Properties.Settings.Default.SearchHasImage && x.Attachments.Find(y => y.IsImage) != null) return true;
                    if (Properties.Settings.Default.SearchHasVideo && x.Attachments.Find(y => y.IsVideo) != null) return true;
                    if (Properties.Settings.Default.SearchHasFile && x.Attachments.Find(y => !y.IsImage && !y.IsVideo) != null) return true;

                    return false;
                });
            }

            if (Properties.Settings.Default.SearchBeforeEnabled)
            {
                m = m.Where(x => x.Timestamp < Properties.Settings.Default.SearchBeforeDate);
            }

            if (Properties.Settings.Default.SearchAfterEnabled)
            {
                m = m.Where(x => x.Timestamp > Properties.Settings.Default.SearchAfterDate);
            }

            return m is List<DMessage> l ? l : m.ToList();
        }

        private int SearchNoText(DChannel channel)
        {
            int count = 0;

            foreach (var msg in FilterMessages(channel.Messages))
            {
                LastSearchResults.Add(msg);
                count++;
            }

            return count;
        }

        private int SearchExact(string searchText, StringComparison stringComp, DChannel channel)
        {
            int count = 0;

            foreach (var msg in FilterMessages(channel.Messages))
            {
                if ((msg.Content ?? "").IndexOf(searchText, stringComp) >= 0)
                {
                    LastSearchResults.Add(msg);
                    count++;
                }
            }

            return count;
        }

        private int SearchRegex(string searchText, Regex compiledRegex, DChannel channel)
        {
            int count = 0;

            foreach (var msg in FilterMessages(channel.Messages))
            {
                if (compiledRegex.IsMatch(msg.Content ?? ""))
                {
                    LastSearchResults.Add(msg);
                    count++;
                }
            }

            return count;
        }

        private async void MessagesPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            if (SearchResultsOffset - MaxSearchResults < 0) return;

            SearchResultsOffset -= MaxSearchResults;
            await LoadSearchResults();
        }

        private async void MessagesNextBtn_Click(object sender, RoutedEventArgs e)
        {
            if (LastSearchResults == null) return;
            if (LastSearchResults.Count <= MaxSearchResults) return;
            if (SearchResultsOffset + MaxSearchResults > LastSearchResults.Count) return;

            SearchResultsOffset += MaxSearchResults;
            await LoadSearchResults();
        }

        private bool imagesLoaded = false;
        private int imagesOffset = 0;
        private int imagesPerPage = 36;

        private async Task LoadImages()
        {
            if (DataPackage.ImageAttachments.Count == 0)
            {
                imagesCountLb.Text = "No images found";
                return;
            }

            imagesNextBtn.IsEnabled = false;
            imagesPrevBtn.IsEnabled = false;

            if (imagesOffset < 0) imagesOffset = 0;
            if (imagesOffset >= DataPackage.ImageAttachments.Count || imagesOffset + imagesPerPage >= DataPackage.ImageAttachments.Count) imagesOffset = DataPackage.ImageAttachments.Count - imagesPerPage;
            if (imagesOffset < 0) imagesOffset = 0;

            // Refresh images on the current page
            if (DataPackage.UsesUnsignedCDNLinks)
            {
                var needRefreshing = new List<DAttachment>();
                for (int i = 0; i < imagesPerPage && imagesOffset + i < DataPackage.ImageAttachments.Count; i++)
                {
                    var attachment = DataPackage.ImageAttachments[imagesOffset + i];
                    if (!attachment.IsSigned)
                    {
                        needRefreshing.Add(attachment);
                    }
                }

                if (needRefreshing.Count > 0)
                {
                    imagesCountLb.Text = $"Refreshing {needRefreshing.Count} attachments...";
                    await Discord.RefreshAttachmentsAsync(needRefreshing);
                }
            }

            imagesPanel.Children.Clear();
            imagesCountLb.Text = $"{imagesOffset + 1}-{Math.Min(imagesOffset + imagesPerPage, DataPackage.ImageAttachments.Count)} of {DataPackage.ImageAttachments.Count}";

            for (int i = 0; i < imagesPerPage && imagesOffset + i < DataPackage.ImageAttachments.Count; i++)
            {
                var attachment = DataPackage.ImageAttachments[imagesOffset + i];

                var pb = new Attachment(attachment);
                imagesPanel.Children.Add(pb);

                _ = pb.LoadImageAsync();
            }

            imagesNextBtn.IsEnabled = true;
            imagesPrevBtn.IsEnabled = true;
        }

        private async void ImagesNextBtn_Click(object sender, RoutedEventArgs e)
        {
            if (imagesPanel.Children.Count > 0)
            {
                imagesOffset += imagesPerPage;
            }
            await LoadImages();
        }

        private async void ImagesPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            if (imagesPanel.Children.Count > 0)
            {
                imagesOffset -= imagesPerPage;
            }
            await LoadImages();
        }

        private async void ImagesCountLb_DoubleTapped(object sender, TappedEventArgs e)
        {
            var offset = await Util.InputBoxAsync("Enter the offset number", "Prompt");
            if (Int32.TryParse(offset, out var parsed))
            {
                imagesOffset = parsed;
                await LoadImages();
            }
        }

        private void DiscordInstanceSettingsChange(object sender, RoutedEventArgs e)
        {
            if (defaultRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "default";
            else if (stableRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "stable";
            else if (ptbRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "ptb";
            else if (canaryRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "canary";
            else if (developmentRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "development";
            else if (phoenixRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "phoenix";
            else if (webStableRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "web_stable";
            else if (webPtbRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "web_ptb";
            else if (webCanaryRb.IsChecked == true) Properties.Settings.Default.UseDiscordInstance = "web_canary";

            Properties.Settings.Default.Save();
        }

        private int MassDeleteIdx = 0;

        private async void MassDeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            if (massDeleteTimer.IsEnabled)
            {
                massDeleteTimer.Stop();
                massDeleteBtn.Content = "Mass Delete";
                searchTb.IsEnabled = true;
                searchBtn.IsEnabled = true;
                return;
            }

            if (LastSearchResults == null || LastSearchResults.Count == 0)
            {
                await Util.MsgBoxErrAsync("You need to search for something first!");
                return;
            }

            var prompt = new MassDeletePrompt();
            await prompt.ShowDialog(this);
            if (prompt.DialogSuccess)
            {
                MassDeleteIdx = 0;
                massDeleteTimer.Interval = TimeSpan.FromMilliseconds(prompt.GetDelay());

                searchTb.IsEnabled = false;
                searchBtn.IsEnabled = false;
                massDeleteBtn.Content = "Click to stop";

                await DHeaders.Init();
                massDeleteTimer.Start();
            }
        }

        private async void MassDeleteTimer_Tick(object sender, EventArgs e)
        {
            massDeleteTimer.Stop(); // Stop and restart the timer every time to prevent overlaps

            DMessage msg;
            while (true)
            {
                if (MassDeleteIdx >= LastSearchResults.Count)
                {
                    massDeleteBtn.Content = "Mass Delete";
                    searchTb.IsEnabled = true;
                    searchBtn.IsEnabled = true;

                    await Util.MsgBoxInfoAsync("Mass Delete Finished!");
                    return;
                }

                msg = LastSearchResults[MassDeleteIdx++];
                if (!msg.IsDeleted) break;
            }

            try
            {
                var res = await DRequest.RequestAsync(HttpMethod.Delete, $"https://discord.com/api/v9/channels/{msg.Channel.Id}/messages/{msg.Id}", new Dictionary<string, string>
                {
                    {"Authorization", Discord.UserToken}
                });

                switch (res.response.StatusCode)
                {
                    case HttpStatusCode.NotFound: // Already deleted = mark as deleted
                    case HttpStatusCode.NoContent:
                        msg.IsDeleted = true;

                        Properties.Settings.Default.DeletedMessageIDs.Add(msg.Id);
                        Properties.Settings.Default.Save();
                        break;
                    case HttpStatusCode.InternalServerError: // Retry on random backend errors
                    case HttpStatusCode.BadGateway:
                    case HttpStatusCode.ServiceUnavailable:
                    case HttpStatusCode.GatewayTimeout:
                        MassDeleteIdx--;
                        break;
                    case (HttpStatusCode)429:
                        MassDeleteIdx--;

                        try
                        {
                            dynamic errorData = JObject.Parse(res.body);

                            int retryAfter = errorData.retry_after;
                            await Task.Delay(retryAfter * 1000);
                        }
                        catch (Exception) // Non-json response (cf error?)
                        {
                            await Util.MsgBoxErrAsync($"Unknown ratelimit error.");
                            return;
                        }
                        break;
                    case HttpStatusCode.Forbidden:
                        break;
                    default:
                        try
                        {
                            dynamic errorData = JObject.Parse(res.body);

                            string errorMsg = errorData.message;
                            int errorCode = errorData.code;
                            switch (errorCode)
                            {
                                case 50001: // No access to channel
                                case 50083: // Thread archived
                                    break;
                                default:
                                    await Util.MsgBoxErrAsync($"Discord error ({errorCode}): {errorMsg}");
                                    return;
                            }
                        }
                        catch (Exception)
                        {
                            await Util.MsgBoxErrAsync($"Request error: {res.response.StatusCode} {res.body}");
                            return;
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                await Util.MsgBoxErrAsync($"Request error: {ex.Message}");
            }

            massDeleteTimer.Start();
        }

        private void CopyIdToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (serversLv.SelectedItem is not ServerRow row) return;
            Util.SetClipboard(row.Id);
        }

        private void CopyInvitesToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (serversLv.SelectedItem is not ServerRow row) return;
            Util.SetClipboard(row.Invites);
        }

        private async void SearchOptionsBtn_Click(object sender, RoutedEventArgs e)
        {
            var prompt = new SearchOptionsPrompt();
            await prompt.ShowDialog(this);
        }

        private void UserTokenTb_TextChanged(object sender, Avalonia.Controls.TextChangedEventArgs e)
        {
            string token = userTokenTb.Text?.Trim();
            Discord.UserToken = string.IsNullOrEmpty(token) ? null : token;
        }

        private void BotTokenTb_TextChanged(object sender, Avalonia.Controls.TextChangedEventArgs e)
        {
            string token = botTokenTb.Text?.Trim();
            Discord.BotToken = string.IsNullOrEmpty(token) ? null : token;
        }

        private void RepoLb_Click(object sender, RoutedEventArgs e)
        {
            Util.OpenUrl("https://github.com/aamiaa/Data-Package-Tool");
        }

        private bool AnalyticsWarningShown = false;

        private async void TabControl1_SelectionChanged(object sender, Avalonia.Controls.SelectionChangedEventArgs e)
        {
            if (sender is not TabControl tabs) return;

            if (DataPackage.ActivityDataStatus.MissingData == true && tabs.SelectedIndex == 3 && !AnalyticsWarningShown)
            {
                await ShowMissingAnalyticsDataWarningAsync();
            }
            else if(tabs.SelectedIndex == 2 && !imagesLoaded)
            {
                imagesLoaded = true;
                await LoadImages();
            }
        }

        private async Task ShowMissingAnalyticsDataWarningAsync()
        {
            this.AnalyticsWarningShown = true;
            switch (DataPackage.ActivityDataStatus.Status)
            {
                case AnalyticsStatus.DisabledNow:
                    await Util.MsgBoxWarnAsync("It seems like your Discord account has analytics disabled.\nSince disabling analytics deletes past events in your package, the Servers tab will be limited to around past 6 months!");
                    break;
                case AnalyticsStatus.DisabledBefore:
                    await Util.MsgBoxWarnAsync($"It seems like you've disabled analytics on your Discord account in the past.\nSince disabling analytics deletes past events in your package, the Servers tab will be limited to the date when you've re-enabled analytics, that is {((DateTime)DataPackage.ActivityDataStatus.CutoffDate).ToShortDateString()}.");
                    break;
                case AnalyticsStatus.PartiallyDisabledNow:
                    await Util.MsgBoxWarnAsync($"It seems like you have some analytics disabled on your Discord account.\nSince disabling analytics deletes past events in your package, the Servers tab might show info from a limited time span!");
                    break;
            }
        }

        private void CheckForUpdatesCb_Changed(object sender, RoutedEventArgs e)
        {
            if (checkForUpdatesCb == null) return;
            Properties.Settings.Default.CheckForUpdates = checkForUpdatesCb.IsChecked == true;
            Properties.Settings.Default.Save();
        }
    }
}
