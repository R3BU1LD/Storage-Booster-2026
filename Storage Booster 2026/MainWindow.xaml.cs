using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Storage_Booster_2026
{
    public class DriveDisplayItem
    {
        public string Letter { get; set; } = string.Empty;
        public string DisplayText { get; set; } = string.Empty;
        public double FreeGB { get; set; }
        public double TotalGB { get; set; }
        public double UsedPercentage { get; set; }
    }

    public partial class MainWindow : Window
    {
        private readonly string logFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Storage_Booster_Logs");

        private double? huidigeLeesSnelheid = null;
        private double? vorigeLeesSnelheid = null;

        private double? huidigeSchrijfSnelheid = null;
        private double? vorigeSchrijfSnelheid = null;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LaadSchijfLetters();
            if (!Directory.Exists(logFolderPath))
            {
                Directory.CreateDirectory(logFolderPath);
            }
        }

        private void LaadSchijfLetters()
        {
            CboDrives.Items.Clear();
            DriveInfo[] allDrives = DriveInfo.GetDrives();

            foreach (DriveInfo drive in allDrives)
            {
                if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                {
                    string letter = drive.Name.Replace(":\\", "").ToUpper();
                    string label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel;
                    double totalGB = Math.Round(drive.TotalSize / (1024.0 * 1024.0 * 1024.0), 1);
                    double freeGB = Math.Round(drive.TotalFreeSpace / (1024.0 * 1024.0 * 1024.0), 1);
                    double usedPct = totalGB > 0 ? Math.Round(((totalGB - freeGB) / totalGB) * 100, 1) : 0;

                    CboDrives.Items.Add(new DriveDisplayItem
                    {
                        Letter = letter.ToLower(),
                        DisplayText = $"[{letter}:] {label} ({freeGB} GB vrij)",
                        FreeGB = freeGB,
                        TotalGB = totalGB,
                        UsedPercentage = usedPct
                    });
                }
            }

            if (CboDrives.Items.Count > 0)
            {
                CboDrives.SelectedIndex = 0;
            }
        }

        private void CboDrives_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboDrives.SelectedItem is DriveDisplayItem selected)
            {
                double usedGB = Math.Round(selected.TotalGB - selected.FreeGB, 1);
                LblDriveSpace.Text = $"{usedGB} / {selected.TotalGB} GB ({selected.UsedPercentage}%)";
                PrgDriveSpace.Value = selected.UsedPercentage;
                PrgDriveSpace.Foreground = selected.UsedPercentage > 85 ? Brushes.OrangeRed : new SolidColorBrush(Color.FromRgb(0, 240, 255));
            }
        }

        private string GetSelectedDriveLetter()
        {
            return (CboDrives.SelectedItem as DriveDisplayItem)?.Letter ?? "c";
        }

        private async void BtnRunWinsat_Click(object sender, RoutedEventArgs e)
        {
            string schijf = GetSelectedDriveLetter();
            ZetAppInLaadStatus(true);
            await VoerBenchmarkUitAsync(schijf, wisOutput: true);
            ZetAppInLaadStatus(false);
        }

        private async void BtnRunTrim_Click(object sender, RoutedEventArgs e)
        {
            string schijf = GetSelectedDriveLetter();
            ZetAppInLaadStatus(true);
            await VoerTrimUitAsync(schijf, wisOutput: true);
            ZetAppInLaadStatus(false);
        }

        private async void BtnTurboBoost_Click(object sender, RoutedEventArgs e)
        {
            string schijf = GetSelectedDriveLetter();
            ZetAppInLaadStatus(true);

            TxtOutput.Text = $"[TURBO BOOST // FASE 1/2] TRIM-optimalisatie starten op schijf {schijf.ToUpper()}:...\n\n";
            await VoerTrimUitAsync(schijf, wisOutput: false);

            TxtOutput.Text += $"\n==================================================\n";
            TxtOutput.Text += $"[TURBO BOOST // FASE 2/2] Prestatie-verificatie (WinSAT) starten op {schijf.ToUpper()}:...\n\n";
            await VoerBenchmarkUitAsync(schijf, wisOutput: false);

            LaadSchijfLetters();
            ZetAppInLaadStatus(false);
        }

        private async Task VoerBenchmarkUitAsync(string schijf, bool wisOutput)
        {
            if (wisOutput)
            {
                TxtOutput.Text = $"[QUANTUM CORE] - Winsat uitgebreide benchmark gestart op schijf {schijf.ToUpper()}:...\n\n";
            }

            string resultaat = await RunSystemProcessAsync("winsat.exe", $"disk -drive {schijf}");
            TxtOutput.Text += resultaat;
            TxtOutput.ScrollToEnd();

            VerwerkEnVergelijkWinsatData(resultaat);
            SlaLogOp($"Winsat_Analyse_Schijf_{schijf.ToUpper()}", TxtOutput.Text);
        }

        private async Task VoerTrimUitAsync(string schijf, bool wisOutput)
        {
            if (wisOutput)
            {
                TxtOutput.Text = $"[QUANTUM CORE] - TRIM & Blok-optimalisatie gestart op schijf {schijf.ToUpper()}:...\n\n";
            }

            string resultaat = await RunSystemProcessAsync("defrag.exe", $"{schijf}: /O");
            TxtOutput.Text += resultaat;
            TxtOutput.ScrollToEnd();

            SlaLogOp($"TRIM_Optimalisatie_Schijf_{schijf.ToUpper()}", TxtOutput.Text);
        }

        private void BtnOpenLogs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Directory.Exists(logFolderPath))
                {
                    Process.Start(new ProcessStartInfo { FileName = logFolderPath, UseShellExecute = true, Verb = "open" });
                }
                else
                {
                    MessageBox.Show("De logmap bestaat nog niet.", "Informatie", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kon de map niet openen: {ex.Message}", "Fout", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void VerwerkEnVergelijkWinsatData(string rawText)
        {
            try
            {
                Match readMatch = Regex.Match(rawText, @"Disk.*Sequential.*Read\s+([\d\.,]+)\s+MB/s", RegexOptions.IgnoreCase);
                if (!readMatch.Success)
                    readMatch = Regex.Match(rawText, @"([\d\.,]+)\s+MB/s");

                if (readMatch.Success)
                {
                    double nieuweLeesSnelheid = double.Parse(readMatch.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);


                    if (huidigeLeesSnelheid.HasValue)
                    {
                        vorigeLeesSnelheid = huidigeLeesSnelheid;
                        LblPreviousReadSpeed.Text = $"{vorigeLeesSnelheid.Value:F2} MB/s";
                    }
                    huidigeLeesSnelheid = nieuweLeesSnelheid;
                    LblReadSpeed.Text = $"{huidigeLeesSnelheid.Value:F2} MB/s";
                    PbReadSpeed.Value = Math.Min(huidigeLeesSnelheid.Value, PbReadSpeed.Maximum);

                    UpdateDiffUiterlijk(huidigeLeesSnelheid, vorigeLeesSnelheid, LblReadDiffArrow, LblReadDiffPercent);
                }

                Match writeMatch = Regex.Match(rawText, @"Disk.*Sequential.*Write\s+([\d\.,]+)\s+MB/s", RegexOptions.IgnoreCase);
                if (writeMatch.Success)
                {
                    double nieuweSchrijfSnelheid = double.Parse(writeMatch.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);


                    if (huidigeSchrijfSnelheid.HasValue)
                    {
                        vorigeSchrijfSnelheid = huidigeSchrijfSnelheid;
                        LblPreviousWriteSpeed.Text = $"{vorigeSchrijfSnelheid.Value:F2} MB/s";
                    }
                    huidigeSchrijfSnelheid = nieuweSchrijfSnelheid;
                    LblWriteSpeed.Text = $"{huidigeSchrijfSnelheid.Value:F2} MB/s";
                    PbWriteSpeed.Value = Math.Min(huidigeSchrijfSnelheid.Value, PbWriteSpeed.Maximum);

                    UpdateDiffUiterlijk(huidigeSchrijfSnelheid, vorigeSchrijfSnelheid, LblWriteDiffArrow, LblWriteDiffPercent);
                }
                else
                {
                    LblWriteSpeed.Text = "Niet gemeten";
                    PbWriteSpeed.Value = 0;
                }
            }
            catch (Exception ex)
            {
                TxtOutput.Text += $"\n[FOUT] Fout bij filteren van waarden: {ex.Message}\n";
            }
        }

        private void UpdateDiffUiterlijk(double? actueel, double? oud, TextBlock arrowLabel, TextBlock percentLabel)
        {
            if (actueel.HasValue && oud.HasValue && oud.Value > 0)
            {
                double procentueelVerschil = ((actueel.Value - oud.Value) / oud.Value) * 100;

                if (procentueelVerschil > 0.1)
                {
                    arrowLabel.Text = "\uE74A"; // Segoe MDL2 Up Arrow
                    arrowLabel.Foreground = Brushes.LimeGreen;
                    percentLabel.Text = $"+{procentueelVerschil:F1}%";
                    percentLabel.Foreground = Brushes.LimeGreen;
                }
                else if (procentueelVerschil < -0.1)
                {
                    arrowLabel.Text = "\uE74B"; // Segoe MDL2 Down Arrow
                    arrowLabel.Foreground = Brushes.OrangeRed;
                    
                    percentLabel.Text = $"{procentueelVerschil:F1}%";
                    percentLabel.Foreground = Brushes.OrangeRed;
                }
                else
                {
                    arrowLabel.Text = "\uE72A"; // Segoe MDL2 Right Arrow
                    arrowLabel.Foreground = Brushes.Gray;
                    percentLabel.Text = "0.0%";
                    percentLabel.Foreground = Brushes.Gray;
                }
            }
        }
        private void SlaLogOp(string actieNaam, string logInhoud)
        {
            try
            {
                string tijdstempel = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string bestandsnaam = $"{actieNaam}_{tijdstempel}.txt";
                string volledigPad = Path.Combine(logFolderPath, bestandsnaam);
                File.WriteAllText(volledigPad, logInhoud);
            }
            catch (Exception ex)
            {
                TxtOutput.Text += $"\n[FOUT] Kon logbestand niet opslaan: {ex.Message}\n";
            }
        }
        private Task<string> RunSystemProcessAsync(string exeName, string arguments)
        {
            return Task.Run(() =>
            {
                try
                {
                    string system32Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32");
                    string fullPath = Path.Combine(system32Path, exeName);
                    if (!File.Exists(fullPath)) return $"Fout: {exeName} niet gevonden op locatie: {fullPath}";
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = fullPath,
                        Arguments = arguments,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    Process? process = Process.Start(startInfo);
                    if (process == null)
                    {
                        return $"Fout bij uitvoeren van {exeName}: het proces kon niet worden gestart.";
                    }

                    using (process)
                    {
                        string output = process.StandardOutput.ReadToEnd();
                        string error = process.StandardError.ReadToEnd();
                        process.WaitForExit();
                        if (!string.IsNullOrEmpty(error)) return $"Systeemfoutmelding:\n{error}\n\nOutput:\n{output}";
                        return output;
                    }
                }
                catch (Exception ex)
                {
                    return $"Fout bij uitvoeren van {exeName}: {ex.Message}";
                }
            });
        }
        private void ZetAppInLaadStatus(bool aanHetLaden)
        {
            BtnRunWinsat.IsEnabled = !aanHetLaden;
            BtnRunTrim.IsEnabled = !aanHetLaden;
            BtnTurboBoost.IsEnabled = !aanHetLaden;
            CboDrives.IsEnabled = !aanHetLaden;
            PrgStatus.Visibility = aanHetLaden ? Visibility.Visible : Visibility.Collapsed;
            PrgStatus.IsIndeterminate = aanHetLaden;
        }
        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
        private void SystemHeader_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}