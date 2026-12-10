# cGrapher privacy

cGrapher is an offline diagram editor. It makes no network connections, and your diagrams, file names, settings and crash details stay on your machine. This page lists what the app stores and where, and the few things Windows does that the app cannot switch off.

## What cGrapher stores

| What | Where | Contents |
|---|---|---|
| Diagrams | Only where you save them (`*.cgraph`) | The diagram, including embedded images. Images are re-encoded on import, so EXIF, GPS and other metadata are not kept. While saving, a `<name>.cgraph.tmp` file exists next to the target for a moment and is then removed. |
| Exports | Only where you save them (PNG, JPEG, BMP, TIFF, GIF, SVG, PDF) | The diagram as drawn. Raster files record only the pixel size and resolution; SVG files embed shape images unless you turn that off; PDF files hold the title (the document name unless you type one), "cGrapher" as creator and producer, the creation time, a file identifier hashed from the file's own content and subsets of the fonts used. While an export is written, a `<file name>.tmp` file (for example `diagram.png.tmp`) exists next to the target. It is removed when the export finishes, fails or is cancelled; closing the app during an export cancels it and waits until the file is gone. |
| Settings | `%LocalAppData%\cGrapher\settings.json` | Theme, wheel mode, canvas dots, snap, smart guides, default wire routing, default font family and size, minimap and pane visibility, plus the last export options of each format (including a PDF title you typed). No file paths and no recent-files list. Local app data does not roam. |
| Crash log | `%LocalAppData%\cGrapher\logs\crash.log`, plus up to four older `crash.1.log` to `crash.4.log` | One entry per unhandled exception or error-reporting problem: UTC time, where it happened and the exception text with its stack trace. Exception messages can contain file paths. Each file is capped at 256 KB, so the folder never exceeds about 1.25 MB. You can delete it at any time. Only a normal start writes here; the command-line modes below do not. |
| Input trace (off by default) | `%LocalAppData%\cGrapher\logs\input-trace.log`, plus one older `input-trace.1.log` | Written only when the environment variable `CGRAPHER_TRACE_INPUT` is set to `1` before a normal start, to diagnose mouse, touch and focus problems. One line per canvas press, release, cancel and held-pointer move, double-click decision, label editor open, focus or close (with its reason) and keyboard focus change: UTC time, pointer ids, device kinds, canvas coordinates, timestamps, object ids (such as `n5`) and control type names. It never contains label text, file names or diagram content. Each file is capped at 512 KB, so the pair never exceeds about 1 MB. Unset the variable and delete the files to stop and remove it. The command-line modes below never write it. |
| Error reporting opt-out | `HKCU\Software\Microsoft\Windows\Windows Error Reporting\ExcludedApplications`, value `CGrapher.App.exe` | Written at every normal start so Windows Error Reporting never collects or uploads cGrapher crash reports or memory dumps. The command-line modes below do not write it. Delete the value to undo it. |
| File dialog folders | Your user registry (Windows common file dialog state) | Windows remembers the last folder separately for diagrams, images and exports. Files you open or save are not added to Recent items or jump lists. |

Nothing else is written. There is no autosave, recovery file, thumbnail cache, usage history or account.

Text you copy or cut from a text box is put on the clipboard with clipboard history and cloud clipboard sync turned off for that item. Copying shapes stays inside the app and never uses the system clipboard.

The `--snapshot`, `--export` and `--benchmark` command-line modes write only the paths you pass to them. On their own they never write the settings file, crash log or registry value above:

- `--snapshot <png>` writes the PNG. `--export <format> <file>` writes the export file, through a `<file name>.tmp` file next to it as above.
- `--settings <file>` makes `--snapshot` and `--export` read settings from that file and save every change to it, including a `--theme` override, through a `<file name>.tmp` file next to it. Without it, settings stay in memory. `--benchmark` always keeps them in memory.
- `--log-dir <folder>` receives `crash.log` and its older copies. Without it, crash details go to standard error only.
- `--benchmark` prints its report to standard output and writes it to a file only when you pass `--out <file>`. `--capture <prefix>` writes `<prefix>-fit.png` and `<prefix>-100.png`.
- They do not register the Windows Error Reporting opt-out. If a normal start has already registered it, it covers them too, because it names the executable.

## Network

cGrapher makes no network connections of its own: no update checks, telemetry, crash upload, accounts, web views, maps or web fonts. It works the same with the network unplugged.

- The build fails if code uses networking, embedded browsers, map controls, URL or process launching, launching on other devices, sharing, images or media loaded from URIs, link navigation, push notifications, sign-in, the Store, roaming app data, Windows AI or ONNX Runtime, or the Windows App SDK file pickers (see `BannedSymbols.txt`). It also fails if XAML sets `NavigateUri` or loads a source from an `http` or `https` URI.
- The app ships only the Windows App SDK parts it uses. The AI and machine-learning runtimes (ONNX Runtime, DirectML, Windows ML), WebView2 and the MapControl page are left out.
- The self-contained build (`dotnet publish src\CGrapher.App\CGrapher.App.csproj -p:PublishProfile=win-x64`) includes .NET and the Windows App SDK, so it starts on a machine that has neither, without downloading anything.

## What Windows does that cGrapher cannot switch off

### Windows diagnostic data

The Windows App SDK, WinUI and Win2D libraries that cGrapher is built on log usage events to Windows' diagnostic data system, as Microsoft documents for these projects. Windows, not cGrapher, uploads them according to your diagnostic data setting. These events do not contain your diagrams, file names or settings, but they can include the app's executable name. The libraries have no switch for an app to turn this off. The app already avoids the one documented per-action event: it uses the classic Windows file dialogs instead of the Windows App SDK pickers.

To limit or stop this:

- **Settings > Privacy & security > Diagnostics & feedback**: keep "Send optional diagnostic data" off, and turn off "Improve inking and typing" and "Tailored experiences". On Windows Home and Pro the required level cannot be turned off.
- **Windows Enterprise, Education and Server**: set the policy *Computer Configuration > Administrative Templates > Windows Components > Data Collection and Preview Builds > Allow Diagnostic Data* to *Diagnostic data off*, or set `AllowTelemetry` (DWORD) to `0` under `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`. On Home and Pro this value acts like "Required".
- **Firewall**: diagnostic data is uploaded by the Windows "Connected User Experiences and Telemetry" service, not by `CGrapher.App.exe`. Blocking the app itself is still a useful guarantee that the app process can never reach the network:

  ```powershell
  New-NetFirewallRule -DisplayName "cGrapher: block outbound" -Direction Outbound -Action Block -Program "<install folder>\CGrapher.App.exe"
  ```

  To stop the diagnostic uploads on Home or Pro, block the Windows diagnostic endpoints (for example `v10.events.data.microsoft.com`, `v10c.events.data.microsoft.com` and `v10.vortex-win.data.microsoft.com`) at a network firewall. That affects every app on the machine.
- **Diagnostic Data Viewer** (Settings > Privacy & security > Diagnostics & feedback > View diagnostic data) shows exactly what Windows has queued for upload.
- **Windows Error Reporting** is already off for cGrapher once it has started normally (see above). To turn it off for every app, use the policy *Windows Components > Windows Error Reporting > Disable Windows Error Reporting*.

### SmartScreen and Smart App Control

The first time you run a downloaded copy of `CGrapher.App.exe` (a file marked as coming from the internet), Windows SmartScreen or Smart App Control checks its reputation and sends the file's hash and metadata to Microsoft. This is Windows behaviour, not the app's. To avoid it, copy the app from an internal share or installer that does not add the internet mark. If you trust the copy, you can also remove the mark with `Unblock-File` before the first start.

### OneDrive and other synced folders

A file saved in a OneDrive folder is uploaded by OneDrive. With OneDrive folder backup, this includes Desktop, Documents and Pictures. cGrapher's file dialogs therefore start in your user folder, not Documents or Pictures, until you choose a folder. After you save a new diagram or an export into a OneDrive folder, a notice at the bottom of the canvas tells you that it will be uploaded. Opening a file that is only stored online makes OneDrive download it.

### Typing

Every text box (labels, names and the PDF title) turns off spell checking and text prediction, and text copied or cut from it skips clipboard history and cloud clipboard sync. Cloud suggestions in some input method editors (for example Chinese or Japanese) and handwriting recognition are Windows settings under Time & language > Typing.

### Fonts

cGrapher draws text in Segoe UI Variable, falling back to Segoe UI, unless you choose another installed font as the default font in the settings or for a selected item. Icons use Segoe Fluent Icons, falling back to Segoe MDL2 Assets.

PDF export uses cGrapher's own PDF writer (`src/CGrapher.Pdf`, no third-party code), which builds the file in memory and makes no network calls. It embeds subsets of the installed TrueType font each piece of text uses, which it reads through DirectWrite's local system font collection without asking it to check for updates, and only when the font's embedding permission (OpenType `fsType`) allows embedding. Text in a variable font, a font with CFF outlines or a font that forbids embedding is written in the default font instead, then in the static Segoe UI fonts; Segoe UI Variable and fonts that are not installed go straight to static Segoe UI. Text that none of these fonts can embed, or with characters the font lacks, is drawn as glyph outlines instead. Segoe UI allows embedding: its permission is 0x0008 (editable embedding) and does not forbid subsetting. No fonts ship with the app; see `THIRD-PARTY-NOTICES.txt` for what does.

## For developers

- `dotnet` commands send .NET SDK usage data unless `DOTNET_CLI_TELEMETRY_OPTOUT=1` is set. The built app sends none.
- Package restore downloads from nuget.org. Use a local feed mirror for builds without a network.
- `art/work/render.ps1` renders icons in headless Edge with background networking, updates, sync and metrics disabled, and a dead proxy, so it does not contact Microsoft.
- Release builds map source paths to `/_/`, so binaries and symbol files do not contain local folder names.
