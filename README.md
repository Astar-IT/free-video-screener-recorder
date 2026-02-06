# Free Screen Recorder

### Бесплатная альтернатива Bandicam, OBS и Camtasia — без ограничений, без водяных знаков, без рекламы

### Free alternative to Bandicam, OBS and Camtasia — no limits, no watermarks, no ads

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?logo=windows)](https://www.microsoft.com/windows)
[![GitHub release](https://img.shields.io/github/v/release/astar-it/free-video-screener-recorder?label=Release)](https://github.com/Astar-IT/free-video-screener-recorder/releases)
[![Open Source](https://img.shields.io/badge/Open%20Source-100%25%20Free-brightgreen)](https://github.com/Astar-IT/free-video-screener-recorder)

---

[Русский](#-русский) | [English](#-english)

---

## Русский

### Описание

**Free Screen Recorder** — полностью бесплатная программа для записи видео с экрана Windows.
Никаких ограничений по времени записи, никаких водяных знаков, никакой рекламы внутри программы.
Открытый исходный код, лицензия MIT — используйте как хотите.

**Зачем платить за Bandicam, если есть Free Screen Recorder?**

| | Free Screen Recorder | Bandicam (бесплатная) | Bandicam (платная) |
|---|:---:|:---:|:---:|
| Запись экрана | ✅ | ✅ | ✅ |
| Без ограничения времени | ✅ | ❌ (10 мин) | ✅ |
| Без водяных знаков | ✅ | ❌ | ✅ |
| Запись области экрана | ✅ | ✅ | ✅ |
| Несколько мониторов | ✅ | ✅ | ✅ |
| Запись микрофона | ✅ | ✅ | ✅ |
| Горячие клавиши | ✅ (F9) | ✅ | ✅ |
| Открытый исходный код | ✅ | ❌ | ❌ |
| Цена | **Бесплатно** | Бесплатно* | ~$40 |

_* Bandicam бесплатная версия ограничена 10 минутами записи и добавляет водяной знак._

Разработано компанией **[ASTAR IT](https://astar-it.com)** — IT-компания, Челябинск, Россия.

### Возможности

- Запись видео с экрана в формате AVI (кодек Motion JPEG)
- Без ограничений по времени — записывайте сколько угодно
- Без водяных знаков — чистое видео
- Выбор области записи — весь экран или произвольный прямоугольник
- Поддержка нескольких мониторов — запись одного или всех мониторов
- Захват звука с микрофона с автоопределением формата
- Тестирование микрофона перед записью
- Настройка FPS (10 / 15 / 20 / 24 / 30 кадров в секунду)
- Настройка качества изображения (10–100%)
- Отображение курсора мыши в записи
- Глобальная горячая клавиша **F9** — старт/стоп записи из любого приложения
- Двуязычный интерфейс — русский и английский
- Отображение длительности и размера файла в реальном времени
- Неограниченный размер файла (OpenDML AVI)
- Установщик (Inno Setup) или portable-версия

### Системные требования

| Параметр | Значение |
|----------|----------|
| ОС | Windows 10 / 11 (x64) |
| Среда выполнения | [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| ОЗУ | от 256 МБ |
| Диск | зависит от длительности записи |

### Установка

#### Установщик (рекомендуется)

Скачайте `FreeScreenRecorder-Setup.exe` из раздела [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases). Установщик создаёт ярлыки на рабочем столе и в меню «Пуск», регистрирует программу в «Установка и удаление программ».

#### Portable (без установки)

Скачайте `FreeScreenRecorder.exe` из раздела [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases) — один файл, запускается без установки.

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

### Использование

1. Запустите **FreeScreenRecorder.exe**
2. Выберите монитор или «Все мониторы»
3. Выберите режим: «Весь экран» или «Область экрана»
4. При выборе области — нажмите «Выбрать» и выделите прямоугольник мышью
5. Настройте FPS и качество
6. При необходимости включите запись микрофона (кнопка «Тест» проверит микрофон)
7. Нажмите **НАЧАТЬ ЗАПИСЬ** или клавишу **F9**
8. Для остановки — нажмите **ОСТАНОВИТЬ** или повторно **F9**
9. Нажмите **Открыть папку** чтобы посмотреть записи

### Формат выходных файлов

| Параметр | Значение |
|----------|----------|
| Контейнер | AVI (OpenDML, без ограничения 2 ГБ) |
| Видеокодек | Motion JPEG (MJPEG) |
| Аудио | PCM, 44100 Гц, моно/стерео, 16 бит |

Конвертация в MP4 (при необходимости):

```bash
ffmpeg -i recording.avi -c:v libx264 -crf 23 -c:a aac output.mp4
```

---

## English

### Description

**Free Screen Recorder** is a completely free screen recording application for Windows.
No time limits, no watermarks, no ads inside the application.
Open source, MIT license — use it however you want.

**Why pay for Bandicam when Free Screen Recorder exists?**

| | Free Screen Recorder | Bandicam (free) | Bandicam (paid) |
|---|:---:|:---:|:---:|
| Screen recording | ✅ | ✅ | ✅ |
| No time limit | ✅ | ❌ (10 min) | ✅ |
| No watermark | ✅ | ❌ | ✅ |
| Region selection | ✅ | ✅ | ✅ |
| Multi-monitor | ✅ | ✅ | ✅ |
| Microphone capture | ✅ | ✅ | ✅ |
| Hotkeys | ✅ (F9) | ✅ | ✅ |
| Open source | ✅ | ❌ | ❌ |
| Price | **Free** | Free* | ~$40 |

_* Bandicam free version is limited to 10-minute recordings and adds a watermark._

Developed by **[ASTAR IT](https://astar-it.com)** — IT company, Chelyabinsk, Russia.

### Features

- Screen video recording in AVI format (Motion JPEG codec)
- No time limits — record as long as you want
- No watermarks — clean video output
- Recording area selection — full screen or custom rectangle region
- Multi-monitor support — record a single monitor or all monitors at once
- Microphone audio capture with automatic format detection
- Microphone testing before recording
- Adjustable FPS (10 / 15 / 20 / 24 / 30 frames per second)
- Adjustable image quality (10–100%)
- Mouse cursor overlay in recording
- Global hotkey **F9** — start/stop recording from any application
- Bilingual interface — Russian and English
- Real-time duration and file size display
- Unlimited file size (OpenDML AVI)
- Installer (Inno Setup) or portable version

### System Requirements

| Parameter | Value |
|-----------|-------|
| OS | Windows 10 / 11 (x64) |
| Runtime | [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| RAM | 256 MB minimum |
| Disk | depends on recording duration |

### Installation

#### Installer (recommended)

Download `FreeScreenRecorder-Setup.exe` from [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases). The installer creates desktop and Start Menu shortcuts, and registers the app in "Add/Remove Programs".

#### Portable (no installation)

Download `FreeScreenRecorder.exe` from [Releases](https://github.com/Astar-IT/free-video-screener-recorder/releases) — a single executable, runs without installation.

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

### Usage

1. Run **FreeScreenRecorder.exe**
2. Select a monitor or "All monitors"
3. Choose mode: "Full screen" or "Screen region"
4. For region mode — click "Select" and drag a rectangle with the mouse
5. Adjust FPS and quality
6. Optionally enable microphone recording ("Test" button to verify)
7. Click **START RECORDING** or press **F9**
8. To stop — click **STOP RECORDING** or press **F9** again
9. Click **Open folder** to view recordings

### Output Format

| Parameter | Value |
|-----------|-------|
| Container | AVI (OpenDML, no 2 GB limit) |
| Video codec | Motion JPEG (MJPEG) |
| Audio | PCM, 44100 Hz, mono/stereo, 16-bit |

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
| Installer | [Inno Setup](https://jrsoftware.org/isinfo.php) |

## Authors

Developed and maintained by **[ASTAR IT](https://astar-it.com)** — IT-компания из Челябинска, Россия / IT company from Chelyabinsk, Russia.

- Website: [astar-it.com](https://astar-it.com)
- GitHub: [github.com/Astar-IT](https://github.com/Astar-IT)
- Email: info@astar-it.com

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

**Keywords / Ключевые слова:** screen recorder, free screen recorder, bandicam alternative, free bandicam, bandicam free alternative, open source screen recorder, Windows screen capture, video capture software, record screen Windows, free screen recording software, screen recorder without watermark, screen recorder no time limit, запись экрана, бесплатная запись экрана, аналог bandicam бесплатный, bandicam бесплатная альтернатива, программа для записи экрана бесплатно, захват видео с экрана Windows, запись видео с экрана без ограничений, запись экрана без водяных знаков, скринкаст, screen recording tool, screencapture, AVI recorder, MJPEG recorder, dotnet WinForms screen recorder, OBS alternative lightweight, camtasia free alternative
