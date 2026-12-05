using Data_Package_Tool.Classes.Parsing;
using Data_Package_Tool.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Data_Package_Tool.Classes
{
    public struct LoadStatus
    {
        public int Progress;
        public int Max;
        public string Status;
        public bool Finished;
    }
    public enum AnalyticsStatus
    {
        Unknown,
        NeverDisabled,
        DisabledBefore,
        PartiallyDisabledNow,
        DisabledNow
    }
    public enum ActivityFile
    {
        Analytics,
        Modeling,
        Reporting,
        TNS
    }
    public struct ActivityDataStatus
    {
        public AnalyticsStatus Status;
        public DateTime? CutoffDate;
        public bool? MissingData;
    }
    public class DataPackage
    {
        public DUser User { get; private set; }
        public readonly MemoryStream Avatar = new();
        public readonly List<DChannel> Channels = new();
        public readonly Dictionary<string, DChannel> ChannelsMap = new();
        public readonly Dictionary<string, DMessage> MessagesMap = new();
        public readonly Dictionary<string, DUser> UsersMap = new();

        public List<DAttachment> ImageAttachments { get; private set; } = new List<DAttachment>();
        public List<DAnalyticsGuild> JoinedGuilds { get; private set; } = new List<DAnalyticsGuild>();
        public List<DAnalyticsEvent> AcceptedInvites { get; private set; } = new List<DAnalyticsEvent>();
        public Dictionary<string, List<string>> ResolvedInvites { get; private set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, string> GuildNamesMap { get; private set; } = new Dictionary<string, string>();

        public DateTime CreationTime { get; private set; }
        public int TotalMessages { get; private set; } = 0;

        public bool UsesUnsignedCDNLinks { get; private set; }

        public ActivityDataStatus ActivityDataStatus = new()
        {
            Status = AnalyticsStatus.Unknown,
            CutoffDate = null,
            MissingData = null,
        };

        public LoadStatus LoadStatus = new()
        {
               Progress = 0,
               Max = 0,
               Status = "",
               Finished = false
        };

        public LoadStatus GuildsLoadStatus = new()
        {
            Progress = 0,
            Max = 100,
            Status = "",
            Finished = false
        };

        private List<string> GetGuildInvites(string guildId, string? extraInvite)
        {
            var invites = new List<string>();
            if (this.ResolvedInvites.ContainsKey(guildId))
            {
                invites = this.ResolvedInvites[guildId].ToList(); // create a copy
            }
            if (extraInvite != null)
            {
                invites.Add(extraInvite);
            }

            return invites.Distinct().ToList();
        }

        private class PackageLayout
        {
            public string ActivityDir;
            public string AccountDir;
            public string MessagesDir;
            public string ServersDir;
        }

        // Folder names are localized in packages requested with non-english locale set,
        // and lowercase in older packages, so we identify folders by their contents instead.
        private static PackageLayout DetectLayout(ZipArchive zip)
        {
            var layout = new PackageLayout();
            var channelFolderRegex = new Regex(@"^c?\d+$");
            var guildFolderRegex = new Regex(@"^\d+$");
            var indexDirs = new List<string>();

            foreach (var entry in zip.Entries)
            {
                var parts = entry.FullName.Split("/");
                if (parts.Length == 2)
                {
                    if (parts[1] == "user.json")
                    {
                        layout.AccountDir = parts[0];
                    }
                    else if (parts[1] == "index.json")
                    {
                        indexDirs.Add(parts[0]);
                    }
                }
                else if (parts.Length == 3)
                {
                    if (parts[2] == "channel.json" && channelFolderRegex.IsMatch(parts[1]))
                    {
                        layout.MessagesDir = parts[0];
                    }
                    else if (parts[2] == "guild.json" && guildFolderRegex.IsMatch(parts[1]))
                    {
                        layout.ServersDir = parts[0];
                    }
                    else if (parts[2].StartsWith("events-") && parts[2].EndsWith(".json"))
                    {
                        layout.ActivityDir = parts[0];
                    }
                }
            }

            // Messages/Servers folders without any channel/guild subfolders only have index.json
            layout.MessagesDir ??= indexDirs.FirstOrDefault(x => x.Equals("messages", StringComparison.OrdinalIgnoreCase));
            layout.ServersDir ??= indexDirs.FirstOrDefault(x => x.Equals("servers", StringComparison.OrdinalIgnoreCase));
            layout.MessagesDir ??= indexDirs.FirstOrDefault(x => x != layout.ServersDir);
            layout.ServersDir ??= indexDirs.FirstOrDefault(x => x != layout.MessagesDir);

            return layout;
        }

        public void Load(string fileName)
        {
            var startTime = DateTime.Now;

            using (var file = File.OpenRead(fileName))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
            {
                this.LoadStatus.Max = zip.Entries.Count;

                var layout = DetectLayout(zip);

                // Messages folder is the primary folder this tool needs,
                // so we check for it in the 1st step.
                var messagesFile = layout.MessagesDir == null ? null : zip.GetEntry($"{layout.MessagesDir}/index.json");
                if(messagesFile == null)
                {
                    throw new Exception("Invalid data package: couldn't find the messages folder");
                }
                this.CreationTime = messagesFile.LastWriteTime.DateTime;

                var messagesDirPattern = Regex.Escape(layout.MessagesDir);
                var userFile = layout.AccountDir == null ? null : zip.GetEntry($"{layout.AccountDir}/user.json");
                if (userFile == null)
                {
                    // Create a dummy user obj for partial package

                    this.User = new DUser
                    {
                        Username = "You",
                        DisplayName = "You",
                        Discriminator = "0",
                        Relationships = new List<DRelationship>(),
                        Notes = new Dictionary<string, string>()
                    };

                    // Attempt to guess the user id from dm recipients
                    this.LoadStatus.Status = $"Determining user id";

                    var channelRegex = new Regex($@"^{messagesDirPattern}/(c?\d+)/channel\.json$", RegexOptions.Compiled);
                    var potentialIds = new Dictionary<string, int>();
                    int i = 0;
                    foreach (var entry in zip.Entries)
                    {
                        i++;
                        this.LoadStatus.Progress = i;
                        this.LoadStatus.Status = $"Determining user id\n{i}/{zip.Entries.Count}";

                        if (channelRegex.IsMatch(entry.FullName))
                        {
                            DChannel channel;
                            using (var rChannel = new StreamReader(entry.Open()))
                            {
                                var json = rChannel.ReadToEnd();
                                channel = Newtonsoft.Json.JsonConvert.DeserializeObject<DChannel>(json);
                            }

                            if(channel.IsDM())
                            {
                                foreach (var userId in channel.RecipientIds)
                                {
                                    if (userId == Consts.DeletedUserId) continue;

                                    if (potentialIds.ContainsKey(userId))
                                    {
                                        potentialIds[userId]++;
                                    }
                                    else
                                    {
                                        potentialIds[userId] = 1;
                                    }
                                }
                            }
                        }
                    }

                    string mostCommon = "";
                    int highestCount = 0;
                    foreach(KeyValuePair<string, int> kvp in potentialIds)
                    {
                        if(kvp.Value > highestCount)
                        {
                            mostCommon = kvp.Key;
                            highestCount = kvp.Value;
                        }
                    }

                    if(highestCount > 2)
                    {
                        this.User.Id = mostCommon;
                    } else
                    {
                        throw new Exception("Unable to determine your user id! Please request a new data package and make sure to tick the \"Account\" option.");
                    }
                } else
                {
                    using (var r = new StreamReader(userFile.Open()))
                    {
                        var json = r.ReadToEnd();
                        this.User = Newtonsoft.Json.JsonConvert.DeserializeObject<DUser>(json);
                    }
                }

                foreach(var relationship in this.User.Relationships)
                {
                    // Since you can technically send a friend request the deleted user account under
                    // specific circumstances, this check is needed or else it will resolve the user
                    // from relationships, and break related functionality.
                    if (relationship.User.Id != Consts.DeletedUserId) {
                        this.UsersMap.Add(relationship.User.Id, relationship.User);
                    }
                }

                if (User.AvatarHash == null)
                {
                    this.User.GetDefaultAvatarBitmap().Save(this.Avatar, System.Drawing.Imaging.ImageFormat.Png);
                }

                var channelNamesMap = new Dictionary<string, string>();
                using (var r = new StreamReader(messagesFile.Open()))
                {
                    var json = r.ReadToEnd();
                    channelNamesMap = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                }

                var guildsFile = layout.ServersDir == null ? null : zip.GetEntry($"{layout.ServersDir}/index.json");
                if(guildsFile != null)
                {
                    using (var r = new StreamReader(guildsFile.Open()))
                    {
                        var json = r.ReadToEnd();
                        this.GuildNamesMap = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                    }  
                }
                              

                var messagesRegex = new Regex($@"^{messagesDirPattern}/(c?(\d+))/messages\.(csv|json)$", RegexOptions.Compiled);
                var avatarRegex = layout.AccountDir == null ? null : new Regex($@"^{Regex.Escape(layout.AccountDir)}/avatar\.[a-z]+$", RegexOptions.Compiled);
                var nameRegex = new Regex(@"^Direct Message with (.+)#(\d{1,4})$", RegexOptions.Compiled);
                int j = 0;
                foreach (var entry in zip.Entries)
                {
                    j++;
                    this.LoadStatus.Progress = j;
                    this.LoadStatus.Status = $"Reading {entry.FullName}\n{j}/{zip.Entries.Count}";

                    var match = messagesRegex.Match(entry.FullName);
                    if (match.Success)
                    {
                        var channelId = match.Groups[2].Value;
                        var folderName = match.Groups[1].Value; // folder name might not start with "c" in older versions
                        var fileExtension = match.Groups[3].Value;

                        DChannel channel;
                        var channelEntry = zip.GetEntry($"{layout.MessagesDir}/{folderName}/channel.json");
                        using (var rChannel = new StreamReader(channelEntry.Open()))
                        {
                            var json = rChannel.ReadToEnd();
                            channel = Newtonsoft.Json.JsonConvert.DeserializeObject<DChannel>(json);
                        }

                        var hasNameInMap = channelNamesMap.TryGetValue(channelId, out var channelName);
                        if (channel.IsDM())
                        {
                            var recipientId = channel.GetOtherDMRecipient(this.User);
                            channel.DMRecipientId = recipientId;

                            if (!this.UsersMap.ContainsKey(recipientId) && recipientId != Consts.DeletedUserId && hasNameInMap)
                            {
                                var nameMatch = nameRegex.Match(channelName);
                                if (nameMatch.Success)
                                {
                                    this.UsersMap.Add(recipientId, new DUser
                                    {
                                        Id = recipientId,
                                        Username = nameMatch.Groups[1].Value,
                                        Discriminator = nameMatch.Groups[2].Value
                                    });
                                }
                            }
                        }

                        // This will be "Unknown channel in <server name>"
                        if(channel.Name == null && hasNameInMap)
                        {
                            channel.FallbackName = channelName;
                        }

                        using (var rMessages = new StreamReader(entry.Open()))
                        {
                            var content = rMessages.ReadToEnd();
                            switch (fileExtension)
                            {
                                case "csv":
                                    channel.LoadMessagesFromCsv(content);
                                    break;
                                case "json":
                                    channel.LoadMessagesFromJson(content);
                                    break;
                            }
                        }

                        foreach(var msg in channel.Messages)
                        {
                            this.MessagesMap.Add(msg.Id, msg);

                            foreach(var attachment in msg.Attachments)
                            {
                                if(attachment.IsImage)
                                {
                                    this.ImageAttachments.Add(attachment);
                                }
                            }
                        }

                        this.TotalMessages += channel.Messages.Count;
                        this.Channels.Add(channel);
                        this.ChannelsMap[channel.Id] = channel;
                    }
                    else if (avatarRegex != null && avatarRegex.IsMatch(entry.FullName))
                    {
                        using (var s = entry.Open())
                        {
                            // Can't create BitmapImage here because it can only be accessed from the thread it was created in
                            s.CopyTo(this.Avatar);
                            this.Avatar.Position = 0;
                        }
                    }

                    if(j % 1000 == 0)
                    {
                        GC.Collect();
                    }
                }
            }

            Dispatcher.CurrentDispatcher.Invoke(() =>
            {
                var avImg = new BitmapImage();
                avImg.BeginInit();
                avImg.StreamSource = this.Avatar;
                avImg.CacheOption = BitmapCacheOption.OnLoad;
                avImg.EndInit();
                avImg.Freeze();

                this.User.AvatarImage = avImg;
            });

            this.ImageAttachments = this.ImageAttachments.OrderByDescending(o => Int64.Parse(o.Message.Id)).ToList();
            this.UsesUnsignedCDNLinks = ImageAttachments.Count > 0 && !ImageAttachments[0].IsSigned;
            this.LoadStatus.Status = $"Finished! Parsed {this.TotalMessages.ToString("N0", new NumberFormatInfo { NumberGroupSeparator = " " })} messages in {Math.Floor((DateTime.Now - startTime).TotalSeconds)}s\nPackage created at: {this.CreationTime.ToShortDateString()}";

            this.LoadStatus.Finished = true;

            GC.Collect();
        }

        public void LoadGuilds(string fileName)
        {
            /*
             * https://github.com/aamiaa/Data-Package-Tool/issues/12
             * 
             * The logic is as follows:
             * For packages created before 05.2024, use activity/reporting.
             * For packages created after 06.2024, use activity/analytics.
             * For packages created in-between, attempt to guess which one to use:
             *   If the account was registered in 2024, use activity/reporting since it doesn't matter.
             *   If the account has any events from before 2024, use activity/reporting.
             *   Otherwise use activity/analytics.
             * 
             * If activity/analytics isn't present, fallback to activity/modeling.
             * If activity/modeling also isn't present, fallback to activity/reporting.
             */

            using (var file = File.OpenRead(fileName))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
            {
                ZipArchiveEntry reportingFile = null;
                ZipArchiveEntry modelingFile = null;
                ZipArchiveEntry analyticsFile = null;

                var activityDir = DetectLayout(zip).ActivityDir;
                if (activityDir == null) // Partial data package without the activity folder
                {
                    this.GuildsLoadStatus.Finished = true;
                    return;
                }

                var activityDirPattern = Regex.Escape(activityDir);
                var reportingRegex = new Regex($@"^{activityDirPattern}/reporting/events.+\.json$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
                var modelingRegex = new Regex($@"^{activityDirPattern}/modeling/events.+\.json$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
                var analyticsRegex = new Regex($@"^{activityDirPattern}/analytics/events.+\.json$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

                foreach (var entry in zip.Entries)
                {
                    if (reportingRegex.IsMatch(entry.FullName))
                    {
                        reportingFile = entry;
                    } else if(modelingRegex.IsMatch(entry.FullName))
                    {
                        modelingFile = entry;
                    } else if(analyticsRegex.IsMatch(entry.FullName))
                    {
                        analyticsFile = entry;
                    }
                }

                if(reportingFile == null) // Technically it should always be present, but just in case
                {
                    this.GuildsLoadStatus.Finished = true;
                    return;
                }

                ActivityFile fileToUse = ActivityFile.Analytics;

                var startDate = new DateTime(2024, 5, 1);
                var endDate = new DateTime(2024, 6, 30);
                var creationTime = reportingFile.LastWriteTime.DateTime; // Using this instead of this.CreationTime to prevent race conditions
                if (creationTime < startDate)
                {
                    this.ActivityDataStatus.MissingData = false;
                    fileToUse = ActivityFile.Reporting;
                }
                else if (creationTime > endDate)
                {
                    fileToUse = ActivityFile.Analytics;
                }
                else
                {
                    // Get true account creation date (not the fingerprint date)
                    DateTime? registerDate = null;
                    bool hasEventsBefore2024 = false;
                    using (var data = new StreamReader(reportingFile.Open()))
                    {
                        var ignoreEvents = new HashSet<string>() {  "payment_", "subscription_" };
                        long bytesRead = 0;
                        while (!data.EndOfStream)
                        {
                            var line = data.ReadLine();
                            if(line.StartsWith("{\"event_type\":\"register\""))
                            {
                                var eventData = Newtonsoft.Json.JsonConvert.DeserializeObject<DAnalyticsEvent>(line);
                                registerDate = eventData.Timestamp;
                            } else if(!hasEventsBefore2024)
                            {
                                var eventData = Newtonsoft.Json.JsonConvert.DeserializeObject<DAnalyticsEvent>(line);
                                if(eventData.Timestamp.Year < 2024 && !ignoreEvents.Any(x => eventData.EventType.StartsWith(x)))
                                {
                                    hasEventsBefore2024 = true;
                                }
                            }

                            bytesRead += line.Length;
                            this.GuildsLoadStatus.Progress = (int)((double)bytesRead / (long)reportingFile.Length * 100);

                            if(registerDate != null && hasEventsBefore2024)
                            {
                                break;
                            }
                        }
                    }

                    if(registerDate == null)
                    {
                        throw new Exception("Couldn't find the register event");
                    }

                    // Use activity/reporting for 2024 accounts, since pre-2024 events being nuked won't affect those
                    if (((DateTime)registerDate).Year == 2024 || hasEventsBefore2024)
                    {
                        this.ActivityDataStatus.MissingData = false;
                        fileToUse = ActivityFile.Reporting;
                    } else
                    {
                        fileToUse = ActivityFile.Analytics;
                    }
                }

                if(fileToUse == ActivityFile.Analytics && analyticsFile == null)
                {
                    if (modelingFile == null)
                    {
                        // Analytics disabled. Fallback to activity/reporting.
                        this.ActivityDataStatus.Status = AnalyticsStatus.DisabledNow;
                        this.ActivityDataStatus.MissingData = true;
                        fileToUse = ActivityFile.Reporting;
                    }
                    else
                    {
                        /*
                         * The MissingData bool here makes a big assumption that the edge case of
                         * "disable analytics & modeling -> re-enable just modeling" will never happen.
                         * 
                         * There is no reliable way to verify this, since the `privacy_control_updated`
                         * event is not in the modeling file. The closest thing we could do is check
                         * if the earliest event in modeling is `update_user_settings`, but that would
                         * require json-parsing every single line, which would slow down the whole process.
                         */
                        this.ActivityDataStatus.Status = AnalyticsStatus.PartiallyDisabledNow;
                        this.ActivityDataStatus.MissingData = true;
                        fileToUse = ActivityFile.Modeling;
                    }
                }

                ZipArchiveEntry entryToUse = null;
                switch (fileToUse)
                {
                    case ActivityFile.Analytics:
                        entryToUse = analyticsFile;
                        break;
                    case ActivityFile.Modeling:
                        entryToUse = modelingFile;
                        break;
                    case ActivityFile.Reporting:
                        entryToUse = reportingFile;
                        break;
                }

                using (var data = new StreamReader(entryToUse.Open()))
                {
                    long bytesRead = 0;
                    while (!data.EndOfStream)
                    {
                        var line = data.ReadLine();
                        bytesRead += line.Length;

                        this.GuildsLoadStatus.Progress = (int)((double)bytesRead / (long)entryToUse.Length * 100);
                        ProcessAnalyticsLine(line);
                    }
                }
            }

            this.AcceptedInvites = this.AcceptedInvites.OrderBy(o => o.Timestamp.Ticks).ToList();

            foreach (var eventData in this.AcceptedInvites)
            {
                var guild = this.JoinedGuilds.Find(x => x.Id == eventData.GuildId);
                if (guild == null)
                {
                    this.JoinedGuilds.Add(new DAnalyticsGuild
                    {
                        Id = eventData.GuildId,
                        JoinType = "invite",
                        Invites = GetGuildInvites(eventData.GuildId,eventData.InviteCode),
                        Timestamp = eventData.Timestamp
                    });
                }
                else
                {
                    if (!guild.Invites.Contains(eventData.InviteCode))
                    {
                        guild.Invites.Add(eventData.InviteCode);
                    }

                    // Handle the case where the original join didn't create a guild_join event, but did create accepted_instant_invite, and then a rejoin created a newer guild_join
                    // (i.e. use older date from accepted_instant_invite if there is one)
                    var joinDate = eventData.Timestamp;
                    if (joinDate.Ticks < guild.Timestamp.Ticks)
                    {
                        guild.Timestamp = joinDate;
                    }
                }
            }

            this.JoinedGuilds = this.JoinedGuilds.OrderByDescending(o => o.Timestamp.Ticks).ToList();
            this.GuildsLoadStatus.Finished = true;

            GC.Collect();
        }

        private void ProcessAnalyticsLine(string line)
        {
            // Pro optimization
            if (
                !line.StartsWith("{\"event_type\":\"guild_joined") && !line.StartsWith("{\"event_type\":\"create_guild")
                && !line.StartsWith("{\"event_type\":\"accepted_instant_invite") && !line.StartsWith("{\"event_type\":\"privacy_control_updated")
                && !line.StartsWith("{\"event_type\":\"network_action_invite_resolve")
            )
            {
                return;
            }

            var eventData = Newtonsoft.Json.JsonConvert.DeserializeObject<DAnalyticsEvent>(line);

            switch (eventData.EventType)
            {
                case "guild_joined":
                case "guild_joined_pending":
                    var idx = this.JoinedGuilds.FindIndex(x => x.Id == eventData.GuildId);
                    if (idx > -1)
                    {
                        var guild = this.JoinedGuilds[idx];
                        if (eventData.InviteCode != null && !guild.Invites.Contains(eventData.InviteCode))
                        {
                            guild.Invites.Add(eventData.InviteCode);
                        }

                        // Get the earliest join date
                        var timestamp = eventData.Timestamp;
                        if (timestamp < guild.Timestamp)
                        {
                            guild.Timestamp = timestamp;
                        }
                    }
                    else
                    {
                        this.JoinedGuilds.Add(new DAnalyticsGuild
                        {
                            Id = eventData.GuildId,
                            JoinType = eventData.JoinType,
                            JoinMethod = eventData.JoinMethod,
                            ApplicationId = eventData.ApplicationId,
                            Location = eventData.Location,
                            Invites = GetGuildInvites(eventData.GuildId, eventData.InviteCode),
                            Timestamp = eventData.Timestamp
                        });
                    }
                    break;
                case "create_guild":
                    this.JoinedGuilds.Add(new DAnalyticsGuild
                    {
                        Id = eventData.GuildId,
                        JoinType = "created by you",
                        Invites = GetGuildInvites(eventData.GuildId, null),
                        Timestamp = eventData.Timestamp
                    });
                    break;
                case "accepted_instant_invite":
                    if (eventData.GuildId != null) this.AcceptedInvites.Add(eventData);
                    break;
                case "network_action_invite_resolve":
                    if (eventData.GuildId != null)
                    {
                        if(!this.ResolvedInvites.ContainsKey(eventData.GuildId)) this.ResolvedInvites[eventData.GuildId] = new List<string>();
                        this.ResolvedInvites[eventData.GuildId].Add(eventData.InviteCode);
                    }
                    break;
                case "privacy_control_updated":
                    // Since this event is only in activity/analytics (aka if we've reached this point then we're 100% processing that file)
                    // then we only care if only that file's analytics have been toggled in the past.
                    if (eventData.ControlType == "usage_statistics")
                    {
                        if (this.ActivityDataStatus.MissingData == null)
                        {
                            this.ActivityDataStatus.MissingData = true;
                        }
                        this.ActivityDataStatus.Status = AnalyticsStatus.DisabledBefore;

                        if (this.ActivityDataStatus.CutoffDate == null || eventData.Timestamp < this.ActivityDataStatus.CutoffDate)
                        {
                            this.ActivityDataStatus.CutoffDate = eventData.Timestamp;
                        }
                    }
                    break;
            }
        }
    }
}
