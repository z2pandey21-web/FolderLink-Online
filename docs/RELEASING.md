# Publishing a release

1. Start from the intended revision on `main` and check that Windows CI passed.
2. Run `Restore-Dependencies.ps1`, `source/Build.ps1`, and the server tests.
3. Run `Package.ps1 -SkipRestore`. Inspect the ZIP and retain its `.sha256` file.
4. In GitHub, open **Releases → Draft a new release**.
5. Choose a new version tag for the tested commit and describe the behavior,
   compatibility, known limitations, and validation.
6. Attach the generated ZIP and checksum, then publish the release.

Source and documentation belong in Git. Generated binaries belong in release
assets or CI artifacts. Preserve third-party licenses and verify dependency
hashes when changing versions. Do not imply that unsigned builds are signed.
