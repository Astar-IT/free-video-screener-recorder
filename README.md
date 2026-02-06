# Free Screen Recorder

**Бесплатная программа с открытым исходным кодом для записи видео с экрана Windows с захватом звука**
**Free open-source screen recording software for Windows with audio capture**

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?logo=windows)](https://www.microsoft.com/windows)
[![GitHub release](https://img.shields.io/github/v/release/astar-it/free-video-screener-recorder?label=Release)](https://github.com/Astar-IT/free-video-screener-recorder/releases)

---

[Русский](#-русский) | [English](#-english)

---

## Русский

### Описание

**Free Screen Recorder** — бесплатная, легковесная утилита для записи видео с экрана компьютера под управлением Windows 10/11. Поддерживает запись всего экрана, выбранной области или нескольких мониторов одновременно. Опционально записывает звук с микрофона. Идеально подходит для создания скринкастов, видеоинструкций, записи онлайн-совещаний и демонстраций.

Разработано компанией [ASTAR IT](https://astar-it.com) — IT-компания из Челябинска, Россия.

### Возможности

- Запись видео с экрана в формате AVI (кодек Motion JPEG)
- Выбор области записи — весь экран или произвольный прямоугольник
- Поддержка нескольких мониторов — запись одного или всех мониторов
- Захват звука с микрофона (опционально, PCM 44100 Гц)
- Настройка FPS (10 / 15 / 20 / 24 / 30 кадров в секунду)
- Настройка качества изображения (10–100%)
- Отображение курсора мыши в записи
- Глобальная горячая клавиша **F9** — старт/стоп записи из любого приложения
- Двуязычный интерфейс — русский и английский
- Отображение длительности и размера файла в реальном времени
- Неограниченный размер файла (OpenDML AVI)
- Не требует установки — portable-приложение

### Системные требования

| Параметр | Значение |
|----------|----------|
| ОС | Windows 10 / 11 (x64) |
| Среда выполнения | [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| ОЗУ | от 256 МБ |
| Диск | зависит от длительности записи |

### Установка и запуск

#### Скачать готовый exe

Скачайте последнюю версию из раздела [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases).

#### Сборка из исходников

```bash
git clone https://github.com/Astar-IT/free-video-screener-recorder.git
cd free-video-screener-recorder
dotnet build -c Release
dotnet run --project src/FreeScreenRecorder -c Release
```

#### Публикация (единый exe, self-contained)

```bash
dotnet publish src/FreeScreenRecorder -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Результат: `publish/FreeScreenRecorder.exe` — один файл, не требующий установки .NET Runtime.

### Использование

1. Запустите **FreeScreenRecorder.exe**
2. Выберите монитор или «Все мониторы»
3. Выберите режим: «Весь экран» или «Область экрана»
4. При выборе области — нажмите «Выбрать» и выделите прямоугольник мышью
5. Настройте FPS и качество
6. При необходимости включите запись микрофона
7. Нажмите **НАЧАТЬ ЗАПИСЬ** или клавишу **F9**
8. Для остановки — нажмите **ОСТАНОВИТЬ** или повторно **F9**
9. Файл сохраняется в выбранную папку (по умолчанию: `Видео/ScreenRecordings`)

### Формат выходных файлов

| Параметр | Значение |
|----------|----------|
| Контейнер | AVI (OpenDML, без ограничения 2 ГБ) |
| Видеокодек | Motion JPEG (MJPEG) |
| Аудио | PCM, 44100 Гц, моно, 16 бит |

Конвертация в MP4 (при необходимости):

```bash
ffmpeg -i recording.avi -c:v libx264 -crf 23 -c:a aac output.mp4
```

---

## English

### Description

**Free Screen Recorder** is a free, lightweight, open-source screen recording application for Windows 10/11. It supports full-screen recording, custom region selection, and multi-monitor capture. Optionally records microphone audio. Perfect for creating screencasts, video tutorials, recording online meetings and demos.

Developed by [ASTAR IT](https://astar-it.com) — IT company from Chelyabinsk, Russia.

### Features

- Screen video recording in AVI format (Motion JPEG codec)
- Recording area selection — full screen or custom rectangle region
- Multi-monitor support — record a single monitor or all monitors at once
- Microphone audio capture (optional, PCM 44100 Hz)
- Adjustable FPS (10 / 15 / 20 / 24 / 30 frames per second)
- Adjustable image quality (10–100%)
- Mouse cursor overlay in recording
- Global hotkey **F9** — start/stop recording from any application
- Bilingual interface — Russian and English
- Real-time duration and file size display
- Unlimited file size (OpenDML AVI)
- No installation required — portable application

### System Requirements

| Parameter | Value |
|-----------|-------|
| OS | Windows 10 / 11 (x64) |
| Runtime | [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| RAM | 256 MB minimum |
| Disk | depends on recording duration |

### Installation

#### Download

Download the latest release from [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases).

#### Build from Source

```bash
git clone https://github.com/Astar-IT/free-video-screener-recorder.git
cd free-video-screener-recorder
dotnet build -c Release
dotnet run --project src/FreeScreenRecorder -c Release
```

#### Publish (single exe, self-contained)

```bash
dotnet publish src/FreeScreenRecorder -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Result: `publish/FreeScreenRecorder.exe` — a single executable, no .NET Runtime installation required.

### Usage

1. Run **FreeScreenRecorder.exe**
2. Select a monitor or "All monitors"
3. Choose mode: "Full screen" or "Screen region"
4. For region mode — click "Select" and drag a rectangle with the mouse
5. Adjust FPS and quality
6. Optionally enable microphone recording
7. Click **START RECORDING** or press **F9**
8. To stop — click **STOP RECORDING** or press **F9** again
9. File is saved to the selected folder (default: `Videos/ScreenRecordings`)

### Output Format

| Parameter | Value |
|-----------|-------|
| Container | AVI (OpenDML, no 2 GB limit) |
| Video codec | Motion JPEG (MJPEG) |
| Audio | PCM, 44100 Hz, mono, 16-bit |

Convert to MP4 (if needed):

```bash
ffmpeg -i recording.avi -c:v libx264 -crf 23 -c:a aac output.mp4
```

---

## Technologies

| Component | Technology |
|-----------|-----------|
| Platform | [.NET 8.0](https://dotnet.microsoft.com/) |
| UI Framework | [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/) |
| Video Writing | [SharpAvi](https://github.com/baSSiLL/SharpAvi) |
| Audio Capture | [NAudio](https://github.com/naudio/NAudio) |
| Screen Capture | GDI+ (System.Drawing) |
| Video Codec | Motion JPEG (MJPEG) |

## Authors

Developed and maintained by **[ASTAR IT](https://astar-it.com)** — IT-компания из Челябинска, Россия / IT company from Chelyabinsk, Russia.

- Website: [astar-it.com](https://astar-it.com)
- GitHub: [github.com/astar-it](https://github.com/Astar-IT)

## Contributing

Contributions are welcome! Feel free to open issues and pull requests.

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/your-feature`)
3. Commit your changes (`git commit -m 'Add your feature'`)
4. Push to the branch (`git push origin feature/your-feature`)
5. Open a Pull Request

## License

This project is licensed under the [MIT License](LICENSE).

Copyright (c) 2026 [ASTAR IT](https://astar-it.com)

---

**Keywords / Ключевые слова:** screen recorder, free screen recorder, open source screen recorder, Windows screen capture, video capture software, record screen Windows, запись экрана, бесплатная запись экрана, программа для записи экрана, захват видео с экрана Windows, запись видео с экрана бесплатно, скринкаст, screen recording tool, screencapture, AVI recorder, MJPEG recorder, dotnet WinForms screen recorder
