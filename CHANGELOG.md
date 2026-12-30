# Changelog

All notable changes to this project are recorded here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and the project uses [semantic versioning](https://semver.org/).

Entries are written in English from 0.3.0 onward: the section of a version is
the body of its release on GitHub, and its asset `notes.en.md`, which the
application reads from 0.7.11 onward. From
0.3.0 onward, each section is also translated in
[CHANGELOG.fr.md](CHANGELOG.fr.md) and [CHANGELOG.es.md](CHANGELOG.es.md). The
translations travel as release assets: they are what the application shows in
French or Spanish, and the French one is what the Discord channel receives. The
0.2.0 and 0.1.0 sections predate the English rule and stay in French.

Keep each entry to one short line saying what the player gets; the why
belongs in the commits and in `docs/DECISIONS.md`.

## [Unreleased]

### Changed

- Android's adb tool is updated to platform-tools 37.0.4, downloaded from Google on first launch.
- The tool that installs the iPhone window is updated to uv 0.14.0.

## [0.15.10] - 2026-12-13

### Fixed

- A copy of DOFUS Touch uninstalled from the phone, or an app added with "+" then uninstalled, no longer stays in the list, where opening it showed a black window.

## [0.15.9] - 2026-12-11

### Fixed

- The "Waiting for the phone" window no longer covers the game for a Wi-Fi hiccup of a few seconds; it now shows after about six seconds without an answer, and the log says when.

## [0.15.8] - 2026-12-08

### Changed

- When the phone does not open its virtual display in time, the message now advises restarting it fully.
- Android's adb tool is updated to platform-tools 37.0.3, downloaded from Google on first launch.
- If Google withdraws the expected adb version, DT Hub uses the one it already installed instead of keeping the game from launching.

### Fixed

- The "Waiting for the phone" window no longer flashes over the game while DT Hub is busy (opening other accounts, for instance) and the Wi-Fi link holds.

## [0.15.7] - 2026-11-29

### Added

- The guides window has a Guides branch: Papycha's guides, tutorials, job and legendary weapon pages, filed by subject, and five quests the list lacked (Troubles à Bonta, Troubles à Brâkmar, La fête aux tire-fesses, La source des sentiments, Vols à la charrette).

### Changed

- The guides search also finds a quest by its starting NPC or its objectives ("kanniboul" finds « T'as les boules »), a dungeon by its boss, NPC or key, and a guide by its subject. Titles that match still come first; the others say why they were found.

## [0.15.6] - 2026-11-27

### Added

- On a Samsung where the game is blurry on the PC, the account's settings can turn off Samsung's game optimizing service, which drew it at a reduced resolution, and turn it back on.

### Changed

- On a Samsung that keeps its Secure Folder closed to the PC, the advice now points to DTCloner, Lomitall's free app that makes one copy of the game per account, instead of Parallel Space.

### Fixed

- A device that cannot send one more window's picture (its video encoder gives up, seen on a Galaxy Tab A9+) no longer reopens that window over and over, the game flashing on the device's screen: the window is reopened once in a smaller size, then DT Hub says why it closed and what to do, instead of a lost connection.

## [0.15.5] - 2026-11-20

### Fixed

- On a PC with no sound output (no speakers, no headset), every game window closed as soon as it opened, behind "Something went wrong while talking to the phone": the game now opens without sound, and DT Hub says why.
- Guides > Recommended no longer stays stuck on "Reading the game's data" once a week: last week's data ranks the quests at once while the new read runs.

## [0.15.4] - 2026-11-14

### Fixed

- Some Samsung tablets (seen on a Galaxy Tab A8 on Android 14) no longer opened the game at all since 0.15.3, showing "The phone disconnected during the session": DT Hub now retries the opening at once without the option that crashed the tablet.

## [0.15.3] - 2026-11-14

### Changed

- With "Close the game on the phone too" unchecked, reopening an account's window brings back the game still running, character still logged in, instead of restarting it.

### Fixed

- A brief loss of the phone's link (USB or Wi-Fi) no longer logs the accounts out: their windows reopen on the game kept running on the phone, even mid-fight.
- Ctrl+Tab and the other shortcuts no longer stay dead after the game windows open or reopen while DT Hub is not in front; there is no more need to click elsewhere and back.
- A phone that Windows reads without its serial number, a sign of a failing USB cable or port, now gets the advice to change cable or port.
- iPhone and iPad: an interrupted setup of the iPhone tools no longer leaves them broken for good; the next try installs them again.

## [0.15.2] - 2026-11-12

### Added

- iPhone and iPad: an optional "HD picture" setting shows the screen at its full resolution over the USB cable, much sharper; it installs a small USB driver on the device once, with Windows' permission. Only players with an iPhone or iPad see it.
- "Show what's new after an update" can be unchecked, and "See what's new" opens the notes on GitHub in your language.

### Changed

- An iPhone and an iPad open together now get the same height from a size (Ctrl+1 to Ctrl+4, the slider) and when they are moved from "Move the game windows", each keeping its shape.

### Fixed

- An iPhone or iPad picture no longer shows a thin band along one edge, and a click near that edge lands where it is made.

## [0.15.1] - 2026-11-12

### Fixed

- DT Hub opens and closes DOFUS Touch on the iPhone and iPad: every command failed.
- On an iPad in landscape, a click lands where you click, not only in the middle of the screen.
- The iPad's sound plays on the PC again.

## [0.15.0] - 2026-11-11

### Added

- An iPhone or iPad is an account in the device list, like an Android phone: open, close, rename, colour, lock, F key, week's playtime and status line.
- iPhone and iPad accounts open at startup and with teams; one closed by its cross is left out of the next startup, as on Android.
- iPhone and iPad windows take part in Ctrl+Tab, F1-F8, Stack, Side by side, Grid, the sizes and full screen with the other game windows.
- An iPhone or iPad can go into the tabbed frame, next to the Android accounts.
- DT Hub starts DOFUS Touch on the iPhone or iPad when its window opens, and the row's restart button restarts the game there.
- "Close the game on the phone too" also closes DOFUS Touch on the iPhone or iPad.
- An iPhone or iPad window that stops on an error reopens by itself, like an Android one; when it cannot, the panel says why.

### Fixed

- On iPad, the screen opens without sound so that clicks go through again.

## [0.14.6] - 2026-11-11

### Fixed

- The accounts of the tabbed frame all get the same picture size: one tab was a few pixels narrower and the frame jumped at each switch.
- Ctrl+E and the other shortcuts work while the iPhone window is in front.
- Hiding the panel during "Reopen now" no longer closes DT Hub.
- A game window closed by its cross while a team is still opening no longer comes back at the next startup.
- A minimized game window now joins the tabbed frame when its tab button is clicked.
- Closing a window on one phone no longer waits for a slow opening on another phone.
- Launching DT Hub while it is still closing opens it instead of doing nothing.
- Window places and settings are saved even when an antivirus holds the settings file for a moment.
- Shortcuts no longer stay off with the panel in front after opening a team.
- Changing the game mode and checking the game's picture work on a phone connected by Wi-Fi under its network name.
- DT Hub no longer piles up closed connections over a long evening of Wi-Fi drops, and its shortcuts keep working through very long sessions.

## [0.14.5] - 2026-11-10

### Added

- The iPhone's sound plays on the PC.
- "Turn the phone's screen off", Ctrl+E on the iPhone window and a ☾ button dim the iPhone to its lowest brightness: iOS cannot switch its screen off while it is shown.
- An iPhone or iPad that is too old shows its version, that it needs iOS or iPadOS 27, and how to update it.
- On Linux, a new version is announced, with the line that installs it.

### Fixed

- An unplugged iPhone no longer leaves a frozen picture: the window says to plug it back in and reopens by itself in its place.
- Ctrl+L, Ctrl+S and Ctrl+H on the iPhone window no longer lock the iPhone or start Siri or the Home screen.
- Characters typed with AltGr (@, #, {, }) reach the iPhone.
- iPhone messages about a busy microphone or camera, a mount without Internet or a timeout are translated.
- The device list no longer stalls while an iPhone is being prepared.
- On Linux, starting DT Hub again wakes the one already open instead of opening every account a second time.
- On Linux, game windows are placed under Wayland too, the tabs button that opened an empty frame is hidden, and the menu entry keeps its icon in the dock.

## [0.14.4] - 2026-11-10

### Added

- iPhones and iPads appear in the device list, with an Open/Close button, and the grid places their windows after the phones'.

### Fixed

- The iPhone window takes the shape of the screen, without black bands, and a button over the screen turns DOFUS Touch upright in landscape.
- A right click on the iPhone screen no longer sends it to the Home screen, and typing "?" no longer blocks the keyboard.

## [0.14.2] - 2026-11-09

### Fixed

- In tabbed mode, the game no longer freezes for a moment now and then while the panel is open: clicks get through as fast as in floating windows.
- The iPhone window shows the whole screen, not just its top.
- When the iPhone tools fail to install, the next try downloads them again instead of failing the same way.
- The iPhone window says when Microsoft's WebView2 component is missing or damaged, and how to repair it.

## [0.14.1] - 2026-11-09

### Fixed

- The app downloads Android's adb tool again: Google withdrew platform-tools 37.0.2, so DT Hub goes back to 37.0.1 and the download no longer fails.

## [0.14.0] - 2026-11-08

### Added

- In the Achievements mode of the recommended quests, a run that finishes its achievement also counts the achievement's XP reward; the kamas the game gives the account show apart, in the hover.
- The Achievements mode also shows a single quest when it finishes its achievement, with the reward.

### Changed

- Android's adb tool is updated to platform-tools 37.0.2, downloaded from Google on first launch.

### Fixed

- The quests of an achievement are listed in the game's order: some came too early when Papycha gave them no prerequisite, such as "Le Fil d'Adrian" before "Dédale au pluriel" (36 achievements out of 96).
- The two "L'Ascension" pages each get their own quest, so their gains are no longer summed, and eight quests the game data had not reached, five of them added by Papycha since, get their names, levels and rewards from the game. "Ixchelonia, la tortue-lune" is no longer offered before "Chaklaplok", and "La destinée" can be offered again.
- A quest is hidden for a character below the game's minimum level, no longer below its optimal level: 68 quests reappear at level 193, such as "Distribution de marrons", done from level 20.
- "Doable" keeps repeatable quests (daily, weekly, seasonal): they are done again. They stay out of the recommended quests.

## [0.13.2] - 2026-11-05

### Fixed

- Dragging an account in the list now drops it where the blue line shows, wherever you let go on the list: released over a name, a button or between two rows, the move used to be lost and had to be done twice.

## [0.13.1] - 2026-11-05

### Changed

- When a phone's accounts are split by another phone's in the list, the second part now reads "↳ phone · continued" instead of looking like a second phone; its tooltip says what the list order controls.

## [0.13.0] - 2026-11-05

### Added

- DT Hub on Mac (Apple silicon, macOS 14 or later): one line in Terminal installs it, then it updates itself. Instructions on dthub.app.
- DT Hub on Linux (64-bit): one line in a terminal installs it; run it again to update. No global shortcuts or tabs there yet.

### Changed

- The website offers the download that fits your computer: Windows, Mac or Linux.

### Fixed

- The 32 "On recherche…" quests no longer show up among the dungeons.

## [0.12.2] - 2026-11-01

### Fixed

- A cold phone no longer shows "Phone too hot, heavily throttled": Android can keep that state long after the last game.
- "This phone refuses clicks" goes away within 30 s once the setting is on, without unplugging the phone.

## [0.12.1] - 2026-10-28

### Fixed

- On Android 14 and earlier, the phone or tablet no longer goes to sleep while you play: asleep, it stopped passing your clicks to the game.

## [0.12.0] - 2026-10-27

### Added

- When a phone's Wi-Fi link drops, its tab or window shows "Waiting for the phone" in place of the game, and the game comes back there.
- A game that crashes or is closed by Android on the phone is relaunched in its window; if it crashes again within 10 minutes, the panel says so.

### Changed

- A Wi-Fi drop no longer pops the panel up: the phone is reconnected in the background.

### Fixed

- After a Wi-Fi drop the phone comes back by itself, without switching wireless debugging off and on (broken since 0.10.0).
- A Wi-Fi link that stops answering is reopened after 15 s instead of leaving a grey window.
- A game window closed by a mirroring crash is reopened, and the account stays in the next startup.
- At startup, an account whose phone is not reconnected yet gets one more reconnection attempt.
- With several screens, full screen windows reopen on the screen they were on.
- Messages about a Wi-Fi drop no longer ask you to stop the game.
- Help opened from a disconnected phone starts at the first step.

## [0.11.1] - 2026-10-24

### Fixed

- The "At startup" list shows your choice again, and no longer closes by itself while open.

## [0.11.0] - 2026-10-24

### Added

- Quest guides show their rewards (XP, kamas, items) computed for your character's level, with a level and Bonus Pack box.
- Every quest list gives each quest's XP, kamas and an estimated time; a gift icon lists the other rewards.
- Hover a quest to see where to find the items it asks for: monsters, harvesting, crafting, archmonsters and their areas.
- A new "Recommended" view: the most rewarding quests to do now, in XP and Kamas tabs, ranked by gain per minute.
- "Recommended" has an "Achievements" mode, a series' run with gains and times added up, one row per path when the game lets you choose, and a "Team" view for several characters.
- Dungeons that complete several recommended quests show in the list, with the number of quests they complete.
- A single "Doable" button replaces "To do" and "Available": only the quests your character can do now.
- Mark many quests done at once, by selection or for a whole achievement.
- A game opened windowed that keeps black bands in full screen offers to reopen.

### Changed

- The prerequisites lock only shows when one is missing, and list rows are tighter and aligned.
- "Reopen now" also reopens the tools (DTStuff, OcrApp...) with the new settings.

### Fixed

- Hiding then showing the guide with its shortcut brings back the quest you were reading instead of the list.
- In a series with a choice of paths, such as "Agriculture ou alchimie", the previous and next quests and the places follow your path.
- Closing the game that carries the sound while DTStuff is open no longer plays the sound twice, and closing an account or quitting no longer waits for the sound relay.
- An interrupted update resumes its download, and a failed replacement no longer leaves DT Hub without its program.
- No more false "game silent" alert when a phone reopens.
- The "At startup" choice and turning DTStuff now say when they fail.
- A tabbed frame created during full screen opens in full screen.
- More room under "Pair a new device".

## [0.10.5] - 2026-10-22

### Added

- DTStuff can open in landscape: the new button on its tile in the tools menu switches it, and reopens it if it is open.

## [0.10.4] - 2026-10-22

### Added

- A 1366 x 768 resolution in custom quality.

### Changed

- Changing a setting no longer reopens the game windows and logs the accounts out: a "Reopen now" button applies it when you choose.

## [0.10.3] - 2026-10-22

### Fixed

- Guide lists no longer keep an empty space before quest names when none of them has a level or a tracking mark.

## [0.10.2] - 2026-10-22

### Fixed

- The guides list no longer leaves a wide gap between a quest's level and its name.
- The guides open at once on the list kept from last time, instead of waiting for papycha.fr to answer.

## [0.10.1] - 2026-10-22

### Added

- A new "Open nothing" choice at startup lets DT Hub start without opening any game, for those who prefer launching their accounts themselves.

### Fixed

- The startup team now keeps the quality and display settings you last chose, instead of restoring the ones it was saved with.

## [0.10.0] - 2026-10-22

### Added

- In English and Spanish, the guides list shows quests, dungeons and achievements under the names the game uses, quest levels now show in the list in every language, and zones and achievement headings show their level range.
- An "Official steps" button shows a quest's steps as the game writes them, in English and Spanish.
- A stop square in a phone's header closes all of its open accounts at once; the other phones are not touched.
- Each team has an Update button that replaces its content with what is open now, keeping its name and place; creating a team now says what opening it will do.
- A "Turn screen on" or "Turn screen off" link in the phone's header, shown whenever one of its accounts is open and doing what Ctrl+E does, with a spinner while the screen changes.
- Accounts lost with their phone reopen by themselves once it is back, and the panel says they are waiting.
- A failed launch now shows a link to the logs folder under its banner.
- Custom quality now offers a 1600 x 900 resolution, between 720 and 1080.
- When the game stops playing any sound on the phone, DT Hub now says so and suggests restarting the phone.

### Changed

- Log messages now follow the application's language: English, French or Spanish.
- Closing a game window or a tab with its cross now takes the account out of the next startup, like the Close button.
- Launch profiles are now called teams, and an "At startup" list says exactly what opens when DT Hub starts.
- In the plus window, Dofus apps come first, apps already shown are no longer offered again, and a profile other than the phone's own is named with a lock.
- Hover tips and help texts are shorter, with steps one per line, and the brand battery notes now show in the sleep help.
- The offline advice follows the link the phone had and suggests moving it closer to the router if it keeps dropping.
- The "Dofus Touch accounts" heading is gone and the gap under the pairing line is tighter.

### Fixed

- Game displays now match the window's client area when opened, avoiding black margins caused by the window frame.
- Tabbed games now appear directly in their restored frame, without briefly showing a large standalone window.
- Turning the screen on and Ctrl+E now work reliably: fast presses are kept in order, and the phone is woken and kept lit on its lock screen.
- A Samsung screen that is lit now reads as lit, so its line and Ctrl+E work.
- A Wi-Fi phone being played no longer lets its radio doze, which caused in-game lag spikes.
- A phone on USB and Wi-Fi at once is no longer reconnected every 30 seconds.
- Dead wireless links left under a phone's mDNS name are now dropped.
- The Secure Folder warning no longer stays up for a player who already plays outside it.
- Switching a screen off, the plus window and restarts no longer grey the play buttons of the whole phone.
- A phone reclaiming a little memory without lag is no longer called saturated.
- An account closed while it was reconnecting, or left by opening another team, no longer comes back a few seconds later.
- Installing an update can no longer leave a broken DtHub.exe when DT Hub is kept on another drive and the PC shuts down.
- Unchecking automatic updates now also keeps an already downloaded version from being installed on quit.
- Incident reports now also hide the serial number of phones with no game open.

## [0.9.6] - 2026-10-21

### Added

- A new High quality, 1080 at 60 frames per second instead of 30, between
  Medium and the former High: for the account you play, while the others
  stay at Medium.

### Changed

- The former High quality is now called Very high. Its settings do not
  change, and the accounts that used it keep it.

## [0.9.5] - 2026-10-20

### Fixed

- A game window reopened in full screen now runs at the screen's definition,
  no longer at that of the smaller size it had before full screen.

## [0.9.4] - 2026-10-19

### Fixed

- Under the quality's fine settings, the note now says how to get a higher
  definition: enlarge the game window, then reopen it, or use a bigger screen
  if the window already fills it. It no longer calls the
  ceiling useless when that ceiling is what limits an account set to the
  phone's format.

- The bitrate shown in the fine settings is worked out on the open window's
  definition, no longer on a ceiling that window does not reach.

## [0.9.3] - 2026-10-18

### Added

- A Translate button on the guides, the DT Portal and Calcofus, which are
  only in French: the page opens in your browser, translated into the
  application's language.

- When the phone runs a game at a reduced resolution, blurry (Game Booster's
  "performance" mode, for instance), a warning sign on the account's row puts
  the standard mode back in one click. The phone's game mode can also be
  chosen in the account's settings.

- "Pair a new device" and the Help each have a Cable tab and a Wi-Fi tab, in a
  few short steps. By cable, the window waits for the phone and closes once it
  is in. "Nothing shows up?" leads straight to the fixes, for your brand.

### Fixed

- Changing the quality or the sharp image no longer relaunches the games at
  once: they get a few seconds first. If the sound still does not come back,
  the panel says so and tells you to restart the phone.

- In English or Spanish on a French Windows, the Almanax shows its
  offering, bonus and days in the application's language.

- An account's loading indicator, and those of the other accounts of its
  phone, no longer go off and on again while it opens.

- Shortcuts with two modifier keys, such as Ctrl+Shift+Tab, keep them after a
  restart, and Ctrl+Shift+Tab works again once windows have closed.

- Settings held for a moment at startup, by an antivirus for instance, are no
  longer replaced by the default ones.

- A game opened after DTStuff or the Play Store has its sound on the PC, and
  two accounts of one phone reopened together no longer echo.

- Importing settings applies them at once, shortcuts included, without a
  restart.

- A phone whose Secure Folder is locked is no longer shown "game not
  installed".

- Adding an account is no longer refused at once on phones without multiple
  users.

- With two phones, pairing no longer picks the other one, and a phone given
  another's address no longer takes its name.

- The video codec follows each account's own quality.

- The Almanax follows the game's day, Paris time, wherever you are, and two
  quick presses no longer open it twice.

- Closing the tabbed frame no longer shows the game for an instant, and the
  tabs keep the list's order.

- A tool download that freezes fails after a minute instead of spinning
  forever, and an update blocked by an antivirus no longer leaves DT Hub
  without its program.

## [0.9.2] - 2026-10-17

### Fixed

- Accounts reopened in tabs at startup show the panel's fullscreen button
  again.

## [0.9.1] - 2026-10-17

### Added

- When a phone draws the game at a reduced resolution, a banner names the
  account and says the blur comes from a phone setting, not from DT Hub.
- The log notes Wi-Fi lag spikes towards each phone, to tell a network lag
  from a phone one.

### Changed

- Game windows are decoded by the PC's graphics card (scrcpy 5.0.1): about
  four times less processor per window.
- A small game window is drawn at 1080 at the least, and stays sharp.
- The fullscreen button sits beside Quit; stacking, side by side and the grid
  open from the small arrow next to it, from two windows on.
- Plugging the charger in or out shows within a few seconds, in the panel
  and in the windows' title.
- The mouse hovering over a game no longer reaches the phone, and Android's
  own keyboard no longer opens on the game (Android 12 and later).
- When a phone does not show up for pairing, the window points to step 5 of
  the Help before typing its address by hand, without which it would not
  reconnect on its own.

### Fixed

- Closing the window that carried a phone's sound no longer silences the
  other accounts of that phone on the PC.
- Side by side, the grid and stacking leave fullscreen cleanly: Esc, the next
  Ctrl+5 and the windows' places behave again.
- An Android 11 phone no longer adds a memory warning to the log every thirty
  seconds.

## [0.9.0] - 2026-10-17

### Added

- Repeatable quests show their rhythm in the guide lists: daily, weekly,
  repeatable or seasonal.
- In fullscreen, Esc leaves it, and the panel gets a fullscreen button.
- Each shortcut has a cross that leaves it without a key.

### Changed

- Fullscreen comes first among the window shortcuts.
- Achievement headings in the guide lists no longer show a level range: the
  site gives a level for too few quests.
- Quest paths head the zone they lead to, and a dungeon's path sits right
  above it.
- DT Hub uses much less processor while the panel is shown, and almost none
  while it is minimized.
- Each game window takes about 160 MB less of the phone's memory.
- A phone left aside for days no longer slows the panel down.

### Fixed

- An account's line keeps its height when its window opens: the lines
  below no longer jump.
- A dragged account takes its new place in the list the moment it is
  dropped, even several times in a row.
- The game's sound no longer cuts out on a busy Wi-Fi: it keeps a reserve of
  its own, as the image does.

## [0.8.22] - 2026-10-16

### Changed

- The Samsung Secure Folder help also covers a login stuck in Island, and
  Parallel Space for one more account.

### Fixed

- On Android 14 and older, a click in a game whose phone fell asleep wakes the
  phone up, and the next clicks get through again.

## [0.8.21] - 2026-10-16

### Changed

- Shortcuts are grouped in three sections, and accounts 1 to 8 and sizes 1 to
  4 each fold into one line.

## [0.8.20] - 2026-10-16

### Added

- F1 to F8 bring forward the account on that line of the accounts list, in its
  tab when it is in the frame. Its key shows in the window's title and beside
  the account. They can be changed in Shortcuts.

### Fixed

- An unexpected error no longer opens a new window every half second: one
  report, and DT Hub stays usable behind it.
- Playtime now counts the windows closed from DT Hub: a tab's cross, a
  shortcut, Quit.
- A window closed while it was opening no longer stays listed as open, and its
  game no longer keeps running on the phone.
- The same account can no longer open twice when clicked during startup.
- A phone slow to answer no longer closes every game window.
- Closing the tabbed frame no longer flashes the hidden tabs, and a slight slide
  on a tab's cross closes the account instead of moving the tab.
- Arranging the windows no longer hands the keyboard to each minimised one.
- A damaged account icon no longer causes repeated errors.
- Quit always closes DT Hub, and relaunching it while it closes no longer
  makes it crash.
- A setting that fails to save now says so in the banner.
- After a download timeout, the tools window offers "Try again" and "Continue
  without" again.

## [0.8.19] - 2026-10-16

### Added

- Each tab carries a cross that closes its account alone.

### Changed

- Ctrl + E switches the phone's screen off even when "Turn the phone's screen
  off while playing" is unticked: the phone of the game in front, or every
  phone from another DT Hub window.
- "Grid" shows from three game windows on.

### Fixed

- After "Turn off", the line saying the phone's screen is lit no longer
  comes back for a few seconds.

## [0.8.18] - 2026-10-15

### Added

- When you light the phone's screen up while playing, for a call or a message,
  a line under the phone switches it off again, as does Ctrl + E from a game
  window.
- "Grid" lays four game windows out on the four quarters of the screen,
  also with Ctrl + G.
- An option shows the phone's battery, heat, lag and the play time in each
  game window's title.

## [0.8.17] - 2026-10-15

### Changed

- Game windows and tabs show the account's name alone, without "DT Hub" in
  front.

### Fixed

- In a tab, the icon of an account without a colour sits against the left
  edge again.

## [0.8.16] - 2026-10-15

### Added

- "All versions", in What's new, opens every version's notes on GitHub, in
  the application's language.

### Changed

- The per-account box "Fix a shifted game" becomes "Phone's ratio (if the
  game is shifted)", and its tooltip says to leave it unticked in most
  cases.

## [0.8.15] - 2026-10-15

### Fixed

- Bitdefender no longer flags the ads of the map shown inside the DT portal:
  their domains are now unreachable from every DT Hub window.
- The pairing fields show an example of what to type.

## [0.8.14] - 2026-10-15

### Added

- With your Papycha tracker linked, each quest zone shows how many quests
  are done out of its total, and how many are in progress.
- Hovering "To do" or "Available" says what each filter keeps.

### Changed

- With a filter on, the count beside a zone is the number of quests it keeps
  showing.
- The quest zones no longer show level ranges.

## [0.8.13] - 2026-10-15

### Fixed

- The DT portal window no longer sets off Bitdefender: its ads are refused,
  as on the map.
- The character's level lines up with its name in the guides.

### Changed

- "Where do I find my phrase?" links straight to your Papycha tracking page
  and says exactly what to copy.

## [0.8.12] - 2026-10-15

### Fixed

- Full screen (Ctrl+5) in tabbed mode covers the whole screen, without the
  tab bar or black bands.
- The map and DofusRoom open in DT Hub's language rather than Windows'; the
  tools that exist only in French say so.

### Added

- Papycha quest tracking in the guides: link your tracker, a quest turns "in
  progress" as you follow its steps, is marked done in one click, and the
  list shows each quest's status with filters.
- "My quests" opens your Papycha dashboard.
- A "DT portal" key opens lomitall.fr in a DT Hub window.
- A key beside the panel's cross minimizes it; Ctrl+P brings it back.
- A "Slightly far" distance, between far and normal.
- Hovering a quality or a distance shows what it sets: definition, frame
  rate, bitrate, density.

### Changed

- The Discord key moves to the DOFUS Touch tools row.

## [0.8.11] - 2026-10-14

### Fixed

- The game fills the PC screen again, as before 0.8.10, which had given it
  the phone's ratio with bands around it.

### Added

- "Fix a shifted game", in an account's menu: for a device that draws the
  game shifted or cut off on your screen, such as a Galaxy Tab S10 Ultra on
  an ultra-wide screen, the game keeps its phone or tablet screen's ratio.
- The DT Hub panel stretches in height by its bottom edge.

## [0.8.10] - 2026-10-14

### Fixed

- The game is shown at the phone's own screen ratio, whatever the PC
  screen: on an ultra-wide screen it no longer draws itself shifted with
  its panel cut, as on a Galaxy Tab S10 Ultra. The game window takes that
  ratio too.

### Removed

- The automatic relaunch added in 0.8.9: the fault it aimed at was not this
  one. The diagnostic report still says how the phone places each game.

## [0.8.9] - 2026-10-14

### Fixed

- A game the phone leaves at the wrong size in its window, shifted with a
  black band and its panel cut, is relaunched once at full size.

### Changed

- The diagnostic report says how the phone places each open game, to find
  what goes wrong on a device we cannot test.

## [0.8.8] - 2026-10-13

### Fixed

- DofusRoom: the map editor sits right under the title bar, and the list no
  longer scrolls into blank space when an ad stays empty.

### Changed

- The tools menu says what DofusRoom is for: the lines of sight of the
  fight maps.

## [0.8.7] - 2026-10-13

### Added

- DofusRoom joins the DOFUS Touch tools: the lines of sight of the Touch
  fight maps, in a window beside the game.
- A battery alert can be hidden from its help page, on a device that has no
  such setting, and shown again from the help.
- A phone without the game can still show its other apps, with the "+".

### Changed

- The help for a device that stays offline after pairing names the usual
  culprits: Wi-Fi band, public network, firewall, VPN.

## [0.8.6] - 2026-10-13

### Added

- The custom quality offers 90 and 120 frames per second, for phones with a
  fast screen.

## [0.8.5] - 2026-10-12

### Fixed

- Switching tabs in the tabbed frame no longer flashes part of the window
  white.

## [0.8.4] - 2026-10-12

### Changed

- The "Sharper image" option no longer raises the Wi-Fi bitrate, which made
  the game lag with several accounts open.

### Fixed

- Ctrl+5, pressed again, leaves full screen and gives the windows back their
  size and place.
- The settings panel can no longer be maximized by dragging it to the top of
  the screen, and a panel stuck maximized reopens at its normal size.
- The tabbed frame comes out of full screen at the size it had.

## [0.8.3] - 2026-10-12

### Added

- A "Sharper image" box under the quality tiers renders the game at twice the
  window's size, so coloured text such as red on grey is as sharp as white.

## [0.8.2] - 2026-10-11

### Fixed

- On a tablet, the game opens full screen in its window instead of a floating
  window inside it, and the chat is back in view.

## [0.8.1] - 2026-10-11

### Fixed

- The density of the custom quality now reaches the game: it was ignored for
  every account. Its list also shows its value, can be typed into, and applies
  as soon as it is picked.
- A setting changed while the windows reopen is no longer lost.
- The Dofus Touch Map window no longer sends its ad pop-ups to the browser.
- Screen readers name the panel's icon buttons and read the choices of its
  lists as shown.

## [0.8.0] - 2026-10-11

### Added

- A DOFUS Touch tools menu in the Devices tab: Dofus Touch Map and Calcofus
  open in a DT Hub window, DTStuff and OcrApp install and open from the PC,
  DofusBook opens in the browser.
- Each alert line has a Help link, suited to the app concerned and to the
  phone's brand.
- An Honor or Huawei phone that is plugged in but not seen gets the steps for
  its own menus.
- A driver that holds the phone's debugging without handing it to DT Hub is
  named, with the steps to replace it.
- A game kept in a locked Samsung Secure Folder is reported, with how to
  unlock it and keep it open.
- Wireless pairing accepts the address typed by hand when the phone does not
  show up.
- The custom quality lets you set the game screen's density: the interface
  keeps its size when the window is smaller.
- The Almanax lists the week's offerings, each one ready to copy for the
  marketplace search, and the day's offering copies in one click.
- Searching a profession in the Almanax, such as Miner, lists its bonus days
  over the next two months, gathering and crafting.
- The Almanax flags the days that also hold a special repeatable quest or a
  blessing, with where to go.

### Changed

- A hotkey can be a single key, such as Tab; only the keys that type in the
  game's chat get a warning.
- Right click does Back in the game windows, as in scrcpy.
- The "No device found" card and the missing driver message give the actual
  cause and what to do.
- The Dofus Touch Map window loads without the ads that set off antiviruses,
  and offers to open the site in the browser or to donate.
- A Samsung Secure Folder that Samsung keeps closed to the PC is said so, and
  Samsung's advice now points to a work profile made with Island.

### Removed

- The Android profile line under a renamed account.

### Fixed

- The panel stays shown after quitting with accounts in tabs.

## [0.7.11] - 2026-10-10

### Changed

- The Samsung help says what to do when USB debugging is greyed out by
  Auto Blocker.

### Fixed

- Kaspersky deleted DT Hub as a trojan: it now checks for updates without
  the GitHub API, and leaves its shortcuts alone when they are already right.

## [0.7.10] - 2026-10-10

### Changed

- The pairing tip and the removal confirmation say that pairing is for
  wireless only, and how to bring a removed phone back.

### Fixed

- A removed phone comes back as soon as its USB cable is plugged in again.
- The settings chip and the buttons of each account stay in line from one
  row to the next, whatever distance or quality is shown, and beside an
  added app.
- The buttons on the right no longer shift when the device list starts
  scrolling.

## [0.7.9] - 2026-10-04

### Added

- The problem report window can send you to the Discord server, report
  copied, to get help there without a GitHub account.

### Fixed

- In a tab, é, à, ? and the other non-letter keys type again in the game.

## [0.7.8] - 2026-10-04

### Changed

- A lag finding shows after about a minute instead of two, and heat and
  memory findings are refreshed every thirty seconds.

### Fixed

- A phone that drops off Wi-Fi leaves the panel within about a second
  instead of several.
- A phone plugged in during a sweep no longer waits for the next one to
  show.

## [0.7.7] - 2026-10-03

### Added

- The tabbed frame's title shows the shortcut reminder, as free windows do.
- Six new account colours, a light tone for each of the six.

### Changed

- A window wears its account's colour on its border only, toned down, in
  the frame as on free windows; title bars stay as Windows draws them.
- Tabs lose their tinted background, and the active one is underlined in
  its account's colour.
- Account colours are brighter.

### Fixed

- An account taken out of the frame gets its border colour back.

## [0.7.6] - 2026-10-03

### Fixed

- After an Alt+Tab, the keyboard keeps reaching the game: a game window
  could believe Alt was still held and keep every keystroke.

## [0.7.5] - 2026-10-03

### Changed

- The medium quality streams at 30 frames per second: about half a core
  less on the phone, and half the bitrate.

### Fixed

- A phone that slows down because its surface is too hot is now named, on
  phones such as Xiaomi that only say so through that sensor.
- Ctrl+Tab typed in the guides, the panel or the almanax brings the tabbed
  frame back and switches account.

## [0.7.4] - 2026-10-03

### Fixed

- In the tabbed frame, Ctrl+Tab keeps switching accounts after an Alt+Tab
  back to it.

## [0.7.3] - 2026-10-03

### Added

- The panel says when the phone, its Wi-Fi or the PC makes the game lag,
  and what to do about it.

### Changed

- A phone shows a single line of findings: the most serious, with the
  count of the others, all of them on hover.
- Wi-Fi advice lives in the link cell beside the phone's name, which only
  turns amber for something going on now.

### Fixed

- A phone connected both by its name and by its address no longer shows
  its findings twice.

## [0.7.2] - 2026-10-02

### Changed

- A dungeon row starts with its level, ends with its key, and shows its soul
  stone again, with its icon.

### Fixed

- Every dungeon position is written with a comma.

## [0.7.1] - 2026-10-02

### Changed

- Dungeon rows are lighter: the band header names the soul stone its
  dungeons share, and a row only shows a size that differs.
- Framed buttons take a soft accent outline on hover, keyboard focus shows
  a rounded ring, and every button answers the press.

### Fixed

- The level of a level 200 dungeon is no longer cut off.

## [0.7.0] - 2026-10-01

### Changed

- The error report now gives the page's address after where the error is, so
  Papycha can open it directly.

### Fixed

- Papycha's top bar no longer covers the guides and the error report since the
  site's October update.

## [0.6.2] - 2026-09-30

### Fixed

- Closing the tabbed frame no longer forgets its accounts or its place: both
  come back at the next launch.

## [0.6.1] - 2026-09-28

### Fixed

- Removing an added app shows a loader instead of seeming to do nothing.

## [0.6.0] - 2026-09-28

### Added

- Option to turn the phone's screen off while you play: it heats less and the
  battery lasts longer.
- The + button can show any app already on the phone, such as a cloned
  DOFUS Touch, or clone the game onto a new account as before.
- An app added this way is removed with the bin on its row.

### Changed

- Tabs take their account's colour.

## [0.5.2] - 2026-09-27

### Added

- Each phone's line says when its memory is full, the moment actions start to
  lag.

## [0.5.1] - 2026-09-27

### Fixed

- After a Ctrl+Tab, an account could stop moving its character.

## [0.5.0] - 2026-09-27

### Added

- The panel shows what each account is doing, and for how long.
- Each phone shows its battery and Wi-Fi, plus its heat or free space when it
  matters.
- Each account has a colour, on its row, its tab and its window (Windows 11
  for the window).
- A phone that does not answer says where to look, with the steps for its
  brand.
- A button at the foot of the panel opens the DT Hub Discord.

### Changed

- Clearer rows: launch and stop in one place, per-account settings in one chip.

### Fixed

- The chosen language applies everywhere, and a phone is no longer listed
  twice.

## [0.4.0] - 2026-09-14

### Added

- The in-game distance is set per account, like the quality.

### Removed

- The "Log the frame rate" setting.

### Fixed

- Game windows no longer stay black, nor need a second click on the first
  launch.
- A renamed account keeps its name and its place in the list.
- A phone whose address changed reconnects, and pairing a new one works again.
- A failed launch or action is reported and stays readable.

### Changed

- The phone list shows up faster.

## [0.3.0] - 2026-09-12

### Added

- The end of a quest says what it unlocks.

### Changed

- The panel shows each phone's battery and summary, and the week's play time
  per account.
- A quality tier per account, with its own frame rate.
- A simulated mouse, as a last resort for phones that refuse clicks.
- Settings can be saved and restored.

### Fixed

- The app opens four and a half times faster and no longer crashes at startup.
- A dropped link no longer closes the app.
- Closing a window also closes the game on the phone.
- The language setting works, and the Spanish no longer mixes tú and usted.

## [0.2.0] - 2026-09-09

Vingt et une décisions depuis la 0.1.0. Le fil conducteur : rendre visibles les
pannes qui ne disaient rien.

### Ajouté

- **Tester la simulation d'entrée**, dans la fiche « La souris ne fait rien ».
  C'était le symptôme le plus fréquent du terrain et le seul entièrement muet :
  l'image passe, la fenêtre s'ouvre, le clic ne fait rien, et il n'y a aucune
  erreur parce qu'il n'y a aucune faute. ADB accepte d'afficher, pas d'injecter.
  Un bouton pose la question à l'appareil et rend l'un de trois verdicts, dont
  « je n'ai pas su dire » : se tromper de diagnostic coûterait plus cher que de
  n'en donner aucun.

- **Un avertissement quand l'appareil chauffe.** C'est la limite qui mord en
  premier sur une tablette à plusieurs comptes, et elle est silencieuse comme la
  précédente : rien n'échoue, tout ralentit. L'état thermique est lu une fois par
  minute, et seulement sur les appareils qui portent une fenêtre ouverte.

- **Le clavier physique simulé**, en option. Le clavier virtuel de certaines
  marques avale les caractères : la fenêtre répond à la souris et rien ne
  s'écrit. Décoché d'origine, parce qu'un clavier physique est lu selon la
  disposition réglée dans Android : mal réglée, un AZERTY tape en QWERTY.

- **Le bouton « Révoquer les autorisations de débogage USB »** dans la fiche de
  souris, avec le chemin de menu de la marque détectée.

- **Le logo de papycha.fr** sur le bouton des guides et dans la fenêtre de
  guides, avec leur accord.

- **Le bouton Profils dit quand un profil est actif.** Il fallait ouvrir la bulle
  pour savoir lequel servait.

- **Un lien vers la recherche du site**, en bas de la fenêtre des guides, dès
  qu'on cherche quelque chose. Notre catalogue ne connaît que des titres ; le
  site cherche dans le corps de ses articles, donc les objets, les monstres et
  les personnages. « ocre » n'y donne rien et lui en trouve deux cent huit. Le
  lien ouvre sa recherche dans votre navigateur.


### Modifié

- **L'application s'ouvre tout de suite.** Le panneau paraissait après le
  lancement des sessions, soit plusieurs secondes d'écran vide où l'on croyait
  qu'elle n'avait pas démarré.

- **Le débit se calcule au lieu d'être fixé par palier.** L'échelle était à
  l'envers : le palier maximal recevait 0,016 bit par pixel contre 0,090 pour le
  palier bas, et rendait donc une image plus grossière en mouvement, l'inverse de
  ce qu'il promet. Le débit suit maintenant la définition et la cadence
  réellement retenues.

- **Un tampon d'affichage adapté à la liaison.** Mesuré sur une liaison que rien
  ne saturait, la latence allait de 4 à 223 millisecondes. Le tampon échange
  cette irrégularité contre un retard constant, de 0 en USB à 60 au pire.

- **Le bridage selon la bande passante est retiré.** Il coûtait de la netteté
  sans rien gagner : la bande passante n'a jamais été le facteur limitant.

- **Un profil cloné est demandé en priorité**, et l'on prévient quand le
  téléphone n'en accorde pas : un profil professionnel amène trois cent
  cinquante-neuf applications et des icônes à valise, là où un cloné en amène
  vingt-deux.

- **Fermer une fenêtre arrête aussi le jeu sur le téléphone.** Un compte fermé
  gardait deux cent vingt mégaoctets et sa connexion aux serveurs, et les oubliés
  s'accumulaient d'un lancement à l'autre.

- **Le bloc d'état de la connexion ne paraît que s'il a quelque chose à dire.**
  Il annonçait « aucun téléphone connecté » quand rien n'était branché, ce qui
  est normal et n'a pas à s'afficher.

- **Les étapes d'un guide ne sont plus résumées.** Le bandeau et la liste des
  rangs portaient une ligne de prose tronquée alors que la page a le paragraphe
  entier juste au-dessus. Le rang suffit à s'y rendre. Ce qui reste est ce qui
  situe vraiment : le départ d'une quête, composé des métadonnées du site, et
  les titres de section d'une fiche de donjon, de raid, de tanière ou de chemin,
  désormais rendus tels quels. Le résumé leur ajoutait un point final :
  « Les salles » s'affichait « Les salles. »

- **L'Almanax du jour, dans DT Hub.** Une touche à côté de « Guides » ouvre une
  fenêtre qui dit ce qu'il faut apporter aujourd'hui, avec une bande de sept
  jours en tête pour préparer les suivants. L'information est lue sur le portail
  d'Ankama, filtré sur DOFUS Touch : le calendrier de DOFUS n'est pas le même, il
  demandait « 1 Aile de dragodinde » le 10 septembre 2026 quand Touch demandait
  « 1 Dent de Dragodinde ». La page n'est pas affichée telle quelle mais réduite
  à l'offrande, au bonus, à la quête et au Méryde. Rien n'est conservé après la
  session, et si le bloc lu n'est pas celui de DOFUS Touch, la fenêtre le dit au
  lieu d'afficher une offrande.

- **L'ordre des onglets va du concret au réglage** : Appareils, Fenêtres,
  Raccourcis.

### Corrigé

- **Rompre l'association rompt vraiment.** L'appareil restait affiché, revenait
  au balayage suivant et survivait à un redémarrage. Trois causes : le balayage
  le réinscrivait dans le geste même qui le retirait, aucune connexion ADB
  n'était coupée, et rien ne gardait mémoire de la rupture. Le registre retient
  maintenant les appareils écartés, et seule une nouvelle association lève la
  marque.

- **La fenêtre de jeu ne saute plus à l'ouverture.** Elle naissait onze pixels à
  gauche et quarante-cinq au-dessus de sa place, puis on la recalait sous les
  yeux : les coordonnées données à scrcpy visent la zone client, pas le cadre.

- **Un compte dont le jeu a été désinstallé disparaît de la liste.** Le nettoyage
  ne couvrait que la disparition du profil entier.

- **Les étapes des guides ne retiennent plus les phrases qui n'ordonnent rien.**
  Le garde ne regardait qu'un mot en arrière, si bien qu'un présent passait pour
  un impératif.

- **Le départ d'une quête n'est plus compté comme une étape.** Un guide qui ne
  porte qu'une consigne annonçait « Étape 1 / 2 » : la ligne de départ, qui dit
  où la quête se lance, entrait dans le total. Elle reste affichée et porte
  maintenant le mot « Départ » au lieu d'un rang. Sur les 782 guides du site,
  182 n'ont qu'une consigne et 30 n'en ont aucune.

- **« Suivant » ne saute plus une quête.** Dans une liste de quêtes d'un succès,
  l'ordre des prérequis l'emporte désormais sur la colonne du site.

- **La fenêtre d'association se ferme d'elle-même** quand la connexion arrive
  après qu'on a cessé de regarder.

- **Le bouton de lancement se débloque plus tôt**, et les autres se bloquent tout
  de suite : le verrou était pris trop tard et rendu trop tard.

- **Un profil créé mais vide est repris** au lieu d'être refusé.

- **L'application n'affirme plus une absence qu'elle n'a pas vérifiée.** Un profil
  qui refuse de répondre n'est plus compté comme un profil sans le jeu.

## [0.1.0] - 2026-09-03

Première version publiée.

### Ajouté

- Un rapport d'incident qu'on peut envoyer. La fenêtre qui s'affichait sur une
  faute montrait un chemin de dossier et un bouton « OK » : le message de
  l'erreur, qui dit ce qui s'est passé, n'atteignait jamais l'écran. Elle montre
  maintenant la faute, laisse lire le rapport avant de le copier, et ouvre le
  formulaire de signalement du dépôt. Un bouton « Signaler un problème » fait la
  même chose sans attendre une faute, dans l'onglet Fenêtres.

  Le rapport porte la version, le système, les écrans, l'erreur avec sa pile et
  les lignes utiles du journal de la session. **Rien n'est envoyé** : il va dans
  le presse-papiers, et c'est la personne qui décide. C'est la ligne que suit
  déjà le signalement vers papycha.fr.

  Ce qui identifie en est retiré : adresses et ports, noms de débogage sans fil
  qui portent le numéro de série, valeurs collées à « --serial= », noms de
  périphériques d'écran, le nom du compte Windows dans les chemins, et les noms
  que la personne a choisis pour ses comptes et ses profils de lancement. Mesuré
  sur sept fichiers de journal réels, près de trois lignes sur dix en portaient
  une, quand les erreurs en font sept sur cent.

  Le rapport est donc collable en public, sur un salon Discord comme ailleurs.
  Vérifié sur un vrai rapport : ni numéro de série, ni adresse, ni nom de
  compte, ni nom de profil, ni nom d'écran, ni nom d'utilisateur Windows.

  Chaque ligne de journal porte désormais l'identifiant du lancement : quatre
  cent huit démarrages en six jours se mêlaient dans sept fichiers, et un
  rapport aurait emporté les fautes de la veille.

- Une fenêtre de préparation au premier lancement. DT Hub téléchargeait
  dix-neuf mégaoctets d'outils avant d'afficher un seul pixel, avec un délai
  réseau de dix minutes : sur une ligne lente, l'exécutable semblait mort. La
  fenêtre nomme ce qui manque, l'adresse d'où ça vient, et montre le
  téléchargement puis la vérification de l'empreinte. Elle ne paraît que s'il
  manque quelque chose, donc au premier lancement seulement, et se ferme d'elle
  même. Mesuré : elle s'affiche à sept cent cinquante millisecondes.

  Onze de ces dix-neuf mégaoctets ne servaient à rien : le ménage des fenêtres
  restées d'une exécution précédente réclamait scrcpy pour les reconnaître,
  alors qu'un scrcpy jamais installé n'a jamais pu en laisser.

### Modifié

- Le démarrage efface ce que les versions précédentes ont laissé dans les
  fichiers temporaires. Windows y dépose les bibliothèques graphiques dont un
  programme d'un seul fichier a besoin, dans un dossier neuf à chaque version :
  cent soixante et un dossiers, un giga-octet et trois cents mégaoctets sur le
  poste de développement. Le fichier lu à ce sujet dans le README disait le
  contraire, il dit maintenant ce qui est.

- Le message affiché quand le démarrage échoue dit enfin de quoi. Un dossier de
  données impossible à créer ne laisse ni journal ni fenêtre de signalement, et
  la boîte du système n'affichait que « Le démarrage a échoué ». Elle porte
  maintenant la cause, qui nomme le chemin en défaut.

- Les options de publication tiennent dans un seul fichier au lieu d'être
  recopiées dans trois, et la chaîne de livraison vérifie que le binaire est
  bien autonome : elle ne lisait que quatre chaînes de métadonnées Windows, qu'un
  exécutable de cent cinquante kilooctets réclamant le .NET installé porte à
  l'identique.

- Le panneau de réglages s'ouvre moins haut : 520 unités au lieu de 580. C'est
  la hauteur exacte de l'onglet Raccourcis, le plus long des trois à ne pas
  défiler, et les deux autres défilaient déjà. La fenêtre reste redimensionnable
  et retient la taille qu'on lui donne.

- Les écrans dessinés dans les aides ressemblent enfin à ce qu'ils montrent. Ils
  portent une barre d'état, une flèche de retour et un grand titre comme les
  réglages d'Android depuis leur douzième version, et leurs lignes ont chacune
  son icône et son chevron dans une carte arrondie. C'étaient auparavant des
  barres grises sous un mince bandeau de titre, qui n'évoquaient aucun téléphone
  en particulier.

  Chaque ligne porte une pastille de couleur, comme Android range ses réglages,
  et une ligne sur trois annonce son état sous son nom. Un écran porte un
  interrupteur, un seul : un écran par lequel on ne fait que passer n'en porte
  pas quatre.

  La longueur des barres est inégale, sans quoi cinq intitulés de même taille
  trahissaient le dessin, mais rien ne bouge d'une ouverture à l'autre : le même
  écran se rend toujours pareil, teintes et interrupteur compris. Cinq lignes par
  écran au lieu de quatre.

  Ce qui n'est pas dit reste muet : ni les autres intitulés du menu, ni l'heure,
  ni le niveau de batterie ne sont inventés. Les pastilles ne disent pas la
  couleur d'un réglage en particulier, que la fiche de marque ne donne pas, mais
  qu'il y en a une.

- Fermer le cadre à onglets ferme les comptes qu'il logeait. Ils en ressortaient
  libres, et l'on se retrouvait avec autant de fenêtres de jeu éparses qu'on
  croyait venir de fermer : le geste ne faisait pas ce qu'il annonce. Chaque
  compte se comporte comme si l'on avait fermé sa fenêtre, sa place est retenue
  et il ne rouvrira pas de lui-même au prochain démarrage. Il reste logé en
  onglets, et y retournera le jour où on le rouvre.

  Les fenêtres quittent le cadre avant de se fermer, et masquées : une fenêtre
  logée est fille du cadre, et Windows détruirait ses enfants avec lui sans
  laisser à scrcpy le temps de s'arrêter proprement.

- Une quête seule peut désormais se glisser entre deux quêtes d'un succès, et
  la série reprend après elle sous un intertitre marqué « suite ». Au Château
  d'Amakna, « Étre plus royaliste que le roi » réclame neuf quêtes seules au
  milieu de sa propre suite : traité comme un bloc insécable, il les rejetait
  toutes avant ou toutes après, et la liste montrait des quêtes avant ce
  qu'elles exigent.

  Deux succès, eux, ne s'entrelacent jamais. Les laisser faire lèverait les
  onze fautes restantes, mais l'île de Frigost, où huit succès se réclament
  mutuellement, devenait un va-et-vient de quinze intertitres entre les mêmes
  séries.

  Mesuré : les prérequis placés après la quête qui les réclame passent de onze
  à sept, et quatre succès sur cent soixante et un sont coupés.

- La barre du bas se lit en deux temps. « Guides » est seul à gauche, dans son
  propre cadre : il ne range rien, contrairement aux deux autres, et les mettre
  tous les trois dans le même cadre les donnait pour trois gestes de même
  nature. Empiler et côte à côte gardent leur cadre commun et perdent leur
  texte : leur dessin dit ce qu'elles font, et le pied de fenêtre respire.

- Empiler et côte à côte ne paraissent plus qu'avec de quoi ranger : deux
  fenêtres au moins, et que ces placements peuvent bouger. Une seule fenêtre
  ouverte, ou deux logées dans le cadre à onglets, et les presser ne faisait
  rien. Elles se retirent maintenant plutôt que de ne rien faire, et
  reparaissent dès qu'une deuxième fenêtre libre s'ouvre.

### Corrigé

- La liste d'une zone montrait des quêtes avant ce qu'elles exigent. Dans
  « Un Piou, c'est tout ! », « L'île Céleste » paraissait avant « Le voyage vers
  Incarnam », qu'elle réclame : la carte des rangs, calculée à l'indexation, se
  contredisait elle-même sur treize quêtes. Les quêtes d'un succès se rangent
  maintenant par leurs prérequis d'abord, la carte ne servant qu'à départager
  celles qu'aucun prérequis ne sépare.

  Une quête qui réclame son propre succès le réclame en entier : elle passe donc
  après tout le reste de son bloc. « En route pour Plantala » est seule dans ce
  cas.

- Une quête seule qui découle d'un succès était rangée après **tous** les
  succès, et non derrière le sien. « La découverte d'un vaste monde », dont le
  seul prérequis est le succès « Devenir une légende », se retrouvait trente
  rangs plus bas à Astrub, entre des quêtes qui n'ont rien à voir. Elle prend
  désormais le rang du succès dont elle découle, et le suit immédiatement ; une
  suite de quêtes seules le suit tout entière, dans l'ordre où on l'enchaîne.

  Mesuré sur les vingt-cinq listes : les prérequis placés après la quête qui les
  réclame passent de treize à onze. Les onze qui restent viennent de boucles,
  deux blocs se réclamant l'un l'autre, qu'un succès insécable ne peut pas
  départager.

- La quête suivante manquait à la fin d'une série. « La légende du Chevalier de
  l'Automne » clôt le succès « Un nouveau départ » et le site propose en pied
  d'article « Dans les pas du Chevalier de l'Automne », première quête du succès
  suivant ; le bouton, lui, disparaissait.

  Deux causes. Le site écrit ses prérequis de trois formes, et l'application
  n'en lisait qu'une : soixante-treize libellés sur cinq cent quatre-vingt-quatre
  nommaient un jalon ou un succès entier plutôt qu'une quête, et l'arête ne
  reliait rien. Et le bloc de progression que le site publie en pied d'article,
  celui qui donne la quête précédente et la suivante, était analysé puis jeté.

  Le site fait foi désormais : quand il nomme une voisine, et une seule, c'est
  elle. Mesuré sur les sept cent quatre-vingt-deux guides : huit succès de moins
  s'achèvent sur un cul-de-sac, quatre suivantes et deux précédentes
  apparaissent, quarante-huit suivantes et quatre-vingt-dix-neuf précédentes
  suivent maintenant l'ordre du site plutôt que le nôtre. Des quatre-vingt-un
  succès qui restent sans suite, soixante-dix-sept sont muets sur le site lui-même.

- Le bloc de progression du site était masqué dans la fenêtre des pages liées,
  qui n'a pas de pied de fenêtre pour le remplacer : l'information y était perdue
  sans contrepartie. Il n'est plus masqué que dans la fenêtre des guides.

### Ajouté

- L'application se montre en anglais, en français ou en espagnol. Elle suit la
  langue d'affichage de Windows sans qu'on ait rien à régler, et retombe sur
  l'anglais quand cette langue n'est pas traduite. Un choix dans l'onglet
  Fenêtres permet de la contredire ; il prend effet au démarrage suivant, les
  fenêtres lisant leurs textes une fois pour toutes à leur construction.

  Toutes les fenêtres sont traduites, infobulles comprises, ainsi que les
  messages d'erreur, les noms de touches et les phrases bâties à l'exécution.

  Ce qui reste français y reste à dessein : les guides viennent de papycha.fr
  et sont du contenu, non de l'habillage ; les noms de rubriques et de quêtes
  servent de clés d'appariement avec le site ; les chemins de menus Android
  sont ceux du téléphone, et l'aide le dit déjà en toutes lettres.

### Corrigé

- L'ordre des onglets rangé à la souris ne survivait pas au démarrage suivant
  quand un profil s'ouvrait tout seul : le profil rejouait l'ordre qu'il avait
  retenu. L'ordre des comptes est un réglage général, celui de la liste comme
  celui des onglets ; un profil le retient pour être lisible, il ne l'impose
  plus. Il tient donc pour la session, pour les profils et d'un lancement à
  l'autre.

  Les onglets sont par ailleurs remis dans cet ordre à chaque arrivée, et non
  laissés dans celui des arrivées : les afficheurs ne se préparent pas à la
  même vitesse.

- Suivre un lien du guide vers un chemin, un donjon, un raid ou une tanière
  perdait le fil : la flèche de retour ne paraissait pas, et rouvrir le panneau
  montrait la branche de ce qu'on venait d'ouvrir au lieu de la fiche d'où l'on
  venait. L'historique n'était empilé que dans la branche des quêtes, et il ne
  savait retenir que des quêtes.

  La règle est maintenant la même pour toutes les natures : un lien s'ouvre à
  part quand le catalogue ne le connaît pas, sur place quand il le connaît, et
  dès qu'il s'ouvre sur place la flèche paraît et le panneau garde la fiche
  d'origine. Choisir dans la liste efface la piste : on a désigné où aller.

- Le repli des boutons « précédente » et « suivante », quand la page n'est pas
  au catalogue, laissait l'état sur la page d'avant : le panneau rouvrait sur
  l'ancienne rubrique et le signalement nommait l'ancienne quête.

- Une adresse du catalogue ornée d'une ancre, « …/quete-x/#etape-3 », partait en
  fenêtre annexe alors qu'elle devait s'ouvrir sur place.

- Le formulaire de signalement se soulignait dès qu'on cliquait dans un champ.
  Le thème du site porte `label:focus { text-decoration: underline }`, et ses
  champs sont écrits `<label><span>intitulé</span><input></label>` : la
  décoration se propageait donc à l'intitulé et à la valeur. Elle est coupée là
  où elle naît, sur le libellé, une décoration ne s'annulant pas depuis ses
  descendants.

- Le bloc « Remonter une erreur » ne se repliait plus. Son résumé était masqué,
  en croyant qu'il faisait doublon avec le titre de la fenêtre ; c'était le seul
  moyen d'ouvrir et de refermer le bloc. Il est de retour, ramené à gauche.

- Les trois bulles de l'application demandaient deux clics pour rouvrir après
  s'être refermées d'elles-mêmes : la liste des étapes, celle des profils et
  celle des réglages fins. Leur ouverture ne suivait la bascule que dans un
  sens, si bien qu'une bulle refermée au clic ailleurs laissait la bascule
  cochée.

- La liste rouvrait sur la mauvaise rubrique. Une quête sur cinq appartient à
  plusieurs rubriques, et le catalogue n'en retient qu'une, la moins peuplée :
  rouvrir la liste depuis une quête de Frigost basculait sur « Quêtes
  principales ». Relevé sur le catalogue, 215 quêtes sur 782 sont dans ce cas,
  dont 93 qu'une rubrique transverse emporte et 80 dans l'autre sens. La liste
  garde désormais la rubrique d'où l'on vient quand la quête y figure, et
  l'étiquette de série des liens précédente et suivante suit la même règle.

- L'encart « Type : Principale » tenait lieu de première étape dans la fenêtre
  des guides. Il n'était pas compté comme étape, mais l'étape de départ est
  ancrée en haut de l'article, et cet encart était le seul morceau du bandeau
  d'intro que la fenêtre ne masquait pas : c'est donc lui qu'on voyait. Le
  bandeau y passe maintenant en entier, ses quatre blocs étant repris par le
  nôtre.

- Trois familles de paragraphes étaient comptées comme étapes sans en être.
  Relevé sur les 782 guides du site, quarante et une étapes sur 3 293 :

  - **L'annonce du départ écrite en prose**, « La quête se lance en [2,-16] en
    parlant à Kerubim Crépin », que le bandeau donne déjà en première étape.
    Trente cas. Elle est gardée quand elle porte en plus sa propre consigne.
  - **Le récit au présent**, « vous vous faites agresser par x2 Bandit ». Le
    garde qui distingue « vous partez » de « partez » ne valait pas pour les
    six verbes irréguliers. Sept cas.
  - **Les encarts « Important : »**, de même nature que « Attention : » et
    « Prérequis : » que la règle écartait déjà. Quatre cas.

  Chacune des quarante et une a été relue. Aucun guide ne perd sa dernière
  étape, et aucune étape n'apparaît là où il n'y en avait pas.

- Le bouton « Ajouter un compte » créait un compte inutilisable. Il faisait un
  utilisateur Android complet, et un utilisateur complet ne peut pas porter de
  fenêtre pendant qu'un autre compte est au premier plan : mesuré sur un Xiaomi
  23078PND5G sous Android 16, `cmd user is-user-visible` rend faux, et
  `am start` répond pourtant `Status: ok` avant de pendre soixante-dix secondes
  sans rien afficher. Le bouton crée désormais un profil rattaché au compte
  principal, dont la fenêtre s'ouvre en quatre secondes, vérifié jusqu'à
  l'écran de connexion du jeu.

- Un refus du téléphone était annoncé comme « l'application n'est plus
  installée », ce qui envoyait réinstaller un jeu bien présent. C'est ce que
  rendent le Dossier sécurisé de Samsung et les profils tenus par une politique
  d'entreprise. Un échec non reconnu reste maintenant sans interprétation, et un
  refus de permission est nommé pour ce qu'il est.

- Un profil en pause n'était pas vu. C'est l'interrupteur du profil
  professionnel, et la fonction principale de Shelter et d'Island : le lancement
  échouait sans que rien n'explique pourquoi. Le drapeau est désormais lu, le
  profil écarté avant le lancement, et le message dit de le rallumer sur le
  téléphone. Aucune commande ADB ne permet de le faire à sa place.

- Le démarrage d'un profil ignorait son propre résultat et lançait quand même.
  L'échec se manifestait plus loin, sous une forme que personne ne rattachait au
  profil.

### Ajouté

- Un bouton **Signaler une erreur**, dans le pied de la fenêtre des guides. Il
  ouvre le formulaire de signalement du site sur la page qu'on lit, dans une
  fenêtre à part, avec le champ « Où se trouve l'erreur ? » déjà rempli : la
  zone et la quête, c'est-à-dire ce que le site nomme lui-même.

  Rien n'est envoyé et rien d'autre n'est écrit : la description reste vide,
  c'est ce que le lecteur a vu, et c'est lui qui appuie. Le repère peut être
  effacé, et il n'écrase jamais une saisie en cours.

  La fenêtre ne montre que le formulaire : le reste de l'article y est masqué,
  le fond photographique du site remplacé par le nôtre, et les champs ramenés à
  la largeur disponible. La zone de texte ne s'étire plus à la poignée, sa
  hauteur suit celle de la fenêtre, et le formulaire défile.

  Le bouton d'envoi du site est rendu visible : sa feuille de style lui donne
  « background: currentColor » avec « color: Canvas », si bien que son fond
  prend la couleur de son propre texte et qu'il disparaît.

  Seuls les articles portent ce formulaire, quêtes, donjons et chemins compris ;
  les rubriques n'en ont pas et le site n'en a pas de général. Depuis une
  rubrique, le bouton mène donc à la page de contact du site, qui renvoie vers
  le serveur Discord de l'équipe.

- **Choisir une étape dans une liste**, en dépliant son rang dans le bandeau des
  guides. Les deux flèches n'avancent que d'une étape à la fois : revenir à la
  troisième d'un guide qui en compte treize demandait neuf clics, et rien ne
  disait ce qu'on trouverait en chemin. Chaque entrée porte son numéro et ce
  qu'il y a à y faire, celle où l'on est se distingue, et la page s'y replace.

- Un mode onglets : une icône sur la ligne du compte le loge dans un cadre
  unique, comme un onglet de navigateur, et un second clic lui rend sa fenêtre
  libre. Autant de comptes qu'on veut, un seul visible à la fois, et passer de
  l'un à l'autre est immédiat : les fenêtres sont cachées, non fermées.

  Les onglets se glissent pour changer leur ordre, qui est aussi celui de la
  liste des comptes : un seul ordre partout. Un trait bleu montre où l'onglet se
  posera, à gauche ou à droite de celui qu'on survole, et lâcher après le dernier
  range en fin de liste. L'onglet part à l'instant où on lâche, sans attendre le
  trajet par les réglages.

  Le cadre s'attrape par n'importe quel bord, comme une fenêtre de jeu libre :
  tirer un côté commande la hauteur, tirer le haut ou le bas commande la
  largeur, et le bord opposé ne bouge pas.

  Le cadre prend la forme de l'image du jeu et la garde à chaque
  redimensionnement, si bien qu'aucune bande noire ne subsiste sur les côtés :
  scrcpy verrouille le rapport de ce qu'il rend, et une zone d'accueil d'une
  autre forme lui laissait forcément du noir. S'il n'y a plus de place en
  hauteur, c'est la largeur qui cède.

  La fenêtre n'est ni recréée ni rouverte, seulement logée : basculer ne coûte
  ni les secondes d'une ouverture ni un nouvel afficheur virtuel sur le
  téléphone. Un compte logé échappe aux placements automatiques, qui
  lutteraient contre le cadre. Le cadre se referme quand son dernier onglet le
  quitte, et un onglet part avec la session qu'il montre : le laisser faisait
  croire que le compte était encore logé, et le rouvrir le sortait du cadre.

- Des profils de lancement : un ensemble de comptes **avec leurs positions et
  leurs réglages**, qu'on retient sous un nom et qu'on rouvre d'un geste.
  « Solo donjon » ouvre un compte en grand et en qualité haute, « Duo pêche »
  deux fenêtres côte à côte en qualité moyenne. Un profil emporte la position et
  la taille de chaque fenêtre, la qualité et sa personnalisation, la distance
  dans le jeu, l'ancrage et la taille en pourcentage, le son du jeu renvoyé sur
  le PC, le presse-papiers partagé, quels comptes sont en onglets et où était le
  cadre qui les logeait.

  Un profil peut être désigné pour le démarrage ; sans désignation, l'application
  rouvre ce qui était ouvert, comme avant. L'ouvrir ferme les fenêtres qui n'en
  font pas partie et ouvre celles qui manquent, après confirmation.

  Ils vivent derrière un bouton « Profils », sur la ligne du bouton
  d'association : dépliés dans la page, ils prenaient quarante-sept pixels à la
  liste des comptes, qui en manque dans une fenêtre courte. La bulle les montre
  tous, une ligne chacun, avec à droite de quoi l'ouvrir, le désigner pour le
  démarrage et le supprimer, cette dernière après confirmation. Désigner une
  ligne ne fait plus rien par soi-même : ouvrir est un geste à part, faute de
  quoi un simple clic d'exploration fermait des fenêtres de jeu en cours.

  « Créer un profil » annonce ce qu'il va retenir avant de demander un nom, avec
  les valeurs du moment plutôt qu'une liste figée : le nombre de comptes
  ouverts, la qualité, la distance dans le jeu et lesquels sont en onglets.

  Un compte retiré du téléphone depuis l'enregistrement est simplement ignoré :
  le profil garde sa raison d'être et les autres comptes s'ouvrent. Un profil
  enregistré avant que les profils ne portent les positions ouvre encore ses
  comptes, là où ils étaient.

- Un quatrième palier de qualité, « Personnalisé ». Ses réglages fins,
  définition maximale, cadence, finesse d'image et codec vidéo, s'ouvrent dans
  une bulle par le rouage qui paraît à côté de lui : dépliés dans la carte, ils
  lui faisaient gagner deux cents pixels de haut et repoussaient tout le reste
  du panneau. La hauteur ne bouge donc plus selon le palier choisi.

  La finesse se règle en bits par pixel, et non en mégabits comme le proposent
  les interfaces qui ne pilotent qu'un seul miroir. Ici la définition de
  l'afficheur suit la taille de la fenêtre : un débit absolu servirait
  grassement une petite fenêtre et affamerait une grande, ce que le reste du
  code avait précisément appris à ne plus faire. La définition, elle, est
  annoncée pour ce qu'elle est, un plafond.

- Le palier « Maximale » s'appelle désormais « Haute », et son rouage de
  réglages fins se tient sur la ligne du titre plutôt que sous les paliers, où
  il retombait seul à la ligne.

- Le nom du jeu paraît là où il lève une ambiguïté, et pas ailleurs : dans
  l'en-tête, sur les fenêtres « de jeu », et au-dessus de la liste des comptes.
  Il ne paraît pas dans la section « Sur le téléphone » : le son capté est celui
  de l'appareil entier et non celui du jeu, l'écran est celui du téléphone, les
  animations sont celles d'Android. L'y nommer aurait été faux.

- Une troisième ligne dit la définition réellement demandée, et prévient quand
  le plafond choisi n'y change rien : « vos fenêtres tournent en 2560 × 1440,
  au-delà ce réglage ne change rien ». Le palier retenu est le premier au-dessus
  de la fenêtre, donc monter le plafond plus haut que les fenêtres ne demande
  rien de plus, alors que l'interface laissait croire l'inverse.

- Sous ces quatre réglages, deux lignes qui disent ce qu'ils valent :
  « 0,090 bit par pixel et par image, confortable » puis « au plus 11,2 Mb/s
  par fenêtre, 22,4 Mb/s à 2 comptes ». La première est la mesure que l'encodeur
  reçoit vraiment, et celle dont l'absence avait laissé passer un débit à
  l'envers dans les paliers automatiques ; le codec y entre, H.265 rendant
  davantage à débit égal. La seconde compte les fenêtres ouvertes sur le
  téléphone, parce qu'elles partagent une seule liaison et un seul encodeur.

- Deux codecs au choix, H.264 et H.265. AV1 et VP8 ne sont pas proposés : relevé
  par `scrcpy --list-encoders`, un téléphone ordinaire n'a pour eux qu'un
  encodeur logiciel, qui coûterait bien plus qu'il ne rend.

- Le son du téléphone se renvoie sur le PC. C'est celui de l'appareil entier,
  Android ne sachant pas l'isoler par application : une seule fenêtre par
  téléphone le porte, sinon le même flux reviendrait en plusieurs exemplaires.

- Chaque compte porte l'icône du jeu, celle qui est sur le téléphone. Elle est
  tirée d'une seule entrée de l'archive de l'application, cinquante et un
  kilooctets pour une archive de quatorze mégaoctets qui ne bouge pas, puis
  gardée dans le cache. Une application dont l'icône n'est pas extractible
  n'affiche rien, et la liste reste ce qu'elle était.
- Un bouton ajoute un compte sur le téléphone, à droite de son nom. Il crée un
  profil Android, y installe le jeu et le démarre : le compte apparaît dans la
  liste, prêt à ouvrir, sans redémarrer l'application. C'est le mécanisme des
  comptes multiples d'Android, celui que la surcouche du téléphone emploie
  elle-même : rien n'est recopié, l'application reste celle de l'éditeur,
  signée par lui. Le profil naît vide, et le jeu y redemandera ses ressources
  et la connexion, ce que la confirmation annonce.
- L'aide « Plusieurs comptes sur un même appareil ? » disparaît : le bouton fait
  ce qu'elle expliquait. Ses fiches de marque servent encore, mais seulement
  quand le téléphone refuse la création, pour dire où aller à la main.
- Un compte dont le profil a été supprimé sur le téléphone quitte la liste tout
  seul. Il y restait indéfiniment, sans qu'aucun bouton puisse l'en retirer.
- La branche « Donjons » s'ouvre : les 83 donjons du site, rangés par palier de
  cinquante niveaux, avec leur niveau entre parenthèses et, à droite, la clef
  exigée, la taille de la pierre d'âme et la position. Le nom de la clef vient
  au survol.
- Une page de donjon se parcourt par ses sections - Monstres, Liste des salles,
  Boss, Mécanique du donjon, Les succès, Fin du donjon - et non par un résumé de
  paragraphe : ce n'est pas une suite de consignes mais un dossier.
- La recherche rend un quatrième groupe, « Donjons ».
- Deux sections de plus à la racine : « Raids » et « Tanières », avec leur
  niveau entre parenthèses et le classement par niveau. Le site ne le met dans
  ses métadonnées que pour une des dix : les neuf autres l'écrivent en clair
  dans leur première ligne, où il est désormais lu.
- Les chemins entrent dans la fenêtre, rangés dans la branche qu'ils servent :
  six sous « Donjons », quinze sous « Zone de Quêtes », chacun dans une
  sous-branche « Chemins ». Un chemin va aux donjons s'il écrit le mot
  « donjon » ou s'il partage au moins deux mots distinctifs avec un donjon du
  catalogue ; un seul mot commun ne suffit pas, faute de quoi le zaap de la
  canopée passerait pour le chemin de la Canopée du Kimbo.
- Un chemin se parcourt par ses étapes, « Jusqu'à la première grotte » à « Fin
  du chemin » : la règle qui distingue le dossier de la consigne ne regarde plus
  le bloc des donjons mais la présence de titres de sections.
- Les quêtes qu'aucun succès ne réclame ne sont plus rejetées en fin de liste.
  Elles se rangent à leur place dans la progression, suivant leurs prérequis :
  « Une arrivée mouvementée » ouvre désormais Albuera devant « Médiation
  expéditive », « En route pour Feudala » se glisse entre « Sous le bois de sa
  colère » et « Sous des nuages de cendre ». L'intertitre « Hors succès »
  disparaît.
- Les quêtes d'un succès se décalent et se relient par un filet vertical. C'est
  ce qui dit maintenant l'appartenance : l'intertitre et ses quêtes étaient au
  même retrait, et une quête au ras de la marge se reconnaît sans rien avoir à
  apprendre.
- Une quête que rien ne lie, ni prérequis reconnu ni quête qui la réclame, reste
  en fin de liste au lieu de se glisser au hasard entre deux succès. Au Château
  d'Amakna, « On recherche Ali Grothor » se retrouvait ainsi entre « Le vallon du
  château » et « Étre plus royaliste que le roi », sans rapport avec ni l'un ni
  l'autre. Cent deux quêtes seules sur trois cent une sont dans ce cas.
- La sentinelle des guides interroge les cinq catégories qu'on lit, et non plus
  le site entier. Sa date de dernière modification bougeait dès qu'un seul de ses
  mille douze articles était touché, même un dont on ne lit rien : une virgule
  ailleurs coûtait cinquante secondes de relecture. Cinq demandes de quarante
  octets, deux cents en tout, et les catégories bougent chacune à leur rythme :
  les raids n'ont pas changé depuis le 28 août, les tanières depuis le 18.
- Le moteur de rendu s'endort quand les guides se masquent, et se réveille quand
  ils reviennent. Mesuré : quarante-quatre mégaoctets rendus sur quatre cent
  soixante-trois. Les six processus restent, seule leur mémoire de travail se
  relâche.
- L'arrêt de l'application laisse tourner sa boucle de messages pendant qu'il
  range. WPF coupe le répartiteur dès que la méthode d'arrêt rend la main, et un
  « await » la lui rend : tout ce qui suivait, dont la pose de la mise à jour,
  se serait perdu dès qu'une fenêtre de jeu aurait été ouverte. Mesuré à la
  sonde, la suite s'exécute aujourd'hui, mais seulement parce que fermer zéro
  fenêtre se termine d'un trait. L'attente est bornée à huit secondes.
- Le guide rouvre à l'étape où on l'avait laissé, et plus à la première. Elle
  n'est reprise que si la page en compte encore autant : le site peut l'avoir
  raccourcie depuis.
- Une chaîne de contrôle compile et éprouve à chaque poussée, avertissements
  traités en erreurs. La seule chaîne existante ne se déclenchait que sur une
  étiquette de version : entre deux livraisons, un test rouge ne se voyait que
  sur la machine de celui qui avait écrit le code.
- La carte d'un donjon ne recouvre plus l'en-tête de la page. Elle remonte de
  quatre-vingt-quatorze pixels pour se glisser à côté, et recouvrait le niveau et
  la pierre d'âme dès que la fenêtre passait huit cent quatre-vingts pixels de
  contenu. Ce n'est pas notre mise en page : le site n'atteint jamais cette
  branche, sa colonne de guide faisant six cent cinquante pixels, un volet
  latéral prenant le reste. Nous écartons ce volet, donc nous y tombons.
- L'exécutable porte enfin son nom. Ses propriétés annonçaient « DT Touch »,
  resté d'un renommage, quand la fenêtre dit « DT Hub », et sa description était
  le nom du fichier. C'est ce que Windows montre et ce que SmartScreen cite. La
  chaîne de livraison refuse désormais un binaire dont le nom, la description ou
  l'éditeur manquent, et sait le signer dès qu'un certificat est configuré.
- L'application n'écrit plus rien à côté de son exécutable. Le moteur de rendu y
  posait son cache, faute qu'on lui dise où aller : vingt-quatre mégaoctets après
  une seule session, trois cent quatre-vingt-dix-neuf après quelques semaines. Il
  écrit maintenant sous `%LOCALAPPDATA%\DtHub\webview`, avec un cache borné à
  cent mégaoctets et balayé s'il déborde.
- La publication ne rend plus qu'un fichier. Trois fichiers de symboles et trois
  de documentation d'un paquet tiers traînaient à côté ; les symboles sont
  désormais embarqués, ce qui garde les numéros de ligne dans les journaux.
- L'application pose un raccourci dans le menu Démarrer, sur l'exécutable là où
  il se trouve. Elle ne se copie ni ne se déplace ; déplacer le fichier corrige
  le raccourci au démarrage suivant. Rien n'est fait depuis un arbre de sources.
- Le composant WebView2 absent se dit en clair, avec le lien pour l'installer, au
  lieu d'une fenêtre vide et d'une ligne de journal. C'est la seule dépendance
  externe de l'application.
- Les guides suivent le site au lieu de suivre un calendrier. L'application lui
  demande s'il a bougé, ce qui coûte quatre-vingt-dix-sept octets, et ne le relit
  que s'il a bougé. Une quête parue le matin était vue jusqu'à sept jours plus
  tard ; elle l'est le jour même, et pour dix-huit mégaoctets de moins quand rien
  ne change.
- Une relecture dit ce qu'elle a rapporté, « 3 quêtes de plus », sans qu'on
  l'ait demandée : personne ne demande une relecture, la sentinelle décide, et
  l'on veut savoir ce qu'elle a trouvé. Elle se tait quand le catalogue n'a rien
  gagné ni perdu, ce qui est le cas courant, le site remaniant souvent ses pages
  sans en ajouter.
- Une sonde de développement vérifie que le site se lit encore comme
  l'application le suppose : titres des donjons, sommaires des raids et des
  tanières, absence de sommaire sur les guides de quête, et une quinzaine de
  comptes comparés à un relevé de référence. Elle rend 1 en cas d'écart. Les
  deux défauts trouvés à l'œil aujourd'hui, tanières et raids sans étapes,
  auraient été dits par elle.
- Redémarrer le poste retient désormais la place des fenêtres. Elle n'était
  enregistrée qu'au « Quitter » : une fin de session Windows la perdait, et les
  fenêtres revenaient à leur place de l'avant-dernière fois. L'écriture est
  attendue avant l'arrêt, bornée à trois secondes des cinq que Windows accorde.
- L'application se met à jour depuis les livraisons du dépôt. Elle demande la
  dernière au démarrage, la télécharge en fond si la case « Se mettre à jour
  toute seule » est cochée, vérifie son empreinte, et pose le nouvel exécutable
  quand on quitte : jamais en pleine session. La note de version paraît au
  démarrage suivant, celui qui exécute enfin la nouvelle version, et un bandeau
  la rend consultable avant.
- Elle refuse de se mettre à jour depuis un arbre de sources : le lanceur de
  développement republie à chaque démarrage et écraserait la mise à jour dans la
  seconde, en faisant croire à une régression.
- Une chaîne de livraison publie l'exécutable, son empreinte et la note de
  version quand une étiquette « v… » est poussée. La marche à suivre est dans
  docs/LIVRAISON.md.
- Les guides tiennent l'application en vie à eux seuls. Fermer la dernière
  fenêtre de jeu, ou masquer les réglages, emportait le guide qu'on était en
  train de lire. Ils comptent désormais comme le panneau : tant qu'ils sont à
  l'écran, l'application continue ; les masquer alors qu'il ne reste rien
  d'autre l'arrête, comme masquer le panneau.
- Le panneau des prérequis s'ouvre à gauche du cadenas et non plus dessous, où il
  recouvrait les lignes suivantes et se calait sur un décalage fixe que la
  largeur du texte démentait. Un second clic sur le cadenas le referme.
- Ces quêtes s'enchaînent aussi entre elles au lieu de se ranger par titre. Les
  quatre-vingts quêtes d'alignement bontarien, qui se lisaient « bontarien 1,
  10, 11, 12, 2 », se lisent dans l'ordre.
- La chaîne de quêtes et la liste rangent enfin un succès de la même façon. La
  chaîne triait à l'endroit un rang de jeu inconnu, donc en tête, là où la liste
  le met en queue : une quête de rang inconnu passait pour la première de son
  succès et se donnait pour la suite de la série précédente.
- La fenêtre s'appelle « Guides » et non plus « Quêtes » : elle ouvre aussi des
  donjons, des raids, des tanières et des chemins. Le raccourci et l'infobulle
  du bouton disent de même.
- Le rond d'attente était dessiné à seize unités quel que soit sa taille : à
  vingt-deux pixels, l'arc bleu restait seize et se retrouvait décalé en haut à
  gauche d'un anneau plus grand que lui. Il est maintenant dessiné à taille fixe
  et mis à l'échelle. L'anneau et l'arc n'avaient d'ailleurs pas le même rayon,
  huit contre sept, ce qui les décalait d'un pixel entier même à seize.
- Le pied de succès disparaît quand il n'a rien à dire. Un donjon, un raid, une
  tanière et un chemin n'appartiennent à aucune suite : ils n'ont ni quête
  avant, ni quête après, ni rang dans un succès, et le pied ne montrait pour eux
  qu'un filet et une bande vide au-dessus de la source.
- Les tanières et les raids se parcourent enfin par leurs sections. Une page se
  lit par ses titres de second rang, mais les deux raids n'ont d'autre titre que
  « Sommaire » et sept tanières sur huit descendent les leurs au quatrième
  rang : on lit alors le sommaire que la page se donne. La tanière du Piou passe
  de une étape à sept, le Domaine du Dark Vlad de une à quatre. Rien ne change
  pour les donjons, les chemins et les quêtes, aucun des sept cent
  quatre-vingt-deux guides ne portant de sommaire.
- Trois des quarante liens de ces sommaires visent une ancre qui n'existe pas,
  « #salles » pour « salle ». Le texte du lien la retrouve, comparé aux
  identifiants de la page sans accents ni article.
- Le niveau d'un donjon se dit « niv. 100 » et non plus « 100 » : le nombre entre
  parenthèses se confondait avec ceux qui comptent les quêtes d'une zone.
- Le rond d'attente se pose en haut de la page et non plus en son milieu, où il
  tombait à cinq cents pixels sous le bandeau, dans une étendue vide qui se
  lisait comme une panne. La ligne d'étape, qui n'affichait alors que deux
  flèches éteintes, dit maintenant « Chargement de la page… ».
- Les chemins prennent une route en perspective ; l'épingle du lieu tenait la
  place, et un chemin n'est pas un lieu.
- Les quatre entrées de la racine ont chacune leur dessin : un parchemin, une
  tour crénelée, un crâne, une empreinte. La clef qui tenait la place des
  donjons a été rendue à son seul emploi, la colonne de droite, où elle dit
  qu'un donjon en exige une ; une recherche la montrait jusque-là deux fois sur
  la même ligne. Les trois lieux de combat gardent une teinte commune : la
  couleur dit le genre, la forme dit lequel des trois.
- Le champ de recherche dit ce qu'il accepte tant qu'on n'y a rien écrit : une
  zone, un succès, une quête ou un donjon. La croix qui le vide est passée
  dedans, où l'on voit ce qu'elle vide.
- Un donjon se suit comme une quête : un lien qui y mène reste dans la fenêtre,
  la liste rouvre sur sa branche, et il est retrouvé au lancement suivant.
- Une ancre de la page, comme « Aller directement à la mécanique du donjon »,
  ne passe plus pour une navigation étrangère et n'ouvre plus de seconde
  fenêtre.
- L'indicateur d'attente ne peut plus rester en l'air : il retombe si la vue
  échoue, et de toute façon au bout de vingt secondes, le journal disant alors
  qu'on a attendu pour rien. Le chemin de chargement est tracé de bout en
  bout.

- Les zones de quêtes suivent l'ordre de progression du jeu, sous leur nom court,
  avec un bloc « Quêtes supplémentaires » pour ce qui n'en relève pas.
- La recherche trouve aussi les zones et les succès, et les rend séparés ; les
  quêtes d'un succès trouvé sont listées sous lui.
- Un lien cliqué dans un guide ouvre une fenêtre à part, redimensionnable et
  toujours au-dessus, nettoyée du décor du site comme la fenêtre de quêtes.
- Le bandeau d'étape affiche un raccourci d'une phrase au lieu du paragraphe.
- Une carte devant les zones, une étoile devant les succès : la nature d'une
  ligne se voit sans la lire.
- Une croix vide la recherche, une autre ferme le panneau.
- Les fenêtres de l'application retrouvent leur place au lancement, y compris
  sur un second écran d'une autre densité.
- Le suivi de quêtes rouvre comme on l'a laissé, sur la dernière quête lue.
- Une icône annonce les prérequis d'une quête, et le survol les donne un par
  ligne, sous un titre et à la puce. Un clic épingle le panneau, et ceux qui
  sont des quêtes s'ouvrent d'un clic.
- Les quêtes se suivent au-delà de leur succès, par leurs prérequis : cent
  soixante-huit gagnent une suivante et cent quatre-vingt-dix-sept une
  précédente. Le bouton nomme la série d'arrivée quand on en change.
- Un indicateur d'attente prend la place du guide le temps qu'une page arrive.
- Une flèche revient sur la quête d'où l'on vient, quel que soit le chemin pris
  pour y arriver.
  Il manquait sur les liens de quête cliqués dans le guide : la navigation
  refusée puis relancée signalait sa fin après le départ de la vraie, et
  l'ancien guide restait à l'écran sans que rien ne l'annonce.
- Chaque nature de ligne porte son icône et sa couleur : un parchemin pour les
  quêtes, une clef pour les donjons, une épingle pour un lieu, un marque-page
  pour une famille de quêtes, une étoile pour un succès, un cadenas pour des
  prérequis. Les deux entrées de la racine sont dessinées pleines, les autres au
  filet.

### Modifié

- **Les touches de l'application se ressemblent enfin.** Ce qui se presse porte
  un angle de cinq pixels, ce qui porte du contenu en garde deux : la
  distinction se voit sans qu'on ait à la nommer, là où deux pixels sur une
  touche de trente de haut lisaient comme un rectangle inachevé. La face prend
  un dégradé à peine perceptible, plus clair en haut, et s'éclaircit sous le
  doigt au lieu de s'effacer : une baisse d'opacité rapprochait la touche du
  fond, ce qui est le contraire de ce qu'un survol doit dire.

- **La barre du bas est un groupe de touches nommées.** Trois icônes flottantes
  y surmontaient chacune son raccourci en chasse fixe : « Ctrl + » paraissait
  trois fois dans un pied de fenêtre qui ne demande qu'à se faire oublier, et il
  fallait survoler pour savoir laquelle faisait quoi. Un seul cadre, deux
  filets, et « Empiler », « Côte à côte », « Guides » écrits à côté de leur
  dessin. Les raccourcis se lisent dans l'onglet qui leur est consacré, et
  l'infobulle dit ce que chaque touche fait.

  Les trois dessins sont redevenus des tracés, comme partout ailleurs dans
  l'application : ils étaient bâtis en rectangles imbriqués, et celui du
  côte-à-côte se remplissait de son propre trait à cette taille.

- Le plus du bouton d'association perd sa pastille et redevient un tracé, du
  même trait que le signet de la touche voisine : la pastille lui donnait un
  poids que l'autre n'avait pas.

- Le rang de l'étape ne déplie plus rien quand le guide n'en a qu'une : la
  pastille y ouvrait une liste d'un seul élément.

- Le signalement porte le succès entre parenthèses : « Île d'Otomaï › Les
  chasses de Crocodaille Dandi (Service de dépannage) ».

- Le signalement porte la zone et la quête, et non plus le rang de l'étape. Ce
  rang est une numérotation qui n'existe que dans cette fenêtre : le site ne
  numérote pas ses paragraphes, et le repère ne désignait donc rien pour qui
  reçoit le signalement. Le champ dit maintenant « Astrub › La découverte d'un
  destin ».

- La fenêtre de signalement épouse le formulaire : sa hauteur s'ajuste à ce
  qu'il mesure, sa largeur ne s'étire plus et le bouton d'agrandissement
  disparaît. Elle s'appelle « Remonter une erreur sur Papycha ».

- Le bouton de signalement ne paraît plus que sur un guide. Le site ne met de
  formulaire qu'en pied d'article, et n'en a pas de général : ailleurs, le
  bouton menait à la page de contact, ce qui n'était pas ce qu'il promettait.

- L'icône des quêtes rejoint la teinte neutre des trois autres lignes de
  l'accueil des guides, où elle était la seule en couleur.

- La croix qui fermait la fenêtre d'un compte devient un carré, en paire avec le
  triangle de lecture. Dans une liste, une croix veut dire « supprimer cette
  ligne » pour à peu près tout le monde ; rien n'est supprimé ici, ni le compte,
  ni son profil Android, ni le jeu sur le téléphone. L'infobulle le dit
  maintenant, et ne renvoie plus à une case à cocher retirée depuis.

- Le bouton d'association et celui des profils forment une paire. Ils partagent
  la même ligne et n'avaient rien en commun : l'un cadré, l'autre flottant sans
  bord, avec un plus en simple caractère qui passait pour de la ponctuation et un
  chevron de fonte à chasse fixe qui pendait sous le texte. Même dessin
  désormais, une marque d'accent à gauche, et le bleu sourd sous le doigt à la
  place d'une baisse d'opacité qui ne disait rien.

- Les aides montrent le chemin de menu comme la suite d'écrans qu'il décrit :
  chaque écran porte son nom en titre et, sur l'une de ses lignes, le libellé
  exact de ce qu'on y touche. C'était une ligne de texte à chevrons. Rien n'a
  été rédigé pour cela, les fiches de marque écrivant déjà leurs chemins sous
  cette forme.

- Le premier lancement ouvre le panneau sur l'onglet Appareils, avec la fenêtre
  d'association par-dessus quand aucun téléphone n'est connu. La fenêtre de mise
  en route disparaît : elle refaisait ce que le panneau fait déjà, et la
  refermer arrêtait l'application. L'état du téléphone en toutes lettres, qui
  n'existait que là, est repris dans le panneau.

- Le retour est un bouton fixe sous le fil d'Ariane, avec sa flèche et son mot :
  il défilait avec la liste et disparaissait dès qu'on descendait.
- Le panneau de recherche prend toute la hauteur : le bandeau d'étape et le pied
  de succès s'effacent tant qu'il est ouvert.
- La barre de recherche prend toute la largeur ; un indicateur discret remplace
  le compte de quêtes pendant l'indexation.
- Une plage de niveaux n'est affichée que lorsqu'elle repose sur assez de
  quêtes : le site ne renseigne le niveau que sur 117 des 782.
- Les encarts du site et les apartés entre parenthèses ne comptent plus pour des
  étapes.
- Le départ d'une quête est une étape à part entière, la première. Il était
  plaqué sur le premier paragraphe du guide, qui n'a le plus souvent rien à
  voir : sur seize guides relevés, treize ouvrent sur un préambule.
- Le départ s'affiche enfin : le premier paragraphe passait la marque de lecture
  avant qu'on ait rien fait défiler, et l'étape 1 n'existait qu'en théorie.
- Une étape choisie au bouton n'est plus reprise par le défilement qu'on vient
  de demander, ni perdue sur un guide trop court pour défiler.
- Le résumé d'étape ne finit plus au milieu d'un mot : le nom capturé débordait
  sur la suite de la phrase seize fois sur dix-huit, coupé net au quarantième
  caractère. Il reconnaît en plus « reparlez », « en parlant », « vos adieux à »
  et « présentez-vous à », relevés sur le site.
- Le personnage de départ vient des métadonnées et n'était pas relu : deux
  quêtes sur six cent quatre-vingt-treize y logent une phrase, d'où « Parlez à
  bateau pour vous rendre au village d'Albuera ».
- Un paragraphe en gras ne suffit plus à faire une étape : il lui faut des
  coordonnées ou un ordre donné au lecteur. Mesuré sur cinquante-cinq guides,
  cinq cent trente-deux paragraphes en gras ne donnaient que trois cent
  cinquante-sept consignes ; le reste décrivait des sorts de boss, commentait un
  choix de dialogue ou titrait une liste, et se retrouvait résumé faute de mieux
  par sa première phrase.
- La suite d'une série se cherche dans tout le succès et non dans sa seule
  dernière quête : sept succès y gagnent une continuation, dont « Médiation
  expéditive », qui se prolonge depuis sa cinquième quête sur six.
- Rouvrir la liste montre la rubrique de la quête affichée, celle-ci
  surlignée. Elle rouvrait sur la racine ou sur une recherche.
- Une recherche sans résultat dit « Aucun résultat ».
- Le survol des prérequis dit « Prérequis » et non « À faire avant » : sur cinq
  cent soixante-sept prérequis distincts, on trouve des objets à apporter, un
  alignement, un nombre de joueurs, un niveau et des créneaux horaires.
- Dans une recherche, les titres « Zones », « Succès » et « Quêtes » dominent
  les succès qu'ils coiffent, au lieu de leur ressembler.
- « Ouvrir dans le navigateur » ouvre ce que la fenêtre montre : l'accueil du
  site à la racine du menu, la page des zones quand on les parcourt, celle d'une
  rubrique quand on y est entré, la quête sinon. Elle menait toujours à la quête, y compris quand la liste
  couvrait l'écran.
- Un blanc sépare « Quêtes principales » des lieux, qu'elle ouvrait sans en
  être un.
- Le crédit « Guides de papycha.fr » porte la couleur d'accent.
- La recherche ne retient plus une quête pour un mot qui n'existe que dans le
  nom de sa zone : « frigost » en rendait cent soixante-dix-sept, dont cent
  soixante-treize par ce seul chemin, et « bworks » onze sans qu'aucune ne porte
  le mot. C'est au groupe des zones que revient cette recherche-là.
- Les prérequis remplacent le niveau à droite d'une quête : le site les donne
  pour six cent treize quêtes contre cent dix-sept pour le niveau.
- Un lien vers une quête du catalogue est suivi dans la fenêtre plutôt que dans
  une seconde, comme le bouton « précédente » qui mène au même endroit.
- Le bloc « Quêtes précédentes » du site disparaît des guides : le pied de la
  fenêtre y mène déjà. Le bandeau d'intro entier part avec lui quand il ne lui
  reste rien à dire, ce qui est le cas hors des quêtes répétables.

### Corrigé

- L'échelle de qualité allait à l'envers. Le débit était fixé par palier alors
  que la définition et la cadence, elles, changeaient : mesuré en bits par pixel
  et par image, ce qu'un encodeur reçoit vraiment, « maximale » en accordait
  cinq fois et demie moins que « basse » et rendait donc une image plus
  grossière en mouvement. Le débit suit maintenant la définition et la cadence
  réellement retenues. Sur le même écran et la même fenêtre, « maximale » passe
  de 0,029 à 0,089 bit par pixel, soit trois fois plus de bits par image.
- La cadence maximale descend de 120 à 60 images par seconde. Mesuré sur le jeu,
  il en rend trente-huit : les cent vingt ne servaient qu'à diviser par deux les
  bits accordés à chaque image qui existe vraiment.
- Le journal dit désormais, à chaque ouverture, la définition, la densité, la
  cadence et le débit retenus. Ils dépendent de la fenêtre, de l'écran et du
  palier, et ne se lisaient nulle part.
- Les succès retrouvent le rang que le site leur donne. Le site n'écrit pas le
  même nom aux deux endroits où il nomme un succès : l'intertitre dit « Brûler
  le pissenlit à la racine », « Fri Carré », « Etre plus royaliste que le roi »,
  la quête dit « par la racine », « Fri carré », « Étre » ; ailleurs c'est une
  coquille franche, « Globlitération » contre « Goblitération ». Le rang se
  prenait sur l'intitulé, si bien que trente des quatre-vingt-seize entrées de
  la liste des rangs ne désignaient aucun succès, et que quarante-neuf succès
  sur cent quinze n'en avaient pas. Il se prend maintenant sur les quêtes que
  l'intertitre coiffe : quatre-vingt-dix-sept rangs, aucun nom en trop, dix-huit
  succès sans rang. Rangés par ordre alphabétique en fin de zone, faute de tout
  signal : douze, contre trente-huit.
- Une page pouvait faire tomber l'application en trois lignes. Le pont est posé
  sur tout document que la fenêtre des guides charge, et la fenêtre lisait ce
  qu'il lui postait sans précaution : un message qui n'a pas le champ « kind »,
  ou qui n'est pas du texte, levait dans un gestionnaire d'événement, où
  personne ne rattrape. Mesuré sur neuf formes qu'une page peut poster, neuf
  levaient. La lecture est descendue dans le noyau, où elle se vérifie, et rend
  désormais un message ou rien.
- Nos fenêtres ne chargent plus que le site. Elles n'ont pas de barre
  d'adresse et portent notre cadre : tout lien qui sort du site part maintenant
  au navigateur, où l'on voit où l'on va. La fenêtre des pages liées prenait
  jusqu'ici n'importe quelle adresse, « file:// » compris, et ne retenait ni la
  navigation ni les ouvertures en fenêtre neuve.
- Suivre la quête précédente ou suivante éteignait la navigation : le pied se
  vidait après un seul saut et il fallait repasser par la liste.
- Rouvrir le panneau sélectionne la quête ouverte, sans reconstruire la liste.
- La reconnaissance des fenêtres de l'application interrogeait la fenêtre de
  quêtes depuis le guet du premier plan, qui ne vit pas sur le fil de
  l'interface : chaque changement de fenêtre levait une exception et les
  raccourcis restaient dans leur état précédent.
- Les sept rubriques venues d'une page du site n'étaient cherchables par aucun
  chemin, et taper « quête » ramenait le catalogue entier.
- Le bouton de retour en haut du site et sa bande verte réapparaissaient au
  premier défilement : ils étaient masqués par style en ligne, que le fondu du
  greffon écrasait.
- Le haut d'une page dépassait dès que la fenêtre passait cinq cent quarante
  pixels de large, seuil sous lequel le site annule lui-même une marge de
  cinquante pixels.
- Le relevé des succès retirait des intitulés de prérequis un préfixe que le
  site n'emploie plus : douze liens de l'ordre de jeu se perdaient en silence.
- La lecture du fichier de succès livré était sensible à la casse et n'y voyait
  aucune entrée, sans le dire.

- Suivi de quêtes adossé à papycha.fr : fenêtre toujours au-dessus ouverte par
  `Ctrl+Q`, recherche par rubrique et par succès sur un catalogue de 782 quêtes,
  sélecteur d'étape et navigation dans la chaîne du succès.
- Contrôle de la version d'Android avant le lancement : un appareil sous
  Android 10 ou plus ancien est écarté aussitôt, en disant sa version, au lieu
  d'échouer au bout de trente secondes sur un message deviné.
- Fiches d'aide pour vivo et iQOO, et pour Amazon Fire, avec l'avertissement que
  Fire OS n'a pas le Play Store.
- Manifeste applicatif déclarant la conscience de la mise à l'échelle écran par
  écran et le socle Windows 10 1809.

### Modifié

- Le repli de définition descend les paliers au lieu de s'arrêter à 1080, ce qui
  couvre enfin les encodeurs plafonnés à 1280x720, et conserve le rapport
  d'image de l'écran au lieu d'imposer du 16:9.
- Les refus de scrcpy sont rangés en catégories : seuls ceux qu'une définition
  plus modeste peut réparer sont retentés. Un téléphone débranché ne coûte plus
  une seconde attente.
- La détection du jeu retient les copies installées sous un nom de paquet
  dérivé, que la comparaison stricte rendait invisibles.
- Le repli de la liste des profils Android est signalé dans le bandeau au lieu
  de passer pour un appareil qui n'a qu'un profil.
- Les chemins de menu de l'aide valent aussi pour une tablette, et les trois
  fenêtres d'aide disent qu'ils supposent un appareil réglé en français.
- Le repli d'Android sans surcouche nomme les constructeurs qu'il couvre :
  ASUS, TCL, ZTE, HMD, Fairphone, Transsion.

### Corrigé

- La densité d'affichage était bornée à 800 au calcul puis rabotée à 640 juste
  avant scrcpy : tout ce qui se trouvait entre les deux disparaissait en
  silence, et le zoom le plus proche saturait avant la hauteur annoncée.
- Un codec vidéo inconnu de scrcpy est écarté au lieu de lui être transmis.
- Depuis la recherche de quêtes, la flèche du bas s'arrêtait sur un intertitre
  de rubrique et Entrée ne faisait rien.

- Squelette de la solution .NET 10 : `DtHub.Core`, `DtHub.Infrastructure`,
  `DtHub.App` (WPF) et `DtHub.Tests` (xUnit).
- Identité produit centralisée pour permettre un renommage simple.
- Icône applicative générée par script reproductible.
