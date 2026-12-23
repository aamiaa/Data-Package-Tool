using Avalonia.Controls;
using Avalonia.Interactivity;
using Data_Package_Tool.Helpers;
using System;
using System.Threading.Tasks;

namespace Data_Package_Tool
{
    public partial class InputBox : Window
    {
        public InputBox()
        {
            InitializeComponent();
        }

        private void InputBox_Opened(object sender, EventArgs e)
        {
            inputTb.Focus();
        }

        private void okBtn_Click(object sender, RoutedEventArgs e)
        {
            Close(inputTb.Text);
        }

        private void cancelBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        public static async Task<string> Show(string prompt, string title = "Data Package Tool")
        {
            var box = new InputBox { Title = title };
            box.promptLb.Text = prompt;

            return await box.ShowDialog<string>(Util.ActiveWindow) ?? "";
        }
    }
}
