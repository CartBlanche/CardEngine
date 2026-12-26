<p align="center"><img alt="The CardEngine start-up animation: four cards fan out, flip to spell C A R D, and Engine appears" src="docs/intro.gif" width="720"></p>

# CardEngine

A small [MonoGame](https://monogame.net) engine for card games: cards, hands and decks, players and rules, an animated table, shuffle and flip animations, a card renderer with lean and foil effects, themes, a screen manager, menus, toasts, achievements and an optional LAN session layer. It grew out of the XNA Card Game Starter Kit and now carries several games, and it is meant for future ones.

Status: **1.0.0-preview.2**, not published yet. Verified on Desktop; Blackjack also has Android, iOS and Windows heads.

## Games using CardEngine

| Game | Notes |
|---|---|
| **Blackjack** | The reference game, up to 5 seats with LAN play and six table themes. Lives in [CartBlanche/MonoGame-Samples](https://github.com/CartBlanche/MonoGame-Samples/tree/main/Blackjack). |
| **Blank** | The empty starting point for a new card game. It lives in this repo, in [`Samples/Blank`](Samples/Blank). |
| **Nine Card Trick** | A quick browser demo: the riffle shuffle, the deal animations and the foil reveal ([play it on itch.io](https://softsavage.itch.io/nine-card-trick)). Build it yourself with the [tutorial](docs/tutorials/01_MagicTrick_NineCardTrick.md). |
| **Gin Rummy** | You against two Renaissance painters or Ninja Turtles: melds, knocking and Gin, touch and mouse, with the same riffle shuffle and deal animations ([play it on itch.io](https://softsavage.itch.io/gin-rummy/)). Build it yourself with the [tutorial](docs/tutorials/02_GinRummy.md). |
| **Warlords** | A card battler with 3D card quads, in development ([CartBlanche/Warlords](https://github.com/CartBlanche/Warlords)). |
| **Royal Flush Rush** | A poker grid game ([itch.io](https://softsavage.itch.io/royal-flush-rush), [CartBlanche/RoyalFlushRush](https://github.com/CartBlanche/RoyalFlushRush)). It keeps its own foil shader for the grid. |

Made a game with CardEngine? Open a pull request adding it to this table.

## What's in it

| Package / project | What it is |
|---|---|
| `CartBlanche.CardEngine` (`1-Framework`) | The card game framework. Namespace `CardEngine`. |
| `CartBlanche.CardEngine.Core` (`2-Core`) | Screens, audio, toasts, session plumbing and the start-up intro. Namespace `CardEngine.Core`. References `MonoGame.Xna.Framework.Net`. |
| `Tests/CardEngine.Tests` | xUnit tests. |
| `2-Core/Content` | The engine's shader, intro font and default fonts and images, built by the game's content pipeline. |

### In the framework (`1-Framework`)

- **Cards and rules**: `CardsGame`, `CardPacket` (the deck), `Hand`, `TraditionalCard`, `Player`, `GameRule` and `GameTable`. A game derives its own and adds its rules.
- **Animated components**: `AnimatedGameComponent` and friends (move, scale, rotate, flip and frame-set animations), `AnimatedHandGameComponent`, and the riffle and overhand shuffles.
- **Card drawing**: `CardQuadDrawer` draws a card as a perspective quad that lifts off the table, leans, sways, carries a foil sheen and can burn away, with a soft shadow. `CardMotion` is the same geometry as plain arithmetic, so it is tested headless. `CardFaceBaker` and `CardGlyphSet` compose card faces from glyph textures. Without the shader a card is drawn flat.
- **Input**: `InputState`, `PointerTracker` (mouse and touch as one pointer) and `PointerGestureRecognizer` (click, double-click, drag, long-press).
- **Themes**: `UiPalette`, `UiTheme`, `UiThemeCatalog` and the painters for buttons, panels and backdrops. A game registers its table themes and the engine draws with them.
- **Utilities**: `Spring`, `MathUtility`, `UIUtility`, fonts by role (`IFontProvider`) and `StampFx`.

### In Core (`2-Core`)

- **Screens**: `ScreenManager`, `GameScreen`, `MenuScreen`, `MenuEntry`, `MessageBoxScreen`, `PauseScreen`, `BackgroundScreen`, `AboutScreen`, an achievements screen base and a toast notification manager (see [TOAST_SYSTEM.md](2-Core/Screens/TOAST_SYSTEM.md)).
- **Intro**: `CardEngineIntroScreen` plays the CardEngine start-up animation, then runs the game's first screens (see below).
- **Sessions**: `NetworkSessionComponent` and `SessionEndPolicy` (what a client does when the host leaves or goes silent).
- **Audio**: `AudioManager` for music and sound effects with volume callbacks.

The engine has no player-visible text of its own: each game supplies its strings and languages.

## The Intro

Every game that uses CardEngine opens with the same animation, so it is changed here once. Four face-down cards sit fanned in the top third of a green table. One after another they travel to a row and flip to spell C, A, R, D, each caught by a gold glint that sweeps from its top left to its bottom right while the word *Engine* appears beneath, with the engine version in the corner. Any key, click or touch skips it.

```csharp
screenManager.AddScreen(new CardEngineIntroScreen(() => new GameScreen[]
{
    new BackgroundScreen(),
    new MainMenuScreen()
}), null);
```

For the full effect the game builds two engine files into its content (a `.mgcb` entry each, pointing at `2-Core/Content`):

| File | Build it as | Without it |
|---|---|---|
| `Shaders/CardQuad.fx` | `Shaders/Card` | cards are drawn flat: no flip, lean or glint |
| `Fonts/Intro/CardEngineIntro.spritefont` | `Fonts/CardEngineIntro` | the subtitle is a scaled-up bold font and looks soft |

```
#begin ../CardEngine/2-Core/Content/Shaders/CardQuad.fx
/importer:EffectImporter
/processor:EffectProcessor
/processorParam:DebugMode=Auto
/build:../CardEngine/2-Core/Content/Shaders/CardQuad.fx;Shaders/Card.fx
```

Under Blackjack a debug build replays the intro with **F2** on the main menu.

## Using it

The engine does not bring a MonoGame platform package with it. Your game head references its own.

```xml
<ItemGroup>
  <PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.*" />       <!-- or your platform's -->
  <PackageReference Include="MonoGame.Content.Builder.Task" Version="3.8.*" />
  <PackageReference Include="CartBlanche.CardEngine" Version="1.0.0-preview.2" />
  <PackageReference Include="CartBlanche.CardEngine.Core" Version="1.0.0-preview.2" />
</ItemGroup>
```

The packages go to this account's GitHub Packages feed (`https://nuget.pkg.github.com/CartBlanche/index.json`) and need a token with `read:packages` to restore. Until the first release, use the project references below.

Then:

1. Derive your game from `CardsGame` and your table from `GameTable`.
2. Add `Player` classes and any `GameRule`s your game needs.
3. Start with `CardEngineIntroScreen`, then your menu, and build the two intro files into your content.

### Working on the engine and a game together

Clone this repo next to your game (`CartBlanche/CardEngine` beside `CartBlanche/MyGame`) and reference the projects instead of the packages. Blackjack, Warlords and Royal Flush Rush all do this with relative paths, for example `..\..\..\CardEngine\1-Framework\CardEngine.csproj`; Blank sits inside this repo and references the projects directly.

## Build and test

```bash
dotnet build CardEngine.slnx
dotnet test CardEngine.slnx
dotnet pack CardEngine.slnx -c Release -o nupkgs
```

CI (`.github/workflows/nuget.yml`, the same file VectorEngine uses) builds and tests on Linux, Windows and macOS, packs on every push, and publishes to GitHub Packages when you push a `v*` tag such as `v1.0.0-preview.2`. The package version is `<Version>` in `Directory.Build.props`; a normal build adds a date stamp.

## Known gaps

- Not published yet: the first release is still to do.
- The packages contain the code only. The shader, fonts and images in `2-Core/Content` are built from this repo by each game; shipping them inside the package, as VectorEngine does, is planned.
- Verified on Desktop only; the Android, iOS and Windows heads are not tested after every change.
- The intro's big letters are drawn from strokes, so they are sans-serif.
- Royal Flush Rush keeps its own foil shader for its grid; the engine's glint is the quad drawer's.

## License

[Microsoft Public License (MS-PL)](LICENSE). CardEngine began as code from the XNA Card Game Starter Kit, which is under the same licence.
