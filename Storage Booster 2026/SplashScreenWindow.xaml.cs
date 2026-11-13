using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace Storage_Booster_2026
{
    public partial class SplashScreenWindow : Window
    {
        public SplashScreenWindow()
        {
            InitializeComponent();
            StartSequence();
        }

        private async void StartSequence()
        {
            LoadingText.Text = "[01/05] INITIALIZING QUANTUM STORAGE KERNEL...";
            await Task.Delay(800);

            LoadingText.Text = "[02/05] SCANNING FIXED STORAGE INTERFACES...";
            await Task.Delay(800);

            string sys32 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32");
            bool winsatOk = File.Exists(Path.Combine(sys32, "winsat.exe"));
            LoadingText.Text = winsatOk
                ? "[03/05] WINSAT TELEMETRY ENGINE VERIFIED [OK]"
                : "[03/05] WARNING: WINSAT MODULE NOT FOUND!";
            await Task.Delay(800);

            bool defragOk = File.Exists(Path.Combine(sys32, "defrag.exe"));
            LoadingText.Text = defragOk
                ? "[04/05] TRIM & DEFRAG OPTIMIZER READY [OK]"
                : "[04/05] WARNING: DEFRAG MODULE NOT FOUND!";
            await Task.Delay(800);

            LoadingText.Text = "[05/05] ALL SYSTEMS ONLINE. LAUNCHING HUD...";
            await Task.Delay(650);

            for (double opacity = 1.0; opacity > 0; opacity -= 0.1)
            {
                this.Opacity = opacity;
                await Task.Delay(25);
            }

            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }
    }
}
