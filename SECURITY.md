# Security policy

## Intended use

FolderLink shares a folder with recipients who have its full URL. It does not
provide individual authentication, password protection, end-to-end encryption
through Cloudflare, or a multi-user administration boundary. LAN transport is
HTTP. Online HTTPS terminates at Cloudflare, which forwards requests through
the helper to the local server.

Run it as a normal Windows user. Keep the PC and its software updated. Do not
share credentials, private keys, or folders whose contents should not be readable
by everyone receiving the link. Changing the displayed QR code does not revoke
access; use **Go offline** or **Stop sharing**.

## Protections and limits

- Random 128-bit share paths are generated per sharing session.
- Visitors have read-only GET/HEAD access.
- Path normalization, folder-boundary checks, and reparse-point checks limit
  access to the selected folder. Hidden/system entries are excluded.
- Content types, no-sniff headers, CSP, no-referrer, and no-store headers reduce
  unwanted browser interpretation, embedding, and caching.
- The helper is pinned by SHA256 and owned by a kill-on-close Windows job.
- Request headers, active clients, and socket timeouts are bounded.

These controls are not a substitute for account-based access control, a hardened
production HTTP server, or protection against a malicious local process that
can change the shared filesystem while requests are in flight. Local races
involving replaced files or directories are outside the current isolation model.
Public endpoints can still be probed, rate-limited, or denied service. Stopping
sharing does not erase copies already downloaded by visitors.

## Reporting a vulnerability

Use the repository's **Security → Advisories → Report a vulnerability** option
if private vulnerability reporting is enabled. Otherwise, open a minimal issue
requesting a private contact route; do not publish exploit details, private
files, or live share links. No private reporting address is currently designated.

Include the app revision, Windows version, expected and actual behavior, and
a reproduction using generated sample files. This volunteer project does not
promise a response deadline. Fixes will target the current source revision.
