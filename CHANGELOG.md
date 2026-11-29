# Changelog

## 2.0.0

This is the first release since the project moved from CodePlex. It brings the library onto modern .NET and fixes several long-standing bugs. Read **Breaking changes** before upgrading.

### Breaking changes

- **Minimum framework is now .NET Framework 4.6.2.** The library previously targeted .NET Framework 4.0 Client Profile. It now ships for `net462` and `net10.0-windows`, so applications on .NET Framework 4.0–4.6.1 must stay on 1.1.1 or upgrade their framework.
- **Themes are scoped to each container.** The Aero and Luna themes are now merged into the `MdiContainer`'s own resources, not the application's. As a result:
  - An `MdiChild` style defined app-wide (for example in `App.xaml`) no longer overrides the Aero or Luna theme. To keep using a custom style, either set `Theme="Generic"` or put the style in the container's `Resources`.
  - Choosing a theme no longer adds or removes dictionaries in `Application.Current.Resources`.
- **Setting `MdiContainer.Children` to `null` throws `ArgumentNullException`.** Previously this was accepted and caused errors later.

### Added

- Support for .NET 10 (`net10.0-windows`).
- The package now includes the README and declares the Apache-2.0 licence.

### Fixed

- Two containers with different themes no longer overwrite each other's theme.
- The control no longer throws when there is no WPF `Application`, for example when hosted in Windows Forms through `ElementHost`.
- A theme set on a container is no longer lost when the container's `Resources` are set in XAML.
- Closing all windows, or closing the last window, now fully resets the container:
  - `ActiveMdiChild` is cleared.
  - A maximised window's caption buttons are removed from the menu row.
  - The scroll bars are restored.
  - New windows are placed from the top-left again.
- `MdiChildTitleChanged` is now raised when the last window closes, so a host title such as "App - [Window 3]" resets.
- Adding a window while the active window is maximised now shows the new window's caption buttons in the menu row. Thanks to @flamegreat (#9).
- Replacing `MdiContainer.Children` with a new collection now shows that collection's windows and follows its changes. Changes to the old collection are ignored.
- Tile Horizontal and Tile Vertical no longer crash when every window is minimised.
- Minimising or arranging windows no longer crashes when the container is narrower than one minimised window (160px).
- The Generic theme's window shadow is visible again. It used `BitmapEffect`, which WPF has ignored since .NET Framework 4.0, and now uses `DropShadowEffect`.

### Project

- Converted to SDK-style projects. The solution builds with `dotnet build`, including on macOS and Linux, although WPF itself only runs on Windows.
- Added an NUnit test suite and GitHub Actions CI. CI builds, tests and packs on Windows for every push and pull request.
- Removed the obsolete CodePlex TFS build templates and solution bindings.

## 1.1.1 and earlier

Released on CodePlex between 2009 and 2013. See the git history for details.
