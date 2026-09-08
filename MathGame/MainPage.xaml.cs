namespace MathGame
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private int BuildOpsMask()
        {
            int mask = 0;
            mask |= (cbAddition.IsChecked ? 1 : 0);       
            mask |= (cbSubtraction.IsChecked ? 2 : 0);   
            mask |= (cbMultiplication.IsChecked ? 4 : 0); 
            mask |= (cbDivision.IsChecked ? 8 : 0);       
            return mask;
        }

        private async void BtnEasy_Clicked(object sender, EventArgs e)
        {
            int ops = BuildOpsMask();
            await Shell.Current.GoToAsync($"{nameof(GamePage)}?dificuldade=0&ops={ops}");
        }

        private async void BtnMedium_Clicked(object sender, EventArgs e)
        {
            int ops = BuildOpsMask();
            await Shell.Current.GoToAsync($"{nameof(GamePage)}?dificuldade=1&ops={ops}");
        }

        private async void BtnHard_Clicked(object sender, EventArgs e)
        {
            int ops = BuildOpsMask();
            await Shell.Current.GoToAsync($"{nameof(GamePage)}?dificuldade=2&ops={ops}");
        }
    }
}