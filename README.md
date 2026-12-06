<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="branding/banner-dark.png">
    <img alt="STUDIO ELI UI: one design system, React and .NET MAUI" src="branding/banner-light.png" width="100%">
  </picture>
</p>

<p align="center">
  <a href="https://ElijahHudley.github.io/studioeli-ui/"><b>Website</b></a> ·
  <a href="https://ElijahHudley.github.io/studioeli-ui/docs.html">Docs</a> ·
  <a href="https://ElijahHudley.github.io/studioeli-ui/components.html">Components</a> ·
  <a href="https://x.com/0x1jah">X</a> ·
  <a href="CONTRIBUTING.md">Contributing</a> ·
  <a href="CHANGELOG.md">Changelog</a>
</p>

<p align="center">
  <img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-0072CE?style=flat-square&labelColor=141410">
  <img alt="Status: pre-release" src="https://img.shields.io/badge/status-pre--release-C2410C?style=flat-square&labelColor=141410">
  <img alt="React 19" src="https://img.shields.io/badge/React-19-0072CE?style=flat-square&labelColor=141410">
  <img alt=".NET MAUI" src="https://img.shields.io/badge/.NET-MAUI-0072CE?style=flat-square&labelColor=141410">
  <img alt="Accessibility target: WCAG 2.2 AA" src="https://img.shields.io/badge/a11y-WCAG%202.2%20AA%20target-1E8A5A?style=flat-square&labelColor=141410">
</p>

# STUDIO ELI UI

An open-source UI library for websites and all-platform apps, with one design system behind two implementations:

- **React** for the web: a CSS-only bundle, a React package, and a shadcn-style copy-in registry.
- **.NET MAUI** for Android, iOS, Mac Catalyst and Windows.

It covers layout, spacing, component styles and behaviour, forms, and charts (lines, bars, pies, stock charts and more). Components have the same names, props and states on both platforms, and they read the same design tokens.

> [!IMPORTANT]
> **Pre-release.** The library is specified and designed, and the visuals below are mockups rendered from the specs with the real tokens and fonts. It is not built or published yet. Package names, commands and APIs in this README are the plan and can change before v1. See [Status](#status).

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="branding/hero-extremo-dark.png">
    <img alt="Calendar, buttons, a stock chart, a donut chart, toasts and a track list" src="branding/hero-paper.png" width="100%">
  </picture>
</p>

## Contents

- [Why](#why) · [Features](#features) · [Quick start](#quick-start) · [Themes](#themes) · [Screenshots](#screenshots)
- [Packages](#packages) · [Repository layout](#repository-layout) · [Status](#status) · [Contributing](#contributing) · [License](#license)

## Why

Product sites, admin tools and media apps built from the same brand tend to drift: three button heights, two kinds of focus ring, colours copied by hand. STUDIO ELI UI is one component set whose differences between products are **values, not forks**. A theme changes tokens. A component never branches on which product it is in.

The look is deliberate: square corners, one-pixel hairlines, IBM Plex Mono and uppercase IBM Plex Sans Condensed, and one accent per surface.

## Features

- **One token source.** Colour, type, spacing, radius, stroke, density, duration and easing are defined once in DTCG JSON. Style Dictionary generates CSS, SCSS, TypeScript, XAML and C#.
- **Six themes.** Paper, Midnight, Neutral light, Neutral dark, Extremo dark, Extremo light, switched by one attribute on the root element.
- **Three ways to use it on the web.** Plain CSS classes (Bootstrap style), React components, or copy the source into your repo (shadcn style).
- **Behaviour you do not rebuild.** React Aria Components under the React package: keyboard, focus, screen readers, date, time and colour pickers.
- **Forms.** `Form`, `FormField`, `Fieldset`, `FormSteps`, `FieldArray`, `FormSummary`, with one validation order on both platforms.
- **Charts.** Sparkline, line, area, bar, stacked bar, combo, scatter, pie, donut, radar, gauge, heatmap, waterfall and stock charts.
- **The pieces other kits leave out.** Calendar, range calendar, date and time fields, clocks, countdown, stopwatch, command palette, carousel, input OTP and more.
- **Accessible by target.** Written keyboard, focus and screen-reader rules per component. Target: WCAG 2.2 AA.

## Quick start

> Package names below are planned and not published yet.

### React, CSS only

```sh
pnpm add @studioeli/css
```

```html
<html lang="en-US" data-theme="paper" data-accent="signal">
  <button class="se-button se-button--primary">Book a sitting</button>
```

### React package

```sh
pnpm add @studioeli/ui
```

```ts
// app entry, in this order
import "@studioeli/tokens/css/tokens.css";
import "@studioeli/tokens/fonts/fonts.css";
import "@studioeli/ui/styles.css";
```

Wrap the app in `StudioEliProvider` (see the [React guide](https://ElijahHudley.github.io/studioeli-ui/docs.html#web)).

### Copy the source (registry)

```sh
npx shadcn@latest add @studioeli/button
```

You then own the copied code. This needs a `registries` entry in `components.json` once the registry is hosted.

### .NET MAUI

```sh
dotnet add package StudioEli.UI
```

```csharp
// MauiProgram.cs
builder
    .UseMauiApp<App>()
    .UseStudioEliUI(options => { options.Theme = SeTheme.Paper; });
```

```xml
<!-- App.xaml -->
<ResourceDictionary.MergedDictionaries>
  <se:StudioEliResources />
</ResourceDictionary.MergedDictionaries>
```

Targets `net10.0-*` and `net11.0-*`. Fonts are embedded; do not register them yourself.

## Themes

Set the theme on the root element. That is the whole switch.

```html
<html data-theme="extremo-dark" data-accent="default" data-density="comfortable">
```

| Theme | Family | Typical use |
|---|---|---|
| `paper`, `midnight` | STUDIO ELI | Public sites, client apps |
| `neutral-light`, `neutral-dark` | Neutral | Admin and tools |
| `extremo-dark`, `extremo-light` | Extremo | Media and creation apps |

## Screenshots

Mockups in the Paper theme. 116 components are rendered in Paper and Extremo dark; browse them all on the [components page](https://ElijahHudley.github.io/studioeli-ui/components.html).

| | | |
|---|---|---|
| <img src="site/assets/screenshots/01-core/Button--paper.png" alt="Button"><br><sub>Button</sub> | <img src="site/assets/screenshots/02-date-time/DatePicker--paper.png" alt="DatePicker"><br><sub>DatePicker</sub> | <img src="site/assets/screenshots/03-forms/Form-complete--paper.png" alt="Complete form"><br><sub>Form</sub> |
| <img src="site/assets/screenshots/08-charts/StockChart--paper.png" alt="StockChart"><br><sub>StockChart</sub> | <img src="site/assets/screenshots/05-patterns/CommandPalette--paper.png" alt="CommandPalette"><br><sub>CommandPalette</sub> | <img src="site/assets/screenshots/01-core/DataTable--paper.png" alt="DataTable"><br><sub>DataTable</sub> |

The same components in the Extremo dark theme:

| | | |
|---|---|---|
| <img src="site/assets/screenshots/01-core/Button--extremo-dark.png" alt="Button, Extremo dark"><br><sub>Button</sub> | <img src="site/assets/screenshots/02-date-time/DatePicker--extremo-dark.png" alt="DatePicker, Extremo dark"><br><sub>DatePicker</sub> | <img src="site/assets/screenshots/08-charts/StockChart--extremo-dark.png" alt="StockChart, Extremo dark"><br><sub>StockChart</sub> |

Not rendered yet: the admin tier, Midnight, Neutral and Extremo light themes, compact density, and a few chart types (treemap, funnel, radial bar, bubble, histogram, bullet).

## Packages

| Web | MAUI | Contents |
|---|---|---|
| `@studioeli/tokens` | (generated into `StudioEli.UI`) | Tokens, fonts, compat files |
| `@studioeli/css` | | CSS-only bundle and SCSS partials |
| `@studioeli/icons` | | SVG icons as React components and a sprite |
| `@studioeli/ui` | `StudioEli.UI` | Layout, core, motifs, patterns, forms, charts |
| `@studioeli/ui-media` | `StudioEli.UI.Media` | Players, transport, waveform, track lists |
| `@studioeli/ui-admin` | `StudioEli.UI.Admin` | Admin tier. Blocked by a build guard in public apps |

## Repository layout

```text
tokens/   DTCG source, shared by both platforms
web/      packages (tokens, css, icons, ui, ui-media, ui-admin), apps (docs, registry)
maui/     StudioEli.UI, StudioEli.UI.Media, StudioEli.UI.Admin, Gallery
site/     GitHub Pages website (static, no build needed to deploy)
branding/ logo, banners, social preview
```

Each side builds alone: no web step needs .NET and no MAUI step needs Node.

## Status

- Done: design system, specification for both platforms, 116 component mockups, task plans for the web and MAUI builds.
- Next: tokens build, CSS bundle, first components (Button, Field, Tabs), then the date and time set, forms, charts.
- Open: package names and hosting, some third-party API details marked `VERIFY` in the plans, and owner decisions listed in the handoff.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) first. In short: tokens only, nested SCSS, `async`/`await` (no bare promises), no invented APIs, and screenshots with every visual change.

## License

Code is [MIT](LICENSE). IBM Plex fonts are under the [SIL Open Font License 1.1](site/assets/fonts/OFL-IBM-Plex-Mono.txt). The STUDIO ELI and Extremo brand marks and app icons are not part of the open-source packages. See [branding/BRAND.md](branding/BRAND.md).

## Credits

STUDIO ELI UI is designed and built by Elijah Hudley ([@0x1jah](https://x.com/0x1jah)). Questions, ideas and security reports all go to the same place.
