<p align="center">
  <img src="Assets/paspas.png" alt="PASPAS" width="128">
</p>

# PASPAS

All-in-one Windows utility to clean temporary files, review registry entries, uninstall programs, and apply reversible system tweaks.

## Features

- **System Cleanup:** Cleans temporary files, logs, memory dumps, prefetch data, GPU shader caches, Delivery Optimization cache, and legacy web caches in Basic, Advanced, or Custom mode.
- **Registry Scanner:** Scans 9 registry categories for orphaned entries and broken paths, excluding critical OS and hardware vendor entries so you only remove what you review.
- **Program Uninstaller:** Lists 32-bit and 64-bit programs with search, sorting, batch removal, optional restore points, and leftover cleanup.
- **System Tweaks:** 8 reversible tweaks (telemetry, activity history, widgets, recommendations, location, background services, and UTC clock), each with its own revert button.
- **Customization:** 7 languages (English, Turkish, French, Spanish, Japanese, Azerbaijani, Chinese), 6 themes (Light, Dark, Frutiger Aero, W98, Luna, Aqua), and GUI scaling (0.9x to 1.45x).
- **Meshranium Integration (Optional):** Optional cross-app integration that is disabled by default and can be toggled on or off anytime from the About screen.

## Installation

- **GitHub Releases:** [Download](https://github.com/berkaygediz/PASPAS/releases)
- **Microsoft Store:**
  <a href="https://apps.microsoft.com/detail/9pbvt4sppm8d?referrer=appbadge&mode=full" target="_blank" rel="noopener noreferrer">
    <img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
  </a>

```bash
winget install -e --id berkaygediz.PASPAS
choco install paspas
```

## Screenshots

<p align="center">
<table>
  <tr>
    <td><img src="Assets/banner/paspas_2000_home_dark.png" alt="Dark Mode" width="100%"></td>
    <td><img src="Assets/banner/paspas_2000_home_light.png" alt="Light Mode" width="100%"></td>
  </tr>
</table>
</p>

## Requirements

- Windows 10 (17763+) or Windows 11
- Administrator privileges for system-wide cleanup, tweaks, and machine-level uninstalls

## Build from Source

Requires the .NET 10 SDK:

```bash
git clone https://github.com/berkaygediz/PASPAS.git
cd PASPAS
dotnet run -c Release
```

## Notes

PASPAS has been in development for quite some time. The initial source code was created back in 2017, going through many phases and complete rewrites. The project officially became open-source starting June 22, 2023 ([first commit](https://github.com/berkaygediz/PASPAS/commit/5f5ee834c56785c14f1c48e663b4118f6d3f8f1a)). If you are looking for older versions, historical source codes, or just want to say hi, feel free to reach out.

## Press

- [Comment Ça Marche](https://www.commentcamarche.net/telecharger/utilitaires/29641-paspas-un-nettoyeur-de-pc-gratuit-et-sans-installation/) (Téo Marciano - 01/12/23 19:53)
- [JustGeek](https://www.justgeek.fr/paspas-logiciel-nettoyage-pc-simple-et-gratuit-111141/) (Benjamin - 11.08.2023)
- [Softpedia](https://www.softpedia.com/get/Tweak/System-Tweak/PASPAS.shtml) (Robert Condorache ⭐ 4.0 / Users ⭐ 4.7)
- [Softaro](https://softaro.jp/paspas/) (2025/02/28 09:28)
- [PlanetaSofta](https://planetasofta.ru/windows/system-tweak/paspas)
- [AlternativeTo](https://alternativeto.net/software/berkaygediz-paspas/about/) (Users ⭐ 5.0)
- [AlternativeTo](https://alternativeto.net/software/berkaygediz-paspas/about/) (Users ⭐ 5.0)
- [YouTube - Actualia tech](https://www.youtube.com/watch?v=Il3TOGORYoM) (24.08.2023)

## License

Licensed under the Apache License, 2.0. See the [LICENSE](LICENSE) file.

