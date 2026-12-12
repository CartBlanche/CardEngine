# Tutorial: Building the Nine Card Trick

## Overview

This tutorial walks you through building a classic 9-card magic trick, the kind that always fools people because it's based on pure maths, not sleight of hand. Along the way, you'll learn how to extend the CardEngine framework with:

- Custom game logic by extending `CardsGame`
- Game rules that respond to player actions
- State machines for controlling game flow
- Card animations and positioning, including the engine's riffle shuffle and its stock deal animation (and how a game swaps in its own)
- The engine's card effects: a card that grows and carries a foil sheen
- A clickable UI that works with mouse, touch and gamepad
- Single-player gameplay
- Giving the game its own name, window title and icon (and, in the Extras, running it in the browser and publishing it to itch.io)

If you're new to MonoGame and card game frameworks, this is a great starting point. It's short enough to complete in 2-3 hours but teaches solid patterns you'll reuse in bigger games.

**Framework note:** The snippets below target the CardEngine and CardEngine.Core API in this repo.
**Host note:** Start from the Blank sample (`Samples/Blank` in the CardEngine repo), copy it to a sibling folder named `Samples/MagicTrick`, and follow this tutorial from there. The completed code compiles against the current CardEngine.

**Difficulty:** Beginner | **Time:** 2-3 hours

---

## The Magic Trick Explained

### How It Works

The 9-Card Mind Reader is a classic maths card trick:

1. **Setup:** Lay out 9 cards face-up in a 3x3 grid
2. **Selection:** The spectator (player) mentally selects one card
3. **Reveal Phase 1:** The magician picks up the cards in 3 columns and asks "Which pile is your card in?"
4. **Rearrange:** The magician places the selected pile in the middle and lays out the cards again in 3 columns
5. **Reveal Phase 2:** The magician asks again "Which pile?"
6. **Final Reveal:** The magician dramatically reveals the middle card - which is always the selected card!

### How the Magic Works

Honestly, it's not magic, it's maths. Put the selected pile in the middle twice, and the card mathematically ends up at the centre position (index 4). Once you understand this, you can impress anyone and explain how the code makes it happen.

---

## Part 1: Project Structure Setup

### Step 1.1: Copy the Blank Template and Rename It

Start by copying the Blank sample to a sibling folder and renaming it to `MagicTrick`. Keep it inside `Samples/`: the project references reach the engine with relative paths, so the copy must sit at the same depth as Blank.

```bash
cp -R Samples/Blank Samples/MagicTrick
```

All the new code lives in a `MagicTrick` folder inside the copy's `Core` project, organised like this:

```
Samples/MagicTrick/Core/MagicTrick/
├── Core/
│   ├── MagicTrickCardGame.cs
│   ├── MagicTrickGameState.cs
│   └── Screens/
│       └── MagicTrickGameplayScreen.cs
├── Players/
│   └── MagicTrickPlayer.cs
├── Rules/
│   ├── CardSelectionRule.cs
│   └── RevealRule.cs
└── UI/
    ├── PileSelector.cs
    └── RevealOverlay.cs
```

Create the folders:

```bash
mkdir -p Samples/MagicTrick/Core/MagicTrick/Core/Screens
mkdir -p Samples/MagicTrick/Core/MagicTrick/Players
mkdir -p Samples/MagicTrick/Core/MagicTrick/Rules
mkdir -p Samples/MagicTrick/Core/MagicTrick/UI
```

The three circles above the columns are a small component we write ourselves in Step 4.3. It reads the engine's unified input (`InputState`), so the same code serves mouse, touch and gamepad.

### Step 1.2: Card Art Comes with CardEngine

Nothing to copy. Blank already references the 54 card faces, the two card backs and the Velvet Noir table from `2-Core/Content/Images`, and `BlankGame` selects the built-in `UiTheme.VelvetNoir`. `CardsGame.LoadContent()` loads the cards and `GameTable` draws the table.

The game below uses the `"Blue"` theme, which selects `CardBack_Blue.png`.

### Step 1.3: A Map of the Engine

Before writing code, here are the handful of CardEngine types this tutorial uses, and what each one is for. You will meet every one of them again, so treat this as a map to come back to.

| Type | What it is | Where this game uses it |
|------|------------|-------------------------|
| `CardsGame` | The base class of every game. It owns the players, the deck (`dealer`), the list of rules and the game loop. | `MagicTrickCardGame` inherits from it |
| `TraditionalCard` | One playing card: a suit and a value. It holds no position and no picture. | The nine cards on the table |
| `CardPacket` and `Hand` | A pile of cards. The `dealer` is a `CardPacket` (the deck); a `Hand` is a pile a player or the table holds. A card is in exactly one pile at a time. | The deck, and the nine table cards |
| `Player` | A named participant with a `Hand`. | `MagicTrickPlayer` |
| `GameRule` | A small class whose `Check()` runs every frame and fires an event when its condition is met. | `CardSelectionRule`, `RevealRule` |
| `AnimatedCardsGameComponent` | The picture of one card on screen: position, rotation, face up or down, and animations. This is a MonoGame component, separate from the `TraditionalCard` it shows. | One per table card |
| `ICardDealAnimation` | How a card flies out of the deck, lands and flips. | `DealAnimation.Deal` and `Collect` |
| `RiffleShuffleAnimation` | The shuffle you see (the order of the cards is decided separately, by `CardPacket.Shuffle`). | The start of every trick |
| `InputState` | One place to ask about mouse, touch, keyboard and gamepad. | `PileSelector` |
| `ScreenManager` and `GameScreen` | The stack of screens (intro, menu, game, pause). | `MagicTrickGameplayScreen` |

Keep one idea in mind throughout: **the model and the picture are separate.** A `TraditionalCard` in a `Hand` is the model (what the rules look at). An `AnimatedCardsGameComponent` is the picture (what the player sees). The game keeps the two in step: when it moves a card in the model, it also animates the picture.

---

## Part 2: Define Game State

### Step 2.1: Create the Game State Enum

The trick flows through distinct phases (dealing → selecting → rearranging → revealing). A state enum keeps things organised and makes the code easy to follow.

**Create:** `Samples/MagicTrick/Core/MagicTrick/Core/MagicTrickGameState.cs`

```csharp
namespace MagicTrick
{
    public enum MagicTrickGameState
    {
        Dealing,              // Deal 9 cards to table
        PlayerSelecting,      // Player picks a card mentally
        FirstPileSelection,   // First "which pile?" question
        FirstRearrange,       // Rearrange after first selection
        SecondPileSelection,  // Second "which pile?" question
        SecondRearrange,      // Final rearrangement
        Revealing,            // Show the selected card
        Complete              // Trick done, show result
    }
}
```

Each state handles one phase of the trick. This keeps the update loop simple and makes it trivial to add animations or UI changes specific to each phase.

---

## Part 3: Create the Player Class

### Step 3.1: Define MagicTrickPlayer

Keep this simple. The player just needs to track which pile they picked.

**Create:** `Samples/MagicTrick/Core/MagicTrick/Players/MagicTrickPlayer.cs`

```csharp
using CardEngine;

namespace MagicTrick
{
    public class MagicTrickPlayer : Player
    {
        public int SelectedPile { get; set; }     // Which pile (0, 1, or 2)
        public bool HasSelected { get; set; }     // Did they pick one yet?

        public MagicTrickPlayer(string name, CardsGame game)
            : base(name, game)
        {
            SelectedPile = -1;
            HasSelected = false;
        }

        public void ResetSelection()
        {
            SelectedPile = -1;
            HasSelected = false;
        }
    }
}
```

That's it. We inherit from `Player` (which gives us Name, Game, Hand), track their selection, and reset for new rounds.

---

## Part 4: Create Game Rules

> **About compiling.** The rules and the pile selector below refer to `MagicTrickCardGame`, which you write in Part 5. The project will not build cleanly until Part 5 is in place, so do not worry about red squiggles yet. Type the files in order, and build for the first time at the start of Part 7.

A **rule**, in CardEngine, is a tiny class that watches the game and tells you when something has happened. It does not change the game itself: it raises an event, and the game decides what to do about it. That keeps "what happened" and "what we do about it" in different places.

### Step 4.1: Card Selection Rule

This rule watches for the player's pile selection and fires an event when they pick one. The game loop will respond to that event and rearrange the cards.

**Create:** `Samples/MagicTrick/Core/MagicTrick/Rules/CardSelectionRule.cs`

```csharp
using System;
using CardEngine;

namespace MagicTrick
{
    public class CardSelectionEventArgs : EventArgs
    {
        public MagicTrickPlayer Player { get; set; }
        public int SelectedPile { get; set; }
    }

    public class CardSelectionRule : GameRule
    {
        private readonly MagicTrickPlayer player;
        private bool previousHasSelected;

        public CardSelectionRule(MagicTrickPlayer player)
        {
            this.player = player;
            this.previousHasSelected = false;
        }

        public override void Check()
        {
            // Fire event only on the transition from not-selected to selected
            if (player.HasSelected && !previousHasSelected)
            {
                previousHasSelected = true;
                FireRuleMatch(new CardSelectionEventArgs
                {
                    Player = player,
                    SelectedPile = player.SelectedPile
                });
            }

            // Reset tracking for the next selection
            if (!player.HasSelected)
                previousHasSelected = false;
        }
    }
}
```

The key trick here: we track the *previous* state and only fire the event when HasSelected changes from false → true. This prevents firing multiple times if the player's selection stays the same.

### Step 4.2: Reveal Rule

This fires when the game is ready to reveal. The magic happens here - we know the selected card is always at position 4 (the centre).

**Create:** `Samples/MagicTrick/Core/MagicTrick/Rules/RevealRule.cs`

```csharp
using System;
using CardEngine;

namespace MagicTrick
{
    public class RevealEventArgs : EventArgs
    {
        public TraditionalCard RevealedCard { get; set; }
    }

    public class RevealRule : GameRule
    {
        private readonly MagicTrickCardGame game;
        private bool hasRevealed;

        public RevealRule(MagicTrickCardGame game)
        {
            this.game = game;
            this.hasRevealed = false;
        }

        public override void Check()
        {
            if (game.State == MagicTrickGameState.Revealing && !hasRevealed)
            {
                hasRevealed = true;

                // The selected card is always at index 4 after two rearrangements
                if (game.TableCards.Count >= 5)
                {
                    FireRuleMatch(new RevealEventArgs
                    {
                        RevealedCard = game.TableCards[4]
                    });
                }
            }

            if (game.State == MagicTrickGameState.Dealing)
                hasRevealed = false;
        }
    }
}
```

Notice the one-shot pattern: `hasRevealed` ensures we only fire once per reveal phase. We reset when dealing starts again.

### Step 4.3: The Pile Selector

Instead of buttons, the player picks a column by clicking one of three circles drawn above the columns. `PileSelector` is a small `DrawableGameComponent` that handles every input device:

| Device | How it picks |
|--------|--------------|
| Mouse | Hover brightens a circle; press (it fills in) and release on the same circle picks it |
| Touch | Tap a circle. The hit area is larger than the drawn circle, so a finger does not have to be exact |
| Gamepad | D-pad or left stick moves a focus ring; **A** confirms |
| Keyboard | Left and Right arrows move the focus ring; Enter or Space confirms |

Mouse and touch both come from `InputState.PointerPressed` / `PointerReleased` (one pointer, in game coordinates), so there is no separate mobile code path. The gamepad needs no on-screen cursor: the focus ring shows which circle is chosen. The first **A** press only reveals the ring, so a stray press never picks a column.

**Create:** `Samples/MagicTrick/Core/MagicTrick/UI/PileSelector.cs`

```csharp
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using CardEngine;
using CardEngine.Core;

namespace MagicTrick
{
    public class PileSelector : DrawableGameComponent
    {
        private const int Radius = 22;        // drawn radius, in game pixels
        private const int TouchRadius = 48;   // hit radius for a finger
        private const int MouseRadius = 30;   // hit radius for the mouse
        private const int TextureSize = 128;

        private readonly ScreenManager screenManager;
        private readonly InputState input;
        private readonly Vector2[] centres;
        private Texture2D disc, ring;

        private int hover = -1, pressed = -1, focus = 1;
        private bool showFocus, armed;
        private Vector2 lastPointer;
        private float time;

        /// <summary>Raised with the column index (0, 1 or 2) when the player picks one.</summary>
        public event Action<int> PileChosen;

        public PileSelector(Game game, ScreenManager screenManager, Vector2[] centres)
            : base(game)
        {
            this.screenManager = screenManager;
            this.input = screenManager.InputState;
            this.centres = centres;
            DrawOrder = 10;
            Visible = false;
        }

        protected override void LoadContent()
        {
            // A soft-edged disc and ring, generated once so the game needs no extra art.
            // Colours are premultiplied, which is what SpriteBatch expects.
            disc = CreateCircle(0f, 1f);
            ring = CreateCircle(0.8f, 1f);
            base.LoadContent();
        }

        private Texture2D CreateCircle(float innerRadius, float outerRadius)
        {
            var texture = new Texture2D(GraphicsDevice, TextureSize, TextureSize);
            var pixels = new Color[TextureSize * TextureSize];
            float c = (TextureSize - 1) / 2f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float d = MathF.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (TextureSize / 2f);
                    float edge = 1.5f / (TextureSize / 2f);
                    float a = MathHelper.Clamp((outerRadius - d) / edge, 0f, 1f)
                            * (innerRadius <= 0f ? 1f : MathHelper.Clamp((d - innerRadius) / edge, 0f, 1f));
                    pixels[y * TextureSize + x] = Color.White * a;
                }
            }
            texture.SetData(pixels);
            return texture;
        }

        public override void Update(GameTime gameTime)
        {
            if (!Visible) { armed = false; return; }

            time += (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Ignore the frame the circles appear, so the click that got us here
            // is not also read as a pick. Start with the ring shown if a pad is plugged in.
            if (!armed)
            {
                armed = true;
                showFocus = input.CurrentGamePadStates[0].IsConnected;
                lastPointer = input.PointerPosition;
                pressed = -1;
                return;
            }

            // Mouse and touch: one unified pointer.
            Vector2 pointer = input.PointerPosition;
            bool touch = input.PointerSource == PointerSource.Touch;
            int hitRadius = touch ? TouchRadius : MouseRadius;

            hover = touch ? -1 : HitTest(pointer, hitRadius);
            if (pointer != lastPointer) { showFocus = false; lastPointer = pointer; }

            if (input.PointerPressed)
            {
                showFocus = false;
                pressed = HitTest(input.PointerPressPosition, hitRadius);
            }
            if (input.PointerReleased)
            {
                int released = HitTest(input.PointerReleasePosition, hitRadius);
                if (released >= 0 && released == pressed) { Choose(released); return; }
                pressed = -1;
            }

            // Gamepad and keyboard: Left/Right move the focus ring, A/Enter/Space confirms.
            PlayerIndex who;
            if (input.IsNewKeyPress(Keys.Left, null, out who)
                || input.IsNewButtonPress(Buttons.DPadLeft, null, out who)
                || input.IsNewButtonPress(Buttons.LeftThumbstickLeft, null, out who))
                MoveFocus(-1);
            else if (input.IsNewKeyPress(Keys.Right, null, out who)
                || input.IsNewButtonPress(Buttons.DPadRight, null, out who)
                || input.IsNewButtonPress(Buttons.LeftThumbstickRight, null, out who))
                MoveFocus(1);
            else if (input.IsMenuSelect(null, out who))
            {
                if (showFocus) Choose(focus);
                else showFocus = true;   // the first press just shows the ring
            }
        }

        private void MoveFocus(int step)
        {
            if (!showFocus) { showFocus = true; return; }   // first press shows the ring
            focus = Math.Clamp(focus + step, 0, centres.Length - 1);
        }

        private int HitTest(Vector2 point, int radius)
        {
            for (int i = 0; i < centres.Length; i++)
                if (Vector2.DistanceSquared(point, centres[i]) <= radius * radius)
                    return i;
            return -1;
        }

        private void Choose(int index)
        {
            pressed = -1;
            PileChosen?.Invoke(index);
        }

        public override void Draw(GameTime gameTime)
        {
            if (!Visible || disc == null) return;

            UiPalette palette = UiThemeCatalog.Current.Palette;
            float pulse = 1f + 0.05f * MathF.Sin(time * 4f);
            Vector2 origin = new Vector2(TextureSize / 2f);
            float unit = Radius * 2f / TextureSize;

            SpriteBatch spriteBatch = screenManager.SpriteBatch;
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null,
                screenManager.GlobalTransformation);

            for (int i = 0; i < centres.Length; i++)
            {
                bool hot = i == hover || (showFocus && i == focus);
                float size = unit * pulse;

                // A hollow ring; it only fills in while the player is pressing it
                spriteBatch.Draw(ring, centres[i], null, hot ? palette.Highlight : palette.Accent, 0f, origin,
                    size, SpriteEffects.None, 0f);
                if (i == pressed)
                    spriteBatch.Draw(disc, centres[i], null, palette.Accent, 0f, origin,
                        size, SpriteEffects.None, 0f);

                // Gamepad and keyboard focus: a second ring around the chosen circle
                if (showFocus && i == focus)
                    spriteBatch.Draw(ring, centres[i], null, palette.Highlight, 0f, origin,
                        unit * 1.4f, SpriteEffects.None, 0f);
            }

            spriteBatch.End();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { disc?.Dispose(); ring?.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
```

Why the extra `armed` frame? The player taps **Continue** (anywhere on screen) and the state changes to pile selection in the same update. Without the skip, a tap that happens to land over a circle could be read as a pick straight away.

---

---

## Part 5: Create the Main Game Class

### Step 5.1: MagicTrickCardGame - Part 1 (Fields and Constructor)

Now for the main game class. This is where everything comes together. We'll build it in chunks to keep it manageable.

**Create:** `Samples/MagicTrick/Core/MagicTrick/Core/MagicTrickCardGame.cs`

```csharp
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using CardEngine;
using CardEngine.Core;
using CardEngine.Fx;

namespace MagicTrick
{
    public class MagicTrickCardGame : CardsGame
    {
        #region Fields

        private MagicTrickGameState currentState;
        public MagicTrickGameState State
        {
            get { return currentState; }
            set { currentState = value; }
        }

        public List<TraditionalCard> TableCards { get; private set; }
        private List<AnimatedCardsGameComponent> animatedCards;

        // The three circles above the columns
        private PileSelector pileSelector;

        // Game pieces
        private MagicTrickPlayer player;
        private CardSelectionRule cardSelectionRule;
        private RevealRule revealRule;

        // Display
        private string instructionText;
        private Vector2 instructionPosition;
        private SpriteFont instructionFont;
        private ScreenManager screenManager;

        // Layout
        private const int CardsPerRow = 3;
        private const int TotalCards = 9;
        private const float CardSpacingX = 120f;
        private const float CardSpacingY = 160f;
        private Vector2 gridStartPosition;

        // State transitions
        private float stateTransitionTimer, stateTransitionDelay;
        private MagicTrickGameState nextState;
        private bool waitingForStateTransition;

        // The reveal: the chosen card grows and a foil sheen sweeps across it (see Step 5.7)
        private const float GrowTime = 0.9f;      // seconds to grow
        private const float SweepTime = 0.8f;     // seconds for the foil to cross the card
        private const float RevealScale = 1.5f;   // how much bigger the card grows (the art is small, so more looks soft)
        private CardQuadDrawer revealDrawer;
        private readonly CardPose revealPose = new CardPose();
        private readonly CardDrawEffects revealEffects = new CardDrawEffects();
        private Action endBatch, beginBatch;
        private Texture2D revealFace;
        private Vector2 revealCentre;
        private float revealTime = -1f;           // below zero means no reveal is running

        // Dealing: the deck sits to the left of the grid
        private const float RowStagger = 0.55f;    // seconds between one row and the next
        private const float ColumnStagger = 0.14f; // seconds between cards in a row: a wave across each row
        private Vector2 deckPosition;
        private Action pendingAction;
        private float actionTimer, actionDelay;

        #endregion

        #region Constructor

        public MagicTrickCardGame(GameTable gameTable, ScreenManager screenManager)
            : base(1, 0, CardSuit.AllSuits, CardEngine.CardValue.NonJokers, 1, 1, gameTable, "Blue", screenManager.Game)
        {
            this.screenManager = screenManager;
            TableCards = new List<TraditionalCard>();
            animatedCards = new List<AnimatedCardsGameComponent>();
            instructionText = "";
        }

        public void Initialize()
        {
            int screenWidth = screenManager.SafeArea.Width;
            int screenHeight = screenManager.SafeArea.Height;

            gridStartPosition = new Vector2(
                (screenWidth - (CardSpacingX * (CardsPerRow - 1))) / 2 - 50,
                100
            );

            // Bottom of the screen: the card grid fills the middle, and the text stays legible
            instructionPosition = new Vector2(screenWidth / 2, screenHeight - 170);
            // The deck sits to the left of the grid, level with the middle row
            deckPosition = gridStartPosition + new Vector2(-300f, CardSpacingY);
            currentState = MagicTrickGameState.Dealing;
        }

        public void LoadContent()
        {
            base.LoadContent();

            instructionFont = screenManager.Font;
            InputState input = screenManager.InputState;

            // Three circles, one centred above each column of cards. A card sprite is 80 x 106 and
            // is drawn from its centre, scaled up by CardDrawScaleMultiplier, so work out where
            // the top of a card ends up and put the circles just above it.
            float cardTop = gridStartPosition.Y + 53f - 53f * AnimationConstants.CardDrawScaleMultiplier;
            var centres = new Vector2[CardsPerRow];
            for (int col = 0; col < CardsPerRow; col++)
                centres[col] = new Vector2(gridStartPosition.X + col * CardSpacingX + 40f, cardTop - 38f);

            pileSelector = new PileSelector(Game, screenManager, centres);
            pileSelector.PileChosen += SelectPile;
            Game.Components.Add(pileSelector);

            // The reveal draws a card as a perspective quad through the engine's card shader.
            // Blank already builds it as "Shaders/Card". Without it the card still grows, just without foil.
            Effect cardEffect = null;
            try { cardEffect = Game.Content.Load<Effect>("Shaders/Card"); }
            catch (ContentLoadException) { }
            revealDrawer = new CardQuadDrawer(Game.GraphicsDevice, screenManager.SpriteBatch, cardEffect);

            // Created once, so drawing never allocates
            endBatch = () => screenManager.SpriteBatch.End();
            beginBatch = () => screenManager.SpriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null,
                screenManager.GlobalTransformation);

            // The grown card must draw on top of the other eight, which are components themselves.
            // A component with a high DrawOrder is drawn last (see Step 5.7).
            Game.Components.Add(new RevealOverlay(Game, DrawReveal));
        }

        #endregion
```

### Step 5.2: MagicTrickCardGame - Part 2 (Player Management)

Next, add methods to register the player and initialize rules:

```csharp
        public override void AddPlayer(Player newPlayer)
        {
            if (!(newPlayer is MagicTrickPlayer))
                throw new ArgumentException("Expected MagicTrickPlayer");

            if (players.Count >= MaximumPlayers)
                throw new InvalidOperationException("Maximum players reached.");

            players.Add(newPlayer);
            player = (MagicTrickPlayer)newPlayer;

            // Set up rules now that we have a player
            cardSelectionRule = new CardSelectionRule(player);
            cardSelectionRule.RuleMatch += CardSelectionRule_RuleMatch;
            rules.Add(cardSelectionRule);

            revealRule = new RevealRule(this);
            revealRule.RuleMatch += RevealRule_RuleMatch;
            rules.Add(revealRule);
        }

        public override Player GetCurrentPlayer() => player;
```

**Key Points:**
- Validates player type
- Initializes rules after player is added (rules need player reference)
- Wires up rule event handlers

### Step 5.3: MagicTrickCardGame - Part 3 (Card Dealing & Rearranging)

Now the fun part: dealing cards and rearranging them. Nothing here just appears. The deck is shuffled with the engine's riffle animation, the nine cards then fly out of it and flip face up as a wave (row by row, left to right inside each row), and every rearrange is another wave. `DealAnimation.Deal` and `DealAnimation.Collect` are explained right after this code, in Step 5.8.

```csharp
        /// <summary>The top left of a card in the 3 x 3 grid.</summary>
        private Vector2 GridPosition(int index) =>
            gridStartPosition + new Vector2((index % CardsPerRow) * CardSpacingX, (index / CardsPerRow) * CardSpacingY);

        /// <summary>
        /// Shuffles, with the engine's riffle animation, then deals the nine cards.
        /// </summary>
        public override void Deal()
        {
            ClearTable();
            dealer.Shuffle();

            // The riffle shuffles up to 52 cards, drawn at the deck's position
            var deckCards = new List<TraditionalCard>();
            for (int i = 0; i < dealer.Count && i < 52; i++)
                deckCards.Add(dealer[i]);

            var shuffle = new RiffleShuffleAnimation(this, deckPosition + new Vector2(40f, 53f),
                TimeSpan.FromSeconds(1.0), new Vector2(100f, 132f))
            {
                SplitDistance = 90f,
                CascadeHeight = 40f
            };
            shuffle.OnAnimationComplete = DealCards;

            Game.Components.Add(new ShuffleAnimationComponent(Game, shuffle, deckCards,
                screenManager.SpriteBatch, screenManager.GlobalTransformation));
        }

        /// <summary>
        /// Deals the nine cards from the deck, one after another, each flipping face up as it lands.
        /// </summary>
        private void DealCards()
        {
            TimeSpan finished = TimeSpan.Zero;
            for (int i = 0; i < TotalCards; i++)
            {
                TraditionalCard card = dealer[i];
                TableCards.Add(card);

                var animatedCard = new AnimatedCardsGameComponent(
                    card, this, screenManager.SpriteBatch, screenManager.GlobalTransformation);

                // DealAnimation is the engine's stock deal unless the game sets its own: hidden at the deck, swoops to its place, then flips face up
                finished = DealAnimation.Deal(animatedCard, deckPosition, GridPosition(i),
                    TimeSpan.FromSeconds((i / CardsPerRow) * RowStagger + (i % CardsPerRow) * ColumnStagger));

                animatedCards.Add(animatedCard);
                Game.Components.Add(animatedCard);
            }

            ScheduleStateTransition(MagicTrickGameState.PlayerSelecting, (float)finished.TotalMilliseconds + 300f);
        }

        private void ClearTable()
        {
            foreach (var card in animatedCards)
                Game.Components.Remove(card);
            animatedCards.Clear();
            TableCards.Clear();
            revealTime = -1f;   // stop any reveal from the last trick
        }

        /// <summary>
        /// Sweeps the nine cards back to the deck, face down, then starts a new trick.
        /// </summary>
        private void CollectCards()
        {
            revealTime = -1f;
            TimeSpan finished = TimeSpan.Zero;
            for (int i = 0; i < animatedCards.Count; i++)
            {
                animatedCards[i].Visible = true;   // the revealed card was hidden
                finished = DealAnimation.Collect(animatedCards[i], deckPosition,
                    TimeSpan.FromSeconds((i / CardsPerRow) * 0.25 + (i % CardsPerRow) * 0.08));
            }
            ScheduleAction(StartPlaying, (float)finished.TotalMilliseconds + 200f);
        }

        private void RearrangeCards(int selectedPile)
        {
            // Work out which old position each new position takes its card from.
            // Cards 0, 3, 6 are the left pile, 1, 4, 7 the middle one and 2, 5, 8 the right one.
            int[] order;
            if (selectedPile == 0)      order = new[] { 1, 4, 7, 0, 3, 6, 2, 5, 8 };
            else if (selectedPile == 1) order = new[] { 0, 3, 6, 1, 4, 7, 2, 5, 8 };
            else                        order = new[] { 0, 3, 6, 2, 5, 8, 1, 4, 7 };

            // Put the selected pile in the middle - this is the magic!
            // Dealing the piles back out in this order puts column c of the new grid from pile order[c].
            var newTable = new List<TraditionalCard>(TotalCards);
            var newAnimated = new List<AnimatedCardsGameComponent>(TotalCards);
            for (int i = 0; i < TotalCards; i++)
            {
                newTable.Add(TableCards[order[i]]);
                newAnimated.Add(animatedCards[order[i]]);
            }
            TableCards.Clear();
            TableCards.AddRange(newTable);
            animatedCards = newAnimated;

            // Each card swoops to its new place, one after another
            for (int i = 0; i < TotalCards; i++)
            {
                animatedCards[i].AddAnimation(new TransitionGameComponentAnimation(
                    animatedCards[i].CurrentPosition, GridPosition(i))
                {
                    StartDelay = TimeSpan.FromSeconds((i / CardsPerRow) * 0.2 + (i % CardsPerRow) * 0.08),
                    Duration = TimeSpan.FromSeconds(0.7)
                });
            }
        }
```

**Shuffling has two halves.** `dealer.Shuffle()` is the engine's `CardPacket` method: it puts the cards in a new random order straight away, in the model. `RiffleShuffleAnimation` only draws a shuffle; it never changes the order. The game does the real shuffle first, hands the already-shuffled cards to the animation, and deals when `OnAnimationComplete` fires. If you ever want a different look, such as `OverhandShuffleAnimation`, swap the animation and nothing else changes.

The key: `RearrangeCards()` does the maths. We split into 3 piles (by column), then place the selected pile in the middle of the new arrangement. Do this twice, and the selected card is guaranteed to be at index 4.

### Step 5.4: MagicTrickCardGame - Part 4 (Game Flow)

Now let's wire up the state machine and the input handling.

```csharp
        public override void StartPlaying()
        {
            currentState = MagicTrickGameState.Dealing;
            Deal();   // the shuffle animation deals the cards when it finishes
        }

        private void ScheduleStateTransition(MagicTrickGameState newState, float delayMs)
        {
            nextState = newState;
            stateTransitionDelay = delayMs;
            stateTransitionTimer = 0;
            waitingForStateTransition = true;
        }

        private void ScheduleAction(Action action, float delayMs)
        {
            pendingAction = action;
            actionDelay = delayMs;
            actionTimer = 0;
        }

        public void Update(GameTime gameTime)
        {
            if (pendingAction != null)
            {
                actionTimer += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
                if (actionTimer >= actionDelay)
                {
                    Action action = pendingAction;
                    pendingAction = null;
                    action();
                }
            }

            if (revealTime >= 0f)
                revealTime += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (waitingForStateTransition)
            {
                stateTransitionTimer += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
                if (stateTransitionTimer >= stateTransitionDelay)
                {
                    currentState = nextState;
                    waitingForStateTransition = false;
                }
            }

            CheckRules();
            UpdateUIForState();
            HandleConfirm();
        }

        /// <summary>
        /// Continue and New Trick have no buttons: a click, a tap or A / Enter / Space anywhere
        /// does the job, so the same code works with mouse, touch and gamepad.
        /// </summary>
        private void HandleConfirm()
        {
            InputState input = screenManager.InputState;
            PlayerIndex who;
            if (!(input.PointerReleased || input.IsMenuSelect(null, out who)))
                return;

            if (currentState == MagicTrickGameState.PlayerSelecting)
                currentState = MagicTrickGameState.FirstPileSelection;
            else if (currentState == MagicTrickGameState.Complete)
                NewTrick();
        }

        private void UpdateUIForState()
        {
            pileSelector.Visible = currentState == MagicTrickGameState.FirstPileSelection
                                || currentState == MagicTrickGameState.SecondPileSelection;

            switch (currentState)
            {
                case MagicTrickGameState.Dealing:
                    instructionText = "Watch carefully as the cards are dealt...";
                    break;
                case MagicTrickGameState.PlayerSelecting:
                    instructionText = "Mentally pick a card. Remember it!\nClick, tap or press A when ready.";
                    break;
                case MagicTrickGameState.FirstPileSelection:
                    instructionText = "Which column has your card?\nPick a circle (click, tap, or D-pad and A).";
                    break;
                case MagicTrickGameState.FirstRearrange:
                    instructionText = "Rearranging the cards...";
                    break;
                case MagicTrickGameState.SecondPileSelection:
                    instructionText = "Which column has your card now?\nPick a circle (click, tap, or D-pad and A).";
                    break;
                case MagicTrickGameState.SecondRearrange:
                    instructionText = "One final rearrangement...";
                    break;
                case MagicTrickGameState.Revealing:
                    instructionText = "Your card is...";
                    break;
                case MagicTrickGameState.Complete:
                    if (TableCards.Count >= 5)
                    {
                        TraditionalCard revealed = TableCards[4];
                        instructionText = $"It\'s the {revealed.Value} of {revealed.Type}s! Was I right?\nClick, tap or press A for a new trick.";
                    }
                    break;
            }
        }
```

### Step 5.5: MagicTrickCardGame - Part 5 (Event Handlers)

Wire up the pile selector and rule events:

```csharp
        private void SelectPile(int pileIndex)
        {
            player.SelectedPile = pileIndex;
            player.HasSelected = true;
        }

        private void NewTrick()
        {
            player.ResetSelection();
            currentState = MagicTrickGameState.Dealing;
            CollectCards();   // then StartPlaying() shuffles and deals again
        }

        private void CardSelectionRule_RuleMatch(object sender, EventArgs e)
        {
            var args = (CardSelectionEventArgs)e;

            if (currentState == MagicTrickGameState.FirstPileSelection)
            {
                currentState = MagicTrickGameState.FirstRearrange;
                RearrangeCards(args.SelectedPile);
                player.ResetSelection();
                ScheduleStateTransition(MagicTrickGameState.SecondPileSelection, 1900f);
            }
            else if (currentState == MagicTrickGameState.SecondPileSelection)
            {
                currentState = MagicTrickGameState.SecondRearrange;
                RearrangeCards(args.SelectedPile);
                ScheduleStateTransition(MagicTrickGameState.Revealing, 1900f);
            }
        }

        private void RevealRule_RuleMatch(object sender, EventArgs e)
        {
            StartReveal();

            // Pause on the reveal for two seconds, then move to Complete. The scheduled
            // transition runs inside Update, on the game thread (a Task.Delay would not).
            ScheduleStateTransition(MagicTrickGameState.Complete, 2000f);
        }
```

**Event Flow:**
1. Player picks a circle (click, tap or gamepad) → `PileSelector.PileChosen` → `SelectPile()` → Updates player state
2. `CardSelectionRule` detects state change → Fires `RuleMatch`
3. `CardSelectionRule_RuleMatch()` → Rearranges cards → Advances state
4. After 2 selections → `RevealRule` fires → Shows result

### Step 5.6: MagicTrickCardGame - Part 6 (Drawing & Utilities)

Almost done with the game class. Just need drawing and a utility method:

```csharp
        #region Drawing

        /// <summary>
        /// Draws the game
        /// </summary>
        public void Draw(GameTime gameTime)
        {
            // Draw instruction text
            if (!string.IsNullOrEmpty(instructionText) && instructionFont != null)
            {
                SpriteBatch spriteBatch = screenManager.SpriteBatch;

                if (spriteBatch != null)
                {
                    // Measure text for centring
                    Vector2 textSize = instructionFont.MeasureString(instructionText);
                    Vector2 centeredPosition = new Vector2(
                        instructionPosition.X - textSize.X / 2,
                        instructionPosition.Y
                    );

                    // Draw text with shadow for readability
                    spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null,
                        screenManager.GlobalTransformation);
                    spriteBatch.DrawString(instructionFont, instructionText,
                        centeredPosition + new Vector2(2, 2), Color.Black);
                    spriteBatch.DrawString(instructionFont, instructionText,
                        centeredPosition, Color.White);
                    spriteBatch.End();
                }
            }
        }


        /// <summary>
        /// Begins the reveal: the ordinary card is hidden and a bigger one is drawn in its place.
        /// </summary>
        private void StartReveal()
        {
            // The chosen card is at index 4 (the centre). Its face is already loaded by CardsGame.LoadContent().
            revealFace = cardsAssets[UIUtility.GetCardAssetName(TableCards[4])];

            // CurrentPosition is the top left of the 80 x 106 card sprite
            animatedCards[4].Visible = false;
            revealCentre = animatedCards[4].CurrentPosition + new Vector2(40f, 53f);
            revealTime = 0f;
        }

        /// <summary>
        /// Draws the revealed card: it grows, then a gold foil sheen sweeps across it from the top left
        /// to the bottom right while the card sways gently.
        /// </summary>
        private void DrawReveal()
        {
            if (revealTime < 0f || revealFace == null)
                return;

            // 1. Grow. The card sprite is 80 x 106 and is normally drawn 1.25 times bigger.
            float grow = Smooth(revealTime / GrowTime);
            float scale = AnimationConstants.CardDrawScaleMultiplier * MathHelper.Lerp(1f, RevealScale, grow);
            float width = 80f * scale, height = 106f * scale;
            var rect = new Rectangle((int)(revealCentre.X - width / 2f), (int)(revealCentre.Y - height / 2f),
                (int)width, (int)height);

            // 2. Lift. A card that rises off the table casts a longer shadow.
            revealPose.ExtraHeight = grow * 2f;

            // 3. Sway. Tilt is measured in half turns, so 0.18 is about 32 degrees. Once the card has grown it
            //    wobbles and settles, so the foil crosses a moving surface.
            float since = revealTime - GrowTime;
            float sway = since > 0f ? MathF.Exp(-since * 0.8f) * MathF.Sin(since * 5f) : 0f;
            revealPose.Snap(new Vector2(sway * 0.18f, MathF.Exp(-since * 0.8f) * 0.08f), sway * 0.03f);

            // 4. Foil. FoilAdd is added to the face at the middle of the sheen; a light card cannot get brighter,
            //    so we take blue away for a gold glint. FoilSweep runs from 0.8 (top left) to -0.8 (bottom right).
            float sweep = Smooth(since / SweepTime);
            revealEffects.FoilAdd = new Vector3(0.12f, -0.14f, -0.5f);
            revealEffects.FoilStrength = since > 0f && since < SweepTime + 0.15f ? 1f : 0f;
            revealEffects.FoilSweep = MathHelper.Lerp(0.8f, -0.8f, sweep);

            beginBatch();
            revealDrawer.DrawCard(revealFace, rect, revealPose, revealEffects, screenManager.GlobalTransformation,
                endBatch, beginBatch);
            screenManager.SpriteBatch.End();
        }

        private static float Smooth(float t)
        {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Gets the value of a card (not used in magic trick, but required by base class)
        /// </summary>
        /// <remarks>
        /// IMPORTANT: The CardsGame base class declares CardValue() as an abstract method,
        /// so every game MUST override it. Even though the magic trick doesn't need card
        /// values for scoring, we provide a standard implementation here. Games like Blackjack
        /// and Gin Rummy use this for actual scoring logic. Because the method shares its name
        /// with the CardValue enum, the code below writes CardEngine.CardValue.Ace in full.
        /// </remarks>
        public override int CardValue(TraditionalCard card)
        {
            // Magic trick doesn't need card values, but we implement for completeness
            // This is a standard card value mapping (Aces=1, Face cards=10)
            switch (card.Value)
            {
                case CardEngine.CardValue.Ace:
                    return 1;
                case CardEngine.CardValue.Two:
                    return 2;
                case CardEngine.CardValue.Three:
                    return 3;
                case CardEngine.CardValue.Four:
                    return 4;
                case CardEngine.CardValue.Five:
                    return 5;
                case CardEngine.CardValue.Six:
                    return 6;
                case CardEngine.CardValue.Seven:
                    return 7;
                case CardEngine.CardValue.Eight:
                    return 8;
                case CardEngine.CardValue.Nine:
                    return 9;
                case CardEngine.CardValue.Ten:
                case CardEngine.CardValue.Jack:
                case CardEngine.CardValue.Queen:
                case CardEngine.CardValue.King:
                    return 10;
                default:
                    return 0;
            }
        }

        #endregion
    }
}
```

**Drawing:**
- Centres instruction text along the bottom of the screen
- Adds shadow for readability
- Cards draw themselves via `AnimatedCardsGameComponent`

### Step 5.7: How the Reveal Works

The reveal is where the engine's card effects come in. Nothing here is specific to this game, so you can reuse it anywhere a card should feel special:

| Effect | How |
|--------|-----|
| **Grow** | Draw the card yourself with a bigger `Rectangle`, easing the scale with a smoothstep curve |
| **Lift and shadow** | `CardPose.ExtraHeight` raises the card, and `CardQuadDrawer` lengthens its shadow to match |
| **Sway** | `CardPose.Snap(tilt, roll)` leans the card in 3D; tilt is in half turns |
| **Foil** | `CardDrawEffects.FoilAdd`, `FoilStrength` and `FoilSweep` run a sheen across the face |

`CardQuadDrawer` draws the face as a perspective quad through the engine's card shader (`CardQuad.fx`). Blank already builds that shader as `Shaders/Card`. If a game does not, `CardQuadDrawer` falls back to a flat card with a shadow, so nothing breaks; there is just no sway or foil.

**Create:** `Samples/MagicTrick/Core/MagicTrick/UI/RevealOverlay.cs`

The nine cards are game components, drawn in `DrawOrder` order. Anything drawn from the screen's `Draw` would end up underneath them, so the grown card is drawn by a tiny component with a high `DrawOrder`:

```csharp
using System;
using Microsoft.Xna.Framework;

namespace MagicTrick
{
    /// <summary>Calls a draw method after every other component, so it appears on top.</summary>
    public class RevealOverlay : DrawableGameComponent
    {
        private readonly Action draw;

        public RevealOverlay(Game game, Action draw)
            : base(game)
        {
            this.draw = draw;
            DrawOrder = 1000;
        }

        public override void Draw(GameTime gameTime) => draw();
    }
}
```

Two details worth knowing:
- `StartReveal()` hides the ordinary `AnimatedCardsGameComponent` for the centre card and draws the quad in its place. Both use the same face texture, so the swap is invisible.
- `beginBatch` and `endBatch` are created once in `LoadContent`. The drawer needs to close your `SpriteBatch` while it draws quads, and a lambda created in `Draw` would allocate every frame.

---

### Step 5.8: How Dealing Is Animated

`CardsGame` has a `DealAnimation` property of type `ICardDealAnimation`. It starts out as the engine's `StockCardDealAnimation`, so a game gets a good deal for free:

```csharp
public interface ICardDealAnimation
{
    // Hide the card at "from", then fly it to "to" and flip it face up. Returns when the card lands.
    TimeSpan Deal(AnimatedGameComponent card, Vector2 from, Vector2 to, TimeSpan startDelay, bool flipFaceUp = true);

    // Fly the card back to "to" and turn it face down. Returns when the card arrives.
    TimeSpan Collect(AnimatedGameComponent card, Vector2 to, TimeSpan startDelay, bool flipFaceDown = true);
}
```

The engine never calls it on its own: your game decides when, and how long to wait. The returned time is when that card finishes, so the game can schedule what comes next (here, `ScheduleStateTransition` and `ScheduleAction`) without guessing. The "wave" is just the `startDelay` you pass: this game uses `(row * RowStagger) + (column * ColumnStagger)`.

To do it your own way, implement `ICardDealAnimation` and assign it (`DealAnimation = new MyDeal();`). Your version can use any of the engine's animations (`TransitionGameComponentAnimation`, `FlipGameComponentAnimation`, `ScaleGameComponentAnimation`, `RotationGameComponentAnimation`) and `AddAnimation` with a `StartDelay`, a `Duration` and an optional `PerformBeforeStart` callback. This game keeps the stock one, so every game that uses the engine deals the same way unless it chooses not to.

---

## Part 6: Integrate with Screen System

### Step 6.1: Create a Screen for the Magic Trick

**Create:** `Samples/MagicTrick/Core/MagicTrick/Core/Screens/MagicTrickGameplayScreen.cs`

```csharp
using System;
using Microsoft.Xna.Framework;
using CardEngine;
using CardEngine.Core;
using MagicTrick;

namespace Blank
{
    /// <summary>
    /// Screen that hosts the magic trick game
    /// </summary>
    public class MagicTrickGameplayScreen : GameScreen
    {
        private MagicTrickCardGame magicTrickGame;

        public MagicTrickGameplayScreen()
        {
            EnabledGestures = Microsoft.Xna.Framework.Input.Touch.GestureType.Tap;
        }

        /// <summary>
        /// Loads content and initializes the game
        /// </summary>
        public override void LoadContent()
        {
            base.LoadContent();

            // Create game table
            GameTable gameTable = new GameTable(ScreenManager.Game, ScreenManager.SpriteBatch, 1); // 1 player position

            // Create the magic trick game
            magicTrickGame = new MagicTrickCardGame(gameTable, ScreenManager);
            magicTrickGame.Initialize();
            magicTrickGame.LoadContent();

            // Add the player
            MagicTrickPlayer player = new MagicTrickPlayer("You", magicTrickGame);
            magicTrickGame.AddPlayer(player);

            // Start the trick
            magicTrickGame.StartPlaying();
        }

        /// <summary>
        /// Handles input
        /// </summary>
        public override void HandleInput(InputState input)
        {
            base.HandleInput(input);

            // Handle back button / escape to return to menu
            if (input.IsPauseGame(null))
            {
                ScreenManager.AddScreen(new PauseScreen(), null);
            }
        }

        /// <summary>
        /// Updates the screen
        /// </summary>
        public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
        {
            base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
            magicTrickGame?.Update(gameTime);
        }

        public override void Draw(GameTime gameTime)
        {
            base.Draw(gameTime);
            magicTrickGame?.Draw(gameTime);
        }

        /// <summary>
        /// Cleanup when exiting
        /// </summary>
        public override void UnloadContent()
        {
            base.UnloadContent();
        }
    }
}
```

**Integration:**
- Creates `GameTable` for layout
- Instantiates `MagicTrickCardGame`
- Adds single player
- Starts the trick
- Handles pause/back navigation

### Step 6.2: Set Up the Main Menu

**Modify:** `Samples/MagicTrick/Core/Screens/MainMenuScreen.cs`

This is a one-game sample, so the menu has just two entries on desktop and one in the browser, where a tab cannot quit. Replace `LoadContent()` and the handlers, and give the menu the game's name:

```csharp
public MainMenuScreen()
    : base("Nine Card Trick")
{
}

public override void LoadContent()
{
    MenuEntries.Clear();

    MenuEntry magicTrickMenuEntry = new MenuEntry("Nine Card Trick");
    magicTrickMenuEntry.Selected += MagicTrickMenuEntrySelected;
    MenuEntries.Add(magicTrickMenuEntry);

    // A browser tab cannot quit, so the web build only offers the trick
    if (!OperatingSystem.IsBrowser())
    {
        MenuEntry exitMenuEntry = new MenuEntry("Exit");
        exitMenuEntry.Selected += OnCancel;
        MenuEntries.Add(exitMenuEntry);
    }

    base.LoadContent();
}

void MagicTrickMenuEntrySelected(object sender, PlayerIndexEventArgs e)
{
    ScreenManager.AddScreen(new MagicTrickGameplayScreen(), e.PlayerIndex);
}
```

Add `using System;` at the top of the file for `OperatingSystem`. You can delete Blank's `PlayGameMenuEntrySelected` handler, which is no longer used.

---

## Part 7: Test It Out

Build and run:

```bash
dotnet build Samples/MagicTrick/Desktop/Blank.csproj
dotnet run --project Samples/MagicTrick/Desktop/Blank.csproj
```

### Step 7.1: Run It

Launch the game, select "Nine Card Trick" from the menu. Here's what should happen:

1. **The deck riffle-shuffles, then 9 cards deal** in a 3x3 grid, flying out and flipping over as a wave
2. **You pick a card mentally** (like "5 of Hearts in the middle row")
3. **First question:** Click which column (left/middle/right) has your card
4. **Cards rearrange** with your pile in the middle, again as a wave
5. **Second question:** Click which column again
6. **Final rearrange** - your card is now guaranteed to be in the centre
7. **Reveal:** The centre card grows and a foil sheen sweeps across it

If you picked a card correctly in your head, it'll be right. If not, funny story anyway!

### Step 7.2: Verify the Maths

Try this manually:
- Pick a card at position 0 (top-left). It's in pile 0 (left column).
- After the first rearrange, it moves to positions 3, 4, or 5 (middle pile).
- After the second rearrange, it's guaranteed at position 4 (centre).

The maths always works. That's the whole point.

---

## Part 8: Name and Icon

### Step 8.1: Window Title and Names

The window title is one line in `BlankGame`'s constructor, right after the `GraphicsDeviceManager` is created:

```csharp
Window.Title = "Nine Card Trick";
```

The app name the operating system shows comes from the project, not the code. In `Desktop/Blank.csproj` (and `Windows/Blank.csproj`) set:

```xml
<AssemblyName>NineCardTrick</AssemblyName>
<AssemblyTitle>Nine Card Trick</AssemblyTitle>
<Description>DesktopGL platform for Nine Card Trick.</Description>
```

On macOS also update `Desktop/Info.plist`: `CFBundleName` and `CFBundleDisplayName` become "Nine Card Trick", `CFBundleExecutable` becomes `NineCardTrick` (it must match the new assembly name), and `CFBundleIdentifier` becomes your own, for example `com.cartblanche.NineCardTrick`. The Android and iOS projects only need `AssemblyTitle` and `Description` changed.

### Step 8.2: A Top Hat and Wand Icon

Blank points every platform project at the engine's icons in `2-Core/Resources/Icons`. A game with its own identity brings its own set. Make a folder `Samples/MagicTrick/Resources/Icons` with the same layout as the engine's, and draw the icon once as a 1024 x 1024 PNG with a transparent background (an open top hat with a white inside and a wand with a few sparkles). Everything else is generated from that master with ImageMagick:

```bash
M=Resources/Icons/icon-1024.png
magick $M -define icon:auto-resize=256,64,48,32,24,16 Resources/Icons/Windows/Icon.ico
magick $M -resize 256x256 -define bmp:format=bmp4 BMP:Resources/Icons/macOS/Icon.bmp
# macOS: build an .iconset of 16..512 (plus @2x) with `magick $M -resize`, then:
iconutil -c icns Icon.iconset -o Resources/Icons/macOS/Icon.icns
# Android: one launcher PNG per density, same names and sizes as the engine's mipmap folders
# iOS: the same sizes again, but flatten onto a solid colour (-background '#1b1426' -alpha remove -alpha off):
#      Apple does not allow transparency in app icons
```

Then repoint the four platform projects. In each `Blank.csproj`, replace `..\..\..\2-Core\Resources\Icons\` with `..\Resources\Icons\`. Two cautions: do not make `Desktop/NineCardTrick.icns` a symlink to the engine's file (a `cp` through it overwrites the engine's icon), and leave the engine's own set alone.

### Step 8.3: Running as a macOS App

`dotnet run` works as is. If you also wrap the build output in a `.app` by hand, put the `Content` folder in `Contents/Resources`, not next to the executable. MonoGame looks inside the bundle's `Resources` folder, and a missing font makes the game fail at start-up with `Error loading "Content/Fonts/MenuFont.xnb"`.

## Part 9: Enhancements (Optional)

### Change the Foil

The foil colour is just a number. Try a cool silver, or a longer, slower sweep:

```csharp
revealEffects.FoilAdd = new Vector3(-0.1f, 0.0f, 0.12f);   // a cool blue glint
```

Or reveal in two sweeps by moving `SweepTime` up to 1.6 seconds and drawing the sheen twice with `FoilSweep`.

### Add Sound Effects

Play a "reveal" sound when showing the card:

```csharp
// In LoadContent:
var revealSound = screenManager.Game.Content.Load<SoundEffect>("Sounds/Reveal");

// In RevealRule_RuleMatch:
revealSound.Play();
```

### Use 21 Cards (Advanced)

Make it even more impressive with 21 cards and 3 selections. Same maths, bigger impact. Requires a 7x3 grid instead of 3x3.

---

## Key Takeaways

You built a complete card game from scratch using the framework. Here's what you learned:

**Game Architecture:**
- Extend `CardsGame` to create custom games
- Use state enums to control game flow cleanly
- Wire up rules to respond to game events

**The Framework:**
- `GameRule` classes handle game logic
- `AnimatedCardsGameComponent` renders and positions cards
- `CardQuadDrawer`, `CardPose` and `CardDrawEffects` give a card lift, sway and a foil sheen
- `InputState` gives one pointer for mouse and touch, plus gamepad and keyboard helpers
- `ScreenManager` integrates with the menu system

**The Maths:**
- A simple mathematical trick proves card handling doesn't require sleight of hand
- Controlled positioning guarantees outcomes
- This pattern appears in many card games

## What's Next?

Now that you understand the basics, move on to the Gin Rummy tutorial. It builds on everything here and adds:
- Hands of cards drawn as a fan, and drag and drop (mouse and touch) to rearrange them
- Meld detection (combinations of cards) and scoring
- NPC opponents with AI, and turn-based play
- Piles you tap or drag from, and a stock that is reshuffled when it runs out
- Its own browser (WebGL) build for itch.io

Happy coding!

---

## Extras

These are optional and go beyond the game itself: putting it in a browser and onto itch.io.

### Extra 1: Run It in the Browser (WebGL)

The same game runs in a browser tab through MonoGame's WebGL2 runtime. It needs one more small project beside `Desktop`, `Android` and the others:

```
Samples/MagicTrick/Web/
├── NineCardTrick.Web.csproj
├── Program.cs
├── .gitignore               (wwwroot/Content/)
├── Properties/launchSettings.json
└── wwwroot/
    ├── index.html           (the page that hosts the canvas)
    ├── mglogo.svg           (the loading logo)
    └── favicon.ico          (the tab icon: copy Resources/Icons/Windows/Icon.ico)
```

**Create:** `Samples/MagicTrick/Web/NineCardTrick.Web.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.WebAssembly">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <RuntimeIdentifier>browser-wasm</RuntimeIdentifier>
    <Nullable>disable</Nullable>
    <WasmBuildNative>true</WasmBuildNative>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <AssemblyName>NineCardTrickWeb</AssemblyName>
    <RootNamespace>NineCardTrick.Web</RootNamespace>
    <JsonSerializerIsReflectionEnabledByDefault>true</JsonSerializerIsReflectionEnabledByDefault>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\Core\Blank.Core.csproj" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="MonoGame.Framework.Native" Version="3.8.7-preview.1" />
    <PackageReference Include="MonoGame.Runtime.Browser.WebGL2" Version="3.8.7-preview.1" />
  </ItemGroup>

  <!-- Content: built with the CartBlanche mgcb (the repo's pinned mgcb has no WebGL2 platform) straight into
       wwwroot/Content, which the browser host stages at startup. The tool is installed locally under obj/. -->
  <PropertyGroup>
    <WebMgcbVersion>3.8.7-preview.1</WebMgcbVersion>
    <WebMgcbToolDir>$(MSBuildProjectDirectory)/obj/mgcb-tool</WebMgcbToolDir>
    <WebContentOutDir>$(MSBuildProjectDirectory)/wwwroot/Content</WebContentOutDir>
  </PropertyGroup>
  <Target Name="BuildWebContent" BeforeTargets="ResolveStaticWebAssetsInputs;ResolveProjectStaticWebAssets;AssignTargetPaths">
    <Exec Condition="!Exists('$(WebMgcbToolDir)/mgcb')" Command="dotnet tool install dotnet-mgcb --version $(WebMgcbVersion) --tool-path &quot;$(WebMgcbToolDir)&quot;" />
    <Exec WorkingDirectory="$(MSBuildProjectDirectory)/../Content" Command="&quot;$(WebMgcbToolDir)/mgcb&quot; /quiet /@:Content.mgcb /platform:WebGL2 /outputDir:&quot;$(WebContentOutDir)&quot; /intermediateDir:&quot;$(MSBuildProjectDirectory)/obj/mgcb&quot; /config:$(Configuration)" />
    <ItemGroup>
      <Content Include="wwwroot/Content/**" Exclude="@(Content)" />
    </ItemGroup>
  </Target>
</Project>
```

**Create:** `Samples/MagicTrick/Web/Program.cs`

```csharp
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Blank;
using MonoGame.Runtime.Browser.WebGL2;

namespace NineCardTrick.Web;

/// <summary>Nine Card Trick (WebGL): entry point, based on the MonoGame.Application.Web template.</summary>
[SupportedOSPlatform("browser")]
internal static class Program
{
    private static async Task Main() => await BrowserGame.RunAsync(new BlankGame());
}
```

Notes on how it fits together:

- The project uses `Microsoft.NET.Sdk.WebAssembly` and references the same `Blank.Core` project as every other head. Only the entry point and the MonoGame package differ (`MonoGame.Framework.Native` plus the WebGL2 runtime).
- The content is built straight into `wwwroot/Content` by a target that runs MonoGame's content tool with `/platform:WebGL2` against the same `Content.mgcb`, so the cards, fonts and the foil shader are shared with the desktop build. That folder is generated, so it is git-ignored.
- `index.html` and `mglogo.svg` come from the MonoGame web template; the page only needs a `<canvas id="canvas">` and the loader script. Replace its title and loading text with the game's name.
- The engine treats a browser like a desktop for input (`UIUtility.IsDesktop` is true in the browser), so the mouse and keyboard work, and touch works through the same unified pointer as the circles. Gamepads work in browsers that expose them.
- The menu in Step 6.2 drops the Exit entry in the browser, because a tab cannot quit.
- There is nothing else to this game, so in the browser the CardEngine intro hands over straight to the trick and the main menu is never shown. In `BlankGame`'s constructor the intro is given the screens to show next:

```csharp
screenManager.AddScreen(new CardEngineIntroScreen(() => OperatingSystem.IsBrowser()
    ? new GameScreen[] { new MagicTrickGameplayScreen() }
    : new GameScreen[] { new MainMenuScreen() }), null);
```

Build and serve it locally:

```bash
dotnet build Samples/MagicTrick/Web/NineCardTrick.Web.csproj
dotnet run --project Samples/MagicTrick/Web/NineCardTrick.Web.csproj --no-build --urls http://localhost:8000
```

Open `http://localhost:8000`. The first build installs the content tool under `obj/mgcb-tool` and links the WebAssembly runtime, so it takes a minute or two.

The next extra turns this into a hosted build.

---

### Extra 2: Publish It to itch.io

itch.io plays an HTML5 game from a zip whose root holds `index.html`. The Web project produces exactly that.

**1. Publish a Release build**

```bash
dotnet publish Samples/MagicTrick/Web/NineCardTrick.Web.csproj -c Release -o publish
```

The page and everything it loads end up in `publish/wwwroot`: `index.html`, `_framework`, `_monogame`, `Content`, the favicon and the logo. A Release publish also links and trims the WebAssembly runtime, so it takes longer than the Debug build the first time.

**2. Zip the contents of `wwwroot`**

Zip the files, not the folder, so `index.html` sits at the root of the archive. The publish also writes `.br` and `.gz` copies of every file; itch.io does not use them, so leave them out:

```bash
cd publish/wwwroot
zip -qr -X ../NineCardTrick-web.zip . -x ".DS_Store" "*.br" "*.gz"
```

Check it before uploading: `unzip -l ../NineCardTrick-web.zip | grep index.html` must show `index.html` with no folder in front of it.

**3. Create the page and upload**

On itch.io choose **Create new project** and set:

| Setting | Value |
|---|---|
| Kind of project | HTML |
| Uploads | the zip, with **This file will be played in the browser** ticked |
| Embed options | a fixed size of 1280 x 720 (the game's base size); tick the **Fullscreen button** |
| Genre | Card Game |

Uploads can also be scripted with itch's `butler` tool: `butler push NineCardTrick-web.zip your-user/your-game:html5`.

**4. Cover image, screenshots and text**

itch.io wants a cover image of 630 x 500 (it shows it at 315 x 250 in lists) and a few screenshots. Capture the screenshots from the running game, and build the cover from the engine's own art: the velvet table (`2-Core/Content/Images/Themes/VelvetNoir/table.png`), three card faces from `2-Core/Content/Images/Cards`, the game's icon and its title, set in a font whose licence allows it (the engine's intro uses Libre Baskerville, which is under the SIL Open Font License). The description is a few short paragraphs: what the game is, how to play it, which controls work (mouse, touch, gamepad), and that it is a small demo of CardEngine.

Tags are comma separated: `Card Game, Singleplayer, Short, Casual, Magic, Touch-Friendly, Mouse only, MonoGame, Tutorial, 2D`.

**5. Test the hosted page**

Open the page in a private window before sharing it, on a desktop browser and on a phone. Check that the intro plays, the trick works with a tap, the foil shows on the revealed card, and the browser console shows no failed requests for `Content/...` files.

---
