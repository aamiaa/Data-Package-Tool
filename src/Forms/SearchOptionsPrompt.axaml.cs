using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Data_Package_Tool.Helpers;
using System;
using System.Collections.Specialized;

namespace Data_Package_Tool
{
    public partial class SearchOptionsPrompt : Window
    {
        private bool ChangesMade = false;
        public SearchOptionsPrompt()
        {
            InitializeComponent();

            AddHandler(ToggleButton.IsCheckedChangedEvent, dummyValueChanged);
            sortOrderCmb.SelectionChanged += dummyValueChanged;
            beforeDateDtp.SelectedDateChanged += dummyValueChanged;
            beforeTimeDtp.SelectedTimeChanged += (s, e) => ChangesMade = true;
            afterDateDtp.SelectedDateChanged += dummyValueChanged;
            afterTimeDtp.SelectedTimeChanged += (s, e) => ChangesMade = true;
        }

        private void FiltersPrompt_Load(object sender, RoutedEventArgs e)
        {
            if (Properties.Settings.Default.SearchMode == "exact")
            {
                exactMatchRb.IsChecked = true;
            }
            else if (Properties.Settings.Default.SearchMode == "words")
            {
                wordsMatchRb.IsChecked = true;
            }
            else if (Properties.Settings.Default.SearchMode == "regex")
            {
                regexMatchRb.IsChecked = true;
            }

            if (Properties.Settings.Default.SortMode == "asc")
            {
                sortOrderCmb.SelectedIndex = 1;
            }
            else if (Properties.Settings.Default.SortMode == "desc")
            {
                sortOrderCmb.SelectedIndex = 0;
            }

            excludeGuildsCb.IsChecked = Properties.Settings.Default.SearchExcludeGuilds;
            excludeDmsCb.IsChecked = Properties.Settings.Default.SearchExcludeDMs;
            excludeGroupDmsCb.IsChecked = Properties.Settings.Default.SearchExcludeGDMs;
            excludeDeletedCb.IsChecked = Properties.Settings.Default.SearchExcludeDeleted;
            hasImageCb.IsChecked = Properties.Settings.Default.SearchHasImage;
            hasVideoCb.IsChecked = Properties.Settings.Default.SearchHasVideo;
            hasFileCb.IsChecked = Properties.Settings.Default.SearchHasFile;
            caseSensitiveCb.IsChecked = Properties.Settings.Default.SearchCaseSensitive;
            beforeDateCb.IsChecked = Properties.Settings.Default.SearchBeforeEnabled;
            afterDateCb.IsChecked = Properties.Settings.Default.SearchAfterEnabled;

            if (Properties.Settings.Default.SearchExcludeIDs != null)
            {
                foreach (var id in Properties.Settings.Default.SearchExcludeIDs)
                {
                    excludedIdsLb.Items.Add(id);
                }
            }

            if (Properties.Settings.Default.SearchWhitelistIDs != null)
            {
                foreach (var id in Properties.Settings.Default.SearchWhitelistIDs)
                {
                    whitelistIdsLb.Items.Add(id);
                }
            }

            beforeDateDtp.SelectedDate = Properties.Settings.Default.SearchBeforeDate.Date;
            beforeTimeDtp.SelectedTime = Properties.Settings.Default.SearchBeforeDate.TimeOfDay;
            afterDateDtp.SelectedDate = Properties.Settings.Default.SearchAfterDate.Date;
            afterTimeDtp.SelectedTime = Properties.Settings.Default.SearchAfterDate.TimeOfDay;

            Dispatcher.UIThread.Post(() => ChangesMade = false);
        }

        private void saveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (exactMatchRb.IsChecked == true)
            {
                Properties.Settings.Default.SearchMode = "exact";
            }
            else if (wordsMatchRb.IsChecked == true)
            {
                Properties.Settings.Default.SearchMode = "words";
            }
            else if (regexMatchRb.IsChecked == true)
            {
                Properties.Settings.Default.SearchMode = "regex";
            }

            if (sortOrderCmb.SelectedIndex == 1)
            {
                Properties.Settings.Default.SortMode = "asc";
            }
            else if (sortOrderCmb.SelectedIndex == 0)
            {
                Properties.Settings.Default.SortMode = "desc";
            }

            Properties.Settings.Default.SearchExcludeGuilds = excludeGuildsCb.IsChecked == true;
            Properties.Settings.Default.SearchExcludeDMs = excludeDmsCb.IsChecked == true;
            Properties.Settings.Default.SearchExcludeGDMs = excludeGroupDmsCb.IsChecked == true;
            Properties.Settings.Default.SearchExcludeDeleted = excludeDeletedCb.IsChecked == true;
            Properties.Settings.Default.SearchHasImage = hasImageCb.IsChecked == true;
            Properties.Settings.Default.SearchHasVideo = hasVideoCb.IsChecked == true;
            Properties.Settings.Default.SearchHasFile = hasFileCb.IsChecked == true;
            Properties.Settings.Default.SearchBeforeEnabled = beforeDateCb.IsChecked == true;
            Properties.Settings.Default.SearchAfterEnabled = afterDateCb.IsChecked == true;
            Properties.Settings.Default.SearchCaseSensitive = caseSensitiveCb.IsChecked == true;

            var excludeIds = new StringCollection();
            foreach (string item in excludedIdsLb.Items)
            {
                excludeIds.Add(item);
            }
            Properties.Settings.Default.SearchExcludeIDs = excludeIds;

            var whitelistIds = new StringCollection();
            foreach (string item in whitelistIdsLb.Items)
            {
                whitelistIds.Add(item);
            }
            Properties.Settings.Default.SearchWhitelistIDs = whitelistIds;

            Properties.Settings.Default.SearchBeforeDate = GetDate(beforeDateDtp, beforeTimeDtp);
            Properties.Settings.Default.SearchAfterDate = GetDate(afterDateDtp, afterTimeDtp);

            Properties.Settings.Default.Save();
            ChangesMade = false;
            Close();
        }

        private static DateTime GetDate(CalendarDatePicker date, TimePicker time)
        {
            return (date.SelectedDate ?? DateTime.Today) + (time.SelectedTime ?? TimeSpan.Zero);
        }

        private async void addBtn_Click(object sender, RoutedEventArgs e)
        {
            string id = await InputBox.Show("Enter the id", "Prompt");
            if (id == "") return;
            if (!excludedIdsLb.Items.Contains(id))
            {
                excludedIdsLb.Items.Add(id);
                ChangesMade = true;
            }
        }

        private void removeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (excludedIdsLb.SelectedIndex > -1)
            {
                int oldIdx = excludedIdsLb.SelectedIndex;
                excludedIdsLb.Items.RemoveAt(excludedIdsLb.SelectedIndex);
                if (excludedIdsLb.Items.Count > 0)
                {
                    excludedIdsLb.SelectedIndex = Math.Min(oldIdx, excludedIdsLb.Items.Count - 1);
                }
                ChangesMade = true;
            }
        }

        private async void addWhitelistBtn_Click(object sender, RoutedEventArgs e)
        {
            string id = await InputBox.Show("Enter the id", "Prompt");
            if (id == "") return;
            if (!whitelistIdsLb.Items.Contains(id))
            {
                whitelistIdsLb.Items.Add(id);
                ChangesMade = true;
            }
        }

        private void removeWhitelistBtn_Click(object sender, RoutedEventArgs e)
        {
            if (whitelistIdsLb.SelectedIndex > -1)
            {
                int oldIdx = whitelistIdsLb.SelectedIndex;
                whitelistIdsLb.Items.RemoveAt(whitelistIdsLb.SelectedIndex);
                if (whitelistIdsLb.Items.Count > 0)
                {
                    whitelistIdsLb.SelectedIndex = Math.Min(oldIdx, whitelistIdsLb.Items.Count - 1);
                }
                ChangesMade = true;
            }
        }

        private void beforeDateCb_CheckedChanged(object sender, RoutedEventArgs e)
        {
            beforeDatePanel.IsEnabled = beforeDateCb.IsChecked == true;
            ChangesMade = true;
        }

        private void afterDateCb_CheckedChanged(object sender, RoutedEventArgs e)
        {
            afterDatePanel.IsEnabled = afterDateCb.IsChecked == true;
            ChangesMade = true;
        }

        private void SearchOptionsPrompt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }

        private async void SearchOptionsPrompt_FormClosing(object sender, WindowClosingEventArgs e)
        {
            if (ChangesMade)
            {
                e.Cancel = true;

                var result = await Util.MsgBoxWarn("Your changes will be lost. Are you sure you want to close?", "Warning", MessageBoxButtons.YesNoCancel);
                if (result == DialogResult.Yes)
                {
                    ChangesMade = false;
                    Close();
                }
            }
        }

        private void dummyValueChanged(object sender, EventArgs e)
        {
            ChangesMade = true;
        }
    }
}
