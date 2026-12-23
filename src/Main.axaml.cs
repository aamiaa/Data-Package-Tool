using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Data_Package_Tool
{
    public partial class Main : Window
    {
        public static DataPackage DataPackage = new DataPackage();

        private static readonly int MaxSearchResults = 500;

        private readonly ObservableCollection<string[]> Servers = new();
        private readonly DispatcherTimer loadTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
        private readonly DispatcherTimer searchTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
        private readonly DispatcherTimer massDeleteTimer = new();
        private readonly BackgroundWorker searchBw = new();

        public Main()
        {
            InitializeComponent();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            loadTimer.Tick += loadTimer_Tick;
            searchTimer.Tick += searchTimer_Tick;
            massDeleteTimer.Tick += massDeleteTimer_Tick;
            searchBw.DoWork += searchBw_DoWork;
            searchBw.RunWorkerCompleted += searchBw_RunWorkerCompleted;
            serversLv.ItemsSource = Servers;
            tabControl1.SelectionChanged += tabControl1_SelectedIndexChanged;

            for (int i = 0; i <= 5; i++)
            {
                Discord.DefaultAvatars.Add(new Bitmap(AssetLoader.Open(new Uri($"avares://Data-Package-Tool/Resources/{i}.png"))));
            }

            // Persist settings across program versions
            if (!ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).HasFile)
            {
                Properties.Settings.Default.Upgrade();
            }

            if (Properties.Settings.Default.DeletedMessageIDs == null)
            {
                Properties.Settings.Default.DeletedMessageIDs = new System.Collections.Specialized.StringCollection();
                Properties.Settings.Default.Save();
            }

            if (Properties.Settings.Default.ResolvedDeletedUsers == null)
            {
                Properties.Settings.Default.ResolvedDeletedUsers = new System.Collections.Specialized.StringCollection();
                Properties.Settings.Default.Save();
            }

            switch (Properties.Settings.Default.UseDiscordInstance)
            {
                case "default":
                    defaultRb.IsChecked = true;
                    break;
                case "stable":
                    stableRb.IsChecked = true;
                    break;
                case "ptb":
                    ptbRb.IsChecked = true;
                    break;
                case "canary":
                    canaryRb.IsChecked = true;
                    break;
                case "development":
                    developmentRb.IsChecked = true;
                    break;
                case "phoenix":
                    phoenixRb.IsChecked = true;
                    break;
                case "web_stable":
                    webStableRb.IsChecked = true;
                    break;
                case "web_ptb":
                    webPTBRb.IsChecked = true;
                    break;
                case "web_canary":
                    webCanaryRb.IsChecked = true;
                    break;
            }

            checkForUpdatesCb.IsChecked = Properties.Settings.Default.CheckForUpdates;
        }

        private async void Main_Load(object sender, EventArgs e)
        {
            this.Title += " v" + Program.Version;

            if (Properties.Settings.Default.CheckForUpdates)
            {
                try
                {
                    if (await Program.CheckForUpdates())
                    {
                        this.Title += " (Update Available)";

                        var result = await Util.MsgBoxInfo("A new version is available. Would you like to open the download page now?", "Data Package Tool", MessageBoxButtons.YesNo);
                        if (result == DialogResult.Yes)
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "https://github.com/aamiaa/Data-Package-Tool/releases/latest",
                                UseShellExecute = true
                            });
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

            Servers.Clear();
            foreach (var guild in DataPackage.JoinedGuilds)
            {
                string guildName = "";
                if (DataPackage.GuildNamesMap.ContainsKey(guild.Id))
                {
                    guildName = DataPackage.GuildNamesMap[guild.Id];
                }

                string[] values = { guild.Timestamp.ToShortDateString(), guild.Id, guildName, guild.JoinType, guild.Location, String.Join(", ", guild.Invites) };
                Servers.Add(values);
            }

            if (isMissingData && tabControl1.SelectedIndex == 3 && !this.AnalyticsWarningShown)
            {
                ShowMissingAnalyticsDataWarning();
            }
        }

        public async void JumpToGuild(string guildId)
        {
            foreach (var item in Servers)
            {
                if (item[1] == guildId)
                {
                    tabControl1.SelectedItem = serversTab;
                    tabControl1.UpdateLayout();

                    serversLv.SelectedItem = item;
                    serversLv.ScrollIntoView(item, null);
                    return;
                }
            }

            await Util.MsgBoxErr("Server could not be found in your joined servers list (bug?)");
        }

        private void ToggleSearchOptions(bool enabled)
        {
            searchBtn.IsEnabled = enabled;
            searchTb.IsEnabled = enabled;
            searchOptionsBtn.IsEnabled = enabled;
            messagesPrevBtn.IsEnabled = enabled;
            messagesNextBtn.IsEnabled = enabled;
        }

        private async void loadFileBtn_Click(object sender, RoutedEventArgs e)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                FileTypeFilter = new[] { new FilePickerFileType("Discord Package files") { Patterns = new[] { "*.zip" } } }
            });
            if (files.Count > 0)
            {
                string fileName = files[0].TryGetLocalPath();

                loadFileBtn.IsVisible = false;
                progressBar1.IsVisible = true;

                Task task = new Task(() =>
                {
                    try
                    {
                        DataPackage.Load(fileName);
                    }
                    catch (Exception ex)
                    {
                        Dispatcher.UIThread.Post(async () =>
                        {
                            loadFileBtn.IsVisible = true;
                            progressBar1.IsVisible = false;

                            await Util.MsgBoxErr($"An error occurred:\n\n{ex.ToString()}");
                        });
                    }
                });
                _ = task.ContinueWith(async t =>
                {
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
                        await Util.MsgBoxWarn("This data package was created before Discord's attachment url signing!\n\nIf you want to be able to view images and other attachments, please enter a bot token in the settings tab.");
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());

                var guildsTask = new Task(() =>
                {
                    DataPackage.LoadGuilds(fileName);
                });
                _ = guildsTask.ContinueWith(t =>
                {
                    LoadJoinedGuilds();

                    serversStatusStrip.IsVisible = false;
                }, TaskScheduler.FromCurrentSynchronizationContext());

                serversStatusStrip.IsVisible = true;
                task.Start();
                guildsTask.Start();

                loadTimer.Start();
            }
        }
        private void loadTimer_Tick(object sender, EventArgs e)
        {
            if (DataPackage.LoadStatus.Finished && DataPackage.GuildsLoadStatus.Finished)
            {
                loadTimer.Stop();
            }

            loadingLb.Text = DataPackage.LoadStatus.Status;
            progressBar1.Maximum = DataPackage.LoadStatus.Max;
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

            messagesList.Clear();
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

            messagesList.DisplayMessages(msgsToShow);
            resultsCountLb.Text = $"{SearchResultsOffset + 1}-{Math.Min(SearchResultsOffset + MaxSearchResults, LastSearchResults.Count)} of {LastSearchResults.Count}";

            ToggleSearchOptions(true);
        }
        private async void searchBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Properties.Settings.Default.SearchMode == "regex")
            {
                try
                {
                    new Regex(searchTb.Text ?? "");
                }
                catch (Exception ex)
                {
                    await Util.MsgBoxErr($"Invalid regex: {ex.Message}");
                    return;
                }
            }

            ToggleSearchOptions(false);
            messagesList.Clear();

            LastSearchResults = new List<DMessage>();
            SearchResultsOffset = 0;

            // Clear images cache to free up RAM
            Discord.AttachmentsCache.Clear();
            GC.Collect();

            searchBw.RunWorkerAsync(searchTb.Text ?? "");
            searchTimer.Start();
        }

        private void searchBw_DoWork(object sender, DoWorkEventArgs e)
        {
            var searchText = (string)e.Argument;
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

        private void searchTimer_Tick(object sender, EventArgs e)
        {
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

        private async void searchBw_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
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

                if (msg.Content.IndexOf(searchText, stringComp) >= 0)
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

                if (compiledRegex.IsMatch(msg.Content))
                {
                    LastSearchResults.Add(msg);
                    count++;
                }
            }

            return count;
        }

        private async void messagesPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            if (SearchResultsOffset - MaxSearchResults < 0) return;

            SearchResultsOffset -= MaxSearchResults;
            await LoadSearchResults();
        }

        private async void messagesNextBtn_Click(object sender, RoutedEventArgs e)
        {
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
                imagesCountLb.Text = $"No images found";
                return;
            }

            imagesNextBtn.IsEnabled = false;
            imagesPrevBtn.IsEnabled = false;

            if (imagesOffset >= DataPackage.ImageAttachments.Count || imagesOffset + imagesPerPage >= DataPackage.ImageAttachments.Count) imagesOffset = DataPackage.ImageAttachments.Count - imagesPerPage;
            if (imagesOffset < 0) imagesOffset = 0;

            var images = DataPackage.ImageAttachments.Skip(imagesOffset).Take(imagesPerPage).ToList();

            // Refresh images on the current page
            if (DataPackage.UsesUnsignedCDNLinks)
            {
                var needRefreshing = new List<DAttachment>();
                foreach (var attachment in images)
                {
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
            imagesCountLb.Text = $"{imagesOffset + 1}-{imagesOffset + images.Count} of {DataPackage.ImageAttachments.Count}";

            foreach (var attachment in images)
            {
                var pb = new Attachment(attachment);
                imagesPanel.Children.Add(pb);

                _ = pb.LoadImageAsync();
            }

            imagesNextBtn.IsEnabled = true;
            imagesPrevBtn.IsEnabled = true;
        }
        private async void imagesNextBtn_Click(object sender, RoutedEventArgs e)
        {
            if (imagesPanel.Children.Count > 0)
            {
                imagesOffset += imagesPerPage;
            }
            await LoadImages();
        }

        private async void imagesPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            if (imagesPanel.Children.Count > 0)
            {
                imagesOffset -= imagesPerPage;
            }
            await LoadImages();
        }

        private async void imagesCountLb_DoubleClick(object sender, TappedEventArgs e)
        {
            var offset = await InputBox.Show("Enter the offset number", "Prompt");
            try
            {
                imagesOffset = Int32.Parse(offset);
                await LoadImages();
            }
            catch (Exception) { }
        }

        private void discordInstanceSettingsChange(object sender, RoutedEventArgs e)
        {
            if (defaultRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "default";
            }
            else if (stableRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "stable";
            }
            else if (ptbRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "ptb";
            }
            else if (canaryRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "canary";
            }
            else if (developmentRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "development";
            }
            else if (phoenixRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "phoenix";
            }
            else if (webStableRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "web_stable";
            }
            else if (webPTBRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "web_ptb";
            }
            else if (webCanaryRb.IsChecked == true)
            {
                Properties.Settings.Default.UseDiscordInstance = "web_canary";
            }

            Properties.Settings.Default.Save();
        }

        private int MassDeleteIdx = 0;
        private async void massDeleteBtn_Click(object sender, RoutedEventArgs e)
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
                await Util.MsgBoxErr("You need to search for something first!");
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

        private async void massDeleteTimer_Tick(object sender, EventArgs e)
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

                    await Util.MsgBoxInfo("Mass Delete Finished!");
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
                            await Util.MsgBoxErr($"Unknown ratelimit error.");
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
                                    await Util.MsgBoxErr($"Discord error ({errorCode}): {errorMsg}");
                                    return;
                            }

                        }
                        catch (Exception)
                        {
                            await Util.MsgBoxErr($"Request error: {res.response.StatusCode} {res.body}");
                            return;
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                await Util.MsgBoxErr($"Request error: {ex.Message}");
            }

            massDeleteTimer.Start();
        }

        private async void copyIdToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (serversLv.SelectedItem == null) return;

            string guildId = ((string[])serversLv.SelectedItem)[1];
            await Util.CopyText(guildId);
        }

        private async void copyInvitesToolStripMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (serversLv.SelectedItem == null) return;

            string invites = ((string[])serversLv.SelectedItem)[5];
            await Util.CopyText(invites);
        }

        private async void searchOptionsBtn_Click(object sender, RoutedEventArgs e)
        {
            var prompt = new SearchOptionsPrompt();
            await prompt.ShowDialog(this);
        }

        private void userTokenTb_TextChanged(object sender, TextChangedEventArgs e)
        {
            string token = (userTokenTb.Text ?? "").Trim();
            if (token != "")
            {
                Discord.UserToken = token;
            }
            else
            {
                Discord.UserToken = null;
            }
        }

        private void botTokenTb_TextChanged(object sender, TextChangedEventArgs e)
        {
            string token = (botTokenTb.Text ?? "").Trim();
            if (token != "")
            {
                Discord.BotToken = token;
            }
            else
            {
                Discord.BotToken = null;
            }
        }

        private void repoLb_LinkClicked(object sender, TappedEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://github.com/aamiaa/Data-Package-Tool",
                UseShellExecute = true
            });
        }

        private bool AnalyticsWarningShown = false;
        private async void tabControl1_SelectedIndexChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataPackage.ActivityDataStatus.MissingData == true && tabControl1.SelectedIndex == 3 && !AnalyticsWarningShown)
            {
                ShowMissingAnalyticsDataWarning();
            } else if(tabControl1.SelectedIndex == 2 && !imagesLoaded)
            {
                imagesLoaded = true;
                await LoadImages();
            }
        }

        private async void ShowMissingAnalyticsDataWarning()
        {
            this.AnalyticsWarningShown = true;
            switch (DataPackage.ActivityDataStatus.Status)
            {
                case AnalyticsStatus.DisabledNow:
                    await Util.MsgBoxWarn("It seems like your Discord account has analytics disabled.\nSince disabling analytics deletes past events in your package, the Servers tab will be limited to around past 6 months!");
                    break;
                case AnalyticsStatus.DisabledBefore:
                    await Util.MsgBoxWarn($"It seems like you've disabled analytics on your Discord account in the past.\nSince disabling analytics deletes past events in your package, the Servers tab will be limited to the date when you've re-enabled analytics, that is {((DateTime)DataPackage.ActivityDataStatus.CutoffDate).ToShortDateString()}.");
                    break;
                case AnalyticsStatus.PartiallyDisabledNow:
                    await Util.MsgBoxWarn($"It seems like you have some analytics disabled on your Discord account.\nSince disabling analytics deletes past events in your package, the Servers tab might show info from a limited time span!");
                    break;
            }
        }

        private void checkForUpdatesCb_CheckedChanged(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.CheckForUpdates = checkForUpdatesCb.IsChecked == true;
            Properties.Settings.Default.Save();
        }
    }
}
