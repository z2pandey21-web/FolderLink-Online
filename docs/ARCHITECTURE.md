# Architecture

## Source map

| File | Responsibility |
| --- | --- |
| `source/FolderLink.cs` | Entry point, embedded dependency loading, QR generation, and read-only HTTP server. |
| `source/MainForm.cs` | Windows Forms interface, folder/network controls, QR/link selection, and sharing state. |
| `source/OnlineTunnel.cs` | Helper verification, asynchronous tunnel startup, output parsing, cancellation, and process ownership. |
| `source/Browser.css` | Responsive browser styling, embedded in the executable. |
| `source/Build.ps1` | Framework-compiler build with embedded QRCoder and CSS. |
| `Restore-Dependencies.ps1` | Pinned dependency downloads and SHA256 validation. |
| `Package.ps1` | Build and assemble the portable ZIP. |

## Request flow

The listener binds to IPv4 on the configured port. Every sharing session creates
a cryptographically random 16-byte token. A valid route begins with `/s/TOKEN/`.
The root displays a directory listing. `file?p=...` streams a file;
`download=1` requests attachment disposition. `view?p=...` renders a media page.
The `p` query parameter is a relative path within the shared folder.

GET and HEAD are supported. Each connection handles one request and closes.
The server limits active clients to 32 and header size to 16 KiB, sets socket
timeouts, and streams files with a 64 KiB buffer. Single bounded, open-ended,
and suffix byte ranges are supported. Multipart ranges are rejected. A HEAD
request returns full-file metadata without a body.

Paths are normalized and checked against the selected root. Traversal segments,
alternate data streams, control characters, and reparse-point/hidden/system
children are rejected. HTML and URL values are encoded before rendering.
The filesystem is not locked against modifications by the host; see SECURITY.md.

## Online lifecycle

Online sharing is opt-in. The tunnel helper must match the expected SHA256.
It uses an explicit empty configuration, outbound HTTP/2, loopback origin, and
an ephemeral loopback metrics listener. The app extracts only a valid
`https://*.trycloudflare.com` hostname from helper output and waits for a
registered tunnel connection before displaying the public URL plus share path.

A Windows job object with `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` owns the helper.
Cancel, Go offline, Stop sharing, and form closure dispose the tunnel. Kernel
handle cleanup also kills the helper when the owning process is terminated.
Startup times out after 90 seconds. DNS propagation and provider/network
failures can still delay or interrupt an established endpoint.

Local and public QR views are display choices, not separate permission states.
Stopping the tunnel leaves the LAN server running; stopping sharing ends both.
The UI monitors unexpected helper exits and offers reconnection.

## Deliberate omissions

There is no upload endpoint, database, user login, stored user preference,
permanent cloud storage, codec conversion, automatic firewall change, router
configuration, or permanent public hostname. Node.js is a test dependency only.
