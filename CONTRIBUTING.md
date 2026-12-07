# Contributing

## Development setup

Use Windows 10/11 x64, PowerShell, and .NET Framework 4.6 or later. Restore
dependencies with `Restore-Dependencies.ps1`, then run `source/Build.ps1`.
Install Node.js 20 or later if you want to run `tests/server.test.cjs`.

## Making a change

1. Open an issue describing the problem or proposed behavior when scope is large.
2. Create a branch and keep the change focused.
3. Build the app and run the automated server tests.
4. For interface changes, check folder selection, keyboard navigation, link/QR
   switching, and error messages on Windows.
5. For tunnel changes, test only generated sample files. Check cancellation,
   offline mode, reconnection, closing the app, and forced termination. Live
   tunnel tests are deliberately excluded from routine CI.
6. Update documentation and include validation details in the pull request.

Do not commit generated executables, DLLs, archives, credentials, personal
files, or live share URLs. Keep the helper's pinned hash synchronized with
the restore script and its version notice when updating dependencies.

Preserve read-only access, folder-boundary checks, link entropy, response
headers, and helper ownership. Avoid adding network access to ordinary tests.

By submitting a contribution, you agree that it may be distributed under this
repository's MIT License. Third-party work retains its own license.
