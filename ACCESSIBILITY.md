# Accessibility

PASPAS aims to be usable across different display configurations, visual preferences, and languages on Windows 10 and Windows 11.

## Current Support

- **High DPI and GUI Scaling:** Supports PerMonitorV2 DPI scaling and built-in GUI scaling from `0.9x` to `1.45x` in Options.
- **Themes and Contrast:** Includes 6 themes (Light, Dark, Frutiger Aero, W98, Luna, Aqua) to accommodate different contrast and visual preferences.
- **Localization:** Available in 7 languages (English, Turkish, French, Spanish, Japanese, Azerbaijani, Chinese).
- **Keyboard Navigation:** Built on Windows Forms controls with standard tab order and keyboard navigation across panels and lists.

## Known Limitations

- **Custom-Drawn Controls:** Some custom-drawn controls (such as themed list headers, toggle switches, and themed combo boxes) may have limited screen reader metadata compared to standard native controls.
- **Elevation Prompts:** Administrative actions trigger standard Windows UAC dialogs outside the application window.

## Reporting Accessibility Barriers

If you encounter an accessibility issue or barrier while using PASPAS, please open an issue on [GitHub Issues](https://github.com/berkaygediz/PASPAS/issues) with details about your Windows version, display scaling, assistive technology (if applicable), and the affected screen.
