using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Helpers;

namespace Data_Package_Tool
{
    public partial class MassDeletePrompt : Window
    {
        public bool DialogSuccess = false;
        public MassDeletePrompt()
        {
            InitializeComponent();
        }

        private void delayTb_Scroll(object sender, RangeBaseValueChangedEventArgs e)
        {
            delayLb.Text = $"Delay: {GetDelay()}ms";
        }

        private async void startBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Discord.UserToken == null)
            {
                await Util.MsgBoxErr(Consts.MissingTokenError);
                return;
            }
            if (!Discord.ValidateToken(Discord.UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErr(Consts.InvalidTokenError);
                return;
            }

            DialogSuccess = true;
            Close();
        }

        public int GetDelay()
        {
            return (int)delayTb.Value * 100;
        }
    }
}
