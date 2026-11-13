<img width="1312" height="816" alt="image_17cd72e9" src="https://github.com/user-attachments/assets/bd8fca37-9d42-41dd-a0da-956ebd1c1672" />
# Storage Booster 2026 // Quantum Storage Core

![Platform](https://shields.io)
![Framework](https://shields.io)
![Engine](https://shields.io)

A modern, sci-fi HUD utility for Windows designed to optimize **NVMe SSDs, SATA SSDs, and HDDs** using native Windows storage engines (`defrag.exe` TRIM & `winsat.exe` disk telemetry) with real-time before-and-after speed comparisons.

---

## Key Features

* **NVMe & SSD TRIM Optimization (`OVERCLOCK PURGE`):** Triggers native Windows block optimization (`defrag /O`) to clear unused data blocks and restore peak SSD write performance.
* **Live WinSAT Disk Telemetry (`INITIALIZE BENCHMARK`):** Measures sequential Read and Write speeds (`MB/s`) and visualizes performance on dual neon speed bars scaled up to **7,500 MB/s** for modern Gen4/Gen5 NVMe drives.
* **Delta Variance Engine:** Automatically compares your latest benchmark results against your previous run, calculating exact percentage gains or drops (`+0.0%` / `-0.0%`) with color-coded directional indicators.
* **1-Click Turbo Boost + Verify:** Runs a full TRIM purge immediately followed by a WinSAT verification benchmark to measure real-world speed improvements in a single workflow.
* **Drive Capacity & Health Monitor:** Displays real-time drive labels, available free space, and a dynamic capacity bar that shifts to warning colors when an SSD exceeds 85% usage.
* **Automated Telemetry Logging:** Saves timestamped `.txt` diagnostic reports directly to `Documents\Storage_Booster_Logs` for historical tracking.
* **Custom Sci-Fi HUD & Boot Splash:** Borderless, draggable neon interface with pre-flight system checks verifying Windows System32 storage binaries on startup.

---

## Project Structure

```text
Storage_Booster_2026/
├── Assets/
│   └── splash_storage.png      # Custom sci-fi lightning HDD splash artwork
├── MainWindow.xaml             # Quantum Storage HUD interface & custom styles
├── MainWindow.xaml.cs          # Async WinSAT/TRIM execution & delta calculator
├── SplashScreenWindow.xaml     # Borderless startup diagnostics window
├── SplashScreenWindow.xaml.cs  # Pre-flight System32 binary verification
└── app.manifest                # Administrator elevation configuration
```

---

## Prerequisites & Setup

1. **Operating System:** Windows 10 or Windows 11 (64-bit).
2. **Runtime:** [.NET 8.0 Desktop Runtime](https://microsoft.com) (or Visual Studio 2022 with **.NET Desktop Development** workload to build from source).
3. **Administrator Privileges:** Required so `defrag.exe` and `winsat.exe` can perform low-level drive optimization and raw disk benchmarks.

---

## Usage Guide

1. **Launch Application:** Start **Storage Booster 2026** as Administrator.
2. **Select Target Drive:** Choose your fixed drive from the custom dropdown (`SELECT DRIVE //`) and inspect its current capacity status.
3. **Run Baseline Benchmark:** Click **INITIALIZE BENCHMARK** to record your current Read/Write speeds.
4. **Optimize & Verify:** Click **TURBO BOOST + VERIFY** (or run **OVERCLOCK PURGE (TRIM)** followed by a second benchmark) to inspect your speed delta in the diagnostics panel.

---

## License

Released under the **GNU General Public License v3.0 (GPL-3.0)**.
