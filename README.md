# YouTube for Windows Media Center

A Media Center add-in for browsing, searching and watching YouTube videos. It gets everything from a [BackTube](https://github.com/RaduTek/BackTube) server through its GData v2 feeds, and follows the layout of Media Center's own gallery and details pages.

- **Home:** featured and most popular videos, by category.
- **Search:** sorted by relevance, upload date, view count or rating.
- **Details:** a synopsis tab with Play, and a comments tab. Left and Right switch between them.
- **Settings:** the server's address (`http://localhost:5000` by default) and the video quality.

BackTube downloads a video completely before it can be played, so the first play of a long video takes a while. Select Play again to cancel.

## Requirements

One build runs on both:

- **Windows 7** with Media Center (6.1), 32-bit or 64-bit. It needs .NET Framework 3.5 SP1, which is part of Windows 7.
- **Newer Windows with Media Center 6.3**, which runs it on .NET Framework 4.

On Windows 7, use an `http://` server address. `https://` only works once Windows and .NET 3.5 have the updates that add TLS 1.2.

## Install

Copy the `bin` folder of a build to the PC and run this in it:

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1
```

It asks for administrator rights. Then open **Extras > YouTube**. Close and reopen Media Center after reinstalling, since it keeps the old DLL loaded. `install.ps1 -Uninstall` removes the add-in.

## Build

You need .NET Framework 3.5 turned on, its reference assemblies (part of Visual Studio's .NET desktop workload), and two files from a Windows 7 PC. They belong to Windows, so they aren't in the repository. Copy them from `C:\Windows\ehome` to `lib\MediaCenter61`:

- `Microsoft.MediaCenter.dll`
- `Microsoft.MediaCenter.UI.dll`

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1     # everything goes to bin
```

Or open `YouTubeMCE.sln` in Visual Studio 2019 or later and build there. The result also goes to `bin`, so run `install.ps1` afterwards. F5 then opens the installed plugin in Media Center with the debugger attached. New pages go in the `Markup` item list in `YouTubeMCE.csproj`.

The code is C# 5, because it is built with the compiler that comes with Windows.

## Tests

`test.ps1` checks the feed parsing and formatting against the saved feeds in `tests\samples`. `test.ps1 -Live` also calls the server from your settings.

## Development

| Path | Contents |
| --- | --- |
| `src\Code\GData*.cs` | Server requests and feed parsing, without any Media Center types |
| `src\Code\*Model.cs`, `Video*.cs` | Models the pages bind to |
| `src\Markup` | Pages (`Home`, `Search`, `Details`, `Settings`) and shared `Controls` and `Styles` |
| `tools\pack-markup.ps1`, `finish-build.ps1` | Build steps shared by `build.ps1` and the Visual Studio project |
| `src\Preview` | Pages for McmlPad only |

`build.ps1 -DebugBuild` followed by `tools\preview.ps1` shows the home page in McmlPad without installing anything. `-Page PreviewDetails` shows the details page. Search and Settings use Media Center's own edit box and spinner (`ShellControls.cs`), which McmlPad can't load.

An installed debug build can load the pages from the source folder. Set the string value `DevMarkup` in `HKCU\Software\YouTubeMCE` to `file://<repo>\src\Markup\`, and changes show up when a page is reopened. `Controls` and `Styles` still come from the DLL.

Things to know when changing the markup:

- A `Default` rule wins over a `Condition` that sets the same property. Put the normal value on the element, or set it from a second condition.
- A UI can't have the same name as one of its properties if other markup uses it.
- `FlowLayout` silently drops children that don't fit.
