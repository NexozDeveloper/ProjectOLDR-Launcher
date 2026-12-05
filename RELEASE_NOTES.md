# Project OLDR Launcher - What's New

## Highlights

- **One file, nothing else.** The launcher is now a single `ProjectOLDR.exe`. The OpenSSL DLLs are gone: config decryption uses the AES built into .NET, so there is nothing to unpack or keep next to the executable.
- **New admin console (F2).** Rebuilt in the same style as the rest of the launcher, with four tabs:
  - **Versions**: add, edit and delete versions, including a game image for each one.
  - **Announcements**: publish and delete news posts that players see in the News tab.
  - **Votes**: create polls with 2 to 6 options, follow live results and delete polls.
  - **Accounts**: create player accounts.
- **Game images.** Every version can have its own image. It is resized automatically and shown on the version card in the Library. Versions without an image keep the default icon.
- **New app logo.** The new artwork is now the launcher logo on the sidebar and the sign-in screen, and the icon of the executable, the window and the desktop shortcut.

- **Friend requests are validated.** Sending a request to a username that does not exist now shows: "This person doesn't exist in the database. Are you sure it's the real username?" Every account gets a profile entry the next time it signs in, which is what the check relies on.
- **Player profiles.** Open any friend's or requester's profile from the Friends tab: avatar, display name, username, bio and online status.
- **Searcher tab.** A new tab lists everyone who is connected right now. Type a username or display name to search every player, open their profile or send a friend request in one click.
- **More themes.** Four new base themes (Midnight, Forest, Sunset, Ocean), six more accent colors and one-click theme presets (Neon Night, Deep Space, Evergreen, Christmas, Sunset, Ocean, Blackout, Paper).

- **Owner badge.** Owners get a red Owner badge next to their name on profiles, in the friends list and in the Searcher. The list of owners lives in Supabase, so it cannot be edited from the app.
- **Profile limits.** Display names are limited to 20 characters, bios to 200 characters and profile photos to 3 MB, with a clear message when an image is too large.
- **Remove friends.** Remove a friend from the Friends tab or from their profile.

- **Optional quality selector.** When adding or editing a version, the Original / Max / Ultra selector is now optional. Versions with a single executable simply launch without it.
- **Time remaining.** Downloads now show the percentage and the estimated time remaining.

## Fixes

- Fixed the startup crash `Cannot animate the 'Color' property on a 'SolidColorBrush' because the object is sealed or frozen`. Theme color transitions no longer rely on WPF brush animations.
- Fixed the first-launch install failing with `The process cannot access the file ... ProjectOLDR.exe because it is being used by another process`. The launcher now closes the previously installed copy before replacing it.
- Removed the `ETSDK1244` build warning.

## Under the hood

- Cleaner publish output: one executable, no `.pdb`.
- The desktop shortcut now uses the application icon.
- Admin actions are checked on the server with the staff account, not only in the client.

## Database update (maintainers)

Projects hosting their own Supabase backend must run the matching SQL update once. It adds the version image column, the announcements and polls tables, and the admin functions. The SQL is intentionally not published in this repository.

## Install

1. Download `ProjectOLDR.exe` from the assets below.
2. Run it. It installs itself to `%appdata%\Nexoz` and creates a desktop shortcut.
3. Sign in or create an account.

If you are updating from an older build, close the launcher first, then run the new executable.
