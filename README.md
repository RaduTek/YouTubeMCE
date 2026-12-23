# YouTube for Windows Media Center

A Media Center add-in for browsing, searching and watching YouTube videos. It gets everything from a [BackTube](https://github.com/RaduTek/BackTube) server through its GData v2 feeds, and follows the layout of Media Center's own galleries and details panel.

- **Home:** featured and most popular videos, and videos by category.
- **Search:** videos sorted by relevance, upload date, view count or rating, and also channels and playlists.
- **Channels:** the playlists of a channel, and its recent, popular and older videos. Subscribe adds the channel to the library, and Details shows its description, subscribers and number of videos. Go to channel in the details of a video or playlist leads here too, and Back returns to them.
- **Playlists:** a panel with the numbered videos, and Save playlist to add it to the library. Opening a video shows its details, and Back returns to the list.
- **Details:** a panel over the gallery, with a synopsis tab with Play, Add to favorites and Go to channel, a comments tab, and a tab with related videos. Left and Right switch between them. Selecting a related video opens its details, and Back or Esc returns to the video before it. From the first video, Back or Esc closes the panel. A click next to the panel always closes it.
- **View:** thumbnails, or a detailed view with the title, channel, views and age next to each video, in three rows. Switch with View detailed or View thumbnails in the context menu of a video, or in the settings. The choice is saved, and applies to all videos. Channels and playlists always have details next to them.
- **Library:** your favorites, the channels you are subscribed to, your saved playlists and your history, each with its own tile on the start menu. Every video you play is added to the history. To add a video to the favorites or remove it without opening its details, press Info on the remote, Ctrl+D or the right mouse button on it. Channels and playlists have the same kind of menu. The lists are the ones of YouTube for Windows, in `%APPDATA%\YouTube`, and videos added here show up in its videos mode. What was added in its music mode isn't shown here. YouTube for Windows only reads its lists when it starts, so close it before you add something here, or its next change overwrites yours.
- **Now playing:** backing out of a video keeps it playing in the bottom left corner, like everywhere in Media Center. Move down to it and press OK to go back to full screen.
- **Settings:** the server's address (`http://localhost:5000` by default), the video quality and the view. Like on Media Center's own settings pages, changes only apply after Save. Back discards them. Open them at the top of the home page, or with YouTube Settings in any context menu of the plugin.

To enter text with the remote, press the number keys to type letters like on a phone (Right accepts a letter at once), or OK for the on-screen keyboard. Double-clicking the box opens it too.

BackTube downloads a video completely before it can be played, so the first play of a long video takes a while. Select Play again to cancel.

The Play key plays the focused video directly, without opening its details. Pressing it again cancels while the video is being prepared. A combined play/pause key does the same, unless something is already playing: then it pauses that.

## Requirements

"popular videos" and "older videos" of a channel need a BackTube whose uploads feed has `orderby`. An older one sends the recent videos for all three.

One build runs on both:

- **Windows 7** with Media Center (6.1), 32-bit or 64-bit. It needs .NET Framework 3.5 SP1, which is part of Windows 7.
- **Newer Windows with Media Center 6.3**, which runs it on .NET Framework 4.

On Windows 7, use an `http://` server address. `https://` only works once Windows and .NET 3.5 have the updates that add TLS 1.2.

## Install

Run `YouTubeMCE-Setup-<version>.exe`, enter the address of your BackTube server, then open Media Center. The start menu has a **YouTube** row with tiles for browsing videos, and for your favorites, channels, playlists and history, and YouTube is also in **Extras**. If you don't want the row, hide it in Media Center's start menu settings.

The plugin looks for a new version once a day. When there is one, **update available** appears on the home page and in the settings. Selecting it downloads and installs the update, after Windows asks for permission. Media Center closes and reopens. You can also run a newer installer over an old one.

To remove the add-in, use Programs and Features.

## Build

You need .NET Framework 3.5 turned on, its reference assemblies (part of Visual Studio's .NET desktop workload), and two files from a Windows 7 PC. They belong to Windows, so they aren't in the repository. Copy them from `C:\Windows\ehome` to `lib\MediaCenter61`:

- `Microsoft.MediaCenter.dll`
- `Microsoft.MediaCenter.UI.dll`

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1     # everything goes to bin
```

Or open `YouTubeMCE.sln` in Visual Studio 2019 or later and build there. The result also goes to `bin`, so run `install.ps1` afterwards. F5 then opens the installed plugin in Media Center with the debugger attached. New pages go in the `Markup` item list in `YouTubeMCE.csproj`.

To try a build on the same PC, run `install.ps1`, and `install.ps1 -Uninstall` to remove it. Do that before switching to the installer, since both use the same folder. Close and reopen Media Center after reinstalling, since it keeps the old DLL loaded.

`package.ps1` builds the plugin and its installer, `dist\YouTubeMCE-Setup-<version>.exe`. It needs the Unicode version of [Inno Setup](https://jrsoftware.org/isinfo.php) 5.6.

The code is C# 5, because it is built with the compiler that comes with Windows.

## Publish an update

1. Run `package.ps1`, and try the installer.
2. Run `publish.ps1 -Notes "What's new"`. It copies the newest installer in `dist` to the web server, with a signed `latest.xml`, and checks that they can be downloaded. It also puts the download page from `web` there, and a copy of the installer as `YouTubeMCE-Setup.exe`, so a link to that name always gets the latest version.

The plugin only accepts updates signed with the key in `%USERPROFILE%\.youtubemce\update-key.xml`, since the downloads are plain http. **Back that file up and never commit it.** Without it, installed plugins can't be updated any more. `tools\new-update-key.ps1` made it, together with `src\Code\UpdateKey.cs`.

A debug build looks for updates at the address in the string value `UpdateUrl` in `HKCU\Software\YouTubeMCE`, if there is one.

## Tests

`test.ps1` checks the feed parsing, the formatting, and the files of the library against the saved feeds in `tests\samples`. `test.ps1 -Live` also calls the server from your settings.

## Development

| Path | Contents |
| --- | --- |
| `src\Code\GData*.cs` | Server requests and feed parsing, without any Media Center types |
| `src\Code\*Model.cs`, `Video*.cs` | Models the pages bind to |
| `src\Code\LocalFeed.cs` | The files of the library, shared with YouTube for Windows |
| `src\Markup` | Pages (`Home`, also used for the library, `Search`, `Channel`, `Settings`), the `Details` panels on top of the galleries, and shared `Controls` and `Styles` |
| `src\Registration.xml` | What Media Center shows: the entry in Extras, and the start menu row. A new tile needs an entry point here, and a page for its `context` in `App.Start`. Media Center shows five at most, which is why search has none |
| `src\Tile.*.png` | The tiles, 258x145 with the focus and 162x91 without. The `.svg` or `.pdn` file next to one is its source |
| `tools\pack-markup.ps1`, `finish-build.ps1` | Build steps shared by `build.ps1` and the Visual Studio project |
| `src\Preview` | Pages for McmlPad only |

`build.ps1 -DebugBuild` followed by `tools\preview.ps1` shows the home page in McmlPad without installing anything. `-Page PreviewLibrary` shows the library, `-Page PreviewDetailed` the detailed view, `-Page PreviewDetails` the home page with the details open, `-Page PreviewInset` as if the video in the corner had the focus, and `-Page PreviewMenu` and `-Page PreviewRowMenu` a context menu that opens and closes by itself, over the gallery and over the details. `-Page PreviewDetailedMenu` does the same in the detailed view. `-Page PreviewChannel` shows a channel, `-Page PreviewChannelDetails` its details, `-Page PreviewPlaylist` a playlist, and `-Page PreviewChannelPlaylists` and `-Page PreviewFoundChannels` the cards for playlists and channels, with their menus. That video itself only shows up in Media Center. Search and Settings can't be shown there: the edit box (`EditBox.mcml`) and Media Center's own spinner (`ShellControls.cs`) need Media Center's shell DLL, which McmlPad can't load.

An installed debug build can load the pages from the source folder. Set the string value `DevMarkup` in `HKCU\Software\YouTubeMCE` to `file://<repo>\src\Markup\`, and changes show up when a page is reopened. `Details`, `Controls` and `Styles` still come from the DLL.

A debug build keeps the library in the folder in the string value `DataFolder`, if there is one, so that trying things out doesn't change the real lists.

Things to know when changing the markup:

- A `Default` rule wins over a `Condition` that sets the same property. Put the normal value on the element, or set it from a second condition.
- A `Condition` that starts a `Timer` runs all its actions again when the timer ticks. Start it, and play sounds, in a rule with `ConditionOp="ChangedTo"`.
- An animation attached in the same step as its view is removed never plays, and `PlayAnimation` does nothing in a view that was only just created. Attach first and swap the content with `InvokePolicy="AsynchronousLowPri"`, and attach a `Show` animation to a new view. See `FeedView`.
- A UI can't have the same name as one of its properties if other markup uses it.
- Default values under `Properties` are shared by all instances of a UI. Put a `Command` that belongs to one instance under `Locals`.
- Media Center's own `Edit` control crashes add-ins when it opens the on-screen keyboard. Use `EditBox`.
- `FlowLayout` silently drops children that don't fit.
- Swiping on a touch screen only scrolls if the `ScrollingHandler` has `GesturePanEnabled="true"`. It is off by default. Pause a `Move` animation on the content while `IsPanning` is true, or the content lags behind the finger.
- A `ScrollingHandler` with `HandlerStage="Bubbled"` gets the mouse wheel and swipes from the controls in its UI, but not from the text between them. For that, the content needs `MouseInteractive="true"`, and the UI a second handler with `HandlerStage="Direct"`. See `SettingsList`.
- Markup has no handler for the Info button or the right mouse button, and Media Center opens a menu of its own for them, even if the add-in has handled them. `MenuKeys` deals with both.
- `NowPlaying` never gives an add-in's UI the focus: `Input.DeepKeyFocus` stays false while the video in the corner has it. Use `Gallery.InsetFocused`, which `InsetWatcher` sets.
