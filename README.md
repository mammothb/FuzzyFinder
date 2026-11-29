# FuzzyFinder

C# fuzzy finding library, with an embeddable terminal UI. **Work in progress.**

The primary deliverable is the library: `FuzzyFinder` does fuzzy matching and ranking with
no dependencies. `FuzzyFinder.Tui` is an optional package that embeds a selection UI into
your app.

See [PROPOSAL-fuzzy-lib.md](PROPOSAL-fuzzy-lib.md) for the design and the planned milestones.

## Packages

| Package | Contents | Status |
| --- | --- | --- |
| `FuzzyFinder` | matching + ranking library | planned (M1) |
| `FuzzyFinder.Tui` | embeddable selection UI | planned (M3) |
| `FuzzyFinder.Cli` | optional console tool | planned (M4, optional) |

`0.0.1` is published as an empty placeholder to reserve the package ID.

## Layout

```
src/FuzzyFinder/          # package FuzzyFinder
src/FuzzyFinder.Tui/      # package FuzzyFinder.Tui
tests/FuzzyFinder.Tests/
tests/FuzzyFinder.Tui.Tests/
```

A `src/FuzzyFinder.Cli/` console tool may be added later; it is a thin shell over the two
libraries.

## Build

```bash
make              # restore → build (Release) → test → pack
make test         # test only
make pack         # full pipeline, output to ./nupkgs/
```

## License

[MIT](LICENSE) — see [NOTICE](NOTICE) for third-party attributions.
