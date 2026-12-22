using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class SearchOptionsPrompt : Window
    {
        private bool ChangesMade = false;
        private bool ForceClose = false;
        private bool ConfirmingClose = false;

        private RadioButton exactMatchRb;
        private RadioButton wordsMatchRb;
        private RadioButton regexMatchRb;
        private ComboBox sortOrderCmb;
        private CheckBox excludeGuildsCb;
        private CheckBox excludeDmsCb;
        private CheckBox excludeGroupDmsCb;
        private CheckBox excludeDeletedCb;
        private CheckBox hasImageCb;
        private CheckBox hasVideoCb;
        private CheckBox hasFileCb;
        private CheckBox caseSensitiveCb;
        private CheckBox beforeDateCb;
        private CheckBox afterDateCb;
        private DatePicker beforeDateDtp;
        private DatePicker afterDateDtp;
        private ListBox excludedIdsLb;
        private ListBox whitelistIdsLb;

        private readonly ObservableCollection<string> excludedIds = new();
        private readonly ObservableCollection<string> whitelistIds = new();

        public SearchOptionsPrompt()
        {
            InitializeComponent();

            excludedIdsLb.ItemsSource = excludedIds;
            whitelistIdsLb.ItemsSource = whitelistIds;

            sortOrderCmb.ItemsSource = new[] { "Newest first", "Oldest first" };

            LoadSettings();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);

            exactMatchRb = this.FindControl<RadioButton>("ExactMatchRb");
            wordsMatchRb = this.FindControl<RadioButton>("WordsMatchRb");
            regexMatchRb = this.FindControl<RadioButton>("RegexMatchRb");
            sortOrderCmb = this.FindControl<ComboBox>("SortOrderCmb");
            excludeGuildsCb = this.FindControl<CheckBox>("ExcludeGuildsCb");
            excludeDmsCb = this.FindControl<CheckBox>("ExcludeDmsCb");
            excludeGroupDmsCb = this.FindControl<CheckBox>("ExcludeGroupDmsCb");
            excludeDeletedCb = this.FindControl<CheckBox>("ExcludeDeletedCb");
            hasImageCb = this.FindControl<CheckBox>("HasImageCb");
            hasVideoCb = this.FindControl<CheckBox>("HasVideoCb");
            hasFileCb = this.FindControl<CheckBox>("HasFileCb");
            caseSensitiveCb = this.FindControl<CheckBox>("CaseSensitiveCb");
            beforeDateCb = this.FindControl<CheckBox>("BeforeDateCb");
            afterDateCb = this.FindControl<CheckBox>("AfterDateCb");
            beforeDateDtp = this.FindControl<DatePicker>("BeforeDateDtp");
            afterDateDtp = this.FindControl<DatePicker>("AfterDateDtp");
            excludedIdsLb = this.FindControl<ListBox>("ExcludedIdsLb");
            whitelistIdsLb = this.FindControl<ListBox>("WhitelistIdsLb");
        }

        private void LoadSettings()
        {
            var settings = Properties.Settings.Default;

            if (settings.SearchMode == "exact") exactMatchRb.IsChecked = true;
            else if (settings.SearchMode == "words") wordsMatchRb.IsChecked = true;
            else if (settings.SearchMode == "regex") regexMatchRb.IsChecked = true;

            sortOrderCmb.SelectedIndex = settings.SortMode == "asc" ? 1 : 0;

            excludeGuildsCb.IsChecked = settings.SearchExcludeGuilds;
            excludeDmsCb.IsChecked = settings.SearchExcludeDMs;
            excludeGroupDmsCb.IsChecked = settings.SearchExcludeGDMs;
            excludeDeletedCb.IsChecked = settings.SearchExcludeDeleted;
            hasImageCb.IsChecked = settings.SearchHasImage;
            hasVideoCb.IsChecked = settings.SearchHasVideo;
            hasFileCb.IsChecked = settings.SearchHasFile;
            caseSensitiveCb.IsChecked = settings.SearchCaseSensitive;
            beforeDateCb.IsChecked = settings.SearchBeforeEnabled;
            afterDateCb.IsChecked = settings.SearchAfterEnabled;

            if (settings.SearchExcludeIDs != null)
            {
                foreach (var id in settings.SearchExcludeIDs)
                {
                    excludedIds.Add(id);
                }
            }

            if (settings.SearchWhitelistIDs != null)
            {
                foreach (var id in settings.SearchWhitelistIDs)
                {
                    whitelistIds.Add(id);
                }
            }

            beforeDateDtp.SelectedDate = new DateTimeOffset(settings.SearchBeforeDate);
            afterDateDtp.SelectedDate = new DateTimeOffset(settings.SearchAfterDate);
            beforeDateDtp.IsEnabled = beforeDateCb.IsChecked == true;
            afterDateDtp.IsEnabled = afterDateCb.IsChecked == true;

            ChangesMade = false;
        }

        private void MarkChanged(object sender, RoutedEventArgs e)
        {
            ChangesMade = true;
        }

        private void BeforeDateCb_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (beforeDateDtp != null) beforeDateDtp.IsEnabled = beforeDateCb.IsChecked == true;
            ChangesMade = true;
        }

        private void AfterDateCb_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (afterDateDtp != null) afterDateDtp.IsEnabled = afterDateCb.IsChecked == true;
            ChangesMade = true;
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            var settings = Properties.Settings.Default;

            if (exactMatchRb.IsChecked == true) settings.SearchMode = "exact";
            else if (wordsMatchRb.IsChecked == true) settings.SearchMode = "words";
            else if (regexMatchRb.IsChecked == true) settings.SearchMode = "regex";

            settings.SortMode = sortOrderCmb.SelectedIndex == 1 ? "asc" : "desc";

            settings.SearchExcludeGuilds = excludeGuildsCb.IsChecked == true;
            settings.SearchExcludeDMs = excludeDmsCb.IsChecked == true;
            settings.SearchExcludeGDMs = excludeGroupDmsCb.IsChecked == true;
            settings.SearchExcludeDeleted = excludeDeletedCb.IsChecked == true;
            settings.SearchHasImage = hasImageCb.IsChecked == true;
            settings.SearchHasVideo = hasVideoCb.IsChecked == true;
            settings.SearchHasFile = hasFileCb.IsChecked == true;
            settings.SearchBeforeEnabled = beforeDateCb.IsChecked == true;
            settings.SearchAfterEnabled = afterDateCb.IsChecked == true;
            settings.SearchCaseSensitive = caseSensitiveCb.IsChecked == true;

            var excludeIds = new System.Collections.Specialized.StringCollection();
            excludeIds.AddRange(System.Linq.Enumerable.ToArray(excludedIds));
            settings.SearchExcludeIDs = excludeIds;

            var whitelistIdsCollection = new System.Collections.Specialized.StringCollection();
            whitelistIdsCollection.AddRange(System.Linq.Enumerable.ToArray(whitelistIds));
            settings.SearchWhitelistIDs = whitelistIdsCollection;

            if (beforeDateDtp.SelectedDate != null) settings.SearchBeforeDate = beforeDateDtp.SelectedDate.Value.DateTime;
            if (afterDateDtp.SelectedDate != null) settings.SearchAfterDate = afterDateDtp.SelectedDate.Value.DateTime;

            settings.Save();
            ChangesMade = false;
            ForceClose = true;
            Close();
        }

        private async void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            string id = await Util.InputBoxAsync("Enter the id", "Prompt");
            if (string.IsNullOrEmpty(id)) return;
            if (!excludedIds.Contains(id))
            {
                excludedIds.Add(id);
                ChangesMade = true;
            }
        }

        private void RemoveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (excludedIdsLb.SelectedIndex > -1)
            {
                excludedIds.RemoveAt(excludedIdsLb.SelectedIndex);
                ChangesMade = true;
            }
        }

        private async void AddWhitelistBtn_Click(object sender, RoutedEventArgs e)
        {
            string id = await Util.InputBoxAsync("Enter the id", "Prompt");
            if (string.IsNullOrEmpty(id)) return;
            if (!whitelistIds.Contains(id))
            {
                whitelistIds.Add(id);
                ChangesMade = true;
            }
        }

        private void RemoveWhitelistBtn_Click(object sender, RoutedEventArgs e)
        {
            if (whitelistIdsLb.SelectedIndex > -1)
            {
                whitelistIds.RemoveAt(whitelistIdsLb.SelectedIndex);
                ChangesMade = true;
            }
        }

        protected override void OnClosing(WindowClosingEventArgs e)
        {
            if (!ForceClose && ChangesMade && !ConfirmingClose)
            {
                e.Cancel = true;
                ConfirmingClose = true;
                _ = ConfirmCloseAsync();
            }

            base.OnClosing(e);
        }

        private async Task ConfirmCloseAsync()
        {
            var result = await Util.MsgBoxWarnAsync("Your changes will be lost. Are you sure you want to close?", "Warning", MsgBoxButtons.YesNo);
            if (result == MsgBoxResult.Yes)
            {
                ForceClose = true;
                Close();
            }
            else
            {
                ConfirmingClose = false;
            }
        }
    }
}
