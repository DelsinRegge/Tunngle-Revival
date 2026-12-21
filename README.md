![Discontinued, crossed out — Tunngle Revival](docs/images/status.svg)

# Tunngle Revival

**~~Discontinued~~ · Community edition for Windows x64**

> **Original description from version 1.5**
>
> Tunngle's original service closed in 2018. Tunngle Revival brings back the game room experience with a new client and an independent directory. Meet friends in a room, chat, and use a game's LAN multiplayer mode across the internet.

**Public release 1.6** includes game discovery, online rooms and chat. The three screenshots below show the original 1.5 interface. Direct play, virtual LAN, hosting, sharing and game launching are absent from the public download.

**[Download for Windows x64](https://github.com/DelsinRegge/Tunngle-Revival/releases/latest/download/Tunngle-Revival-Public-Windows-x64.zip)** · [Release notes and checksum](https://github.com/DelsinRegge/Tunngle-Revival/releases/latest) · [Directory status](https://revival-central-lan.merereed32.chatgpt.site/) · [Build from source](BUILDING.md)

![Game directory with search, game cards, filters and Join buttons in version 1.5](docs/images/game-directory.png)

## Inside the client

| Room chat and player list | A private group in Factorio |
| --- | --- |
| ![Two test players chatting in the Counter-Strike 1.6 room](docs/images/counter-strike.png) | ![Two test players in a Factorio group using the earlier Direct play feature](docs/images/factorio.png) |

## Meet friends in a room

1. Extract the ZIP and open **TunngleRevival.exe**. The app is unsigned and includes its Windows runtime. It requires no network driver, administrator access or port forwarding.
2. Browse **1,972 games** offline in **Games**. Search for a title, filter by genre or platform, or select ☆ to bookmark it.
3. Choose a nickname in **Settings**. Select **Go online**, then double-click a room or select **Join** on a game card.
4. Type a message and press Enter. Click a name for direct chat. Right-click to mute someone or add a friend.

For a smaller group, choose **Groups → Create private group**. Reopen **Groups**, copy the code and give it to friends privately. Anyone with the code can enter. Friends paste it into **Join private group**. Joining a group changes which people and messages you see.

## Starting and closing the app

Closing the window keeps chat running in the Windows notification area. Click the tray icon or open the app again to return. Select **Go offline** to disconnect, or right-click the icon and choose **Exit Tunngle Revival** to quit. You can disable closing to the tray in **Settings**.

## What other players can see

| Who | What they can see |
| --- | --- |
| Members of your group | Your nickname, room, temporary player identifiers, and messages sent to them or their room. Topics and events are visible across the group. |
| Revival Central and its hosting provider | The service receives your connection address and processes chat in readable form. Chat goes over HTTPS and has no end-to-end encryption. |
| This PC | Preferences, group code, bookmarks, friends and muted names are stored under `%LOCALAPPDATA%\TunngleRevivalChat`. The client keeps chat history in memory. |

The client starts offline by default. Online, it sends requests to one Central service. The directory omits player IP addresses and the app opens no listener for players. Messages are plain text. Links and attachments never open automatically. Keep addresses, passwords and personal details out of messages. Nicknames can be reused.

Messages expire from the live directory after 60 seconds. They may remain on another person's screen or in a copy they made. The service has 64 concurrent session slots across all groups.

## Project

[Build and run the tests](BUILDING.md) · [Windows source](src/) · [Chat service](central/) · [Game catalog](src/Games.tsv) · [Third-party notices](THIRD-PARTY.md)

This is an independent community project. Original accounts do not carry over. Never enter an old Tunngle password. Tunngle branding, third-party artwork, game names, audio and fonts belong to their respective owners.
