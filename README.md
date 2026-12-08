# PasswordKeeper

[![CI](https://github.com/AlexxanndR/PasswordKeeper/actions/workflows/ci.yml/badge.svg)](https://github.com/AlexxanndR/PasswordKeeper/actions/workflows/ci.yml)

A cross-platform password manager built with .NET and Avalonia UI. The vault is a
SQLCipher database keyed by a PBKDF2-stretched master password, and every stored
password value is additionally encrypted field-level with AES-256-GCM.

## Screenshots

| Dark | Light |
| :--: | :--: |
| ![Unlock screen, dark theme](docs/screenshots/unlock-dark.png) | ![Unlock screen, light theme](docs/screenshots/unlock-light.png) |
| ![Vault list, dark theme](docs/screenshots/list-dark.png) | ![Vault list, light theme](docs/screenshots/list-light.png) |

| Adding an entry | Icon picker |
| :--: | :--: |
| ![Add/edit entry form](docs/screenshots/editor-light.png) | ![Platform icon picker](docs/screenshots/editor-icon-picker-light.png) |

Actions confirm themselves with a toast in the bottom-left corner, keeping the
bottom-right free for the floating action button:

![Removal confirmation toast](docs/screenshots/toast-dark.png)

## Features

- **Master-password vault** — first run creates the vault; SQLCipher encrypts the
  whole database file, and the key is derived with PBKDF2 (200k iterations) from
  the master password and a per-install salt.
- **Field-level value encryption** — password values are wrapped in AES-256-GCM
  with an HKDF-derived, domain-separated key before they reach the database.
- **Per-platform icons** — pick from the bundled brand icons or import your own;
  imported icons join the picker.
- **Reveal, edit, remove per entry** — passwords stay masked until revealed, and
  every change is written to the vault first, then confirmed with a toast.
- **Light and dark themes** — switched at runtime from the top bar.
- **Validation you only see when it matters** — FluentValidation rules surface
  errors on touched fields and gate the action buttons.
- **One codebase, many heads** — desktop (Windows/Linux/macOS), Android, browser
  (WebAssembly) and iOS projects share the same core.

## Getting started

Requires the .NET 10 SDK.

```bash
# desktop (Windows/Linux/macOS)
dotnet run --project PasswordKeeper/PasswordKeeper.Desktop

# browser (WebAssembly)
dotnet run --project PasswordKeeper/PasswordKeeper.Browser
```

Android (API 34+) and iOS heads build with the corresponding .NET workloads
installed:

```bash
dotnet build PasswordKeeper/PasswordKeeper.Android -f net10.0-android
```

On first launch you create a master password — there is no recovery path, by
design. The vault lives in the OS local app-data folder (e.g.
`%LOCALAPPDATA%\PasswordKeeper` on Windows) as `passwords.db` plus `vault.salt`.

## Tech stack

| Concern | Library |
| --- | --- |
| UI | [Avalonia](https://avaloniaui.net/) 11.3 with [Material.Avalonia](https://github.com/AvaloniaCommunity/Material.Avalonia) |
| MVVM | CommunityToolkit.Mvvm |
| Dependency injection | Microsoft.Extensions.DependencyInjection |
| Storage | EF Core over [SQLCipher](https://www.zetetic.net/sqlcipher/) (SQLitePCLRaw bundle_e_sqlcipher) |
| Validation | FluentValidation |
| Icons | Material.Icons.Avalonia + bundled brand icons |

## Project layout

```
PasswordKeeper/
├── PasswordKeeper/            # shared core: models, views, view models, services
│   ├── Services/Database/     # vault manager, EF Core context, repositories
│   ├── Services/Icons/        # bundled icons, icon store, icon importer
│   ├── Services/Notifications/# toast notifications
│   ├── Validation/            # FluentValidation validators per view model
│   ├── Navigation/            # view-model navigator
│   └── Results/               # operation result records
├── PasswordKeeper.Desktop/    # desktop app head
├── PasswordKeeper.Android/    # Android app head
├── PasswordKeeper.Browser/    # WebAssembly app head
└── PasswordKeeper.iOS/        # iOS app head
```
