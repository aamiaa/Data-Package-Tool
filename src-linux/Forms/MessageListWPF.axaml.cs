using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes.Parsing;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Data_Package_Tool
{
    public partial class MessageListWPF : UserControl
    {
        public ObservableCollection<DMessage> Messages { get; set; } = new ObservableCollection<DMessage>();

        public MessageListWPF()
        {
            InitializeComponent();
            this.DataContext = this;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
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
        }
    }
}
