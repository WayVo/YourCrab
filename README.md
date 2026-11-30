# YourCrab - Modern YouTube Downloader

**YourCrab** is a modern, fast, and user-friendly desktop application for downloading videos, audio, subtitles, and thumbnails from YouTube. Built with C# and WPF.

[![.NET](https://img.shields.io/badge/.NET-8.0-blueviolet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/WPF-Windows-blue)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

---

## 📸 Screenshots
![Download](./screenshots/download.png)
| Dark Theme | Light Theme |
| :---: | :---: |
| ![Dark Theme](./screenshots/dark_theme.png) | ![Light Theme](./screenshots/light_theme.png) |

---

## ✨ Key Features

*   **Video & Audio Downloading:** Supports MP4/WebM (up to 4K) and extracting audio to MP3/M4A/Opus.
*   **Thumbnails:** Download video thumbnails in maximum available resolution (JPG/PNG).
*   **Subtitles & Transcripts:** Download in SRT, VTT, ASS or convert to clean text (TXT, MD, DOCX, PDF).
*   **Modern UI/UX:**
    *   Instant switch between **Dark and Light** themes.
    *   **Multi-language support** (EN / RU) on the fly.
    *   Smooth animations and custom circular progress bars.

---

## 🛠 Tech Stack & Architecture

The project was developed with a strong focus on **clean architecture (Separation of Concerns)** and decoupling logic.

### Technologies:
*   **Language:** C# 12 / .NET 8
*   **UI:** WPF (Windows Presentation Foundation), XAML
*   **Backend Engine:** [yt-dlp](https://github.com/yt-dlp/yt-dlp), FFmpeg (for muxing and conversion), Deno (JS Runtime for bypassing YouTube restrictions).

---

## 🚀 Getting Started

### Prerequisites
*   Windows 10/11
*   [.NET 8 SDK](https://dotnet.microsoft.com/download)
*   Visual Studio 2022 (with the ".NET Desktop Development" workload installed)

## Installation

### Ready-to-use
1. Go to the [**Releases page**](https://github.com/WayVo/YourCrab-VideoDownloader/releases/latest).
2. Download the latest release.
3. Extract the archive and run **`YourCrab.exe`**.

### Build from source
**Requirements:** Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download), Visual Studio 2022.
1. Clone the repo and open it in Visual Studio:
   ```bash
   git clone https://github.com/WayVo/YourCrab-VideoDownloader.git
2. Download the required tools and place them in the tools/ folder in the project root:
 * [yt-dlp.exe](https://github.com/yt-dlp/yt-dlp/releases/latest)
 * [ffmpeg.exe](https://www.gyan.dev/ffmpeg/builds/)
 * [deno.exe](https://github.com/denoland/deno/releases/latest)
3. Build and run the project (F5).

---

## ⚠️ Disclaimer
This software is created strictly for educational purposes and for personal use.
Downloading copyrighted content may violate YouTube's Terms of Service. The author is not responsible for any misuse of this software. Please respect the work of content creators.

If you like this project, please give it a ⭐ star! It is the best motivation for further development.
