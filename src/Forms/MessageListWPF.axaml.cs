using Avalonia.Controls;
using Data_Package_Tool.Classes.Parsing;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Data_Package_Tool
{
    /// <summary>
    /// Interaction logic for MessageListWPF.axaml
    /// </summary>
    public partial class MessageListWPF : UserControl
    {
        public ObservableCollection<DMessage> Messages { get; set; } = new ObservableCollection<DMessage>();
        public MessageListWPF()
        {
            InitializeComponent();
            this.DataContext = this;
        }

        public void Clear()
        {
            Messages.Clear();
        }

        public void DisplayMessages(List<DMessage> messages)
        {
            foreach(var msg in messages)
            {
                Messages.Add(msg);
            }

            mainList.ScrollIntoView(0);
        }
    }
}
