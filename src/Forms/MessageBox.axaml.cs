using Avalonia.Controls;
using Avalonia.Layout;
using Data_Package_Tool.Helpers;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public enum DialogResult
    {
        None,
        OK,
        Yes,
        No,
        Cancel
    }

    public enum MessageBoxButtons
    {
        OK,
        YesNo,
        YesNoCancel
    }

    public partial class MessageBox : Window
    {
        public MessageBox()
        {
            InitializeComponent();
        }

        private void AddButtons(params DialogResult[] results)
        {
            foreach (var result in results)
            {
                var btn = new Button
                {
                    Content = result.ToString(),
                    MinWidth = 75,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    IsDefault = result == results[0],
                    IsCancel = result == results[^1]
                };
                btn.Click += (s, e) => Close(result);
                buttonsPanel.Children.Add(btn);
            }
        }

        public static Task<DialogResult> Show(string msg, string title, MessageBoxButtons btns)
        {
            var box = new MessageBox { Title = title };
            box.messageLb.Text = msg;

            switch (btns)
            {
                case MessageBoxButtons.OK:
                    box.AddButtons(DialogResult.OK);
                    break;
                case MessageBoxButtons.YesNo:
                    box.AddButtons(DialogResult.Yes, DialogResult.No);
                    break;
                case MessageBoxButtons.YesNoCancel:
                    box.AddButtons(DialogResult.Yes, DialogResult.No, DialogResult.Cancel);
                    break;
            }

            return box.ShowDialog<DialogResult>(Util.ActiveWindow);
        }
    }
}
