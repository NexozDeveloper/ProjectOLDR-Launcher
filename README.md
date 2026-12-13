<div align="center">

# Project OLDR

**A standalone launcher and game client for the multiplayer build of Secret Neighbor.**

![Version](https://img.shields.io/badge/version-3.8.0-8b5cf6)
![.NET](https://img.shields.io/badge/.NET-10-512bd4)
![UI](https://img.shields.io/badge/UI-WPF-0078d4)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-lightgrey)
![License](https://img.shields.io/badge/license-MIT-green)

[Download the latest release](../../releases/latest) - [Discord](https://discord.gg/JcZA4p2BHk) - [Privacy Policy](PRIVACY.md)

</div>

---

Project OLDR is a launcher built from scratch with C# / .NET 10 and WPF. It focuses on a polished custom interface, an install-less end-user flow and real-time social features backed by a cloud database.

## Table of Contents

- [Features](#features)
- [Social](#social)
- [Badges](#badges)
- [VIP](#vip)
- [Moderation and Admin Console](#moderation-and-admin-console)
- [Customization](#customization)
- [Privacy and Security](#privacy-and-security)
- [Building from Source](#building-from-source)
- [Compiling It Yourself](#compiling-it-yourself)
- [License](#license)

## Features

- **Install-less single-file deployment.** One portable `ProjectOLDR.exe`. On first launch it installs itself silently into `%appdata%\Nexoz`, creates a desktop shortcut and runs without any extra DLL or third-party installer.
- **Game library.** One library for every game version, each with its own game image, release notes, optional quality selector, and download progress with the estimated time remaining.
- **Embedded game handling.** Archive validation, automatic extraction of game files into `%appdata%` and native process supervision.
- **Automated updates.** A release checker queries the GitHub REST API and flags newer tags compared with your local build.
- **News.** Announcements posted by the team show up in the News tab for every player.
- **Community votes.** Polls with live results, created and ended by staff.
- **Real-time presence.** A regular heartbeat tracks active clients and drives the live counter of connected players and the service status chip.
- **Discord Rich Presence.** Shows what you are doing in the launcher on your Discord profile, with a download button. Can be turned off in Settings.

## Social

- **Friends.** Friends list with live online/offline states, friend requests, request cancelling, friend removal, and an activity line such as "Online - Playing <version>".
- **Searcher.** A dedicated tab listing every player, online players first. Search by username or display name, open a profile and send a friend request in one click.
- **Player profiles.** Avatar, display name and bio, plus badges and relationship status (friend, pending, request sent).
- **Validated friend requests.** Requests are checked against the real accounts database, so you can only send them to players who actually exist.
- **Automatic cleanup.** When an account is deleted, its profile, presence, game sessions and friend entries are removed with it, so deleted accounts never linger in the Searcher.
- **Appear offline.** Friends and the Searcher see you as offline while this is on.

## Badges

Badges appear next to a player's name in the Searcher, the Friends list and profiles. They are stored in the database, so everyone sees the same thing.

| Badge | Who gets it |
| --- | --- |
| **Owner** (red) | Project owners |
| **VIP** (gold) | VIP members. Owners are always VIP, so they show both badges. |

Badges refresh automatically every few minutes and at login.

## VIP

The VIP tab unlocks tools and services for VIP members.

- Permanently unlocked by buying the Roblox gamepass and verifying your Roblox username inside the launcher.
- The VIP area is populated by the team and can include tools, downloads, early access builds and member perks.
- VIP status is checked server-side, so it cannot be faked from the client.
- Staff can grant or revoke VIP, and manage VIP content, from the Admin Console.

## Moderation and Admin Console

Press **F2** to open the built-in Admin Console. It is only available to authorized staff.

- **Versions.** Add, edit and delete game versions, including their images.
- **Announcements.** Write, edit and delete news.
- **Votes.** Create polls, follow the results live, end or delete them.
- **Accounts.** Create accounts with credentials you set.
- **VIP.** Manage VIP content and VIP members.
- **Users.** Browse and search every player, then moderate them.

### Player bans

- **Temporary ban.** Choose a duration in hours and give a reason.
- **Permanent ban.** Stays until staff lift it.
- **Unban.** One click from the Users panel.
- **Banned players are signed out automatically.** The launcher checks the ban status regularly, shows the reason and, for temporary bans, the date the ban ends.
- **Instantly invisible.** Banning a player removes their live presence and game session.
- **Staff protection.** Owners and staff cannot be banned, and you cannot ban yourself.
- **Bans survive account deletion**, so a banned name cannot simply be recreated.

## Customization

- **Themes.** Dark, AMOLED, Light, Midnight, Forest, Sunset and Ocean, with accent colors and one-click presets.
- **Theme Studio.** Create, import and share your own themes as `.json` files.
- **Motion and effects.** Toggle animations, cursor glow and the animated background to match your taste or your hardware.
- **Profile.** Change your display name, bio and avatar.
- **Launcher settings.** Default quality, game data folder, saved login and update checks.

## Privacy and Security

- Do not share your `credentials.dat`. Your saved username and password are stored inside it, and anyone who gets the file could compromise your account.
- Passwords are hashed before being stored. No email, real name or IP address is collected. See the full [Privacy Policy](PRIVACY.md).
- **Change password** from Settings. You are signed out afterwards and a fresh `credentials.dat` is created.
- Accounts left unused for 90 days are deleted automatically and can be recreated later with the same username.
- Staff actions such as bans and VIP management are verified on the server with the staff member's own credentials.

## Building from Source

### Prerequisites

- .NET 10.0 SDK
- Visual Studio 2026 or newer, with the .NET desktop development workload
- A configured `EmbeddedConfig.xml` containing our Supabase URL and public key, embedded as a resource

### Build

To produce the single-file, self-contained binary:

```
dotnet publish Project_OLDR/Project_OLDR.csproj -c Release
```

The resulting file is located at:

```
Project_OLDR\bin\Release\net10.0-windows\win-x64\publish\ProjectOLDR.exe
```

## Compiling It Yourself

The database setup is not published for security reasons. If you compile the launcher yourself, you must keep using the official database and not your own. See [README2.md](README2.md).

## License

Released under the MIT license. See [LICENSE](LICENSE). Review it before redistribution, branching or commercial use.

<div align="center">

Made by Nexoz and RyZe - the OLDR Team

</div>
