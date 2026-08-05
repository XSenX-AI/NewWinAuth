# NewWinAuth

NewWinAuth is a lightweight x64 Windows authenticator derived from the open-source WinAuth project. It keeps the original WinAuth XML structure while using a modern .NET Windows Forms implementation.

## Features

- Generates and automatically refreshes TOTP codes.
- Reads only `NewAuth.xml` beside `NewAuth.exe`.
- Creates an empty configuration automatically on first launch.
- Adds Google and Microsoft authenticators from Base32 secrets or `otpauth://` URIs.
- Detects duplicate authenticators by secret key.
- Imports original WinAuth XML files and Key URI text exports.
- Exports one `otpauth://` Key URI per line.
- Supports renaming, deleting, copying codes, viewing secrets and QR codes, and changing icons.
- Uses a five-column layout with vertical scrolling when required.
- Publishes as a compressed, self-contained x64 single-file executable.

Steam, Battle.net, Guild Wars 2 and Trion menu entries are currently placeholders. Their advanced service-specific workflows have not yet been fully migrated.

## Security

`NewAuth.xml` and exported text files contain authenticator secrets. Never commit, upload or share them. The repository `.gitignore` excludes these files and all publish output.

Use `NewAuth.example.xml` only as an empty configuration example.

## Requirements

- Windows 10 or later, x64.
- .NET 10 SDK for development and publishing.
- Git for source control.

End users of the self-contained release do not need to install .NET.

## Build

Run from the project directory:

```text
dotnet build NewAuth.csproj -c Release
```

## Publish

```text
dotnet publish NewAuth.csproj -c Release -o publish
```

The executable is generated at `publish/NewAuth.exe`. Keep the user's `NewAuth.xml` beside the executable, but never include that file in a Git commit or GitHub Release.

## GitHub Releases

Compiled executables are not committed to the repository. The workflow at `.github/workflows/release.yml` creates a self-contained x64 single-file executable whenever a version tag matching `v*` is pushed.

Example release commands:

```text
git tag v0.1.0
git push origin v0.1.0
```

The workflow publishes `NewAuth.exe` and its SHA-256 checksum as Release assets. GitHub automatically provides ZIP and TAR archives of the source code for every tagged release, so previous binaries and source snapshots remain downloadable from the Releases page.

## Project Page

https://github.com/XSenX-AI/NewWinAuth

## License

NewWinAuth is distributed under the GNU General Public License v3.0 only. It is derived from WinAuth and includes resources originating from that project. See `LICENSE` and `THIRD_PARTY_NOTICES.md`.
