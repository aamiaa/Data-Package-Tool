using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Data_Package_Tool.Properties
{
    internal sealed class Settings
    {
        private static readonly Settings defaultInstance = new Settings();

        public static Settings Default => defaultInstance;

        private sealed class SettingsData
        {
            public string UseDiscordInstance { get; set; } = "default";
            public bool SearchExcludeGuilds { get; set; }
            public bool SearchExcludeDMs { get; set; }
            public bool SearchExcludeGDMs { get; set; }
            public List<string> SearchExcludeIDs { get; set; } = new();
            public string SearchMode { get; set; } = "exact";
            public List<string> DeletedMessageIDs { get; set; } = new();
            public List<string> SearchWhitelistIDs { get; set; } = new();
            public bool SearchBeforeEnabled { get; set; }
            public DateTime SearchBeforeDate { get; set; } = new DateTime(2023, 1, 1);
            public bool SearchAfterEnabled { get; set; }
            public DateTime SearchAfterDate { get; set; } = new DateTime(2023, 1, 1);
            public bool SearchCaseSensitive { get; set; }
            public string SortMode { get; set; } = "desc";
            public bool SearchHasImage { get; set; }
            public bool SearchHasFile { get; set; }
            public bool SearchHasVideo { get; set; }
            public List<string> ResolvedDeletedUsers { get; set; } = new();
            public bool CheckForUpdates { get; set; } = true;
            public bool SearchExcludeDeleted { get; set; }
        }

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DataPackageTool",
            "settings.json");

        private SettingsData _data;

        private StringCollection _searchExcludeIDs;
        private StringCollection _deletedMessageIDs;
        private StringCollection _searchWhitelistIDs;
        private StringCollection _resolvedDeletedUsers;

        private Settings()
        {
            _data = Load();
            _searchExcludeIDs = ToCollection(_data.SearchExcludeIDs);
            _deletedMessageIDs = ToCollection(_data.DeletedMessageIDs);
            _searchWhitelistIDs = ToCollection(_data.SearchWhitelistIDs);
            _resolvedDeletedUsers = ToCollection(_data.ResolvedDeletedUsers);
        }

        private static SettingsData Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<SettingsData>(json) ?? new SettingsData();
                }
            }
            catch (Exception)
            {
            }

            return new SettingsData();
        }

        private static StringCollection ToCollection(List<string> values)
        {
            var collection = new StringCollection();
            if (values != null && values.Count > 0)
            {
                collection.AddRange(values.ToArray());
            }
            return collection;
        }

        private static List<string> ToList(StringCollection collection)
        {
            return collection?.Cast<string>().ToList() ?? new List<string>();
        }

        public string UseDiscordInstance
        {
            get => _data.UseDiscordInstance;
            set => _data.UseDiscordInstance = value;
        }

        public bool SearchExcludeGuilds
        {
            get => _data.SearchExcludeGuilds;
            set => _data.SearchExcludeGuilds = value;
        }

        public bool SearchExcludeDMs
        {
            get => _data.SearchExcludeDMs;
            set => _data.SearchExcludeDMs = value;
        }

        public bool SearchExcludeGDMs
        {
            get => _data.SearchExcludeGDMs;
            set => _data.SearchExcludeGDMs = value;
        }

        public StringCollection SearchExcludeIDs
        {
            get => _searchExcludeIDs;
            set => _searchExcludeIDs = value ?? new StringCollection();
        }

        public string SearchMode
        {
            get => _data.SearchMode;
            set => _data.SearchMode = value;
        }

        public StringCollection DeletedMessageIDs
        {
            get => _deletedMessageIDs;
            set => _deletedMessageIDs = value ?? new StringCollection();
        }

        public StringCollection SearchWhitelistIDs
        {
            get => _searchWhitelistIDs;
            set => _searchWhitelistIDs = value ?? new StringCollection();
        }

        public bool SearchBeforeEnabled
        {
            get => _data.SearchBeforeEnabled;
            set => _data.SearchBeforeEnabled = value;
        }

        public DateTime SearchBeforeDate
        {
            get => _data.SearchBeforeDate;
            set => _data.SearchBeforeDate = value;
        }

        public bool SearchAfterEnabled
        {
            get => _data.SearchAfterEnabled;
            set => _data.SearchAfterEnabled = value;
        }

        public DateTime SearchAfterDate
        {
            get => _data.SearchAfterDate;
            set => _data.SearchAfterDate = value;
        }

        public bool SearchCaseSensitive
        {
            get => _data.SearchCaseSensitive;
            set => _data.SearchCaseSensitive = value;
        }

        public string SortMode
        {
            get => _data.SortMode;
            set => _data.SortMode = value;
        }

        public bool SearchHasImage
        {
            get => _data.SearchHasImage;
            set => _data.SearchHasImage = value;
        }

        public bool SearchHasFile
        {
            get => _data.SearchHasFile;
            set => _data.SearchHasFile = value;
        }

        public bool SearchHasVideo
        {
            get => _data.SearchHasVideo;
            set => _data.SearchHasVideo = value;
        }

        public StringCollection ResolvedDeletedUsers
        {
            get => _resolvedDeletedUsers;
            set => _resolvedDeletedUsers = value ?? new StringCollection();
        }

        public bool CheckForUpdates
        {
            get => _data.CheckForUpdates;
            set => _data.CheckForUpdates = value;
        }

        public bool SearchExcludeDeleted
        {
            get => _data.SearchExcludeDeleted;
            set => _data.SearchExcludeDeleted = value;
        }

        public void Upgrade() { }

        public void Save()
        {
            try
            {
                _data.SearchExcludeIDs = ToList(_searchExcludeIDs);
                _data.DeletedMessageIDs = ToList(_deletedMessageIDs);
                _data.SearchWhitelistIDs = ToList(_searchWhitelistIDs);
                _data.ResolvedDeletedUsers = ToList(_resolvedDeletedUsers);

                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception)
            {
            }
        }
    }
}
