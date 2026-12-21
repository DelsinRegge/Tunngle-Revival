# Build and test

The Windows project uses WPF and a Windows Forms tray icon. The client reads the bundled game list and connects to the fixed HTTPS origin in `src/Client.cs`. No development credentials are required.

## Windows client

Use Windows x64 and the .NET 10 SDK. Run from the repository root in PowerShell.

~~~powershell
dotnet publish src/Revival.csproj -c Release -r win-x64 -o dist
~~~

The result is a self-contained executable. Keep the Notices directory and THIRD-PARTY.md with the executable when packaging it. The release is unsigned.

## Desktop checks

Test switches require a separate build. Use an empty output folder. The first check opens an offline test window, searches the catalog and exercises the tray. The second uses two test nicknames and a new random private group on the live service. It sends sample messages and signs out. Neither check needs an administrator prompt.

~~~powershell
dotnet build src/Revival.csproj -c Release -p:RunChecks=true -o checks/app
New-Item -ItemType Directory -Force checks/shell, checks/chat
Start-Process -Wait -FilePath .\checks\app\TunngleRevival.exe -ArgumentList '--shell-check','checks/shell'
Get-Content checks/shell/shell.txt
Start-Process -Wait -FilePath .\checks\app\TunngleRevival.exe -ArgumentList '--chat-check','checks/chat'
Get-Content checks/chat/chat.txt
~~~

## Directory

The hosted worker uses a D1-compatible database binding named **DB**. The schema in [0004_chat.sql](central/drizzle/0004_chat.sql) stands alone. The directory stores a hashed session token, temporary player and group information, and short-lived text messages. Expired messages are excluded from reads and removed by later cleanup requests.

Run the isolated tests with Node.js 26. They use in-memory SQLite, synthetic users and no external requests.

~~~powershell
Set-Location central
node scripts/check.mjs
~~~

The server exposes a status page, a public aggregate count, and three HTTPS actions for opening, syncing and closing a session. Sync accepts room changes, nickname changes, polling and text. Old connection routes are retired. Only a temporary session identifier is used to address a direct message.

The first five tab-separated catalog fields are title, listing date, genre, platforms and game modes. The client combines game names with the classic room names and sorts them in ordinal order to assign 1-based room numbers. A change to the set of names requires a coordinated protocol and room-limit update.
