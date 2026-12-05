using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Data_Package_Tool.Classes.Parsing
{
    public class DMessage : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public string Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string Content { get; set; }
        public List<DAttachment> Attachments { get; } = new List<DAttachment>();
        public DChannel Channel { get; set; }

        // Raises PropertyChanged so bound WPF views (ex. MessageWPF) update when this is set from WinForms code
        private bool _isDeleted = false;
        public bool IsDeleted
        {
            get { return _isDeleted; }
            set
            {
                if (_isDeleted == value) return;
                _isDeleted = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDeleted)));
            }
        }

        public string GetMessageLink()
        {
            string guild;
            if (this.Channel.Guild != null)
            {
                guild = this.Channel.Guild.Id;
            }
            else if (this.Channel.IsDM() || this.Channel.IsGroupDM())
            {
                guild = "@me";
            }
            else
            {
                throw new Exception($"Unable to find the server this message was sent in. This usually happens if you've left the server.");
            }

            return $"{guild}/{this.Channel.Id}/{this.Id}";
        }
    }
}
