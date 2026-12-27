# Claude Usage Bar

Your Claude subscription limits as two thin bars right above the Windows taskbar, always in sight, like an experience bar in a game.

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/preview-windows10-light.png">
  <img alt="Two thin progress bars above the taskbar, with the details card and the context menu open" src="docs/preview-windows10-dark.png">
</picture>

<sub>The Windows 10 style, drawn by the widget's own code with sample numbers: the details card (hover) and the context menu (right-click). There is [one for Windows 11](#design) and one for the Metamorf dock too.</sub>

- **Top bar, purple:** the 5-hour limit.
- **Bottom bar, blue:** the weekly limit (all models).
- **Marker:** pace. It shows how much of the time window has passed. A fill that stops before the marker means you are under pace; a fill that goes past it means you are using your limit too fast.
- Bars turn orange from 80%, red from 95%, and gray when the numbers are more than 5 minutes old.

Hover over the bars for exact numbers, reset times and two ways to use a limit evenly:

- **On Pace:** what gets you back on pace: how long to pause if you are over, or how much more you can use if you are under. Within 2% of the marker counts as on pace, and the line disappears.
- **Budget:** the steady use, per hour or per day, that makes what is left last exactly until the reset. In the last hour (or the last day of the week) it shows simply what is left.

Each limit is planned on its own, so follow the stricter one. The numbers refresh once a minute, without using any tokens.

> This is an unofficial project. It is not affiliated with or endorsed by Anthropic, Apple or Microsoft.

## Requirements

- Windows 10 (version 1903 or later) or Windows 11
- [Claude Code](https://code.claude.com/docs), installed and signed in with a Claude subscription

Built and tested on Windows 10 22H2. It is written to work on Windows 11 too, but has not been tried on a real Windows 11 PC yet; reports are welcome.

## Install

1. Download `claude-usage-bar.exe` from the [latest release](../../releases/latest) and put it in a folder of its own.
2. Run it. There is no installer and it needs no administrator rights.
3. To start it with Windows, right-click the bar and choose **Open at Login**.

The file is not digitally signed, so Windows SmartScreen may warn you the first time. If you would rather not run a downloaded file, [build it yourself](#build): it takes one command and nothing to install.

## Use

- **Hover:** show the details card.
- **Click:** refresh now.
- **Right-click:** Refresh, Keep Windows Above Bar, Open at Login, Quit. The menu also works from the keyboard: arrows, Enter, Esc, first letter.
- The bar hides by itself while an app is full screen (a game, a movie).

### Programs stop at the bar

With **Keep Windows Above Bar** on (the default), the bar behaves like an extension of the taskbar on the primary screen:

- maximized windows are stopped by Windows itself;
- the widget takes care of the rest: a window that reaches under the bar is shortened from the bottom, and one you drag there is raised and keeps its size.

Full-screen apps, tool palettes and windows on other screens are left alone. Programs running as administrator, such as Task Manager, cannot be moved by the widget, because Windows does not allow it. With the option off, the bar floats over windows and moves nothing.

## Where the numbers come from

Once a minute the widget runs `claude -p "/usage"`, a command of the official Claude Code CLI, and reads the percentages from its answer. The command sends no prompt and uses no tokens.

- **Your sign-in stays in Claude Code.** The widget never reads or stores a token, and makes no network requests of its own.
- **Safety stop:** if a future version of Claude Code ever sent `/usage` to the model as a regular prompt, automatic refresh would stop after the first such answer instead of using up your limit.
- When the 5-hour window resets, the new numbers are requested right away.
- After an error, the last numbers stay on screen and the widget retries after 1, 2, 4… up to 10 minutes.
- Nothing is read while the screen is locked.

If the card says "Claude Code did not report usage", the format of the answer has probably changed. Compare the output of the command with the expressions in [`src/UsageParser.cs`](src/UsageParser.cs).

## Design

The bar, card and menu have three styles. The widget picks the one that belongs to the taskbar it sits on, by itself, and changes it while it runs.

| | Windows 10 | Windows 11 | Metamorf dock |
|---|---|---|---|
| **When** | Windows 10 taskbar | Windows 11 taskbar | the macOS theme of the Metamorf theme manager has replaced the taskbar with its dock |
| **Bar** | taskbar acrylic, square ends | taskbar acrylic, round ends on a thin track | a floating plate of the same glass as the dock, tinted by the desktop picture |
| **Card and menu** | square, standing on the bar | 8 pt corners, floating above the bar | the panels of the dock, light and solid |
| **Font** | Segoe UI | Segoe UI Variable | Inter |

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/preview-windows11-light.png">
  <img alt="The Windows 11 style: rounded card and menu floating above the bar" src="docs/preview-windows11-dark.png">
</picture>

<sub>The Windows 11 style. The picture was drawn on Windows 10, which does not have Segoe UI Variable, so its text is in Segoe UI.</sub>

![The style for the Metamorf dock: a floating glass bar with a light card and menu](docs/preview-metamorf.png)

<sub>The style for the Metamorf dock, over a made-up wallpaper, without the dock itself.</sub>

- **Sizes and colors** ([`src/Style.cs`](src/Style.cs), [`src/Palette.cs`](src/Palette.cs)): the Windows 10 menu was measured on a real one and takes its colors from the system theme. The Windows 11 style follows WinUI, the Windows 11 controls. The dock style follows Metamorf and a macOS 27 menu, measured on a real 2x screenshot.
- **Acrylic** ([`src/Glass.cs`](src/Glass.cs)): what is under a panel is captured once, when the panel opens, then blurred and tinted. If the picture underneath moves, the panel does not follow it while it is open.
- **Fonts:** Segoe UI comes with Windows. [Inter](https://github.com/rsms/inter) is embedded in the program and not installed in Windows, with its spacing adjusted to match the width of SF Pro, which Apple licenses for its own platforms only.

On the Windows taskbars, the theme (dark or light), transparency and taskbar color come from the Windows settings and change on the fly. Texts are in English, or in Romanian on a Romanian Windows. Times follow your regional settings.

## Build

Quit the widget if it is running, then:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This runs the tests and writes `dist\claude-usage-bar.exe`, using the C# compiler that comes with Windows. There are no dependencies to download.

- `build.ps1 -Samples <folder>` also saves images of the bar, card and menu in every style and various states, including the ones on this page.
- `tools\icon.ps1` redraws the icon.

## Uninstall

Right-click the bar, turn off **Open at Login**, choose **Quit**, then delete the folder. If you move the folder, start the widget from its new place and turn **Open at Login** on again.

## License

[MIT](LICENSE). The Inter font files in [`src/fonts`](src/fonts) are under the [SIL Open Font License 1.1](src/fonts/OFL.txt).

Claude is a trademark of Anthropic. macOS and SF Pro are trademarks of Apple Inc. Windows is a trademark of Microsoft.
