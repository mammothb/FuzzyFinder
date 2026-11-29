# FuzzyFinder

C# fuzzy finding library, with an embeddable terminal UI. **Work in progress.**

One package: `FuzzyFinder` — the matching + ranking library, plus an embeddable selection
UI (namespace `FuzzyFinder.Tui`) once it lands.

Runtime dependency: [Terminal.Gui](https://github.com/tui-cs/Terminal.Gui) (MIT), used by the
TUI.

See [PROPOSAL-fuzzy-lib.md](PROPOSAL-fuzzy-lib.md) for the design and the planned milestones.

## Packages

| Package | Contents | Status |
| --- | --- | --- |
| `FuzzyFinder` | matching + ranking library, embeddable TUI | planned (M1 matcher, M3 TUI) |

`0.0.1` is published as an empty placeholder to reserve the package ID.

The optional `fuzzy` console tool is **not** a NuGet package — it ships as self-contained
binaries in GitHub releases, so `FuzzyFinder` stays the only package on nuget.org.

## Layout

```
FuzzyFinder/          # the library — package and assembly FuzzyFinder
FuzzyFinder.Tests/    # tests, mirroring the library
```

Source layout inside the library:

```
FuzzyFinder/
├── FuzzyOptions.cs, FuzzyMatcher.cs, MatchResult.cs   # namespace FuzzyFinder
├── Ranking/                                             # namespace FuzzyFinder
└── Tui/                                                 # namespace FuzzyFinder.Tui
```

A `FuzzyFinder.Cli/` console tool may be added later; it is a thin shell over the library.

## Build

```bash
make              # restore → build (Release) → test → pack
make test         # test only
make pack         # full pipeline, output to ./nupkgs/
```

## License

[MIT](LICENSE) — see [NOTICE](NOTICE) for third-party attributions.
