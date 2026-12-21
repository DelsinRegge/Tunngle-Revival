![Discontinued, crossed out — Tunngle Revival](docs/images/status.svg)

# Tunngle Revival

Remember picking a game, double-clicking a room and seeing who was around? This independent Windows app brings back the Tunngle room browser and chat. Explore **1,972 games** offline, meet in public rooms, or use a group code to chat with friends.

**[Download for Windows x64](https://github.com/DelsinRegge/Tunngle-Revival/releases/latest/download/Tunngle-Revival-Public-Windows-x64.zip)** · [Release notes and checksum](https://github.com/DelsinRegge/Tunngle-Revival/releases/latest) · [Directory status](https://revival-central-lan.merereed32.chatgpt.site/)

This edition is for finding people and talking about games. It does **not** provide multiplayer connectivity, virtual LAN, a game launcher, hosting, file sharing or game downloads.

![The Games tab with search, genre, platform and mode filters](docs/images/Games.png)

## Find your room

1. Extract the ZIP and open **TunngleRevival.exe**. The app is unsigned and includes its Windows runtime. It requires no network driver, administrator access or port forwarding.
2. Browse **Games** offline. Search for a title, filter by genre or platform, or select ☆ to bookmark it.
3. Choose a nickname in **Settings**. Select **Go online**, then double-click a room or select **Join** on a game card.
4. Type a message and press Enter. Click a name for direct chat. Right-click to mute someone or add a friend.

![An isolated Terraria chat with two test players](docs/images/Chat.png)

For a smaller group, choose **Groups → Create private group**. Reopen **Groups**, copy the code and give it to friends privately. Anyone with the code can enter. Friends paste it into **Join private group**. Joining a group changes which people and messages you see.

## Starting and closing the app

![The startup screen with the built-in catalog loading](docs/images/Startup.png)

Closing the window keeps chat running in the Windows notification area. Click the tray icon or open the app again to return. Select **Go offline** to disconnect, or right-click the icon and choose **Exit Tunngle Revival** to quit. You can disable closing to the tray in **Settings**.

## What other players can see

| Who | What they can see |
| --- | --- |
| Members of your group | Your nickname, room, temporary player identifiers, and messages sent to them or their room. Topics and events are visible across the group. |
| Revival Central and its hosting provider | The service receives your connection address and processes chat in readable form. Chat goes over HTTPS and has no end-to-end encryption. |
| This PC | Preferences, group code, bookmarks, friends and muted names are stored under `%LOCALAPPDATA%\TunngleRevivalChat`. The client keeps chat history in memory. |

The client starts offline by default. Online, it sends requests to one Central service. The directory omits player IP addresses and the app opens no listener for players. Messages are plain text. Links and attachments never open automatically. Keep addresses, passwords and personal details out of messages. Nicknames can be reused.

Messages expire from the live directory after 60 seconds. They may remain on another person's screen or in a copy they made. The service has 64 concurrent session slots across all groups.

<details>
<summary>See the classic room browser</summary>

![Room directory with the Shooter category selected](docs/images/Rooms.png)
</details>

## Project

[Build and run the tests](BUILDING.md) · [Windows source](src/) · [Chat service](central/) · [Game catalog](src/Games.tsv) · [Third-party notices](THIRD-PARTY.md)

**~~Discontinued~~** refers to the original Tunngle service. This is an independent community project. Old accounts and passwords are neither needed nor supported.
