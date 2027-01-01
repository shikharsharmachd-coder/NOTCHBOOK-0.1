# NOTCHBOOK

A notch for Windows. It sits at the top of the screen with your music and the time, and opens into thirteen pages when you point at it: music with live lyrics, notifications, AI agents, files, clipboard, quick settings and more.

![The music page](docs/images/music.png)

At rest it stays out of the way:

![The notch at rest](docs/images/rest.png)

Over a browser or any other app it becomes a thin line, and every click goes to your tabs. To open it there, push the mouse up against the top edge, or rest at the edge for a second. You can change this in **Settings > General**.

Made by [Shikhar Sharma](https://github.com/shikharsharmachd-coder) and [Saatwik Sharma](https://github.com/saatwiksharma07). This version is developed by Shikhar, and adds study sessions, a LeetCode page, widgets outside the notch, a larger taskbar with a size setting, and a notch that stays out of the way of browser tabs.

## Get it

**[Download NOTCHBOOK-Setup.exe](https://github.com/shikharsharmachd-coder/NOTCHBOOK-0.1/releases/latest/download/NOTCHBOOK-Setup.exe)** (80 MB) and open it. It installs in a few seconds and the notch starts by itself. There is nothing else to download, and it doesn't need an administrator.

The installer isn't signed, so Windows may show a warning the first time. If you'd rather not run a downloaded program, [build it from the code](#build-it-yourself).

- **Start with Windows:** turn on **Settings > General > Run at startup**.
- **Update:** the notch tells you when a newer version is out and installs it when you click **Update**. Your settings stay. Turn this off in **Settings > General**.
- **Remove:** Windows Settings > Apps > Installed apps > NOTCHBOOK.

**Works on:** 64-bit Windows. It is built and tested on Windows 11. There is no Mac version: the notch relies on Windows' own windows, taskbar, media, Wi-Fi and Bluetooth features.

To quit, right-click its icon among the background apps by the clock and choose **Quit**.

## The pages

### Music
Album art, controls, a seek bar and volume for whatever is playing. Two or three lines of lyrics move in time with the song, and the background takes the colours of the album.

### Sites
Tiles for the websites you open most.

### Notifications
Your Windows notifications in one list, with a button to clear them. Windows asks once for your permission.

![Notifications](docs/images/notifications.png)

### Agents
See what your AI agents are doing: the step they are on, how far along they are, and whether one is waiting for you. Claude, Codex and Antigravity are picked up on their own. Click an agent to go to it.

![Agents](docs/images/agents.png)

You can [add your own agent](#add-your-own-agent) too, and give it one of 40 jelly characters.

### Shelf
Drop files on the notch and pick them up later. **Send to phone** shows a QR code, and the phone downloads them over the same Wi-Fi.

![Shelf](docs/images/shelf.png)

### Clipboard
What you copied, sorted into text, links, images and files. Drag a card straight into another app. Right-click text to keep it as a snippet.

![Clipboard](docs/images/clipboard.png)

### Widgets
A clock with a second city, to-dos, weather and batteries. A finished to-do is crossed out, then slides away.

![Widgets](docs/images/widgets.png)

You can also set a timer, which drops down when it's done:

![Timer](docs/images/timer.png)

### Quick settings
Brightness, volume, Wi-Fi, Bluetooth, night light, focus and mute.

![Quick settings](docs/images/quick-settings.png)

Click Wi-Fi or Bluetooth to switch it on or off. Right-click it, or hold for a second, to choose a network or device.

| Wi-Fi | Bluetooth |
|---|---|
| ![Wi-Fi](docs/images/wifi.png) | ![Bluetooth](docs/images/bluetooth.png) |

### Capture and apps
Screenshot, snip, record the screen, and open your favourite apps.

![Capture](docs/images/capture.png)

### Phone
Turns your phone into a remote for the PC: a trackpad, a music remote, your apps and a clicker for slides. It opens in the phone's browser, so there is nothing to install. It is off until you turn it on, and each phone waits for your OK.

![Phone](docs/images/phone.png)

### Calls
Mute the microphone, test the speakers, microphone and camera, and join your next call.

![Calls](docs/images/calls.png)

### Study
Focus sessions with breaks and a countdown in the notch. While a session runs, only browsers, music players and the apps you allow stay open; others are minimised, never closed, and a break opens everything again. It also keeps your hours and streak, counts down to exams, reminds you before classes, and gives achievements for the kind of work you do.

The kind of work is told from the app in front and its window title. That happens on your PC, and titles are never kept.

### LeetCode and GitHub
Both are off until you turn them on in **Settings > Coding**, so people who use only one see only that one. Your streak, numbers and a calendar of every day, from your public profiles. Buttons open the profiles, today's question and your repositories.

## Beyond the notch

All of these are optional and live in Settings:

- **Widgets** outside the notch: LeetCode and GitHub calendars, study timer, clock, to-dos, exams, music and weather. Drag them out of the notch onto the wallpaper or over any app.
- **Taskbar** in the same style as the notch, at the bottom or on either side, with its own Start menu. Windows' own taskbar comes back when you quit. Rest the cursor on an open app to see its windows.
- **Alt+Tab** as you know it, with every window live, minimised ones too. The one you are on grows a little and glows in the colour of its app. It opens in a blink, in games too. Or let a root grow from a character in the middle to every window, with 40 characters or your own picture or GIF. A ring and a flip stack are there as well.
- **Live wallpaper** from a video, or from Wallpaper Engine if you have it.
- **Gaming** settings for what the notch does during full-screen games and videos.

## Make it yours

Notch or floating island, eight colours, and a slider from solid to completely clear: everything is real glass that blurs what is behind it. Also different progress bars and visualizers, fonts, sizes and motion.

![Appearance settings](docs/images/settings-appearance.png)

The floating island, with hearts for the progress bar:

![The island shape](docs/images/island.png)

## Shortcuts

They work in every app, and you can change them all in **Settings > Shortcuts**.

| Keys | What they do |
|---|---|
| `Ctrl+Alt+N` | Open or close the notch |
| `Ctrl+Alt+O` | Settings |
| `Ctrl+Alt+P` | Music |
| `Ctrl+Alt+B` | Notifications |
| `Ctrl+Alt+A` | Agents |
| `Ctrl+Alt+F` | Shelf |
| `Ctrl+Alt+V` | Clipboard |
| `Ctrl+Alt+W` | Widgets |
| `Ctrl+Alt+Q` | Quick settings |
| `Ctrl+Alt+C` | Capture and apps |
| `Ctrl+Alt+S` | Study |
| `Ctrl+Alt+G` | LeetCode and GitHub |
| `Ctrl+Alt+K` | Play or pause |
| `Ctrl+Alt+J` / `Ctrl+Alt+L` | Previous / next song |

Once the notch is open, the arrow keys move around, `Enter` chooses, `1` to `9` and `Tab` change page, and `Esc` goes back or closes.

![Shortcut settings](docs/images/settings-shortcuts.png)

## Add your own agent

On the Agents page choose **Add agent** and pick its program, script or folder. The notch shows it as working while it runs.

To show more, have the agent keep a file called `notch.json` in its folder:

```json
{
  "name": "Invoices",
  "state": "working",
  "step": "Reading the invoices",
  "done": 3,
  "total": 8,
  "open": "http://localhost:3000"
}
```

| Field | Meaning |
|---|---|
| `state` | `working`, `waiting` (needs an answer from you), `done` or `stopped` |
| `step` | One short line about what it is doing now |
| `done`, `total` | Steps finished and steps in all. Leave both out if you don't know the total. |
| `open` | Optional web address to open when you click the agent |

## How light is it?

Measured with the notch taskbar on, on an Intel Core 7 240H. Processor use is a share of **one** core.

| | Processor | Its own memory |
|---|---|---|
| Resting | about 1% | about 35 MB |
| Resting, with music | about 3% | about 40 MB |
| Music page open | 3 to 8% | about 50 MB |

The processor draws the notch, because the graphics card alone would take another hundred megabytes. Alt+Tab and the video wallpaper fill the whole screen, so they borrow the card: memory goes up while they are open and comes back a few seconds later. You can let the card draw everything in **Settings > General > Use less memory**.

## Privacy

There is no account and no tracking. Settings stay on your PC, in `%APPDATA%\NOTCHBOOK`. The notch goes online only for:

- **Lyrics:** the title, artist and length of the song go to [LRCLIB](https://lrclib.net).
- **Updates:** once a day it asks [GitHub](https://github.com/shikharsharmachd-coder/NOTCHBOOK-0.1/releases) for the newest version number. You can turn this off.
- **LeetCode:** the user name you type goes to [LeetCode](https://leetcode.com), only after you add it.
- **GitHub:** the user name you type goes to [GitHub](https://github.com), only after you add it.
- **Weather:** the city you set goes to [Open-Meteo](https://open-meteo.com).

To keep words readable, the glass looks every few seconds at how bright the screen is around it. Only that one number is used, and nothing is kept.

The phone features work over your own Wi-Fi. Agent progress is read from files and programs on your PC.

## Build it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```powershell
git clone https://github.com/shikharsharmachd-coder/NOTCHBOOK-0.1
cd NOTCHBOOK-0.1
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

That makes `build\NOTCHBOOK-Setup.exe`. To try the app without installing it, run `build\app\NOTCHBOOK.exe`.

## What's in here

| Folder | What it holds |
|---|---|
| [`src`](src) | All the code (C# and WPF) and the artwork |
| [`installer`](installer) | The one-file installer and the script that builds it |
| [`docs/images`](docs/images) | The pictures on this page, with made-up sample content |
| [`docs/concept`](docs/concept) | The first plan and the three concept videos made before the app |
| [`docs/avatars`](docs/avatars) | Early drawings of the jelly characters |

<details>
<summary>Where to find things in the code</summary>

| File | What it does |
|---|---|
| `Program.cs` | Starts the app |
| `Notch.cs`, `Tabs.cs`, `Flow.cs` | The notch itself, its pages and scrolling |
| `Ui.cs`, `Nav.cs`, `Hot.cs` | Shared controls, keyboard use, global shortcuts |
| `Panel.cs`, `Store.cs` | The settings window and saved settings |
| `Services.cs`, `Audio.cs`, `Lyrics.cs` | Media, notifications, clipboard, sound and lyrics |
| `Agents.cs`, `Own.cs`, `Visit.cs`, `Jelly.cs` | Agents, your own agents, opening them, and their characters |
| `Wifi.cs`, `Blue.cs` | Wi-Fi and Bluetooth |
| `Phone.cs`, `Deck.cs` | Sending files to a phone, and the phone remote |
| `Bar.cs`, `Start.cs`, `Sprout.cs`, `Icons.cs` | The taskbar, Start menu and background app icons |
| `Switcher.cs`, `Board.cs`, `Roots.cs`, `Wall.cs`, `Wins.cs`, `Extras.cs` | Alt+Tab, wallpaper and window handling |
| `Frost.cs`, `Bead.cs`, `Push.cs` | The glass, the light that flows to what you choose, and pushing against the top edge to open |
| `Live.cs` | The app's own checks |

</details>

Lyrics by [LRCLIB](https://lrclib.net), weather by [Open-Meteo](https://open-meteo.com), QR codes by [QRCoder](https://github.com/codebude/QRCoder).
