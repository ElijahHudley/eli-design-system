# Contributing

Thanks for helping. This library is one design system with two implementations (React and .NET MAUI), so most changes touch a shared rule first and a platform second.

## Before you start

1. Search existing issues. Open one for anything bigger than a typo fix.
2. For a new component, use the **Component request** issue form. A component needs a name that is identical on web and MAUI, props, states, keyboard behaviour and a mockup.
3. Anything with a visual change needs screenshots (see below).

## Rules (binding)

- **Tokens only.** No hard-coded colours, sizes, durations or fonts. Web: `--se-*` variables. MAUI: `{DynamicResource Se.*}`.
- **Themes change values, not components.** A component never branches on theme, family or product. Differences go through trait tokens.
- **SCSS, always nested**, with global `se-` class names on the web.
- **`async`/`await` only.** No bare promise chains or floating promises, in TypeScript or C#.
- **Do not invent APIs.** If you use a third-party package, link its docs in the PR. If you cannot verify a call, say so and ask.
- **List dependencies first.** A PR that adds or changes a package says so at the top, with the reason and the docs link.
- **One accent per surface.** Square corners unless the spec lists the exception. 1 px hairlines.
- **Accessibility is part of done.** Keyboard, focus ring, screen-reader name and state, 4.5:1 text contrast (or flag the token), reduced motion.

## Pull requests

- Keep PRs small. Send only what changed.
- Fill in the template. Include before/after screenshots for any visual change, in at least `paper` and `extremo-dark`.
- Web and MAUI should stay in step: if you change a shared rule, update both or open an issue for the other side.
- Commit messages: short imperative subject (`Add Calendar range selection`).

## Screenshots

Put component screenshots in `site/assets/screenshots/<group>/<Name>--<theme>.png`. These feed the README and the website gallery. Do not edit them by hand once the real components exist; they will be regenerated from the built library.

## Website (GitHub Pages)

The site is static and lives in `site/`. Styles are nested SCSS in `site/src/scss/`; the compiled `site/css/main.css` is committed. Rebuild with the Sass command-line compiler:

```sh
sass --no-source-map --style=compressed site/src/scss/main.scss site/css/main.css
```

(Install instructions: https://sass-lang.com/install.)

## Conduct

By taking part you agree to the [Code of Conduct](CODE_OF_CONDUCT.md).
