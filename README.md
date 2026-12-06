# ProLyric

<p align="center">
  <img src="ProLyric/Assets/logo.png" alt="ProLyric Logo" width="128" height="128" />
</p>

<p align="center">
  <strong>High-performance, keyboard-first lyric generator for Renewed Vision ProPresenter 7+</strong><br>
  Single & Dual-language presentations • 100% offline Malayalam-to-Manglish transliteration • SongDB hymn search • Instant .pro export
</p>

<p align="center">
  <a href="https://dotnet.microsoft.com/download/dotnet/8.0"><img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 8.0" /></a>
  <img src="https://img.shields.io/badge/Version-1.1.0-111111?style=flat-square" alt="Version 1.1.0" />
  <img src="https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=flat-square&logo=windows&logoColor=white" alt="Platform" />
  <img src="https://img.shields.io/badge/UI-WPF%20XAML-00599C?style=flat-square" alt="WPF" />
  <img src="https://img.shields.io/badge/Architecture-MVVM-informational?style=flat-square" alt="MVVM" />
  <img src="https://img.shields.io/badge/Tests-106%20Passed-brightgreen?style=flat-square" alt="Tests" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" alt="License" /></a>
</p>

---

## Overview

**ProLyric** is a purpose-built desktop application designed to streamline church media preparation. Creating bilingual, dual-language, or single-language hymn and worship presentations for **Renewed Vision ProPresenter 7+** traditionally requires hours of manual copy-pasting, line splitting, transliterating, and formatting.

ProLyric turns this workflow into a seconds-long, keyboard-driven experience: import lyrics from SongDB databases, paste unstructured text, auto-transliterate Malayalam to Manglish with a single keystroke, organize ProPresenter sections, split/merge/reorder slides on the fly, and export directly into native `.pro` presentation files.

```
┌────────────────────────────────────────────────────────────────────────┐
│                              PROLYRIC                                  │
│                                                                        │
│   [ SongDB Search ]  ──┐                                               │
│   [ Bulk Paste Text ] ─┼─► [ Smart Slide Editor ] ─► [ Native .pro ]   │
│   [ Direct Typing ]  ──┘          │                         │          │
│                                   ▼                         ▼          │
│                       [ Ctrl+Shift+T Transliterate ]  [ ProPresenter ] │
│                        (Malayalam ➔ Manglish)         (7.0 - 7.16+)    │
└────────────────────────────────────────────────────────────────────────┘
```

---

## Key Features

### 🚀 Direct ProPresenter 7+ Generation
* **Binary Protobuf Serialization**: Builds official `.pro` files with internal Google Protocol Buffer binary schemas.
* **Fully Compatible**: Works out-of-the-box with ProPresenter 7.0 through latest releases on both Windows and macOS.
* **ProPresenter Section Picker**: Click **`Selection`** in the slide header to pick standard ProPresenter color-coded sections (`Verse`, `Verse 1–6`, `Chorus`, `Chorus 1–5`, `Pre-Chorus`, `Bridge`, `Intro`, `Outro`, `Ending`, `Tag`, `Interlude`, `Instrumental`, `Vamp`, `Title`, `Blank`)—exported directly as colored `CueGroups`.
* **Smart Export Filenames**: Automatically includes **Song Number** and **Manglish Title** in exported `.pro` filenames when available (e.g., `42 - ദൈവം നല്ലവൻ - Daivam Nallavan.pro`).
* **Built-in Zero-Config Template**: Includes an internal 54pt centered default layout—no external template files required.
* **Custom Template Support**: Optionally connect any custom `.pro` file using standard `Lang1` and `Lang2` slide layers to preserve your church's custom fonts, margins, positions, and styling.

### 🌐 Dual-Language & Offline Transliteration
* **Single & Dual-Language Modes**:
  * **Single Lang**: Clean, focused presentation for Malayalam, English, or any single language.
  * **Dual Lang**: Stacked bilingual slides featuring primary text (`Lang1`) and secondary phonetics (`Lang2`).
* **Instant Transliteration (`Ctrl + Shift + T`)**: Automatically converts all Malayalam lyrics across every slide into phonetic Manglish in milliseconds.
* **100% Offline & Private**: Runs entirely on your local machine using customized phonetic linguistic algorithms—no internet connection, cloud APIs, or external dependencies required.
* **Linguistic Accuracy**: Handles complex Malayalam phonetics including chillu letters (*ർ, ൽ, ൾ, ൻ, ൺ*), samvruthokaram word-final vowels, anusvara assimilation (*ഗംഗ ➔ Ganga*), and conjunct ligatures.

### 📖 SongDB & Hymn Database Search (`Ctrl + D`)
* **Multi-Format Support**: Connects to SQLite (`.db`, `.sqlite`) and XML song databases.
* **Auto-Focus & Relevance-First Ranking**: Opening SongDB immediately focuses the search box and ranks exact matches and starting words at the top.
* **Flexible Number Syntax**: Supports queries like `25`, `#25`, `Song 25`, `No. 25`, or `Hymn 25` with instant exact-match prioritization.
* **Library Availability Badge**: Automatically flags songs already saved in your local Library with an **`IN LIBRARY`** badge.
* **Persistent Import Preferences**: Remembers your last used Language Mode and Split Stanzas preference in both **SongDB** and **Bulk Paste**.

### ⚡ Keyboard-First, Pitch-Black UI
* **Integrated Pitch-Black Window Chrome**: Antigravity-inspired unified pitch-black title bar with quick file/import actions, custom dark tooltips, and Windows 10/11 DWM dark title bars across all dialogs.
* **Drag-and-Drop Slide Reordering**: Drag slide cards in the navigator list (with drop-target highlights and edge auto-scroll) or use keyboard/context-menu actions.
* **Precision Slide Split & Merge**:
  * <kbd>Ctrl</kbd> + <kbd>Enter</kbd> / <kbd>Ctrl</kbd> + <kbd>Click</kbd>: Split the active slide at the cursor or clicked character.
  * <kbd>Ctrl</kbd> + <kbd>Backspace</kbd> (on the first line): Merge the current slide's text back into the previous slide and remove the empty card.
* **One-Click Lyric Cleaner**: Compact editor button removes unwanted leading verse numbers (`1.`, `2)`, `(3)`) and stray symbols (`;`, `,`, `.`, `:`) while preserving `-` word breaks and trailing repetition markers (`(2)`, `x2`, `2`).
* **Built-In Shortcuts Reference**: Click the compact **`?`** button in the status bar (or press <kbd>F1</kbd>) to view all shortcuts at any time.

### 🎨 Theme-Proof RTF Typography
* ProLyric injects standardized Rich Text Format control words (`\pard`, `\fN`, `\fsN`, `\cfN`, `\qc`) for every line.
* When your church AV team applies a custom ProPresenter Theme during service, fonts adapt uniformly without shrinking, distortion, or missing character tags.

---

## Keyboard Shortcuts

ProLyric is built for rapid, mouse-free operation:

| Shortcut | Action | Description |
| :--- | :--- | :--- |
| <kbd>Ctrl</kbd> + <kbd>N</kbd> | **New Song** | Start a fresh presentation with a clean slide |
| <kbd>Ctrl</kbd> + <kbd>S</kbd> | **Save to Library** | Persist song project to local SQLite library |
| <kbd>Ctrl</kbd> + <kbd>E</kbd> | **Export .pro** | Export native ProPresenter presentation file |
| <kbd>Ctrl</kbd> + <kbd>O</kbd> | **Open Library** | Browse and load previously saved songs |
| <kbd>Ctrl</kbd> + <kbd>D</kbd> | **Open SongDB** | Search and import from connected hymn databases |
| <kbd>Ctrl</kbd> + <kbd>B</kbd> | **Bulk Paste** | Open bulk paste parser for multi-stanza lyric imports |
| <kbd>Ctrl</kbd> + <kbd>M</kbd> / <kbd>Ctrl</kbd> + <kbd>+</kbd> | **Add Slide** | Append a new slide to the presentation |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | **Split Slide at Cursor** | Break slide into two consecutive slides at the cursor position |
| <kbd>Ctrl</kbd> + <kbd>Click</kbd> | **Split Slide at Mouse** | Click anywhere in the text editor to split at that position |
| <kbd>Ctrl</kbd> + <kbd>Backspace</kbd> | **Merge into Previous Slide** | On the first line of a slide, move its text back to the previous slide |
| <kbd>Alt</kbd> + <kbd>▲</kbd> / <kbd>▼</kbd> | **Reorder Slide** | Move current slide up or down (or drag cards in the slide list) |
| <kbd>Ctrl</kbd> + <kbd>T</kbd> | **Transliterate Current** | Transliterate only the currently selected slide |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>T</kbd> | **Transliterate All** | Convert all Malayalam slides to Manglish (auto-activates Dual Mode) |
| <kbd>F1</kbd> | **Keyboard Shortcuts** | Toggle the shortcuts quick-reference popup |
| <kbd>Esc</kbd> | **Close Popup** | Dismiss the section picker or shortcuts popup |

---

## Getting Started

### Download & Install (Windows x64)

Choose the package from [Releases](https://github.com/git-itsjoel/ProLyric/releases) that fits your setup:

* **Full Package (Self-Contained — Zero Dependencies)**:
  * `ProLyric-Setup.exe` (Windows Installer) or `ProLyric-Full.exe` (Standalone portable `.exe`).
  * Bundles the .NET 8 runtime and native SQLite libraries—runs out of the box on Windows 10 (19041+) and Windows 11.
* **Small Package (Lite — ~5 MB)**:
  * `ProLyric-Lite-Setup.exe` (Windows Installer) or `ProLyric-Lite.exe` (Standalone portable `.exe`).
  * Requires **.NET 8.0 Desktop Runtime (x64)**. If the package is missing, ProLyric displays an error prompt offering to open the official Microsoft download page.

### Building from Source

Prerequisites: [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer.

```powershell
# Clone the repository
git clone https://github.com/git-itsjoel/ProLyric.git
cd ProLyric

# Restore dependencies & build
dotnet build

# Run the application
dotnet run --project ProLyric

# Run unit tests
dotnet test -c Release
```

### Compiling Standalone EXEs & Windows Installers

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php) for `.exe` setup installers (standalone `.exe` builds can also run with `-SkipInstaller`):

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

Generates in `dist/`:
* `ProLyric-Lite.exe` & `ProLyric-Lite-Setup.exe` (small framework-dependent builds)
* `ProLyric-Full.exe` & `ProLyric-Setup.exe` (full self-contained builds)

---

## Architecture & Project Structure

```text
ProLyric/
├── ProLyric/                          # WPF .NET 8 Desktop Application
│   ├── Assets/                        # Branding, logos, and high-DPI application icons
│   ├── Models/                        # Core data & catalog models
│   │   ├── AppSettings.cs             # Application configuration & remembered dialog modes
│   │   ├── KeyboardShortcutCatalog.cs # Shortcuts reference catalog
│   │   ├── LanguageMode.cs            # Single vs. Dual language enum
│   │   ├── LyricSlide.cs              # Slide data model with section & language properties
│   │   ├── SongProject.cs             # Full song presentation project structure
│   │   └── SongSectionCatalog.cs      # ProPresenter 7+ section definitions & group colors
│   ├── Protos/                        # Official ProPresenter 7+ Protocol Buffer definitions
│   ├── Services/                      # Application business logic
│   │   ├── LyricCleanerService.cs     # Leading verse number & symbol cleaner
│   │   ├── LyricParserService.cs      # Stanza chunking, title & export filename resolution
│   │   ├── MalayalamTransliteratorService.cs # Offline Malayalam-to-Manglish phonetic engine
│   │   ├── ProPresenterService.cs     # .pro protobuf presentation generator & template cloner
│   │   ├── RtfUnicodeEncoder.cs       # RTF Unicode character replacement & paragraph formatter
│   │   ├── SettingsService.cs         # Settings manager (%AppData%\ProLyric)
│   │   ├── SongDbService.cs           # Relevance-ranked SQLite & XML hymn database provider
│   │   ├── SongLibraryDbService.cs    # Local SQLite song repository & library match index
│   │   └── WindowThemeHelper.cs       # Windows 10/11 DWM pitch-black title bar helper
│   ├── ViewModels/                    # MVVM view models (CommunityToolkit.Mvvm)
│   └── Views/                         # XAML UI windows & dialogs
├── ProLyric.Tests/                    # Comprehensive xUnit test suite (106 tests)
├── build-installer.ps1                # Dual Full + Lite release & installer build script
├── installer.iss                      # Inno Setup 6 script (Full & /DLiteMode)
├── ProLyric.slnx                      # Modern .NET solution file
└── README.md
```

---

## Acknowledgments & Credits

ProLyric is made possible thanks to these open-source projects:

* **[greyshirtguy/ProPresenter7-Proto](https://github.com/greyshirtguy/ProPresenter7-Proto)**: Protocol Buffer definitions reverse-engineered for Renewed Vision ProPresenter 7+.
* **[knadh/ml2en](https://github.com/knadh/ml2en)** by Kailash Nadh: Foundational phonetic vowel and consonant transliteration mappings.
* **[Ajishkbn/aksharam](https://github.com/Ajishkbn/aksharam)** by Ajish: Advanced Malayalam phonetic syllable parsing, chillu letters, and contextual conjunct handling.

---

## License

Distributed under the **MIT License**. See [`LICENSE`](LICENSE) for full details.

<p align="center">
  <sub>made with 🤍 by joe!</sub>
</p>
