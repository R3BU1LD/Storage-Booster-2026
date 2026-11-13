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
    public partial class MainWindow : Window
    {
        private readonly string logFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Storage_Booster_Logs");

        // Geheugen voor de leessnelheden
        private double? huidigeLeesSnelheid = null;
        private double? vorigeLeesSnelheid = null;

        // Geheugen voor de schrijfsnelheden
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
                    string letter = drive.Name.Replace(":\\", "").ToLower();
                    CboDrives.Items.Add(letter.ToUpper());
                }
            }
            if (CboDrives.Items.Count > 0)
            {
                CboDrives.SelectedIndex = 0;
            }
        }

        private async void BtnRunWinsat_Click(object sender, RoutedEventArgs e)
        {
            string geselecteerdeSchijf = CboDrives.SelectedItem?.ToString().ToLower() ?? "c";

            ZetAppInLaadStatus(true);
            TxtOutput.Text = $"[Storage Booster 2026] - Winsat uitgebreide benchmark gestart op schijf {geselecteerdeSchijf.ToUpper()}:...\n\n";

            string resultaat = await RunSystemProcessAsync("winsat.exe", $"disk -drive {geselecteerdeSchijf}");
            TxtOutput.Text += resultaat;

            // Verwerk en vergelijk nu beide waarden
            VerwerkEnVergelijkWinsatData(resultaat);

            SlaLogOp($"Winsat_Analyse_Schijf_{geselecteerdeSchijf.ToUpper()}", TxtOutput.Text);
            ZetAppInLaadStatus(false);
        }

        private async void BtnRunTrim_Click(object sender, RoutedEventArgs e)
        {
            string geselecteerdeSchijf = CboDrives.SelectedItem?.ToString().ToLower() ?? "c";

            ZetAppInLaadStatus(true);
            TxtOutput.Text = $"[Storage Booster 2026] - TRIM optimalisatie gestart op schijf {geselecteerdeSchijf.ToUpper()}:...\n";
            TxtOutput.Text += "Defrag stuurt een TRIM-commando naar je SSD/NVMe om blokken op te schonen.\n\n";

            string resultaat = await RunSystemProcessAsync("defrag.exe", $"{geselecteerdeSchijf}: /O");
            TxtOutput.Text += resultaat;

            SlaLogOp($"TRIM_Optimalisatie_Schijf_{geselecteerdeSchijf.ToUpper()}", TxtOutput.Text);
            ZetAppInLaadStatus(false);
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
                // 1. FILTER LEESSNELHEID (Zoekt naar de regel met Sequential of Read en pakt de MB/s)
                Match readMatch = Regex.Match(rawText, @"Disk.*Sequential.*Read\s+([\d\.,]+)\s+MB/s", RegexOptions.IgnoreCase);

                // Mocht de specifieke regel missen, pakken we de hoogste algemene MB/s waarde voor lezen
                if (!readMatch.Success)
                    readMatch = Regex.Match(rawText, @"([\d\.,]+)\s+MB/s");

                if (readMatch.Success)
                {
                    double nieuweLeesSnelheid = double.Parse(readMatch.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);

                    if (huidigeLeesSnelheid.HasValue)
                    {
                        vorigeLeesSnelheid = huidigeLeesSnelheid;
                        LblPreviousReadSpeed.Text = $"{vorigeLeesSnelheid.Value.ToString("F2")} MB/s";
                    }
                    huidigeLeesSnelheid = nieuweLeesSnelheid;
                    LblReadSpeed.Text = $"{huidigeLeesSnelheid.Value.ToString("F2")} MB/s";

                    // Bereken Diff Lezen
                    UpdateDiffUiterlijk(huidigeLeesSnelheid, vorigeLeesSnelheid, LblReadDiffArrow, LblReadDiffPercent);
                }

                // 2. FILTER SCHRIJFSNELHEID (Zoekt naar de regel met Sequential of Write en pakt de MB/s)
                Match writeMatch = Regex.Match(rawText, @"Disk.*Sequential.*Write\s+([\d\.,]+)\s+MB/s", RegexOptions.IgnoreCase);

                if (writeMatch.Success)
                {
                    double nieuweSchrijfSnelheid = double.Parse(writeMatch.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);

                    if (huidigeSchrijfSnelheid.HasValue)
                    {
                        vorigeSchrijfSnelheid = huidigeSchrijfSnelheid;
                        LblPreviousWriteSpeed.Text = $"{vorigeSchrijfSnelheid.Value.ToString("F2")} MB/s";
                    }
                    huidigeSchrijfSnelheid = nieuweSchrijfSnelheid;
                    LblWriteSpeed.Text = $"{huidigeSchrijfSnelheid.Value.ToString("F2")} MB/s";

                    // Bereken Diff Schrijven
                    UpdateDiffUiterlijk(huidigeSchrijfSnelheid, vorigeSchrijfSnelheid, LblWriteDiffArrow, LblWriteDiffPercent);
                }
                else
                {
                    LblWriteSpeed.Text = "Niet ondersteund/gemeten";
                }
            }
            catch (Exception ex)
            {
                TxtOutput.Text += $"\n[FOUT] Fout bij filteren van waarden: {ex.Message}\n";
            }
        }

        // Universele helper om de pijltjes en procenten te berekenen en te kleuren
        private void UpdateDiffUiterlijk(double? actueel, double? oud, TextBlock arrowLabel, TextBlock percentLabel)
        {
            if (actueel.HasValue && oud.HasValue && oud.Value > 0)
            {
                double procentueelVerschil = ((actueel.Value - oud.Value) / oud.Value) * 100;

                if (procentueelVerschil > 0.1)
                {
                    arrowLabel.Text = "⬆️";
                    arrowLabel.Foreground = Brushes.Green;
                    percentLabel.Text = $"+{procentueelVerschil.ToString("F1")}%";
                    percentLabel.Foreground = Brushes.Green;
                }
                else if (procentueelVerschil < -0.1)
                {
                    arrowLabel.Text = "⬇️";
                    arrowLabel.Foreground = Brushes.Red;
                    percentLabel.Text = $"{procentueelVerschil.ToString("F1")}%";
                    percentLabel.Foreground = Brushes.Red;
                }
                else
                {
                    arrowLabel.Text = "➡️";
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

                    using (Process process = Process.Start(startInfo))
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
            CboDrives.IsEnabled = !aanHetLaden;
            if (aanHetLaden)
            {
                PrgStatus.Visibility = Visibility.Visible;
                PrgStatus.IsIndeterminate = true;
            }
            else
            {
                PrgStatus.Visibility = Visibility.Collapsed;
                PrgStatus.IsIndeterminate = false;
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }


        // Zorgt ervoor dat het venster versleept kan worden via de header
        private void SystemHeader_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}