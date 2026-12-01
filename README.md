<h1>
<img width="32" height="32" alt="readme_icon" src="https://github.com/user-attachments/assets/9e2d5add-32d4-4624-8623-52fb41c55520" />
<svg width="32" height="32" viewBox="0 0 32 32" fill="none" xmlns="http://www.w3.org/2000/svg">
<path d="M31.2363 12.0361L16.1514 27.1211L1.06641 12.0361L8.5332 4.56934V11.8848H11.6572L8.45801 15.084L16 22.627L23.543 15.084L20.3438 11.8848H23.4668V4.2666L31.2363 12.0361ZM22.0342 15.084L16 21.1182L9.96582 15.084L16 9.05078L22.0342 15.084Z" fill="#DB504A"/>
</svg>
 YourCrab - Modern YouTube Downloader
</h1>

**YourCrab** is a modern, fast, and user-friendly desktop application for downloading videos, audio, subtitles, and thumbnails from YouTube. Built with C# and WPF.

[![.NET](https://img.shields.io/badge/.NET-8.0-blueviolet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/WPF-Windows-blue)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

---

## 📸 Preview
<img width="964" height="690" alt="yourcrab_demo" src="https://github.com/user-attachments/assets/a0169c9f-f6cf-4c1f-9395-c5b70ed9a4b7" />

| Dark Theme | Light Theme |
| :---: | :---: |
| <img width="893" height="630" alt="dark_theme" src="https://github.com/user-attachments/assets/43c6cf94-247f-4b75-9785-72ba69480750" /> | <img width="893" height="630" alt="light_theme" src="https://github.com/user-attachments/assets/4ac2b776-5043-49db-b214-97bbc17c2247" /> |

---

## ✨ Key Features

*   **High-Quality Downloading:** Save videos up to 4K, extract audio (MP3/M4A/Opus), download subtitles (SRT, VTT, TXT, PDF), transcripts (TXT, MD, DOC, PDF) and thumbnails (JPG, PNG).
*   **Parallel Processing:** Download video, audio, and thumbnails *simultaneously*.
*   **Modern UI/UX:** Custom frameless window (WindowChrome), smooth animations, Dark/Light themes, and EN/RU localization on the fly.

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

### Installation

#### Ready-to-use
1. Go to the [**Releases page**](https://github.com/WayVo/YourCrab-VideoDownloader/releases/latest).
2. Download the latest release.
3. Extract the archive and run **`YourCrab.exe`**.

#### Build from source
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

## 🗺️ Roadmap

Here are the planned features and improvements for future releases:
- [ ] **Cross-Platform Support:** Port the application to Linux and macOS.
- [ ] **Web Version:** Develop a web-based interface using Blazor WebAssembly or ASP.NET Core.
- [ ] **Multi-Site Support:** Add support for other platforms (TikTok, Reels, VK, X, SoundCloud) powered by `yt-dlp`.
- [ ] **"One-Click" Archive:** Download all available media (video, audio, subtitles, thumbnail) at once and save it as a single ZIP archive.
- [ ] **Playlist Downloading:** Ability to download entire playlists.
- [ ] **Expanded Localization:** Add more interface languages.

---

## ⚠️ Disclaimer
This software is created strictly for educational purposes for personal use.
Downloading copyrighted content may violate YouTube's Terms of Service. The author is not responsible for any misuse of this software. Please respect the work of content creators.

If you like this project, please give it a ⭐ star! It is the best motivation for further development.
