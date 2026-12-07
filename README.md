# FolderLink

[Download for Windows](https://github.com/z2pandey21-web/FolderLink-Online/releases/latest) · [About the project](ABOUT.md)

A portable Windows app that shares a chosen folder through a local IP link or
a temporary public HTTPS link. Scan its QR code on a phone to browse files,
download them, or stream media supported by your browser.

## Features

- Native folder picker, selectable LAN address, and configurable port.
- Local sharing over Wi-Fi or Ethernet.
- **Go online** creates a public Cloudflare HTTPS link for devices on other networks.
- Separate local and online links with matching QR codes.
- Subfolder browsing, current-folder filtering, and individual file downloads.
- Image previews, audio/video players, and byte-range requests for seeking.
- Read-only access and a randomly generated share path for each sharing session.
- **Go offline** ends public access while keeping LAN sharing available.
- **Stop sharing** or closing the app stops both kinds of access.
- The helper is terminated automatically if FolderLink exits or crashes.

## Requirements

Windows 10 or Windows 11 on x64, with .NET Framework 4.6 or later. No Python,
Node.js, account, or installation is needed to run the packaged app.
Internet access is required for online sharing.

## Use the app

1. Download **FolderLink-Online-Windows.zip** from [Releases](https://github.com/z2pandey21-web/FolderLink-Online/releases/latest).
2. Extract the entire archive. Keep `tools` beside `FolderLink-Online.exe`.
3. Open `FolderLink-Online.exe` and choose a folder. Sharing starts locally.
   You can also cancel the picker, paste a folder path, and click **Start sharing**.
4. For local access, scan **Local link / QR** or copy the local IP link. Devices
   must be on the same LAN. Allow private-network firewall access if Windows asks.
5. For Internet access, click **Go online** and wait for **Online link / QR**.
   Send the complete HTTPS link, including its `/s/.../` path, to your visitor.
6. Use **Go offline** to end public access, or **Stop sharing** to end all access.

Switching the displayed QR code does not stop the tunnel. Keep the PC awake,
connected, and running the app. A newly created public hostname may need about
a minute before it resolves. A new online session gets a different hostname.

## Build from source

Clone this repository and open PowerShell in its root directory:

```powershell
.\Restore-Dependencies.ps1
.\source\Build.ps1
.\FolderLink-Online.exe
```

The restore script downloads pinned official QRCoder and cloudflared releases,
verifies SHA256 hashes, and installs their files locally. Generated dependencies
and executables are excluded from Git. The build uses the .NET Framework C#
compiler included with Windows; a separate .NET SDK is not required.

For local sharing only, restore with `-SkipTunnel`. The app will still build,
but **Go online** will report that its helper is missing.

Create a distributable ZIP:

```powershell
.\Package.ps1
```

The archive is written under `dist`. Both the application and its official
tunnel helper are included. Keep the third-party license notices in the archive.

## Test

Node.js 20 or later is needed only for the automated server tests:

```powershell
node .\tests\server.test.cjs
```

Tests use generated fixtures on localhost. They do not publish your files or
start an Internet tunnel. The Windows CI workflow restores dependencies,
builds the app, runs these tests, and packages a build artifact.

See [validation](docs/VALIDATION.txt) for the checks performed on the original
build, including public endpoint and tunnel-lifecycle checks, and their limits.

## Access and privacy

Anyone who can reach the server and has the **full share link** can read and
download files in the chosen folder. There is no password, user account, or
per-person permission system. Treat the complete link as an access secret.
Only share folders intended for the recipients of that link.

The app is read-only: there are no upload, rename, edit, or delete routes.
Hidden/system files and filesystem links are excluded. Traversal outside the
selected folder and Windows alternate data streams are rejected. QR codes are
generated locally. LAN links use HTTP on your local network; online traffic
passes through Cloudflare using HTTPS. FolderLink does not add application
telemetry or permanently upload your folder to a storage service.

Read the [security policy](SECURITY.md) for the threat model and reporting guidance.

## Limits and troubleshooting

| Situation | What to check |
| --- | --- |
| Port is busy | Close another FolderLink instance or choose a different port. |
| Phone cannot open a LAN link | Use the same Wi-Fi/LAN, correct adapter, and private-network firewall permission. Guest Wi-Fi may isolate devices. |
| Online connection fails | Check Internet access and whether the network blocks Cloudflare Tunnel. Retry **Go online**. |
| New online link does not open yet | Wait approximately a minute for DNS, then retry the complete link. |
| Helper is missing or fails integrity verification | Restore dependencies again or extract the complete original ZIP. |
| Video does not play | Download it and use a compatible media player. FolderLink does not transcode codecs. |
| Slow downloads or buffering | Check the host PC's upload speed, receiver connection, and tunnel availability. |

Cloudflare Quick Tunnels are temporary and have no uptime guarantee. They are
intended for testing and development, and may return errors when their limits
are reached. FolderLink allows up to 32 active server connections. This is an
occasional sharing utility, not a permanent or high-volume hosting service.
Folders are browsed; whole-folder ZIP downloads and resume-state management
are not included. The executable is unsigned. The current interface is English.

## How it works

```mermaid
flowchart LR
    LAN[Device on the LAN] -->|HTTP + private share path| Server[FolderLink read-only server]
    Remote[Device on any network] -->|HTTPS + private share path| CF[Cloudflare Quick Tunnel]
    CF -->|Outbound tunnel connection| Helper[cloudflared helper]
    Helper -->|Loopback HTTP| Server
    Server --> Folder[Chosen folder]
```

The desktop interface controls a bounded TCP-based HTTP server. Media is copied
in fixed-size chunks rather than loaded into memory. A Windows job object
owns the helper process so that a crashed application cannot leave its tunnel
running. More detail is in [architecture](docs/ARCHITECTURE.md).

## Contributing and licensing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening
a pull request. FolderLink's original code is licensed under the [MIT License](LICENSE).
QRCoder is MIT-licensed and cloudflared is Apache-2.0-licensed; see
[third-party notices](THIRD-PARTY-NOTICES.md). This project is independent of
Cloudflare and QRCoder.

Official tunnel documentation: [Cloudflare Quick Tunnels](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).
