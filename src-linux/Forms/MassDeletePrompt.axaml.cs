using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Data_Package_Tool.Classes;
using Data_Package_Tool.Helpers;

namespace Data_Package_Tool
{
    public partial class MassDeletePrompt : Window
    {
        public bool DialogSuccess = false;

        private TextBlock delayLb;
        private Slider delayTb;

        public MassDeletePrompt()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            delayLb = this.FindControl<TextBlock>("DelayLb");
            delayTb = this.FindControl<Slider>("DelayTb");
            delayLb.Text = $"Delay: {(int)delayTb.Value * 100}ms";
        }

        private void DelayTb_ValueChanged(object sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (delayLb != null && delayTb != null)
            {
                delayLb.Text = $"Delay: {(int)delayTb.Value * 100}ms";
            }
        }

        private async void StartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Discord.UserToken == null)
            {
                await Util.MsgBoxErrAsync(Consts.MissingTokenError);
                return;
            }
            if (!Discord.ValidateToken(Discord.UserToken, Main.DataPackage.User.Id))
            {
                await Util.MsgBoxErrAsync(Consts.InvalidTokenError);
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
