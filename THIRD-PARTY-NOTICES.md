# Third-party notices

| Component | Pinned version | License | Upstream |
| --- | --- | --- | --- |
| QRCoder | 1.4.3 | MIT | https://github.com/codebude/QRCoder |
| cloudflared, Windows amd64 | 2026.12.0 | Apache-2.0 | https://github.com/cloudflare/cloudflared |

QRCoder is embedded in the application at build time. Its full license is
included in `source/QRCoder-LICENSE.txt`. The pinned NuGet package SHA256 is
`8ade16246255ae99986fc60b9532de52b4db196f00166dab5ec916ecdbc2b4c2`.

cloudflared is distributed as a separate official executable in packaged
builds. Its license is included in `tools/LICENSE-cloudflared.txt`. Its SHA256
is `d0e5ea55d46d0d28e5b55029f5a960b08751594634eb75e43652aeeb0082bcba`.
Version and download information are recorded in `tools/VERSION.txt`.

Source checkouts do not contain these generated binaries. The restore script
fetches and checks the pinned artifacts. FolderLink's MIT License applies to
its original code and documentation, not to third-party ownership or trademarks.
