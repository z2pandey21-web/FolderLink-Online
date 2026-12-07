# Publishing a release

The repository includes a main-branch release workflow. Update `release.json`
with a new version and its release-notes path, then push to `main`, or use
**Actions → Publish Windows release → Run workflow** for an unpublished version.
The workflow restores dependencies, builds, tests, packages, creates a draft,
uploads the ZIP/checksum, and publishes after both uploads complete. For an
existing version, it only adds missing assets and verifies matching existing
digests; it never overwrites a different asset, changes the tag, or replaces
existing release notes. A failed draft can be completed by retrying. Immutable
releases require a new version. Only this job receives contents
write permission; it uses GitHub's short-lived workflow token.

Manual publishing is also available:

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
