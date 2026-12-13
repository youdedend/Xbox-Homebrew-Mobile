# Attribution & Licensing

## Upstream project

This repository is an **Android port** of the desktop application
[XB Homebrew Vault](https://github.com/marcelofrau/xb-homebrew-vault).

| | |
|---|---|
| **Upstream project** | XB Homebrew Vault (`xb-homebrew-vault`) |
| **Upstream author** | Marcelo Frau — <https://github.com/marcelofrau> |
| **Upstream license** | GNU General Public License v3.0 |
| **Upstream copyright** | Copyright (c) 2026 Marcelo Frau |
| **This port** | Xbox-Homebrew-Mobile — Android port |
| **Changes** | See [`docs/android/10-port-notes.md`](docs/android/10-port-notes.md) |

## Why this file exists

The GNU GPL (v3) requires that redistributed derivative works:

1. carry the **full license text** — see [`LICENSE`](LICENSE);
2. keep the **original copyright and permission notices**;
3. state the **changes** that were made;
4. keep the notices intact in every copy.

This repository satisfies all four:

- `LICENSE` is an unmodified copy of the GNU GPL v3.
- This file preserves the upstream copyright notice.
- `docs/android/10-port-notes.md` documents every change made in this port.
- The upstream notice is also kept in `CHANGELOG.md`, which is the upstream
  changelog with this port's entries prepended.

## Third-party components

| Component | License | Used for |
|---|---|---|
| [Avalonia](https://avaloniaui.net) 12 | MIT | Cross-platform UI (desktop + Android) |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) 8.4 | MIT | MVVM source generators |
| [Serilog](https://serilog.net) 4.2 | Apache-2.0 | Logging |
| [SSH.NET](https://github.com/sshnet/SSH.NET) 2026.0.0 | MIT | SSH/SFTP access to the console |
| [ZXing.Net](https://github.com/microhacker/ZXing.Net) 0.16.9 | Apache-2.0 | QR codes |
| [Emulation Revival](https://emulationrevival.github.io) catalog | — | Homebrew catalog API |
| [Oxanium](https://github.com/googlefonts/oxanium) | SIL OFL 1.1 | App and brand typeface — see [`XBVault/Assets/Fonts/OFL/Oxanium-OFL.txt`](XBVault/Assets/Fonts/OFL/Oxanium-OFL.txt) |

## Artwork and content

- Icons: [Icons8](https://icons8.com) (3d-fluency & fluency), the
  [Microsoft FluentUI Emoji](https://github.com/microsoft/fluentui-emoji) set and
  [KyleBing retro console icons](https://github.com/KyleBing/retro-game-console-icons).
- Navigation and menu pictograms: [Noto Color Emoji](https://github.com/googlefonts/noto-emoji)
  (SIL OFL 1.1). The glyphs that the mobile shell composes into its own
  artwork are kept in `tools/noto/` and are refreshed with
  `python3 tools/fetch-noto-emoji.py`.
- Splash and About backgrounds: **Johnson Martin** on [Unsplash](https://unsplash.com/@johnsonmartin).
- The catalog data is provided by the **Emulation Revival** project and its
  contributors — a huge thank you to [MewLew](https://github.com/MewLew) and the
  whole team for the infrastructure that makes this app possible.

See [`docs/attributions.md`](docs/attributions.md) for the upstream attribution list.

## Trademarks

XB Homebrew Vault is **not affiliated with, endorsed by, or sponsored by**
Microsoft, Xbox, or Emulation Revival. All product names and trademarks are the
property of their respective owners.
