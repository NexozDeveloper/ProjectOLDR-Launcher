# Project OLDR - Standalone Game Client & Launcher

Welcome to the official repository of Project OLDR, a standalone launcher and game management client built for a custom multiplayer build of Secret Neighbor (2020 Edition).

This project was built from scratch using C# / .NET 10 and WPF, with a strong focus on a polished custom interface, an install-less end-user flow, and real-time social features backed by a cloud database.

## Key Highlights

- **Install-less Single-File Deployment:** Distributed as a single, portable `ProjectOLDR.exe`. On first launch it installs itself silently into `%appdata%\Nexoz`, creates a desktop shortcut, and runs without any extra DLL or third-party installer.
- **Custom WPF Interface:** Fully custom dark interface with animated rounded surfaces and hand-drawn vector icons, with no external asset packs.
- **Themes:** Several base themes (Dark, AMOLED, Light, Midnight, Forest, Sunset, Ocean), accent colors and one-click presets, plus a built-in theme studio to create, import and share your own themes as `.json` files.
- **Game Library:** One library for every game version, each with its own game image, release notes, optional quality selector, and download progress with the estimated time remaining.
- **Social Hub:** Friends list with live online/offline states, friend requests that are checked against the database, friend removal, and player profiles with avatar, display name and bio.
- **Searcher:** A dedicated tab listing every connected player, with search by username or display name, profile view and one-click friend requests.
- **Owner Badge:** Owners are highlighted with a red Owner badge next to their name. The list of owners is managed in the database.
- **Real-Time Presence:** Regular heartbeat to track active clients and show an accurate, live counter of connected players.
- **Community Features:** News announcements and community votes.
- **Admin Console (F2):** Built-in console for authorized staff to manage versions (with images), announcements, votes and accounts.
- **Account Security:** Reset Password from Settings, with automatic sign-out and a fresh `credentials.dat`. Accounts that stay unused for 90 days are deleted automatically and can be recreated later with the same username.
- **Automated Updates:** Release checker querying the GitHub REST API to detect and flag newer tags compared with the local build.
- **Embedded Game Handling:** Archive validation, automatic extraction of game files into `%appdata%`, and native process supervision.

## What's New In This Release

- Custom themes: click a color, choose it with the color picker, press Save Color, then Save Theme and Apply.
- One Color, Two Colors and Advanced modes, with a live preview.
- Themes are saved as `.json` files in `%appdata%\Nexoz\Themes` and can be shared and imported.

See [RELEASE_NOTES.md](RELEASE_NOTES.md) for the full list.

## Security Note

Do not share your `credentials.dat`. Your saved username and password are stored inside it, and anyone who gets the file could compromise your account.

## Building from Source

### Prerequisites

- .NET 10.0 SDK
- Visual Studio 2026 or newer (with the .NET desktop development workload enabled)
- A configured `EmbeddedConfig.xml` containing your Supabase URL and public key, embedded as a resource

### Compilation Command

To produce the single-file, portable binary without external libraries:

```
dotnet publish .\Project_OLDR\Project_OLDR.csproj -c Release -r win-x64 --self-contained true
```

The resulting file will be located at:

```
Project_OLDR\bin\Release\net10.0-windows\win-x64\publish\ProjectOLDR.exe
```

## License

This software is released under the terms specified in the [LICENSE](LICENSE) file. Review the license before redistribution, branching, or commercial application.
