# Free Screen Recorder

### Бесплатная альтернатива Bandicam для Windows  
### Free Bandicam alternative for Windows

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?logo=windows)](https://www.microsoft.com/windows)
[![GitHub release](https://img.shields.io/github/v/release/Astar-IT/free-video-screener-recorder?label=Release)](https://github.com/Astar-IT/free-video-screener-recorder/releases)
[![Open Source](https://img.shields.io/badge/Open%20Source-100%25%20Free-brightgreen)](https://github.com/Astar-IT/free-video-screener-recorder)

---

[Русский](#русский) | [English](#english)

---

## Русский

### Что это

**Free Screen Recorder** — бесплатная open-source программа для записи экрана на Windows.  
Проект позиционируется как **free Bandicam alternative**: без ограничения времени, без водяных знаков, без платных функций.

Разработка: **[ASTAR IT](https://astar-it.com)** (Челябинск, Россия).

### Основные возможности

- Запись **всего экрана**, **выбранной области**, **окна приложения**
- Поддержка нескольких мониторов и виртуального рабочего стола
- Запись микрофона + тест микрофона перед записью
- Горячая клавиша `F9` для старта/остановки
- Встроенный простой редактор:
  - обрезка по таймлайну (левая/правая граница)
  - сохранение фрагмента в `AVI`
  - экспорт интервала в `GIF`
- Автонастройка FFmpeg для редактора/GIF (при необходимости)
- Интерфейс на русском и английском

### Почему это хороший аналог Bandicam

| Возможность | Free Screen Recorder | Bandicam Free |
|---|:---:|:---:|
| Без лимита по времени | ✅ | ❌ |
| Без водяных знаков | ✅ | ❌ |
| Запись окна программы | ✅ | ✅ |
| Запись области | ✅ | ✅ |
| Запись микрофона | ✅ | ✅ |
| Open source (MIT) | ✅ | ❌ |
| Цена | **Бесплатно** | Бесплатно с ограничениями |

### Системные требования

| Параметр | Значение |
|---|---|
| ОС | Windows 10 / 11 (x64) |
| Runtime | [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| RAM | от 256 МБ |
| Диск | зависит от длительности и качества записи |

### Быстрый старт

1. Скачайте из [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases):
   - `FreeScreenRecorder-Setup-*.exe` (инсталлятор), или
   - `FreeScreenRecorder.exe` (portable)
2. Запустите программу
3. Выберите режим записи: экран / область / окно программы
4. Нажмите `НАЧАТЬ ЗАПИСЬ` (или `F9`)

### Формат записи

- Контейнер: `AVI (OpenDML)`
- Видеокодек: `MJPEG`
- Аудио: `PCM (WAV)`, встроенное в итоговый AVI после пост-склейки

### Конвертация в MP4 (опционально)

```bash
ffmpeg -i recording.avi -c:v libx264 -crf 23 -c:a aac output.mp4
```

### Сборка из исходников

```bash
git clone https://github.com/Astar-IT/free-video-screener-recorder.git
cd free-video-screener-recorder
dotnet build src/FreeScreenRecorder -c Release
dotnet run --project src/FreeScreenRecorder -c Release
```

### Сборка релиза и инсталлятора

```powershell
.\build-release.ps1 -Installer
```

Артефакты появятся в папке `release`:

- `FreeScreenRecorder.exe`
- `FreeScreenRecorder-Setup-<version>.exe`

---

## English

### Overview

**Free Screen Recorder** is a free and open-source screen recording app for Windows.  
It is built as a **Bandicam alternative**: no recording time limit, no watermark, no paid lock-ins.

Developed by **[ASTAR IT](https://astar-it.com)** (Chelyabinsk, Russia).

### Key Features

- Record **full screen**, **custom region**, or **application window**
- Multi-monitor support
- Microphone recording + microphone test before recording
- Global hotkey `F9` for start/stop
- Built-in basic video editor:
  - trim with left/right timeline boundaries
  - save trimmed segment as `AVI`
  - export selected interval as `GIF`
- Automatic FFmpeg setup for editor/GIF workflow
- Bilingual UI (Russian/English)

### Why use this instead of Bandicam Free

| Feature | Free Screen Recorder | Bandicam Free |
|---|:---:|:---:|
| No time limit | ✅ | ❌ |
| No watermark | ✅ | ❌ |
| App window capture | ✅ | ✅ |
| Region recording | ✅ | ✅ |
| Microphone capture | ✅ | ✅ |
| Open source (MIT) | ✅ | ❌ |
| Price | **Free** | Free with limitations |

### System Requirements

| Parameter | Value |
|---|---|
| OS | Windows 10 / 11 (x64) |
| Runtime | [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| RAM | 256 MB minimum |
| Disk | depends on recording length and quality |

### Quick Start

1. Download from [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases):
   - `FreeScreenRecorder-Setup-*.exe` (installer), or
   - `FreeScreenRecorder.exe` (portable)
2. Run the app
3. Select recording mode: screen / region / application window
4. Press `START RECORDING` (or `F9`)

### Output Format

- Container: `AVI (OpenDML)`
- Video codec: `MJPEG`
- Audio: `PCM (WAV)`, merged into final AVI during post-processing

### Optional MP4 Conversion

```bash
ffmpeg -i recording.avi -c:v libx264 -crf 23 -c:a aac output.mp4
```

### Build from Source

```bash
git clone https://github.com/Astar-IT/free-video-screener-recorder.git
cd free-video-screener-recorder
dotnet build src/FreeScreenRecorder -c Release
dotnet run --project src/FreeScreenRecorder -c Release
```

### Build Release + Installer

```powershell
.\build-release.ps1 -Installer
```

Release artifacts are generated into `release`:

- `FreeScreenRecorder.exe`
- `FreeScreenRecorder-Setup-<version>.exe`

---

## Technologies

| Component | Technology |
|---|---|
| Platform | [.NET 8](https://dotnet.microsoft.com/) |
| UI | Windows Forms |
| Audio | [NAudio](https://github.com/naudio/NAudio) |
| Video container writer | Custom `SimpleAviWriter` |
| Screen capture | GDI+ (`Graphics.CopyFromScreen`) |
| Installer | [Inno Setup](https://jrsoftware.org/isinfo.php) |

## Authors

Developed and maintained by **[ASTAR IT](https://astar-it.com)**.

- Website: [astar-it.com](https://astar-it.com)
- GitHub: [github.com/Astar-IT](https://github.com/Astar-IT)
- Email: info@astar-it.com

## License

MIT License. See [LICENSE](LICENSE).

Copyright (c) 2026 [ASTAR IT](https://astar-it.com)

---

## SEO Keywords

`free screen recorder`, `bandicam alternative`, `free bandicam alternative`, `screen recorder no watermark`, `screen recorder no time limit`, `application window recorder`, `windows screen recorder`, `open source screen recorder`, `winforms screen recorder`, `AVI screen recorder`, `GIF export from video`, `video trim tool`, `record screen windows 10`, `record screen windows 11`, `запись экрана бесплатно`, `аналог bandicam`, `бесплатная программа записи экрана`, `запись окна программы`, `обрезка видео`, `экспорт в gif`, `ASTAR IT`, `astar-it.com`
