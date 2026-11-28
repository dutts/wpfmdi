# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

WPF.MDI is a WPF control library that adds Windows Forms–style Multiple Document Interface (MDI) windows to WPF. It was migrated from CodePlex (originally written by xadet and stbear, 2009–2010) and is Apache-2.0 licensed. The solution contains the library (`WPF.MDI/`) and a demo app (`Example/`). NUnit tests live in `WPF.MDI.Tests/` and run only on Windows (CI).

## Build

SDK-style projects. The library multi-targets `net462` and `net10.0-windows`; the Example targets `net10.0-windows`.

```sh
dotnet build WPF.MDI.sln -c Release
dotnet test WPF.MDI.sln -c Release
dotnet test WPF.MDI.Tests --filter "FullyQualifiedName~CloseAllTests.Clear_ResetsActiveChild"
dotnet pack WPF.MDI/WPF.MDI.csproj -c Release --no-build -o artifacts
```

- `EnableWindowsTargeting` is set, so the solution **compiles on macOS/Linux**, but WPF cannot run there. Running the Example (`dotnet run --project Example`) and any behavioural verification needs Windows.
- CI (`.github/workflows/build.yml`) builds, tests and packs on `windows-latest`, and uploads the `.nupkg` and `.trx` test results as artifacts. It does not publish.
- Tests are STA (`[Apartment(ApartmentState.STA)]`), must not create an `Application`, and pump the dispatcher via `WpfTestHelper.DoEvents()` after showing windows.
- The `WPF.MDI` package ID on nuget.org belongs to an unrelated fork, so publishing needs a different `PackageId`.

## Architecture

Two public controls, tightly coupled through internal members:

- **`MdiContainer`** (`UserControl`, `[ContentProperty("Children")]`) builds its visual tree in code, not XAML: a `Grid` with a top `DockPanel` (the user's `Menu` on the left, the maximised child's caption buttons on the right) and a `ScrollViewer` wrapping a `Canvas`. `Children` is an `ObservableCollection<MdiChild>`; `Children_CollectionChanged` mirrors it into the canvas. Activation and focus order are tracked purely through `Panel.ZIndex` (`GetTopChild`, `ActiveMdiChildValueChanged`). Setting `MdiLayout` to Cascade or Tile performs a one-off arrangement and then resets the property to `ArrangeIcons`.
- **`MdiChild`** (templated `Control`) finds its parent container by walking `Parent` on `Loaded`, positions itself via the `Position` DP (which maps to `Canvas.Left/Top`), and handles drag and resize through `Thumb`s in its template. When maximised, it moves its minimise, maximise and close buttons out of its own `ButtonsPanel` into a `StackPanel` assigned to `MdiContainer.Buttons`, which puts them in the menu row, and moves them back on restore. Some code reaches into the container's visual tree by index (`((Grid)mdiContainer.Content).Children[1]` is the ScrollViewer), so changing the container's layout in the constructor breaks `MdiChild`.

### Themes and template contract

- `Themes/Generic.xaml` is a compiled `Page` used as the default style (via `ThemeInfo` in `Properties/AssemblyInfo.cs`).
- `Themes/Aero.xaml` and `Themes/Luna.xaml` and their PNGs are deliberately **`Resource`** items (loose XAML), not `Page`. `MdiContainer.ThemeValueChanged` loads them at runtime through `/WPF.MDI;component/Themes/*.xaml` pack URIs and merges them into **that container's own `Resources.MergedDictionaries`** at index 0, so the theme has the lowest precedence there. The `EndInit` override merges it again, because XAML `<mdi:MdiContainer.Resources>` replaces the dictionary after the constructor runs. `OnInitialized` cannot be used because the constructor already marks the container initialised. Selecting `ThemeType.Generic` just removes the merged dictionary. Never use `Application.Current`, because it is null in non-WPF hosts such as WinForms. Keep these as `Resource` items if you change the csproj.
- A custom theme's `MdiChild` template must provide the named parts that `MdiChild.OnApplyTemplate` looks up with `Template.FindName`: `MinimizeButton`, `MaximizeButton`, `CloseButton`, `ButtonsPanel`, `DragThumb`, and the eight `Resize*` thumbs (`ResizeLeft`, `ResizeTopLeft`, `ResizeTop`, `ResizeTopRight`, `ResizeRight`, `ResizeBottomRight`, `ResizeBottom`, `ResizeBottomLeft`).

## Conventions

- C# source uses tabs, `#region` blocks, and XML doc comments on members. Match this style.
- Package metadata (version, authors, licence) lives in `WPF.MDI/WPF.MDI.csproj`. `AssemblyInfo.cs` holds only `ThemeInfo`.
