# Tutorial: Building Gin Rummy

## Overview

This tutorial builds a complete Gin Rummy game for one person against two computer opponents. It is a step up from the Nine Card Trick: there are real opponents, hands you rearrange with your finger or mouse, and rules that decide who wins. It teaches patterns you will use in almost every card game:

- Showing a hand as a **fan** of cards, and cards that glide to their place
- **Drag and drop** with one piece of code for mouse and touch
- Dealing with the engine's **shuffle and deal animations**
- Finding **melds** (sets and runs) and counting **deadwood**
- A computer opponent that draws, discards and knocks
- `GameRule` classes that tell the game when something has happened
- A turn-based **state machine**
- Piles you **tap or drag from**, and a stock that is reshuffled when it runs out
- Running the same game in the browser (WebGL) and publishing it on itch.io

**Who this is for.** You do not need to know the CardEngine, and you do not need to have written a card game. If you have done the Nine Card Trick tutorial first, a lot will feel familiar, but every step here explains what it adds and why. If you have not, Part 2 gives you a one page map of the engine.

**How the steps work.** Each step makes or changes one file, and the next step builds on it. The files are ordered so that the pieces that stand on their own come first (cards and melds, players, rules, the way cards are drawn), and the game class that ties them together comes after them. Nothing is left as "fill this in later". A few steps say when the project will compile: until the game class exists, the rules and players that refer to it will show errors, and that is expected.

**Framework note:** The snippets target the CardEngine and CardEngine.Core API in this repo.
**Host note:** Start from the Blank sample (`Samples/Blank` in the CardEngine repo), copy it to a sibling folder named `Samples/GinRummy`, and follow this tutorial from there. The completed code compiles against the current CardEngine, and every file below is exactly the file in `Samples/GinRummy`.

**Difficulty:** Intermediate | **Time:** 6-8 hours

---

## What Is Gin Rummy?

You are trying to arrange your cards into **melds**, and to leave as few points as possible in the cards that are left over, which are called **deadwood**.

**Setup (three players here: you and two computer players):**
- Each player gets 10 cards.
- The rest of the cards form the **stock** (face down). The next card is turned face up to start the **discard pile**.

**A turn:**
1. Draw the top card of the stock, or the top card of the discard pile.
2. Discard one card onto the discard pile (you always hold 10 cards at the end of your turn).

**Melds** are of two kinds:
- A **set**: 3 or 4 cards of the same rank (7♥ 7♠ 7♣).
- A **run**: 3 or more cards in a row in the same suit (4♠ 5♠ 6♠). Aces are low.

**Card values** for deadwood: an Ace is 1, the cards 2 to 10 are worth their number, and J, Q, K are worth 10.

**Ending a round.** When your deadwood is 10 or less, you may **knock**: you discard your last card (face down, as at a real table) and everyone shows their hands. If you have no deadwood at all, that is **Gin**.

**Scoring:**
- **Knock:** you score the difference between the other players' deadwood and yours.
- **Gin:** you score the others' deadwood plus a 25 point bonus.
- **Undercut:** if another player has the same deadwood as the knocker, or less, they score the difference plus 25 instead.

**The house rules this tutorial uses.** Real Gin Rummy has several variations, and a few are left out on purpose to keep the code readable. There is no "laying off" cards onto the knocker's melds (an extension at the end adds it), the first player to act may decline the first upcard and so may each player after (the "opening offer"), and when the stock runs out the discard pile is shuffled to make a new stock. The game plays single rounds; adding a running score is a short extension, also at the end.

---

## Part 1: Project Setup

### Step 1.1: Copy the Blank Template

Copy the Blank sample to a sibling folder. Keep it inside `Samples/`: the project references reach the engine with relative paths, so the copy must sit at the same depth as Blank.

```bash
cp -R Samples/Blank Samples/GinRummy
```

All the new code lives in a `GinRummy` folder inside the copy's `Core` project. Create the folders:

```bash
mkdir -p Samples/GinRummy/Core/GinRummy/Core/Screens
mkdir -p Samples/GinRummy/Core/GinRummy/Players
mkdir -p Samples/GinRummy/Core/GinRummy/Rules
mkdir -p Samples/GinRummy/Core/GinRummy/UI
mkdir -p Samples/GinRummy/Core/GinRummy/AI
```

By the end it will look like this:

```
Samples/GinRummy/Core/GinRummy/
├── Core/
│   ├── GinRummyGameState.cs
│   ├── Meld.cs
│   ├── MeldDetector.cs
│   ├── GinRummyCardGame.cs            (the game class, in eight files)
│   ├── GinRummyCardGame.Dealing.cs
│   ├── GinRummyCardGame.Flow.cs
│   ├── GinRummyCardGame.Input.cs
│   ├── GinRummyCardGame.Events.cs
│   ├── GinRummyCardGame.Reshuffle.cs
│   ├── GinRummyCardGame.Scoring.cs
│   ├── GinRummyCardGame.Drawing.cs
│   └── Screens/
│       └── GinRummyGameplayScreen.cs
├── Players/
│   ├── GinRummyPlayer.cs
│   └── GinRummyNPCPlayer.cs
├── AI/
│   └── GinRummyNPC.cs
├── Rules/
│   ├── KnockRule.cs
│   ├── GinRule.cs
│   └── TurnCompleteRule.cs
└── UI/
    ├── CardFanPile.cs
    ├── DiscardTarget.cs
    ├── GinRummyAnimatedHand.cs
    └── HandOrganizer.cs
```

Blank's own sample files (`BlankCardGame*.cs`, `Players/BlankPlayer.cs`, `Screens/GameplayScreen.cs`) can stay where they are. The game never uses them, and leaving them alone keeps your copy easy to compare with Blank.

For buttons the game uses the engine's shared `CardEngine.Button`, so there is no button code to write.

### Step 1.2: Card Art Comes with CardEngine

Nothing to copy. Blank already references the 54 card faces, the two card backs and the Velvet Noir table from `2-Core/Content/Images`, and `BlankGame` selects the built-in `UiTheme.VelvetNoir`. `CardsGame.LoadContent()` loads the cards and `GameTable` draws the table. The game below uses the `"Blue"` theme, which selects the blue card back.

### Step 1.3: Remove the Main Menu

Gin Rummy is the only game here, so a menu would just be a button between the player and the cards. Delete Blank's `Core/Screens/MainMenuScreen.cs`. The game screen (Part 8) will start the game, and the game's own **Start** button will wait for the player.

---

## Part 2: A Map of the Engine

If you have not read the Nine Card Trick tutorial, this is all you need before the code. If you have, skim it and carry on.

| Type | What it is | Where this game uses it |
|------|------------|-------------------------|
| `CardsGame` | The base class of every game. It owns the players, the deck (`dealer`), the list of `rules` and the game loop. | `GinRummyCardGame` inherits from it |
| `TraditionalCard` | One playing card: a suit and a value. It holds no position and no picture. | Every card |
| `CardPacket` and `Hand` | A pile of cards. The `dealer` is a `CardPacket` (the stock); a `Hand` is a pile that someone holds. A card is in exactly one pile at a time, and `card.MoveToHand(hand)` moves it. | The stock, each player's hand, the discard pile |
| `Player` | A named participant with a `Hand`. | `GinRummyPlayer` |
| `GameRule` | A small class whose `Check()` runs every frame and fires an event when its condition is met. | `KnockRule`, `GinRule`, `TurnCompleteRule` |
| `AnimatedCardsGameComponent` | The picture of one card on screen: position, rotation, face up or down, and animations. | One per card |
| `AnimatedHandGameComponent` | The pictures of all the cards in one `Hand`; it listens to the `Hand` and adds or removes pictures as cards come and go. | We extend it to make fans |
| `ICardDealAnimation` | How a card flies from one place to another and flips. | `DealAnimation.Deal` and `Collect` |
| `RiffleShuffleAnimation` | The shuffle you see. (The order of the cards is decided separately, by `CardPacket.Shuffle`.) | The start of every round |
| `InputState` | One place to ask about mouse, touch, keyboard and gamepad. | Drag and drop |
| `ScreenManager` and `GameScreen` | The stack of screens (intro, game, pause). | `GinRummyGameplayScreen` |

Two ideas to hold on to:

1. **The model and the picture are separate.** A `TraditionalCard` in a `Hand` is the model: it is what the rules look at. An `AnimatedCardsGameComponent` is the picture. The game keeps them in step. When it moves a card between hands, the picture follows.
2. **The rules do not run the game.** A `GameRule` only notices something and raises an event. The game class decides what happens next. We will return to this in Part 5.

---

## Part 3: Cards and Melds

This part is plain C#: no drawing and no engine types beyond `TraditionalCard`. It is the part of Gin Rummy that is hard to get right, so it comes first, on its own.

### Step 3.1: The Game State

The game moves through a few phases. A state enum keeps the code that cares about them simple.

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyGameState.cs`

```csharp
namespace GinRummy
{
    public enum GinRummyGameState
    {
        NotStarted,       // Waiting for the Start button
        Dealing,          // Shuffling and dealing the hands
        Drawing,          // Player drawing phase
        Discarding,       // Player discarding phase
        Knocked,          // Someone knocked, showing hands
        Gin,              // Someone got Gin
        Scoring,          // Calculating round score
        RoundEnd,         // Results displayed
        Waiting           // Between turns
    }
}
```

`NotStarted` is the Start screen. `Dealing` covers the shuffle and the deal (nobody may act). `Drawing` and `Discarding` are the two halves of a turn. `Knocked` and `Gin` mean the round has just been ended by a player; `Scoring` and `RoundEnd` are the count and the result. `Waiting` is the moment between a discard and the next player's turn.

### Step 3.2: A Meld

**Create:** `Samples/GinRummy/Core/GinRummy/Core/Meld.cs`

```csharp
using System.Collections.Generic;
using System.Linq;
using CardEngine;

namespace GinRummy
{
    public enum MeldType { Set, Run }

    public class Meld
    {
        public MeldType Type { get; set; }
        public List<TraditionalCard> Cards { get; set; } = new();

        public int PointValue => Cards.Sum(GetCardPoints);

        public Meld() { }
        public Meld(MeldType type, List<TraditionalCard> cards)
        {
            Type = type;
            Cards = new List<TraditionalCard>(cards);
        }

        public static int GetCardPoints(TraditionalCard card) => card.Value switch
        {
            CardValue.Ace => 1,
            CardValue.Two => 2, CardValue.Three => 3, CardValue.Four => 4,
            CardValue.Five => 5, CardValue.Six => 6, CardValue.Seven => 7,
            CardValue.Eight => 8, CardValue.Nine => 9,
            CardValue.Ten or CardValue.Jack or CardValue.Queen or CardValue.King => 10,
            _ => 0
        };

        public bool IsValid()
        {
            if (Cards.Count < 3) return false;
            return Type == MeldType.Set ? IsValidSet() : IsValidRun();
        }

        private bool IsValidSet()
        {
            if (Cards.Count > 4) return false;
            var firstValue = Cards[0].Value;
            return Cards.All(c => c.Value == firstValue);
        }

        private bool IsValidRun()
        {
            var suit = Cards[0].Type;
            if (!Cards.All(c => c.Type == suit)) return false;

            var sorted = Cards.OrderBy(GetCardNumericValue).ToList();
            for (int i = 1; i < sorted.Count; i++)
            {
                if (GetCardNumericValue(sorted[i]) != GetCardNumericValue(sorted[i-1]) + 1)
                    return false;
            }
            return true;
        }

        public static int GetCardNumericValue(TraditionalCard card) => card.Value switch
        {
            CardValue.Ace => 1, CardValue.Two => 2, CardValue.Three => 3,
            CardValue.Four => 4, CardValue.Five => 5, CardValue.Six => 6,
            CardValue.Seven => 7, CardValue.Eight => 8, CardValue.Nine => 9,
            CardValue.Ten => 10, CardValue.Jack => 11, CardValue.Queen => 12,
            CardValue.King => 13, _ => 0
        };
    }
}
```

A meld is a list of cards and its type, plus `GetCardPoints`, the deadwood value of one card (an Ace is 1, and anything above ten counts ten).

### Step 3.3: Finding the Best Melds

A hand can often be melded more than one way. 7♥ 7♠ 7♣ 8♣ 9♣ could be a set of sevens, or a run 7♣ 8♣ 9♣, but not both, because a card can only be in one meld. The best choice leaves the least deadwood. `MeldDetector` finds every possible meld, then tries the ways to choose among them that do not share a card, and keeps the best.

**Create:** `Samples/GinRummy/Core/GinRummy/Core/MeldDetector.cs`

```csharp
using System.Collections.Generic;
using System.Linq;
using CardEngine;

namespace GinRummy
{
    /// <summary>
    /// Detects valid melds in a hand and calculates deadwood
    /// </summary>
    public class MeldDetector
    {
        /// <summary>
        /// Finds the optimal set of melds that minimizes deadwood
        /// </summary>
        public static List<Meld> FindOptimalMelds(List<TraditionalCard> cards)
        {
            // Find all possible melds
            List<Meld> allPossibleMelds = FindAllPossibleMelds(cards);

            // Find combination with minimum deadwood
            return FindBestMeldCombination(cards, allPossibleMelds);
        }

        /// <summary>
        /// Finds all possible valid melds in the hand
        /// </summary>
        private static List<Meld> FindAllPossibleMelds(List<TraditionalCard> cards)
        {
            List<Meld> melds = new List<Meld>();

            // Find all sets (3-4 of same rank)
            melds.AddRange(FindSets(cards));

            // Find all runs (3+ consecutive same suit)
            melds.AddRange(FindRuns(cards));

            return melds;
        }

        /// <summary>
        /// Finds all possible sets in the hand
        /// </summary>
        private static List<Meld> FindSets(List<TraditionalCard> cards)
        {
            List<Meld> sets = new List<Meld>();

            // Group by card value
            var grouped = cards.GroupBy(card => card.Value)
                               .Where(g => g.Count() >= 3);

            foreach (var group in grouped)
            {
                var cardList = group.ToList();

                // Sets of 3
                if (cardList.Count >= 3)
                {
                    sets.Add(new Meld(MeldType.Set, cardList.Take(3).ToList()));
                }

                // Sets of 4
                if (cardList.Count == 4)
                {
                    sets.Add(new Meld(MeldType.Set, cardList));
                }
            }

            return sets;
        }

        /// <summary>
        /// Finds all possible runs in the hand
        /// </summary>
        private static List<Meld> FindRuns(List<TraditionalCard> cards)
        {
            List<Meld> runs = new List<Meld>();

            // Group by suit
            var bySuit = cards.GroupBy(card => card.Type);

            foreach (var suitGroup in bySuit)
            {
                var sortedCards = suitGroup.OrderBy(card => GetCardNumericValue(card)).ToList();

                // Find consecutive sequences
                for (int i = 0; i < sortedCards.Count; i++)
                {
                    List<TraditionalCard> sequence = new List<TraditionalCard> { sortedCards[i] };

                    // Build consecutive sequence
                    for (int j = i + 1; j < sortedCards.Count; j++)
                    {
                        int prevValue = GetCardNumericValue(sortedCards[j - 1]);
                        int currValue = GetCardNumericValue(sortedCards[j]);

                        if (currValue == prevValue + 1)
                        {
                            sequence.Add(sortedCards[j]);
                        }
                        else
                        {
                            break;
                        }
                    }

                    // Add all possible runs of length 3+
                    if (sequence.Count >= 3)
                    {
                        // Add runs of different lengths
                        for (int length = 3; length <= sequence.Count; length++)
                        {
                            runs.Add(new Meld(MeldType.Run, sequence.Take(length).ToList()));
                        }
                    }
                }
            }

            return runs;
        }

        /// <summary>
        /// Finds the best combination of non-overlapping melds
        /// </summary>
        private static List<Meld> FindBestMeldCombination(
            List<TraditionalCard> allCards,
            List<Meld> possibleMelds)
        {
            List<Meld> bestCombination = new List<Meld>();
            int minDeadwood = CalculateDeadwood(allCards, new List<Meld>());

            // Try all combinations of melds
            FindBestCombinationRecursive(
                allCards,
                possibleMelds,
                new List<Meld>(),
                ref bestCombination,
                ref minDeadwood);

            return bestCombination;
        }

        /// <summary>
        /// Recursive helper to find best non-overlapping meld combination
        /// </summary>
        private static void FindBestCombinationRecursive(
            List<TraditionalCard> allCards,
            List<Meld> possibleMelds,
            List<Meld> currentCombination,
            ref List<Meld> bestCombination,
            ref int minDeadwood)
        {
            // Calculate deadwood for current combination
            int deadwood = CalculateDeadwood(allCards, currentCombination);

            // Update best if this is better
            if (deadwood < minDeadwood)
            {
                minDeadwood = deadwood;
                bestCombination = new List<Meld>(currentCombination);
            }

            // Try adding each remaining meld
            for (int i = 0; i < possibleMelds.Count; i++)
            {
                Meld meld = possibleMelds[i];

                // Check if this meld overlaps with current combination
                if (!OverlapsWithCombination(meld, currentCombination))
                {
                    // Add this meld and recurse
                    currentCombination.Add(meld);

                    FindBestCombinationRecursive(
                        allCards,
                        possibleMelds.Skip(i + 1).ToList(),
                        currentCombination,
                        ref bestCombination,
                        ref minDeadwood);

                    // Backtrack
                    currentCombination.RemoveAt(currentCombination.Count - 1);
                }
            }
        }

        /// <summary>
        /// Checks if a meld uses any cards already in the combination
        /// </summary>
        private static bool OverlapsWithCombination(Meld meld, List<Meld> combination)
        {
            var usedCards = new HashSet<TraditionalCard>();

            foreach (var existingMeld in combination)
            {
                foreach (var card in existingMeld.Cards)
                {
                    usedCards.Add(card);
                }
            }

            return meld.Cards.Any(card => usedCards.Contains(card));
        }

        /// <summary>
        /// Calculates deadwood (unmatched cards) point value
        /// </summary>
        public static int CalculateDeadwood(List<TraditionalCard> allCards, List<Meld> melds)
        {
            // Get all cards in melds
            var meldedCards = new HashSet<TraditionalCard>();
            foreach (var meld in melds)
            {
                foreach (var card in meld.Cards)
                {
                    meldedCards.Add(card);
                }
            }

            // Calculate deadwood points
            int deadwood = 0;
            foreach (var card in allCards)
            {
                if (!meldedCards.Contains(card))
                {
                    deadwood += Meld.GetCardPoints(card);
                }
            }

            return deadwood;
        }

        /// <summary>
        /// Gets numeric value for card ordering
        /// </summary>
        private static int GetCardNumericValue(TraditionalCard card)
        {
            return Meld.GetCardNumericValue(card);
        }
    }
}
```

Read it in three pieces: `FindSets` and `FindRuns` list every candidate meld (`FindAllPossibleMelds` joins them); `FindOptimalMelds` and `FindBestMeldCombination` pick the combination of melds that share no card and leave the lowest deadwood; `CalculateDeadwood` adds up the cards no chosen meld contains. With 10 or 11 cards, trying every combination is fast enough to do on every turn.

---

## Part 4: Players and the Opponent

### Step 4.1: The Player

A `GinRummyPlayer` is a `Player` (which gives us a name and a `Hand`) plus the facts the game and its rules need.

**Create:** `Samples/GinRummy/Core/GinRummy/Players/GinRummyPlayer.cs`

```csharp
using System.Collections.Generic;
using CardEngine;

namespace GinRummy
{
    public class GinRummyPlayer : Player
    {
        public List<Meld> Melds { get; set; } = new();
        public int Deadwood { get; set; }
        public bool HasKnocked { get; set; }
        public bool HasGin { get; set; }
        public int RoundScore { get; set; }
        public int TotalScore { get; set; }
        public bool IsMyTurn { get; set; }
        public bool HasDrawn { get; set; }

        public GinRummyPlayer(string name, CardsGame game) : base(name, game) { }

        public void AnalyzeHand()
        {
            var handCards = new List<TraditionalCard>(Hand.Count);
            for (int i = 0; i < Hand.Count; i++)
                handCards.Add(Hand[i]);
            Melds = MeldDetector.FindOptimalMelds(handCards);
            Deadwood = MeldDetector.CalculateDeadwood(handCards, Melds);
            HasGin = (Deadwood == 0 && handCards.Count == 10);
        }

        public bool CanKnock() => Deadwood <= 10 && Hand.Count == 10;

        /// <summary>
        /// With 11 cards in hand, finds the card to discard that leaves the least deadwood in the other 10
        /// (the highest card wins a tie). That is the card a player discards when they knock or go Gin.
        /// </summary>
        public TraditionalCard FindBestDiscard(out int deadwoodAfter)
        {
            var all = new List<TraditionalCard>(Hand.Count);
            for (int i = 0; i < Hand.Count; i++)
                all.Add(Hand[i]);

            TraditionalCard best = null;
            deadwoodAfter = int.MaxValue;
            var rest = new List<TraditionalCard>(all.Count);

            foreach (TraditionalCard candidate in all)
            {
                rest.Clear();
                foreach (TraditionalCard card in all)
                    if (card != candidate)
                        rest.Add(card);

                int deadwood = MeldDetector.CalculateDeadwood(rest, MeldDetector.FindOptimalMelds(rest));
                if (deadwood < deadwoodAfter ||
                    (deadwood == deadwoodAfter && Meld.GetCardPoints(candidate) > Meld.GetCardPoints(best)))
                {
                    deadwoodAfter = deadwood;
                    best = candidate;
                }
            }
            return best;
        }

        public void ResetForNewRound()
        {
            Melds.Clear();
            Deadwood = 0;
            HasKnocked = false;
            HasGin = false;
            RoundScore = 0;
            IsMyTurn = false;
            HasDrawn = false;
        }
    }
}
```

- `AnalyzeHand()` finds the best melds and the deadwood. The game calls it whenever the hand changes.
- `HasGin` is true when ten cards leave no deadwood.
- `FindBestDiscard` looks at an eleven card hand and finds the card whose removal leaves the least deadwood. That is the card to discard when knocking or going Gin: **you discard first, and only the ten cards that remain are counted.**
- `HasKnocked`, `HasDrawn`, `IsMyTurn` are simple flags. Rules and the game read and write them.

### Step 4.2: The Computer Player

The computer player is the same thing with a marker type, so the game can tell a person from a computer, plus the "brain" that makes its choices.

**Create:** `Samples/GinRummy/Core/GinRummy/Players/GinRummyNPCPlayer.cs`

```csharp
using CardEngine;

namespace GinRummy
{
    public class GinRummyNPCPlayer : GinRummyPlayer
    {
        // NPC logic lives in a separate class
        public GinRummyNPC AI { get; private set; }

        public GinRummyNPCPlayer(string name, CardsGame game)
            : base(name, game)
        {
            AI = new GinRummyNPC(this);
        }
    }
}
```

**Create:** `Samples/GinRummy/Core/GinRummy/AI/GinRummyNPC.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using CardEngine;

namespace GinRummy
{
    public class GinRummyNPC
    {
        private GinRummyPlayer player;
        private Random random;

        public GinRummyNPC(GinRummyPlayer player)
        {
            this.player = player;
            this.random = new Random();
        }

        // Should we grab the discard pile's top card?
        public bool ShouldDrawFromDiscard(TraditionalCard topDiscard)
        {
            if (topDiscard == null)
                return false;

            var testHand = GetCurrentHandCards();
            testHand.Add(topDiscard);
            var melds = MeldDetector.FindOptimalMelds(testHand);
            int newDeadwood = MeldDetector.CalculateDeadwood(testHand, melds);

            return newDeadwood < player.Deadwood;
        }

        // Which card should we discard?
        public TraditionalCard SelectCardToDiscard()
        {
            var handCards = GetCurrentHandCards();
            var melds = MeldDetector.FindOptimalMelds(handCards);
            var meldedCards = GetMeldedCards(melds);
            var deadwood = handCards.Where(card => !meldedCards.Contains(card)).ToList();

            if (deadwood.Any())
                // Get rid of the highest-value useless card
                return deadwood.OrderByDescending(Meld.GetCardPoints).First();
            
            // No deadwood; sacrifice a card from a meld
            return SelectCardFromMelds(melds);
        }

        // Is it time to knock?
        /// <param name="deadwood">The deadwood the hand would have after the knocking discard.</param>
        public bool ShouldKnock(int deadwood)
        {
            // Knock if deadwood is very low
            if (deadwood == 0)
                return true;

            if (deadwood <= 5)
                return true;

            // Knock with higher deadwood with some probability
            if (deadwood <= 10)
            {
                // 50% chance if deadwood is 6-10
                return random.NextDouble() < 0.5;
            }

            return false;
        }

        /// <summary>
        /// Evaluates how useful a card is for melds
        /// </summary>
        private int EvaluateCardUsefulness(TraditionalCard card, List<TraditionalCard> hand)
        {
            int usefulness = 0;

            // Check for potential sets (same rank)
            int sameRankCount = hand.Count(c => c.Value == card.Value);
            usefulness += sameRankCount * 10;

            // Check for potential runs (consecutive same suit)
            var sameSuit = hand.Where(c => c.Type == card.Type).ToList();

            foreach (var otherCard in sameSuit)
            {
                int valueDiff = Math.Abs(
                    GetCardNumericValue(card) - GetCardNumericValue(otherCard));

                if (valueDiff == 1)
                    usefulness += 15; // Adjacent card
                else if (valueDiff == 2)
                    usefulness += 5;  // One card away
            }

            return usefulness;
        }

        /// <summary>
        /// Selects a card to discard from melds (when no deadwood)
        /// </summary>
        private TraditionalCard SelectCardFromMelds(List<Meld> melds)
        {
            // Find the smallest meld
            var smallestMeld = melds.OrderBy(m => m.Cards.Count).First();

            // Discard highest value card from smallest meld
            return smallestMeld.Cards.OrderByDescending(card => Meld.GetCardPoints(card)).First();
        }

        /// <summary>
        /// Gets all cards currently in melds
        /// </summary>
        private HashSet<TraditionalCard> GetMeldedCards(List<Meld> melds)
        {
            var meldedCards = new HashSet<TraditionalCard>();

            foreach (var meld in melds)
            {
                foreach (var card in meld.Cards)
                {
                    meldedCards.Add(card);
                }
            }

            return meldedCards;
        }

        /// <summary>
        /// Gets current hand as list
        /// </summary>
        private List<TraditionalCard> GetCurrentHandCards()
        {
            List<TraditionalCard> cards = new List<TraditionalCard>();

            for (int i = 0; i < player.Hand.Count; i++)
            {
                cards.Add(player.Hand[i]);
            }

            return cards;
        }

        /// <summary>
        /// Gets numeric value for card
        /// </summary>
        private int GetCardNumericValue(TraditionalCard card)
        {
            switch (card.Value)
            {
                case CardValue.Ace: return 1;
                case CardValue.Two: return 2;
                case CardValue.Three: return 3;
                case CardValue.Four: return 4;
                case CardValue.Five: return 5;
                case CardValue.Six: return 6;
                case CardValue.Seven: return 7;
                case CardValue.Eight: return 8;
                case CardValue.Nine: return 9;
                case CardValue.Ten: return 10;
                case CardValue.Jack: return 11;
                case CardValue.Queen: return 12;
                case CardValue.King: return 13;
                default: return 0;
            }
        }
    }
}
```

The opponent is deliberately simple, so you can read all of it:

- It takes the top discard only if that lowers its deadwood.
- It discards its highest-value card that is not in a meld.
- It knocks if the knocking discard would leave 5 or less, and about half the time if that would leave 6 to 10.

A smarter opponent that remembers what has been discarded is a good first extension (see the end).

---

## Part 5: Rules

A **rule**, in CardEngine, is a small class that watches the game and tells you when something has happened. It does not change the game: it raises an event, and the game decides what to do about it. `CardsGame` keeps a list called `rules`, and the game calls `CheckRules()` every frame, which calls `Check()` on each rule.

Here the three rules watch flags and counts that the game and players set. They are honest about how little they do: **scoring, the opening offer, drawing and the reshuffle are not rules, they are methods of the game class.** That is a choice. Put something in a rule when you want the engine to check it every frame and tell you when it first becomes true.

### Step 5.1: Knock Rule

**Create:** `Samples/GinRummy/Core/GinRummy/Rules/KnockRule.cs`

```csharp
using System;
using CardEngine;

namespace GinRummy
{
    public class KnockEventArgs : EventArgs
    {
        public GinRummyPlayer Player { get; set; }
    }

    /// <summary>
    /// Rule that fires when a player knocks
    /// </summary>
    public class KnockRule : GameRule
    {
        private readonly GinRummyCardGame game;

        public KnockRule(GinRummyCardGame game)
        {
            this.game = game;
        }

        public override void Check()
        {
            foreach (var player in game.Players)
            {
                if (player is GinRummyPlayer ginPlayer)
                {
                    if (ginPlayer.HasKnocked && !ginPlayer.HasGin)
                    {
                        FireRuleMatch(new KnockEventArgs { Player = ginPlayer });
                        return;
                    }
                }
            }
        }
    }
}
```

### Step 5.2: Gin Rule

**Create:** `Samples/GinRummy/Core/GinRummy/Rules/GinRule.cs`

```csharp
using System;
using CardEngine;

namespace GinRummy
{
    public class GinEventArgs : EventArgs
    {
        public GinRummyPlayer Player { get; set; }
    }

    /// <summary>
    /// Rule that fires when a player gets Gin
    /// </summary>
    public class GinRule : GameRule
    {
        private readonly GinRummyCardGame game;

        public GinRule(GinRummyCardGame game)
        {
            this.game = game;
        }

        public override void Check()
        {
            foreach (var player in game.Players)
            {
                if (player is GinRummyPlayer ginPlayer)
                {
                    if (ginPlayer.HasGin)
                    {
                        FireRuleMatch(new GinEventArgs { Player = ginPlayer });
                        return;
                    }
                }
            }
        }
    }
}
```

### Step 5.3: Turn Complete Rule

A turn is complete when a player who drew has gone from 11 cards back to 10. That one transition tells the game to pass play on.

**Create:** `Samples/GinRummy/Core/GinRummy/Rules/TurnCompleteRule.cs`

```csharp
using System;
using CardEngine;

namespace GinRummy
{
    public class TurnCompleteEventArgs : EventArgs
    {
        public GinRummyPlayer Player { get; set; }
    }

    /// <summary>
    /// Rule that fires when a player completes their turn
    /// </summary>
    public class TurnCompleteRule : GameRule
    {
        private readonly GinRummyCardGame game;
        private int previousHandCount = -1;

        public TurnCompleteRule(GinRummyCardGame game)
        {
            this.game = game;
        }

        public override void Check()
        {
            var currentPlayer = game.GetCurrentGinRummyPlayer();

            if (currentPlayer != null && currentPlayer.IsMyTurn)
            {
                // Turn is complete when player has drawn and discarded
                // (hand back to 10 cards after temporarily having 11)
                if (currentPlayer.HasDrawn && currentPlayer.Hand.Count == 10)
                {
                    if (previousHandCount == 11)
                    {
                        FireRuleMatch(new TurnCompleteEventArgs { Player = currentPlayer });
                        previousHandCount = 10;
                    }
                }
                else if (currentPlayer.Hand.Count == 11)
                {
                    previousHandCount = 11;
                }
            }
        }
    }
}
```

> **About compiling.** These three rules and the players refer to `GinRummyCardGame`, which you write in Part 7. The project will not build cleanly until then, so red squiggles are normal. The parts that need nothing from the game class (Part 3 and Part 6) build on their own.

---

## Part 6: Showing the Cards

Everything so far was logic. This part is how the cards look and move. These four classes depend only on the engine, so they compile as soon as you add them, and you could use them in a different game.

The engine already has `AnimatedHandGameComponent`, which draws the cards of a `Hand` in a row and keeps up as cards arrive and leave. We extend it for a fan, for dragging, and for the piles.

### Step 6.1: A Hand Organiser

Before the fan, a small helper that sorts a hand: melds first, deadwood after, each group in rank order. The game uses it to lay out a hand at the end of a round, so a person can see at a glance why it scored.

**Create:** `Samples/GinRummy/Core/GinRummy/UI/HandOrganizer.cs`

```csharp
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using CardEngine;

namespace GinRummy
{
    /// <summary>
    /// Organizes cards in hand for better visualization
    /// </summary>
    public class HandOrganizer
    {
        /// <summary>
        /// Sorts and groups cards for display
        /// </summary>
        public static List<TraditionalCard> OrganizeHand(List<TraditionalCard> cards, List<Meld> melds)
        {
            List<TraditionalCard> organized = new List<TraditionalCard>();

            // Get cards in melds
            var meldedCards = new HashSet<TraditionalCard>();
            foreach (var meld in melds)
            {
                foreach (var card in meld.Cards)
                {
                    meldedCards.Add(card);
                }
            }

            // Add melded cards first (grouped by meld)
            foreach (var meld in melds)
            {
                organized.AddRange(meld.Cards);
            }

            // Add remaining cards (deadwood) sorted
            var deadwood = cards.Where(c => !meldedCards.Contains(c))
                               .OrderBy(c => c.Type)
                               .ThenBy(c => GetCardNumericValue(c))
                               .ToList();

            organized.AddRange(deadwood);

            return organized;
        }

        private static int GetCardNumericValue(TraditionalCard card)
        {
            switch (card.Value)
            {
                case CardValue.Ace: return 1;
                case CardValue.Two: return 2;
                case CardValue.Three: return 3;
                case CardValue.Four: return 4;
                case CardValue.Five: return 5;
                case CardValue.Six: return 6;
                case CardValue.Seven: return 7;
                case CardValue.Eight: return 8;
                case CardValue.Nine: return 9;
                case CardValue.Ten: return 10;
                case CardValue.Jack: return 11;
                case CardValue.Queen: return 12;
                case CardValue.King: return 13;
                default: return 0;
            }
        }

        /// <summary>
        /// Calculates card positions for visual display
        /// </summary>
        public static List<Vector2> CalculateCardPositions(
            int cardCount,
            Vector2 startPosition,
            float cardSpacing,
            List<int> meldBreaks = null)
        {
            List<Vector2> positions = new List<Vector2>();

            float currentX = startPosition.X;

            for (int i = 0; i < cardCount; i++)
            {
                positions.Add(new Vector2(currentX, startPosition.Y));

                // Add extra space between melds
                if (meldBreaks != null && meldBreaks.Contains(i))
                {
                    currentX += cardSpacing + 20; // Extra gap
                }
                else
                {
                    currentX += cardSpacing;
                }
            }

            return positions;
        }
    }
}
```

### Step 6.2: A Hand as a Fan

This is the biggest piece of the display. The idea in one paragraph: card number *n* of a hand sits at a position along a shallow arc and leans by *n* times a small angle, so the whole hand is a fan. The human's fan opens toward the player; an opponent's is the same fan turned around, as if the opponent held it. Each card **eases** toward its slot a little every frame instead of jumping, so when a card leaves or joins the hand, the others glide.

Three details make it feel right:

1. **The fan keeps its own left to right order**, separate from the order of the cards in the `Hand`. A Gin player arranges cards as they like, and melds mean the same whatever the order. Reordering the picture never touches the model.
2. **Hit tests turn the pointer back.** Each card leans, so to ask "is the pointer on this card?" the code rotates the pointer by minus that lean and tests a plain rectangle.
3. **Picking a card up** (`BeginDrag`, `UpdateDrag`, `EndDrag`) lifts it, adds a shadow, follows the pointer, and opens a gap in the fan where the card would land.

**Create:** `Samples/GinRummy/Core/GinRummy/UI/GinRummyAnimatedHand.cs`

```csharp
using System;
using System.Collections.Generic;
using CardEngine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GinRummy
{
    /// <summary>
    /// A hand drawn as a fan: the cards sit on a shallow arc and each leans a little further than the one before.
    /// The human's fan opens towards the player; a <paramref name="seenFromBehind"/> fan is the same fan turned
    /// round, as an opponent across the table would hold it. Cards ease into their slots, so a card that leaves
    /// or joins the hand makes the others glide rather than jump.
    ///
    /// The fan keeps its own left to right order, separate from the order of the cards in the <see cref="Hand"/>,
    /// because a Gin player arranges their cards as they like (melds mean the same whatever the order).
    /// A card can be picked up and dropped somewhere else in the fan: see <see cref="BeginDrag"/>.
    /// </summary>
    public class GinRummyAnimatedHand : AnimatedHandGameComponent
    {
        private const int MinimumLayout = 10;   // a hand is laid out for ten cards even while it is being dealt
        private const int DrawOrderBase = 100;  // above the piles, so a card in flight is never hidden by one
        private const int DraggedDrawOrder = 600;

        private float spacing;
        private float fanStep;
        private readonly float curve;
        private readonly bool seenFromBehind;

        // Where the fan rests, and where it is easing to (see Spread)
        private readonly float homeSpacing, homeFanStep;
        private readonly Vector2 homeAnchor;
        private float targetSpacing, targetFanStep;
        private Vector2 targetAnchor;

        // Slots where a new group of cards starts (the melds of a revealed hand), and the gap between groups
        private readonly List<int> groupStarts = new List<int>();
        private float groupGap, targetGroupGap;
        private const float GroupGapWidth = 16f;

        // The cards left to right as the player sees them
        private readonly List<TraditionalCard> order = new List<TraditionalCard>();

        // The card being carried, if any
        private AnimatedCardsGameComponent dragVisual;
        private TraditionalCard dragCard;
        private Vector2 dragOffset;
        private int dragInsert;

        /// <param name="anchor">Where the middle card's sprite goes (its top left corner).</param>
        /// <param name="spacing">Pixels from one card to the next along the row.</param>
        /// <param name="fanStep">How many radians each card leans more than its neighbour.</param>
        /// <param name="curve">How many pixels the arc drops at one card from the middle, squared.</param>
        /// <param name="seenFromBehind">True for an opponent's fan, which is turned round.</param>
        public GinRummyAnimatedHand(int place, Vector2 anchor, float spacing, float fanStep, float curve, bool seenFromBehind,
            Hand hand, CardsGame game, SpriteBatch spriteBatch, Matrix globalTransformation)
            : base(place, hand, game, spriteBatch, globalTransformation)
        {
            CurrentPosition = anchor;
            this.spacing = spacing;
            this.fanStep = fanStep;
            this.curve = curve;
            this.seenFromBehind = seenFromBehind;
            homeSpacing = targetSpacing = spacing;
            homeFanStep = targetFanStep = fanStep;
            homeAnchor = targetAnchor = anchor;

            for (int i = 0; i < hand.Count; i++)
                order.Add(hand[i]);
            hand.ReceivedCard += Hand_ReceivedCard;
            hand.LostCard += Hand_LostCard;
        }

        private void Hand_ReceivedCard(object sender, CardEventArgs e) => order.Add(e.Card);

        private void Hand_LostCard(object sender, CardEventArgs e)
        {
            order.Remove(e.Card);
            if (e.Card == dragCard)
            {
                dragCard = null;
                dragVisual = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            Hand.ReceivedCard -= Hand_ReceivedCard;
            Hand.LostCard -= Hand_LostCard;
            base.Dispose(disposing);
        }

        private float Middle => (Math.Max(Hand.Count, MinimumLayout) - 1) / 2f;

        public override Vector2 GetCardRelativePosition(int cardLocationInHand)
        {
            float t = cardLocationInHand - Middle;
            float drop = curve * t * t;
            return new Vector2(t * spacing + GroupOffset(cardLocationInHand), seenFromBehind ? -drop : drop);
        }

        /// <summary>Extra distance along the row for the gaps between groups, centred on the row.</summary>
        private float GroupOffset(int slot)
        {
            if (groupStarts.Count == 0 && groupGap < 0.01f)
                return 0f;

            int gapsBefore = 0;
            for (int i = 0; i < groupStarts.Count; i++)
                if (groupStarts[i] <= slot)
                    gapsBefore++;
            return groupGap * (gapsBefore - groupStarts.Count / 2f);
        }

        /// <summary>
        /// Opens the fan out (a revealed hand, so it can be read) or closes it back to how it rests.
        /// The cards glide there.
        /// </summary>
        /// <param name="openSpacing">Pixels from card to card when open.</param>
        /// <param name="openFanStep">How far each card leans more than its neighbour when open.</param>
        /// <param name="openAnchor">Where the middle card goes when open.</param>
        public void Spread(bool open, float openSpacing, float openFanStep, Vector2 openAnchor)
        {
            targetSpacing = open ? openSpacing : homeSpacing;
            targetFanStep = open ? openFanStep : homeFanStep;
            targetAnchor = open ? openAnchor : homeAnchor;
            if (!open)
                ClearGroups();
        }

        /// <summary>
        /// Puts the cards in this left to right order, with a gap before each of <paramref name="groupStartSlots"/>
        /// (the first slot of every group after the first).
        /// </summary>
        public void SetOrder(IList<TraditionalCard> cards, IList<int> groupStartSlots)
        {
            order.Clear();
            for (int i = 0; i < cards.Count; i++)
                order.Add(cards[i]);

            groupStarts.Clear();
            for (int i = 0; i < groupStartSlots.Count; i++)
                groupStarts.Add(groupStartSlots[i]);
            targetGroupGap = groupStarts.Count > 0 ? GroupGapWidth : 0f;
        }

        /// <summary>How many gaps between groups the hand has (one fewer than its groups).</summary>
        public int GroupGaps => groupStarts.Count;

        /// <summary>The gap, in pixels, left between two groups.</summary>
        public static float GroupGap => GroupGapWidth;

        /// <summary>Closes the gaps between groups.</summary>
        public void ClearGroups()
        {
            targetGroupGap = 0f;
            groupStarts.Clear();
        }

        /// <summary>How far card number <paramref name="cardLocationInHand"/> leans, in radians.</summary>
        public float GetCardRotation(int cardLocationInHand)
        {
            float t = cardLocationInHand - Middle;
            return seenFromBehind ? -t * fanStep : t * fanStep;
        }

        /// <summary>The top left of the sprite for a slot in the fan: where a card dealt to that slot must land.</summary>
        public Vector2 SlotPosition(int slot) => CurrentPosition + GetCardRelativePosition(slot);

        /// <summary>The slot a card sits in, counted from the left.</summary>
        public int SlotOf(TraditionalCard card) => order.IndexOf(card);

        #region Picking cards up

        /// <summary>True if a point is over the fan or just above it: where a card dropped is kept.</summary>
        public bool IsOverFan(Vector2 point)
        {
            Vector2 first = SlotPosition(0);
            Vector2 last = SlotPosition(Math.Max(Hand.Count, MinimumLayout) - 1);
            return point.X > first.X - 60f && point.X < last.X + 140f && point.Y > CurrentPosition.Y - 100f;
        }

        /// <summary>True while a card is being carried.</summary>
        public bool IsDragging => dragVisual != null;

        public TraditionalCard DraggedCard => dragCard;

        /// <summary>
        /// The card under a point, topmost first (cards overlap, the rightmost is on top). A card still in flight
        /// is skipped. Each card leans, so the point is turned back by the lean before the box test.
        /// </summary>
        public TraditionalCard CardAt(Vector2 point)
        {
            for (int i = order.Count - 1; i >= 0; i--)
            {
                AnimatedCardsGameComponent visual = GetCardGameComponent(order[i]);
                if (visual == null || visual.IsAnimating || visual == dragVisual)
                    continue;

                Vector2 offset = point - (visual.CurrentPosition + new Vector2(40f, 53f));
                float cos = MathF.Cos(-visual.CurrentRotation), sin = MathF.Sin(-visual.CurrentRotation);
                float x = offset.X * cos - offset.Y * sin;
                float y = offset.X * sin + offset.Y * cos;
                float halfWidth = 40f * AnimationConstants.CardDrawScaleMultiplier * CardScale;
                float halfHeight = 53f * AnimationConstants.CardDrawScaleMultiplier * CardScale;
                if (Math.Abs(x) <= halfWidth && Math.Abs(y) <= halfHeight)
                    return order[i];
            }
            return null;
        }

        /// <summary>Picks a card up. The card lifts and follows the pointer, and the others make room.</summary>
        public void BeginDrag(TraditionalCard card, Vector2 pointer)
        {
            AnimatedCardsGameComponent visual = GetCardGameComponent(card);
            if (visual == null || dragVisual != null)
                return;

            dragVisual = visual;
            dragCard = card;
            dragOffset = pointer - visual.CurrentPosition;
            dragInsert = order.IndexOf(card);

            visual.CurrentScale = CardScale * 1.12f;
            visual.DrawShadow = true;
            visual.ShadowOffset = new Vector2(10f, 12f);
        }

        /// <summary>Moves the carried card to the pointer and works out which gap it is over.</summary>
        public void UpdateDrag(Vector2 pointer)
        {
            if (dragVisual == null)
                return;

            dragVisual.CurrentPosition = pointer - dragOffset;

            // The gap is the slot whose middle the card is nearest, counted along the row
            float firstCentre = SlotPosition(0).X + 40f;
            float cardCentre = dragVisual.CurrentPosition.X + 40f;
            dragInsert = (int)MathHelper.Clamp(MathF.Round((cardCentre - firstCentre) / spacing), 0, order.Count - 1);
        }

        /// <summary>
        /// Puts the carried card down. With <paramref name="reorder"/> it takes the gap it is over, otherwise it
        /// returns to where it came from. Either way it eases into its slot.
        /// </summary>
        public void EndDrag(bool reorder)
        {
            if (dragVisual == null)
                return;

            if (reorder)
            {
                order.Remove(dragCard);
                order.Insert((int)MathHelper.Clamp(dragInsert, 0, order.Count), dragCard);
            }

            dragVisual.CurrentScale = CardScale;
            dragVisual.DrawShadow = false;
            dragVisual.Color = Color.White;
            dragVisual = null;
            dragCard = null;
        }

        #endregion

        /// <summary>
        /// When true, cards that have finished flying stay where they landed. Used while the cards are swept
        /// back to the stock, so they do not ease back to their slots before the next deal.
        /// </summary>
        public bool Hold { get; set; }

        /// <summary>How big the cards are drawn (1 is the normal size). The human's hand is a little bigger, to read on a phone.</summary>
        public float CardScale { get; set; } = 1f;

        public override void Update(GameTime gameTime)
        {
            if (Hold)
                return;

            // Not calling base: it would snap every card straight to its slot. This eases them there instead.
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            float ease = 1f - MathF.Exp(-14f * dt);

            // The fan opens and closes slowly, a gentler glide than a card finding its slot
            float open = 1f - MathF.Exp(-5f * dt);
            spacing = MathHelper.Lerp(spacing, targetSpacing, open);
            fanStep = MathHelper.Lerp(fanStep, targetFanStep, open);
            groupGap = MathHelper.Lerp(groupGap, targetGroupGap, open);
            CurrentPosition = Vector2.Lerp(CurrentPosition, targetAnchor, open);

            int slot = 0;   // the next free slot, counting only the cards that are not being carried
            for (int i = 0; i < order.Count; i++)
            {
                AnimatedCardsGameComponent card = GetCardGameComponent(order[i]);
                if (card == null)
                    continue;

                if (card == dragVisual)
                {
                    // Carried: it follows the pointer (UpdateDrag), stands up straight and draws on top
                    card.DrawOrder = DraggedDrawOrder;
                    card.CurrentRotation = MathHelper.Lerp(card.CurrentRotation, 0f, ease);
                    continue;
                }

                // Leave a gap where the carried card would land
                int mySlot = dragVisual != null && slot >= dragInsert ? slot + 1 : slot;
                slot++;

                if (card.DrawOrder != DrawOrderBase + mySlot)
                    card.DrawOrder = DrawOrderBase + mySlot;

                float rotation = GetCardRotation(mySlot);

                // A card in flight is moved by its animation, but it already leans like its slot
                if (card.IsAnimating)
                {
                    card.CurrentRotation = rotation;
                    continue;
                }

                Vector2 target = SlotPosition(mySlot);
                card.CurrentPosition = Vector2.DistanceSquared(card.CurrentPosition, target) < 0.25f
                    ? target
                    : Vector2.Lerp(card.CurrentPosition, target, ease);
                card.CurrentRotation = MathHelper.Lerp(card.CurrentRotation, rotation, ease);
                card.CurrentScale = MathHelper.Lerp(card.CurrentScale, CardScale, ease);
            }
        }
    }
}
```

### Step 6.3: The Stock and Discard Piles

Both piles show their top four cards as a little fan, and you tap or drag them. `CardFanPile` is that fan. Where a hand's cards lie on a shallow arc, a pile's cards lie on a circle of a given `radius`: each card under the top one is turned a further `stepAngle` about a point below the pile, so the cards lean to match the curve and the fan looks even. `tilt` turns the whole fan: the discard pile is tilted 15 degrees to the right so it reads as a different pile from the stock.

`Sync` is the one method the game calls: give it the cards the pile should show, bottom to top, and it keeps the pictures it already has, creates the new ones and removes the rest.

**Create:** `Samples/GinRummy/Core/GinRummy/UI/CardFanPile.cs`

```csharp
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;

namespace GinRummy
{
    /// <summary>
    /// A pile drawn as a small fan of up to four cards, the top card exactly at <see cref="TopPosition"/>.
    /// The pile is only a picture of the top of a deck or a Hand: the game keeps the real cards and calls
    /// <see cref="Sync"/> whenever they change. Cards the pile already shows stay put and ease into their
    /// new place in the fan; a card that is new on top is handed back so the game can fly it in.
    /// </summary>
    public class CardFanPile : GameComponent
    {
        private const int DrawOrderBase = 10;   // above the table, below the hands (see GinRummyAnimatedHand)
        private readonly CardsGame cardGame;
        private readonly SpriteBatch spriteBatch;
        private readonly Matrix globalTransformation;
        private readonly List<AnimatedCardsGameComponent> cards = new List<AnimatedCardsGameComponent>(); // bottom to top

        // The fan is an arc, like a hand of cards held at the bottom: each card under the top one is turned
        // a further stepAngle about a pivot that is radius below the top card's middle, so the cards lie on a
        // circle and lean to match. The whole fan is then turned by tilt.
        private readonly float radius, stepAngle, tilt;

        /// <summary>Where the top card's sprite goes (its top left corner).</summary>
        public Vector2 TopPosition { get; }

        /// <summary>True for a stock pile (card backs), false for a discard pile.</summary>
        public bool FaceDown { get; }

        /// <summary>How many cards the fan shows at most.</summary>
        public int MaxCards { get; set; } = 4;

        /// <summary>The top card's visual, or null when the pile is empty.</summary>
        public AnimatedCardsGameComponent Top => cards.Count > 0 ? cards[cards.Count - 1] : null;

        /// <summary>All the pile's visuals, bottom to top.</summary>
        public IReadOnlyList<AnimatedCardsGameComponent> Cards => cards;

        public CardFanPile(Game game, CardsGame cardGame, SpriteBatch spriteBatch, Matrix globalTransformation,
            Vector2 topPosition, bool faceDown, float radius = 160f, float stepAngle = -0.10f, float tilt = 0f)
            : base(game)
        {
            this.radius = radius;
            this.stepAngle = stepAngle;
            this.tilt = tilt;
            this.cardGame = cardGame;
            this.spriteBatch = spriteBatch;
            this.globalTransformation = globalTransformation;
            TopPosition = topPosition;
            FaceDown = faceDown;
        }

        /// <summary>
        /// Shows these cards, bottom to top (only the top <see cref="MaxCards"/> are used).
        /// Returns the visual of the top card if it is new, so the caller can animate it, otherwise null.
        /// </summary>
        public AnimatedCardsGameComponent Sync(IList<TraditionalCard> bottomToTop)
        {
            int first = Math.Max(0, bottomToTop.Count - MaxCards);
            var next = new List<AnimatedCardsGameComponent>(MaxCards);
            AnimatedCardsGameComponent added = null;

            for (int i = first; i < bottomToTop.Count; i++)
            {
                TraditionalCard card = bottomToTop[i];
                AnimatedCardsGameComponent visual = Take(card);
                if (visual != null)
                    visual.Color = Color.White;   // a card that has been covered is no longer highlighted
                else
                {
                    visual = new AnimatedCardsGameComponent(card, cardGame, spriteBatch, globalTransformation)
                    {
                        IsFaceDown = FaceDown
                    };
                    int depth = bottomToTop.Count - 1 - i;
                    visual.CurrentPosition = SlotPosition(depth);
                    visual.CurrentRotation = SlotRotation(depth);
                    Game.Components.Add(visual);
                    added = visual;
                }
                next.Add(visual);
            }

            // Whatever is left in the old list has left the pile
            for (int i = 0; i < cards.Count; i++)
                Game.Components.Remove(cards[i]);

            cards.Clear();
            cards.AddRange(next);
            return added == Top ? added : null;
        }

        /// <summary>When true, cards that have finished flying stay where they landed instead of easing back to the fan.</summary>
        public bool Hold { get; set; }

        /// <summary>Removes every visual.</summary>
        public void Clear()
        {
            for (int i = 0; i < cards.Count; i++)
                Game.Components.Remove(cards[i]);
            cards.Clear();
            Hold = false;
        }

        /// <summary>True if a point is over the pile (a generous box around the top card and the fan).</summary>
        public bool Contains(Vector2 point)
        {
            // Turn the point back by the pile's tilt, then it is a box from the left end of the fan to the
            // right edge of the top card
            Vector2 centre = TopPosition + new Vector2(40f, 53f);
            Vector2 offset = point - centre;
            float cos = MathF.Cos(-tilt), sin = MathF.Sin(-tilt);
            var local = new Vector2(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
            float left = -60f + radius * MathF.Sin(stepAngle * Math.Max(0, cards.Count - 1));
            return local.X > left && local.X < 60f && Math.Abs(local.Y) < 75f;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (Hold)
                return;

            float ease = 1f - MathF.Exp(-14f * (float)gameTime.ElapsedGameTime.TotalSeconds);
            for (int i = 0; i < cards.Count; i++)
            {
                AnimatedCardsGameComponent visual = cards[i];
                int depth = cards.Count - 1 - i;

                if (visual.DrawOrder != DrawOrderBase + i)
                    visual.DrawOrder = DrawOrderBase + i;

                // A card in flight is moved by its animation
                if (visual.IsAnimating)
                    continue;

                Vector2 target = SlotPosition(depth);
                visual.CurrentPosition = Vector2.DistanceSquared(visual.CurrentPosition, target) < 0.25f
                    ? target
                    : Vector2.Lerp(visual.CurrentPosition, target, ease);
                visual.CurrentRotation = MathHelper.Lerp(visual.CurrentRotation, SlotRotation(depth), ease);
            }
        }

        /// <summary>Where a card <paramref name="depth"/> places under the top card sits (0 is the top).</summary>
        private Vector2 SlotPosition(int depth) => TopPosition + Rotate(ArcOffset(depth), tilt);

        private float SlotRotation(int depth) => tilt + stepAngle * depth;

        /// <summary>Where the card <paramref name="depth"/> places under the top one sits, before the tilt, on the arc.</summary>
        private Vector2 ArcOffset(int depth)
        {
            float angle = stepAngle * depth;
            return new Vector2(radius * MathF.Sin(angle), radius * (1f - MathF.Cos(angle)));
        }

        private static Vector2 Rotate(Vector2 v, float angle)
        {
            float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
            return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
        }

        /// <summary>Removes and returns the old visual for this card, if the pile has one.</summary>
        private AnimatedCardsGameComponent Take(TraditionalCard card)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Card == card)
                {
                    AnimatedCardsGameComponent visual = cards[i];
                    cards.RemoveAt(i);
                    return visual;
                }
            }
            return null;
        }
    }
}
```

### Step 6.4: The Discard Target

When the discard pile is empty (just after you pull its only card into your hand) there is nothing to drop a card onto, and a player cannot tell where to drop. The fix is a gold rounded rectangle, with a faint "Discarded", drawn underneath the cards: empty, you see it; with cards on it, they hide it. It lights up while you carry a card over it. The outline texture is made in code, pixel by pixel from the distance to the edge of a rounded box, so there is no art to load.

**Create:** `Samples/GinRummy/Core/GinRummy/UI/DiscardTarget.cs`

```csharp
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GinRummy
{
    /// <summary>
    /// A gold rounded rectangle marking where the discard pile goes, with a faint label. It is drawn under the cards,
    /// so once cards are on the pile it cannot be seen. It lights up while a card is being carried over it.
    /// </summary>
    public class DiscardTarget : DrawableGameComponent
    {
        // The outline is made once, twice as big as it is drawn so the edge stays sharp
        private const int TextureWidth = 200, TextureHeight = 264;
        private const float Radius = 26f, BorderWidth = 5f;

        private readonly SpriteBatch spriteBatch;
        private readonly Matrix globalTransformation;
        private readonly Vector2 centre;
        private readonly float tilt;
        private readonly SpriteFont font;
        private readonly string label;
        private readonly Vector2 labelOrigin;
        private Texture2D outline;

        /// <summary>True while a card that could be dropped here is over it.</summary>
        public bool Highlight { get; set; }

        /// <param name="centre">The middle of the pile (where the centre of the top card goes).</param>
        /// <param name="tilt">How far the pile is turned, in radians.</param>
        public DiscardTarget(Game game, SpriteBatch spriteBatch, Matrix globalTransformation,
            Vector2 centre, float tilt, SpriteFont font, string label)
            : base(game)
        {
            this.spriteBatch = spriteBatch;
            this.globalTransformation = globalTransformation;
            this.centre = centre;
            this.tilt = tilt;
            this.font = font;
            this.label = label;
            labelOrigin = font.MeasureString(label) / 2f;

            DrawOrder = 5;   // above the table, below every card
            outline = MakeOutline(game.GraphicsDevice);
        }

        public override void Draw(GameTime gameTime)
        {
            Color border = Highlight ? Color.White : new Color(212, 175, 55);   // gold
            float fade = Highlight ? 1f : 0.85f;

            spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, globalTransformation);

            // A touch smaller than a card (100 x 132) so a card on top hides it completely
            spriteBatch.Draw(outline, centre, null, border * fade, tilt,
                new Vector2(TextureWidth / 2f, TextureHeight / 2f), 0.48f, SpriteEffects.None, 0f);

            // Faint, so it reads as a hint and not as a card
            spriteBatch.DrawString(font, label, centre, Color.White * (Highlight ? 0.7f : 0.28f), tilt,
                labelOrigin, 0.55f, SpriteEffects.None, 0f);

            spriteBatch.End();
        }

        /// <summary>
        /// A white rounded rectangle outline with a faint fill, drawn pixel by pixel from its distance to the edge.
        /// SpriteBatch expects premultiplied colours, so the colour is scaled by its alpha.
        /// </summary>
        private static Texture2D MakeOutline(GraphicsDevice device)
        {
            var pixels = new Color[TextureWidth * TextureHeight];
            float halfW = TextureWidth / 2f, halfH = TextureHeight / 2f;

            for (int y = 0; y < TextureHeight; y++)
            {
                for (int x = 0; x < TextureWidth; x++)
                {
                    // Distance from the edge of a rounded box: negative inside, positive outside
                    float px = MathF.Abs(x + 0.5f - halfW) - (halfW - 1f - Radius);
                    float py = MathF.Abs(y + 0.5f - halfH) - (halfH - 1f - Radius);
                    float outside = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f));
                    float distance = outside + MathF.Min(MathF.Max(px, py), 0f) - Radius;

                    // One pixel of softness on both edges of the border; a faint fill inside
                    float edge = MathHelper.Clamp(0.5f - distance, 0f, 1f);
                    float inner = MathHelper.Clamp(0.5f + distance + BorderWidth, 0f, 1f);
                    float line = edge * inner;
                    float fill = edge * (1f - inner) * 0.08f;
                    float alpha = MathHelper.Clamp(line + fill, 0f, 1f);

                    pixels[y * TextureWidth + x] = new Color(alpha, alpha, alpha, alpha);
                }
            }

            var texture = new Texture2D(device, TextureWidth, TextureHeight);
            texture.SetData(pixels);
            return texture;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && outline != null)
            {
                outline.Dispose();
                outline = null;
            }
            base.Dispose(disposing);
        }
    }
}
```

---

## Part 7: The Game Class

`GinRummyCardGame` is where everything meets. It is long, so it is a `partial` class split over eight files, the same way Blank splits its own game class (`BlankCardGame.Rendering.cs` and friends). Each file has one job. Type them in order; the project builds once the last one is in.

A quick tour of what is in each:

| File | Job |
|------|-----|
| `GinRummyCardGame.cs` | Fields, the constructor, loading the buttons, piles and rules, and the players |
| `.Dealing.cs` | Shuffling, dealing, drawing and discarding: the card moves |
| `.Flow.cs` | The per-frame update, the state machine, and the computer players' turns |
| `.Input.cs` | Mouse and touch: tap a pile, drag a card |
| `.Events.cs` | Button clicks and what the rules' events do |
| `.Reshuffle.cs` | The stock has run out |
| `.Scoring.cs` | Scores, the end of round reveal, and starting another round |
| `.Drawing.cs` | The status text, the rules panel on the Start screen, and `Draw` |

### Step 7.1: Fields, Construction and Players

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame : CardsGame
    {
        #region Fields

        // Game state
        private GinRummyGameState currentState;
        public GinRummyGameState State
        {
            get { return currentState; }
            set { currentState = value; }
        }

        // Stock and discard piles
        private Hand discardPile;
        public TraditionalCard TopDiscard
        {
            get { return discardPile.Count > 0 ? discardPile[discardPile.Count - 1] : null; }
        }

        // UI Components
        public IReadOnlyList<Player> Players => players;

        private List<GinRummyAnimatedHand> animatedHands;

        // A card texture is 80x106 and is drawn 1.25 times larger
        private const int CardWidth = 100;
        private const int CardHeight = 132;
        private const int HumanSpacing = 80;
        private const int NpcSpacing = 30;

        // The stock and the discard pile are small fans; you tap them to draw
        private CardFanPile stockPile;
        private CardFanPile discardFan;
        private DiscardTarget discardTarget;      // the gold outline that shows where the pile goes
        private Vector2 stockPosition;
        private Vector2 discardPosition;

        // Dealing and the opening offer
        private const float DiscardTilt = 0.2618f;     // the whole discard fan is turned 15 degrees to the right
        private const float DealStep = 0.2f;        // seconds between one dealt card and the next
        private int openingOffer;                   // players who may still take the first upcard
        private bool handsRevealed;
        private bool reshuffling;                   // the discards are being turned over to make a new stock

        // Picking up a card from the human's hand
        private const float DragThreshold = 8f;     // pixels the pointer must move before a press becomes a drag
        private TraditionalCard pressedCard;
        private bool pressedDiscardPile;            // the press began on the discard pile, so a drag pulls its top card
        private TraditionalCard pulledFromDiscard;  // the card being carried that came off the discard pile
        private int offerBeforePull;
        private Vector2 pressPoint;
        private Action pendingAction;
        private float actionTimer, actionDelay;

        private Button buttonStart;
        private Button buttonKnock;
        private Button buttonGin;
        private Button buttonNewRound;

        // Current turn management
        private int currentPlayerIndex;

        // Game rules
        private KnockRule knockRule;
        private GinRule ginRule;
        private TurnCompleteRule turnCompleteRule;

        // Display
        private SpriteFont gameFont;
        private string statusText;

        // Screen management
        private ScreenManager screenManager;

        #endregion

        #region Initialization

        /// <summary>
        /// Creates a new Gin Rummy game
        /// </summary>
        /// <param name="gameTable">The game table for layout</param>
        /// <param name="screenManager">The screen manager for SpriteBatch and Content</param>
        public GinRummyCardGame(GameTable gameTable, ScreenManager screenManager)
            : base(
                decks: 1,
                jokersInDeck: 0,
                suits: CardSuit.AllSuits,
                cardValues: CardEngine.CardValue.NonJokers,
                minimumPlayers: 2,
                maximumPlayers: 4,
                gameTable: gameTable,
                theme: "Blue",
                game: screenManager.Game)
        {
            this.screenManager = screenManager;

            // A slower deal than the engine's default: this game's own instance, so the shared one is left alone
            DealAnimation = new StockCardDealAnimation { Travel = TimeSpan.FromMilliseconds(800), Flip = TimeSpan.FromMilliseconds(500) };

            discardPile = new Hand();
            animatedHands = new List<GinRummyAnimatedHand>();
            currentPlayerIndex = 0;
            statusText = "";
        }

        public void Initialize()
        {
            currentState = GinRummyGameState.NotStarted;
        }

        public new void LoadContent()
        {
            base.LoadContent();

            // Use font from ScreenManager
            gameFont = screenManager.Font;

            // Get input state for buttons
            InputState input = screenManager.InputState;

            int screenWidth = screenManager.SafeArea.Width;
            int screenHeight = screenManager.SafeArea.Height;
            int buttonWidth = 200;
            int buttonHeight = 60;

            // Create buttons using the actual Button constructor
            // Buttons use texture names, not Texture2D objects

            // Start button: the game waits for it before shuffling and dealing
            buttonStart = new Button(
                "ButtonRegular",
                "ButtonPressed",
                input,
                this,
                screenManager.SpriteBatch,
                screenManager.GlobalTransformation
            );
            buttonStart.Text = "Start";
            buttonStart.Font = gameFont;
            buttonStart.Bounds = new Rectangle(screenWidth / 2 - buttonWidth / 2, screenHeight - 175, buttonWidth, buttonHeight);
            buttonStart.Color = Color.LightGreen;
            buttonStart.Click += ButtonStart_Click;
            buttonStart.Visible = false;
            Game.Components.Add(buttonStart);

            // Knock button
            buttonKnock = new Button(
                "ButtonRegular",
                "ButtonPressed",
                input,
                this,
                screenManager.SpriteBatch,
                screenManager.GlobalTransformation
            );
            buttonKnock.Text = "Knock";
            buttonKnock.Font = gameFont;
            buttonKnock.Bounds = new Rectangle(screenWidth / 2 - buttonWidth / 2, screenHeight - 175, buttonWidth, buttonHeight);
            buttonKnock.Color = Color.Yellow;
            buttonKnock.Click += ButtonKnock_Click;
            buttonKnock.Visible = false;
            Game.Components.Add(buttonKnock);

            // Gin button
            buttonGin = new Button(
                "ButtonRegular",
                "ButtonPressed",
                input,
                this,
                screenManager.SpriteBatch,
                screenManager.GlobalTransformation
            );
            buttonGin.Text = "Gin!";
            buttonGin.Font = gameFont;
            buttonGin.Bounds = new Rectangle(screenWidth / 2 - buttonWidth / 2, screenHeight - 175, buttonWidth, buttonHeight);
            buttonGin.Color = Color.Green;
            buttonGin.Click += ButtonGin_Click;
            buttonGin.Visible = false;
            Game.Components.Add(buttonGin);

            // New Round button
            buttonNewRound = new Button(
                "ButtonRegular",
                "ButtonPressed",
                input,
                this,
                screenManager.SpriteBatch,
                screenManager.GlobalTransformation
            );
            buttonNewRound.Text = "New Round";
            buttonNewRound.Font = gameFont;
            buttonNewRound.Bounds = new Rectangle(screenWidth / 2 - buttonWidth / 2, screenHeight - 175, buttonWidth, buttonHeight);
            buttonNewRound.Color = Color.LightBlue;
            buttonNewRound.Click += ButtonNewRound_Click;
            buttonNewRound.Visible = false;
            Game.Components.Add(buttonNewRound);

            // The stock sits left of centre and the discard pile right of it
            stockPosition = new Vector2(screenWidth / 2 - 100, screenHeight / 2 - 130);
            discardPosition = new Vector2(screenWidth / 2 + 150, screenHeight / 2 - 130);

            stockPile = new CardFanPile(Game, this, screenManager.SpriteBatch, screenManager.GlobalTransformation,
                stockPosition, faceDown: true);
            discardFan = new CardFanPile(Game, this, screenManager.SpriteBatch, screenManager.GlobalTransformation,
                discardPosition, faceDown: false, radius: 240f, stepAngle: -0.16f, tilt: DiscardTilt);
            Game.Components.Add(stockPile);
            Game.Components.Add(discardFan);

            discardTarget = new DiscardTarget(Game, screenManager.SpriteBatch, screenManager.GlobalTransformation,
                discardPosition + new Vector2(40f, 53f), DiscardTilt, gameFont, "Discarded");
            Game.Components.Add(discardTarget);

            // Initialize rules
            knockRule = new KnockRule(this);
            knockRule.RuleMatch += KnockRule_RuleMatch;
            rules.Add(knockRule);

            ginRule = new GinRule(this);
            ginRule.RuleMatch += GinRule_RuleMatch;
            rules.Add(ginRule);

            turnCompleteRule = new TurnCompleteRule(this);
            turnCompleteRule.RuleMatch += TurnCompleteRule_RuleMatch;
            rules.Add(turnCompleteRule);
        }

        #endregion
        #region Player Management

        public override void AddPlayer(Player newPlayer)
        {
            if (!(newPlayer is GinRummyPlayer))
            {
                throw new ArgumentException("Player must be of type GinRummyPlayer");
            }

            if (players.Count >= MaximumPlayers)
                throw new InvalidOperationException("Maximum players reached.");

            players.Add(newPlayer);

            // Lay the hands out as fans: the human's along the bottom, opening towards the player, and the two
            // NPCs' along the top, turned round as if held by someone across the table.
            int index = Players.Count - 1;
            int screenWidth = screenManager.SafeArea.Width;
            int screenHeight = screenManager.SafeArea.Height;
            GinRummyAnimatedHand animatedHand = index == 0
                ? new GinRummyAnimatedHand(index, new Vector2(screenWidth / 2f - 40f, screenHeight - 320f),
                    HumanSpacing, 0.055f, 2.0f, false,
                    newPlayer.Hand, this, screenManager.SpriteBatch, screenManager.GlobalTransformation)
                : new GinRummyAnimatedHand(index, new Vector2(index == 1 ? 190f : screenWidth - 270f, 100f),
                    NpcSpacing, 0.045f, 1.2f, true,
                    newPlayer.Hand, this, screenManager.SpriteBatch, screenManager.GlobalTransformation);
            animatedHand.CardScale = index == 0 ? 1.15f : 1f;   // the human's cards are a little bigger
            animatedHands.Add(animatedHand);

            // Adding it to the game's components is what makes the hand draw and update.
            // It listens to the Hand, so cards dealt later appear on their own.
            Game.Components.Add(animatedHand);
        }

        public override Player GetCurrentPlayer()
        {
            if (Players.Count == 0)
                return null;

            return Players[currentPlayerIndex];
        }

        public GinRummyPlayer GetCurrentGinRummyPlayer()
        {
            return GetCurrentPlayer() as GinRummyPlayer;
        }

        private void NextPlayer()
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            if (currentPlayer != null)
            {
                currentPlayer.IsMyTurn = false;
                currentPlayer.HasDrawn = false;
            }

            currentPlayerIndex = (currentPlayerIndex + 1) % Players.Count;

            var nextPlayer = GetCurrentGinRummyPlayer();
            if (nextPlayer != null)
            {
                nextPlayer.IsMyTurn = true;
            }

            statusText = $"{(nextPlayer.Name == "You" ? "Your" : nextPlayer.Name + "'s")} turn";
        }

        #endregion
    }
}
```

Things to notice:

- The constructor passes the deck description to `CardsGame`: one deck, no jokers, all suits, `NonJokers` values. It also selects the card back with `theme: "Blue"`.
- `DealAnimation` is assigned a **new** `StockCardDealAnimation` with a longer `Travel` and `Flip`. The engine has a shared default; making our own instance slows only this game's deal.
- `LoadContent` builds the four buttons (all in the same spot, only one visible at a time), the two piles and the discard target, and registers the three rules into `rules`, with their events wired to handlers we write in Step 7.5.
- `AddPlayer` creates a `GinRummyAnimatedHand` for each player. The human's fan is at the bottom and the two computers' are across the table, turned round. Adding it to `Game.Components` is what makes it update and draw.
- `NextPlayer` passes the turn on and sets the status text.

### Step 7.2: Dealing, Drawing and Discarding

This file is every place a card changes hands.

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Dealing.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Card Management

        /// <summary>
        /// Shuffles with the engine's riffle animation, then deals.
        /// </summary>
        public override void Deal()
        {
            handsRevealed = false;
            currentState = GinRummyGameState.Dealing;
            PickOpponentsAndFirstPlayer();

            dealer.Shuffle();

            // The riffle shuffles up to 52 cards, drawn at the stock's position
            var deckCards = new List<TraditionalCard>();
            for (int i = 0; i < dealer.Count && i < 52; i++)
                deckCards.Add(dealer[i]);

            var shuffle = new RiffleShuffleAnimation(this, stockPosition + new Vector2(40f, 53f),
                TimeSpan.FromSeconds(1.0), new Vector2(CardWidth, CardHeight))
            {
                SplitDistance = 90f,
                CascadeHeight = 40f
            };
            shuffle.OnAnimationComplete = DealCards;

            Game.Components.Add(new ShuffleAnimationComponent(Game, shuffle, deckCards,
                screenManager.SpriteBatch, screenManager.GlobalTransformation));
        }

        /// <summary>
        /// Deals ten cards to each player in turn with the engine's deal animation, then turns up the first discard.
        /// </summary>
        private void DealCards()
        {
            stockPile.Sync(StockFan());

            float delay = 0f;
            TimeSpan finished = TimeSpan.Zero;
            for (int round = 0; round < 10; round++)
            {
                for (int p = 0; p < Players.Count; p++)
                {
                    TraditionalCard card = dealer[0];
                    card.MoveToHand(Players[p].Hand);

                    // The human's cards flip face up as they land, the NPCs' stay face down
                    finished = DealToHand(card, p, stockPosition, delay, flipFaceUp: p == 0);
                    delay += DealStep;
                }
            }

            // The next card starts the discard pile
            dealer[0].MoveToHand(discardPile);
            AnimatedCardsGameComponent upcard = discardFan.Sync(DiscardFan());
            if (upcard != null)
                finished = DealAnimation.Deal(upcard, stockPosition, discardPosition, TimeSpan.FromSeconds(delay + 0.2f), flipFaceUp: true);

            stockPile.Sync(StockFan());

            // Analyze all hands
            foreach (var player in Players)
            {
                if (player is GinRummyPlayer ginPlayer)
                {
                    ginPlayer.AnalyzeHand();
                }
            }

            // The first player starts once the last card has landed. Everyone gets the chance to take the upcard.
            openingOffer = Players.Count;
            ScheduleAction(BeginPlay, (float)finished.TotalMilliseconds + 250f);
        }

        private static readonly string[] OpponentNames =
        {
            "Leonardo", "Donatello", "Raphael", "Michelangelo", "Botticelli", "Titian", "Caravaggio",
            "Tintoretto", "Giorgione", "Masaccio", "Bellini", "Correggio", "Verrocchio", "Ghirlandaio",
            "Veronese", "Uccello", "Mantegna", "Giotto", "Fra Angelico", "Piero della Francesca"
        };
        private readonly Random nameRandom = new Random();

        /// <summary>
        /// Each round the NPCs are two different painters (or turtles) from the list, and anyone, the human
        /// included, may be first to play.
        /// </summary>
        private void PickOpponentsAndFirstPlayer()
        {
            int first = nameRandom.Next(OpponentNames.Length);
            int second = nameRandom.Next(OpponentNames.Length - 1);
            if (second >= first)
                second++;

            int next = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i] is GinRummyNPCPlayer)
                {
                    Players[i].Name = OpponentNames[next == 0 ? first : second];
                    next++;
                }
            }

            currentPlayerIndex = nameRandom.Next(Players.Count);
        }

        private void BeginPlay()
        {
            var firstPlayer = GetCurrentGinRummyPlayer();
            if (firstPlayer != null)
                firstPlayer.IsMyTurn = true;

            currentState = GinRummyGameState.Drawing;
        }

        /// <summary>
        /// Deals a card that is already in a hand (the game's own record) to its place in the fan, with the
        /// game's deal animation. Returns when the animation has finished, counted from now.
        /// </summary>
        private TimeSpan DealToHand(TraditionalCard card, int playerIndex, Vector2 from, float delaySeconds, bool flipFaceUp)
        {
            GinRummyAnimatedHand hand = animatedHands[playerIndex];
            AnimatedCardsGameComponent visual = hand.GetCardGameComponent(card);
            Vector2 to = hand.SlotPosition(hand.SlotOf(card));
            return DealAnimation.Deal(visual, from, to, TimeSpan.FromSeconds(delaySeconds), flipFaceUp);
        }

        /// <summary>The top of the stock as the pile wants it: bottom to top, so the next card to draw is last.</summary>
        private List<TraditionalCard> StockFan()
        {
            var cards = new List<TraditionalCard>(stockPile.MaxCards);
            for (int i = Math.Min(stockPile.MaxCards, dealer.Count) - 1; i >= 0; i--)
                cards.Add(dealer[i]);
            return cards;
        }

        /// <summary>The top of the discard pile, bottom to top.</summary>
        private List<TraditionalCard> DiscardFan()
        {
            var cards = new List<TraditionalCard>(discardFan.MaxCards);
            for (int i = Math.Max(0, discardPile.Count - discardFan.MaxCards); i < discardPile.Count; i++)
                cards.Add(discardPile[i]);
            return cards;
        }

        public void DrawFromStock()
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            if (currentPlayer == null || !currentPlayer.IsMyTurn)
                return;

            if (dealer.Count > 0)
            {
                TraditionalCard card = dealer[0];
                card.MoveToHand(currentPlayer.Hand);

                // It flies to the end of the hand; the human's card turns face up on arrival, an NPC's stays hidden
                bool human = !(currentPlayer is GinRummyNPCPlayer);
                DealToHand(card, currentPlayerIndex, stockPosition, 0f, flipFaceUp: human);
                stockPile.Sync(StockFan());

                openingOffer = 0;
                currentPlayer.HasDrawn = true;
                currentPlayer.AnalyzeHand();

                currentState = GinRummyGameState.Discarding;
            }
        }

        /// <summary>
        /// Moves the top discard into the current player's hand and updates the turn. The caller shows the card
        /// arriving. Returns the card, or null if this is not a moment to take one.
        /// </summary>
        private TraditionalCard TakeTopDiscard()
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            if (currentPlayer == null || !currentPlayer.IsMyTurn || discardPile.Count == 0)
                return null;

            TraditionalCard card = discardPile[discardPile.Count - 1];
            card.MoveToHand(currentPlayer.Hand);
            discardFan.Sync(DiscardFan());

            offerBeforePull = openingOffer;
            openingOffer = 0;
            currentPlayer.HasDrawn = true;
            currentPlayer.AnalyzeHand();

            currentState = GinRummyGameState.Discarding;
            return card;
        }

        public void DrawFromDiscard()
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            TraditionalCard card = TakeTopDiscard();
            if (card == null)
                return;

            // The card is face up on the pile, so it flies face up. An NPC's turns face down once it lands
            // (everyone sees what it took, but not what is in its hand).
            GinRummyAnimatedHand hand = animatedHands[currentPlayerIndex];
            AnimatedCardsGameComponent visual = hand.GetCardGameComponent(card);
            visual.IsFaceDown = false;
            TimeSpan landed = DealToHand(card, currentPlayerIndex, discardPosition, 0f, flipFaceUp: false);
            if (currentPlayer is GinRummyNPCPlayer)
            {
                visual.AddAnimation(new FlipGameComponentAnimation
                {
                    IsFromFaceDownToFaceUp = false,
                    StartDelay = landed,
                    Duration = TimeSpan.FromMilliseconds(450)
                });
            }
        }

        /// <summary>
        /// The human drags the top discard off the pile: the card joins their hand under the pointer, to be dropped
        /// in place. Letting go outside the hand puts it back (see <see cref="DropCard"/>).
        /// </summary>
        private void PullDiscardIntoHand(GinRummyAnimatedHand hand, Vector2 pointer)
        {
            Vector2 from = discardFan.Top.CurrentPosition;
            TraditionalCard card = TakeTopDiscard();
            if (card == null)
                return;

            AnimatedCardsGameComponent visual = hand.GetCardGameComponent(card);
            visual.CurrentPosition = from;
            visual.CurrentRotation = 0f;
            visual.IsFaceDown = false;
            visual.Visible = true;

            pulledFromDiscard = card;
            hand.BeginDrag(card, pointer);
        }

        /// <summary>
        /// The human changed their mind: the card pulled off the discard pile goes back and the turn is as it was.
        /// </summary>
        private void ReturnPulledDiscard(GinRummyAnimatedHand hand, TraditionalCard card)
        {
            AnimatedCardsGameComponent visual = hand.GetCardGameComponent(card);
            Vector2 from = visual != null ? visual.CurrentPosition : discardPosition;
            hand.EndDrag(reorder: false);

            var player = GetCurrentGinRummyPlayer();
            card.MoveToHand(discardPile);
            AnimatedCardsGameComponent top = discardFan.Sync(DiscardFan());
            if (top != null)
                DealAnimation.Deal(top, from, discardPosition, TimeSpan.Zero, flipFaceUp: false);

            player.HasDrawn = false;
            player.AnalyzeHand();
            openingOffer = offerBeforePull;
            currentState = GinRummyGameState.Drawing;
        }

        /// <summary>
        /// The current player declines the first upcard: the offer moves to the next player.
        /// </summary>
        private void PassOpeningOffer()
        {
            openingOffer--;
            NextPlayer();
        }

        /// <param name="declare">True when the player knocks with this discard (Gin is always declared).</param>
        public void DiscardCard(TraditionalCard card, bool declare = false)
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            if (currentPlayer == null || !currentPlayer.IsMyTurn || !currentPlayer.HasDrawn)
                return;

            // The card flies from where it sits in the hand to the top of the pile
            AnimatedCardsGameComponent visual = animatedHands[currentPlayerIndex].GetCardGameComponent(card);
            Vector2 from = visual != null ? visual.CurrentPosition : discardPosition;
            bool wasFaceDown = visual != null && visual.IsFaceDown;

            // Remove from hand
            card.MoveToHand(discardPile);

            AnimatedCardsGameComponent top = discardFan.Sync(DiscardFan());

            // Analyze hand after discard
            currentPlayer.AnalyzeHand();
            bool endsRound = currentPlayer.HasGin || (declare && currentPlayer.Deadwood <= 10);

            if (top != null)
            {
                if (endsRound)
                {
                    // As at a real table, the card that ends the round goes on the pile face down
                    DealAnimation.Deal(top, from, discardPosition, TimeSpan.Zero, flipFaceUp: false);
                    top.IsFaceDown = true;
                }
                else
                {
                    // An NPC's card is face down in its hand: it turns face up as it lands on the pile
                    DealAnimation.Deal(top, from, discardPosition, TimeSpan.Zero, flipFaceUp: wasFaceDown);
                }
            }

            // Check if player can knock or has gin
            if (currentPlayer.HasGin)
            {
                currentState = GinRummyGameState.Gin;
            }
            else if (endsRound)
            {
                // The knocker has discarded first, so the deadwood counted is that of the 10 cards left in hand
                currentPlayer.HasKnocked = true;
                currentState = GinRummyGameState.Knocked;
            }
            else
            {
                currentState = GinRummyGameState.Waiting;
            }
        }

        #endregion
    }
}
```

The order of things in `Deal` matters, and it is the pattern for any shuffle in the engine:

1. `dealer.Shuffle()` shuffles the real cards right away. That is the model.
2. The already-shuffled cards are handed to a `RiffleShuffleAnimation`, which only draws a shuffle.
3. When the animation finishes (`OnAnimationComplete`), `DealCards` deals.

`DealCards` moves each card to a hand first (`card.MoveToHand`), which makes the hand's picture appear, then asks `DealAnimation.Deal` to fly that picture from the stock to its slot and flip it. The wave of cards is only the `delay` growing by `DealStep` for each card. The human's cards flip face up; the computers' stay face down. The game schedules the first turn for when the last card has landed, using the time `Deal` returns.

Look at `DiscardCard`. It is where the knocking rule lives: it moves the card, analyses the ten cards that remain, and if the player is knocking (or has Gin) the card is sent **face down** and the state becomes `Knocked` or `Gin`. Everyone else's discards land face up.

### Step 7.3: The Update Loop and the Turns

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Flow.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Game Flow

        public override void StartPlaying()
        {
            currentState = GinRummyGameState.Dealing;
            Deal();
        }

        private void ScheduleAction(Action action, float delayMs)
        {
            pendingAction = action;
            actionDelay = delayMs;
            actionTimer = 0;
        }

        public void Update(GameTime gameTime)
        {
            // A timer in Update, not Task.Delay: it runs on the game thread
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

            // Nobody can knock or have Gin before the deal is finished
            if (currentState != GinRummyGameState.NotStarted && currentState != GinRummyGameState.Dealing)
                CheckRules();

            discardTarget.Visible = currentState != GinRummyGameState.NotStarted;   // the outline belongs to play, not the Start screen
            UpdateUIForState();
            ProcessAITurns(gameTime);
        }

        private string TurnText(GinRummyPlayer player)
        {
            if (turnTextName != player.Name)
            {
                turnTextName = player.Name;
                turnText = $"{player.Name}'s turn";
            }
            return turnText;
        }

        private void UpdateUIForState()
        {
            // Hide all buttons initially
            buttonStart.Visible = false;
            buttonKnock.Visible = false;
            buttonGin.Visible = false;
            buttonNewRound.Visible = false;

            var currentPlayer = GetCurrentGinRummyPlayer();
            bool human = currentPlayer != null && !(currentPlayer is GinRummyNPCPlayer);

            switch (currentState)
            {
                case GinRummyGameState.NotStarted:
                    buttonStart.Visible = true;
                    statusText = "Press Start to shuffle and deal";
                    break;

                case GinRummyGameState.Dealing:
                    statusText = reshuffling ? "The stock is empty: shuffling the discards" : "Shuffling and dealing...";
                    break;

                case GinRummyGameState.Drawing:
                    if (!human)
                        statusText = TurnText(currentPlayer);
                    else if (openingOffer > 0)
                        statusText = "Tap the upcard to take it, or the stock to pass";
                    else
                        statusText = "Your turn: tap the stock to draw, or tap or drag the top discard";
                    break;

                case GinRummyGameState.Discarding:
                    // Show knock/gin buttons if eligible
                    if (human)
                    {
                        RefreshKnockOption(currentPlayer);
                        if (knockCard != null && knockDeadwood == 0)
                            buttonGin.Visible = true;
                        else if (knockCard != null && knockDeadwood <= 10)
                            buttonKnock.Visible = true;

                        statusText = buttonGin.Visible || buttonKnock.Visible
                            ? "Drag or double tap a card to discard, or use the button to end the round"
                            : "Drag or double tap a card to discard (or rearrange your hand)";
                    }
                    else
                    {
                        statusText = TurnText(currentPlayer);
                    }
                    break;

                case GinRummyGameState.RoundEnd:
                    buttonNewRound.Visible = true;
                    if (!handsRevealed)
                        RevealHands();
                    break;
            }
        }

        private double npcThinkTime;

        private void ProcessAITurns(GameTime gameTime)
        {
            var currentPlayer = GetCurrentGinRummyPlayer();

            if (!(currentPlayer is GinRummyNPCPlayer npcPlayer) ||
                (currentState != GinRummyGameState.Drawing && currentState != GinRummyGameState.Discarding))
            {
                npcThinkTime = 0;
                return;
            }

            // Pause a moment before every NPC action so the player can follow along.
            // Do this with a timer in Update, not with Task.Delay: Update runs every
            // frame, and a task would start a new thread-pool job each time and change
            // the game state off the main thread.
            npcThinkTime += gameTime.ElapsedGameTime.TotalSeconds;
            if (npcThinkTime < 1.6)
                return;
            npcThinkTime = 0;

            if (currentState == GinRummyGameState.Drawing)
            {
                bool takeDiscard = npcPlayer.AI.ShouldDrawFromDiscard(TopDiscard);
                if (openingOffer > 0 && !takeDiscard)
                    PassOpeningOffer();     // declines the upcard
                else if (takeDiscard)
                    DrawFromDiscard();
                else
                    DrawFromStock();
            }
            else
            {
                // Knock (or go Gin) with the discard that leaves the least deadwood, if the hand is good enough
                TraditionalCard knockDiscard = npcPlayer.FindBestDiscard(out int deadwoodAfter);
                if (deadwoodAfter <= 10 && npcPlayer.AI.ShouldKnock(deadwoodAfter))
                    DiscardCard(knockDiscard, declare: true);
                else
                    DiscardCard(npcPlayer.AI.SelectCardToDiscard());
            }
        }
        #endregion
    }
}
```

`Update` does four things every frame: runs a delayed action if one is due, calls `CheckRules()`, shows or hides the buttons for the current state (`UpdateUIForState`), and lets a computer player act (`ProcessAITurns`).

The delay is a timer in `Update`, not `Task.Delay`. A task would carry on on another thread and change the game's state from there, which is a recipe for rare, impossible-to-reproduce bugs. Update runs on the game thread, every frame.

`ProcessAITurns` pauses 1.6 seconds before each computer action (long enough to read a name and see what they did) so you can follow the play. In the Drawing state the AI chooses stock or discard (or declines the opening upcard). In Discarding it asks `FindBestDiscard` whether knocking is possible, asks `ShouldKnock`, and either knocks or discards.

### Step 7.4: Drag and Drop

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Input.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Input

        /// <summary>
        /// Mouse and touch, the same way. Press on a card and move to pick it up: drop it between two cards to
        /// rearrange the hand, or on the discard pile to discard it. A tap on the stock or the discard pile draws; a double tap on a card discards it.
        /// Call this every frame from the screen's HandleInput.
        /// </summary>
        public void HandlePointer(InputState input)
        {
            HandlePointer(input.PointerPressed, input.PointerDown, input.PointerReleased,
                input.PointerPosition, input.PointerPressPosition, input.PointerReleasePosition);
        }

        /// <summary>The same, from the pointer's state this frame (a mouse button or a finger).</summary>
        public void HandlePointer(bool pressed, bool down, bool released, Vector2 position, Vector2 pressPosition, Vector2 releasePosition)
        {
            if (animatedHands.Count == 0)
                return;

            GinRummyAnimatedHand hand = animatedHands[0];

            // The hand can be rearranged whenever the cards are on the table, on anyone's turn
            bool canDrag = currentState == GinRummyGameState.Drawing
                        || currentState == GinRummyGameState.Discarding
                        || currentState == GinRummyGameState.Waiting;

            if (hand.IsDragging && !canDrag)
            {
                hand.EndDrag(reorder: false);   // the round ended while a card was in the air
                pulledFromDiscard = null;
            }

            if (pressed)
            {
                pressedCard = canDrag ? hand.CardAt(pressPosition) : null;
                pressedDiscardPile = pressedCard == null && currentState == GinRummyGameState.Drawing && IsHumanTurn()
                    && TopDiscard != null && !discardFan.Top.IsAnimating && discardFan.Contains(pressPosition);
                pressPoint = pressPosition;
            }

            // A press that moves far enough is a drag (so a plain tap never moves a card)
            if (down && !hand.IsDragging && Vector2.Distance(position, pressPoint) > DragThreshold)
            {
                if (pressedCard != null)
                    hand.BeginDrag(pressedCard, pressPoint);
                else if (pressedDiscardPile)
                    PullDiscardIntoHand(hand, pressPoint);   // drag the top discard straight into the hand
            }

            if (hand.IsDragging)
            {
                hand.UpdateDrag(position);

                // Light the discard pile while a card could be dropped on it
                bool canDiscard = currentState == GinRummyGameState.Discarding && IsHumanTurn();
                TintDiscardPile(canDiscard && discardFan.Contains(position));
            }
            else
            {
                TintDiscardPile(false);
            }

            if (released)
            {
                if (hand.IsDragging)
                    DropCard(hand, releasePosition);
                else if (pressedCard == null)
                    HandleTap(releasePosition);   // a tap on a pile
                else
                    HandleCardTap(pressedCard);   // a tap on a card: two quick taps discard it

                pressedCard = null;
                pressedDiscardPile = false;
            }
        }

        private TraditionalCard lastTappedCard;
        private long lastTapTicks;
        private const long DoubleTapMilliseconds = 450;

        /// <summary>
        /// Two quick taps (or clicks) on the same card in your hand discard it, like dragging it to the pile.
        /// </summary>
        private void HandleCardTap(TraditionalCard card)
        {
            long now = Environment.TickCount64;
            bool second = card == lastTappedCard && now - lastTapTicks <= DoubleTapMilliseconds;

            if (second && currentState == GinRummyGameState.Discarding && IsHumanTurn())
            {
                lastTappedCard = null;
                DiscardCard(card);
            }
            else
            {
                lastTappedCard = card;
                lastTapTicks = now;
            }
        }

        /// <summary>Lights the top of the discard pile gold, or puts it back to normal. The cards under it stay plain.</summary>
        private void TintDiscardPile(bool light)
        {
            discardTarget.Highlight = light;

            for (int i = 0; i < discardFan.Cards.Count; i++)
            {
                AnimatedCardsGameComponent card = discardFan.Cards[i];
                if (card.IsAnimating)
                    continue;   // a flip sets its own colour

                card.Color = light && card == discardFan.Top ? new Color(255, 235, 150) : Color.White;
            }
        }

        private bool IsHumanTurn()
        {
            var player = GetCurrentGinRummyPlayer();
            return player != null && !(player is GinRummyNPCPlayer);
        }

        /// <summary>
        /// The carried card is let go at <paramref name="point"/>: on the discard pile it is discarded (if that is
        /// allowed now), anywhere else it takes its place in the hand.
        /// </summary>
        private void DropCard(GinRummyAnimatedHand hand, Vector2 point)
        {
            TraditionalCard card = hand.DraggedCard;
            bool overDiscard = discardFan.Contains(point);

            // A card pulled off the discard pile stays only if it is dropped on the hand
            if (card == pulledFromDiscard)
            {
                pulledFromDiscard = null;
                if (overDiscard || !hand.IsOverFan(point))
                    ReturnPulledDiscard(hand, card);
                else
                    hand.EndDrag(reorder: true);
                return;
            }

            if (overDiscard && currentState == GinRummyGameState.Discarding && IsHumanTurn())
            {
                hand.EndDrag(reorder: false);
                DiscardCard(card);   // flies on from where it was dropped
            }
            else
            {
                // Dropped on the pile when it is not allowed: back to where it came from
                hand.EndDrag(reorder: !overDiscard);
            }
        }

        /// <summary>
        /// A tap or click on the stock or the discard pile draws. On the opening offer, the discard pile takes
        /// the upcard and the stock passes.
        /// </summary>
        public void HandleTap(Vector2 point)
        {
            if (currentState != GinRummyGameState.Drawing || !IsHumanTurn())
                return;

            if (stockPile.Contains(point))
            {
                if (openingOffer > 0)
                    PassOpeningOffer();
                else
                    DrawFromStock();
            }
            else if (discardFan.Contains(point) && TopDiscard != null)
            {
                DrawFromDiscard();
            }
        }

        #endregion
    }
}
```

The screen calls `HandlePointer(input)` every frame. It reads the engine's **unified pointer**: the same `PointerPressed`, `PointerDown` and `PointerReleased` for a mouse and for a finger, in game coordinates. There is no mobile code path.

Two quick taps on the same card within 0.45 seconds are the second way to discard. `HandleCardTap` remembers the last card tapped and when, using `Environment.TickCount64`, so nothing is allocated.

A press on a card does not pick it up straight away. The pointer has to move `DragThreshold` (8 pixels) first, so a tap and a drag are different things. That is the one rule that keeps a shaky finger from dragging a card it only meant to touch. The logic is in the overload that takes plain values, not an `InputState`, so you can test it without a mouse.

What the player can do:

| Gesture | Result |
|---------|--------|
| Tap the stock, or the top discard (on your turn) | Draws it |
| Drag a card within your hand | Opens a gap; dropping it reorders the hand |
| Drag a card onto the discard pile (after drawing) | Discards it |
| Double tap (double click) a card (after drawing) | Discards it, as if dragged there (`HandleCardTap`) |
| Drag the top discard into your hand (before drawing) | Draws it, into the slot you drop it in |
| Drop a drawn discard back on the pile, or off the hand | Undoes the draw |

### Step 7.5: Buttons and Rule Events

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Events.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Event Handlers

        private void ButtonStart_Click(object sender, EventArgs e)
        {
            if (currentState == GinRummyGameState.NotStarted)
                StartPlaying();
        }

        private void ButtonKnock_Click(object sender, EventArgs e)
        {
            DiscardForKnock(declare: true);
        }

        /// <summary>The Knock and Gin! buttons discard the card that leaves the least deadwood, then declare.</summary>
        private void DiscardForKnock(bool declare)
        {
            var currentPlayer = GetCurrentGinRummyPlayer();
            if (currentState != GinRummyGameState.Discarding || currentPlayer is not { IsMyTurn: true } || currentPlayer is GinRummyNPCPlayer)
                return;

            RefreshKnockOption(currentPlayer);
            if (knockCard != null && knockDeadwood <= 10)
                DiscardCard(knockCard, declare);
        }

        // The best knocking discard for the human's current hand. It is worked out again only when the hand changes,
        // so the per frame check in UpdateUIForState does not allocate.
        private ulong knockKey;
        private TraditionalCard knockCard;
        private int knockDeadwood = int.MaxValue;

        private void RefreshKnockOption(GinRummyPlayer player)
        {
            ulong key = 0;
            for (int i = 0; i < player.Hand.Count; i++)
            {
                TraditionalCard card = player.Hand[i];
                key |= 1UL << ((int)card.Type * 13 + (int)card.Value);
            }
            if (key == knockKey && knockCard != null)
                return;

            knockKey = key;
            knockCard = player.Hand.Count == 11 ? player.FindBestDiscard(out knockDeadwood) : null;
        }

        private void ButtonGin_Click(object sender, EventArgs e)
        {
            DiscardForKnock(declare: true);
        }

        private void ButtonNewRound_Click(object sender, EventArgs e)
        {
            // Sweep every card back to the stock, then shuffle and deal again
            currentState = GinRummyGameState.Dealing;
            TimeSpan finished = TimeSpan.Zero;
            int swept = 0;
            discardFan.Hold = true;     // the swept cards stay on the stock until the new deal
            for (int h = 0; h < animatedHands.Count; h++)
            {
                animatedHands[h].Hold = true;
                foreach (AnimatedCardsGameComponent card in animatedHands[h].AnimatedCards)
                    finished = DealAnimation.Collect(card, stockPosition, TimeSpan.FromMilliseconds(swept++ * 25), flipFaceDown: true);
            }
            foreach (AnimatedCardsGameComponent card in discardFan.Cards)
                finished = DealAnimation.Collect(card, stockPosition, TimeSpan.FromMilliseconds(swept++ * 25), flipFaceDown: true);

            ScheduleAction(() =>
            {
                ResetForNewRound();
                StartPlaying();
            }, (float)finished.TotalMilliseconds + 200f);
        }

        private void KnockRule_RuleMatch(object sender, EventArgs e)
        {
            KnockEventArgs args = (KnockEventArgs)e;
            statusText = $"{args.Player.Name} knocked!";

            currentState = GinRummyGameState.Scoring;
            CalculateScores();
        }

        private void GinRule_RuleMatch(object sender, EventArgs e)
        {
            GinEventArgs args = (GinEventArgs)e;
            statusText = $"{args.Player.Name} got Gin!";

            currentState = GinRummyGameState.Scoring;
            CalculateScores();
        }

        private void TurnCompleteRule_RuleMatch(object sender, EventArgs e)
        {
            // A knocking or Gin discard ends the round, not the turn
            if (currentState != GinRummyGameState.Drawing && currentState != GinRummyGameState.Discarding && currentState != GinRummyGameState.Waiting)
                return;
            NextPlayer();

            // If that was the last card of the stock, the next player has nothing to draw: turn the discards over first
            if (dealer.Count == 0)
                BeginReshuffle();
            else
                currentState = GinRummyGameState.Drawing;
        }

        #endregion
    }
}
```

This is where the rules in Part 5 pay off. The rule handlers are three small methods:

- `KnockRule_RuleMatch` and `GinRule_RuleMatch` say who knocked and ask for the scores.
- `TurnCompleteRule_RuleMatch` passes play on. It first checks that the round is not over: a knocking discard also takes the hand from 11 cards to 10, so without that check the turn-complete rule would start the next turn on top of the result.

The Knock and Gin buttons both call `DiscardForKnock`, which discards the best card (the one `FindBestDiscard` found) and declares. `RefreshKnockOption` finds that card again only when the hand has changed, by turning the hand into a 52 bit number: asking every frame would repeat a lot of meld arithmetic for nothing.

### Step 7.6: When the Stock Runs Out

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Reshuffle.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Reshuffle

        /// <summary>
        /// The stock has run out. The top discard stays where it is and the rest of the discard pile is shuffled to
        /// make a new stock, so the round goes on. (The strict rule is a drawn hand when two cards are left;
        /// turning the discards over is the usual house rule.)
        /// </summary>
        private void BeginReshuffle()
        {
            if (discardPile.Count <= 1)
            {
                // Nothing to turn over: nobody can draw, so the round ends without a winner
                statusText = "The stock is empty: no winner this round";
                currentState = GinRummyGameState.RoundEnd;
                return;
            }

            currentState = GinRummyGameState.Dealing;   // nobody acts until the new stock is ready
            reshuffling = true;

            // The discards that show on the pile sweep over to the stock, face down
            TimeSpan finished = TimeSpan.Zero;
            for (int i = 0; i < discardFan.Cards.Count - 1; i++)
                finished = DealAnimation.Collect(discardFan.Cards[i], stockPosition, TimeSpan.FromMilliseconds(i * 120), flipFaceDown: true);

            ScheduleAction(ReshuffleDiscards, (float)finished.TotalMilliseconds + 150f);
        }

        private void ReshuffleDiscards()
        {
            // Every discard but the top one becomes the new stock. A Hand is a CardPacket, so it can be the dealer.
            var newStock = new Hand();
            while (discardPile.Count > 1)
                discardPile[0].MoveToHand(newStock);
            newStock.Shuffle();
            dealer = newStock;

            discardFan.Sync(DiscardFan());   // only the top card is left on the pile

            var cards = new List<TraditionalCard>(52);
            for (int i = 0; i < dealer.Count && i < 52; i++)
                cards.Add(dealer[i]);

            var shuffle = new RiffleShuffleAnimation(this, stockPosition + new Vector2(40f, 53f),
                TimeSpan.FromSeconds(1.0), new Vector2(CardWidth, CardHeight))
            {
                SplitDistance = 90f,
                CascadeHeight = 40f
            };
            shuffle.OnAnimationComplete = FinishReshuffle;

            Game.Components.Add(new ShuffleAnimationComponent(Game, shuffle, cards,
                screenManager.SpriteBatch, screenManager.GlobalTransformation));
        }

        private void FinishReshuffle()
        {
            stockPile.Sync(StockFan());
            reshuffling = false;
            currentState = GinRummyGameState.Drawing;
        }

        #endregion
    }
}
```

Draw through the whole stock and the game used to stop with nothing to draw. The usual rule is that the discards are turned over and shuffled to make a new stock, and the top discard stays on the pile. It is the same pattern again: the cards are swept to the stock with `DealAnimation.Collect`, the real shuffle is `Shuffle()` on a new `Hand` that becomes the new `dealer`, and the `RiffleShuffleAnimation` is for show. Real Gin Rummy calls a hand a draw when two cards are left in the stock; this game uses the common house rule instead.

### Step 7.7: Scoring, the Reveal and a New Round

One detail of the **New Round** button (in `Events.cs`): every card flies back to the stock first. When a flight ends, a hand would normally ease its card back to its slot, which showed the old hands for a moment before the new shuffle. So the hands and the discard pile have a `Hold` switch that is on during the sweep and off again in `ResetForNewRound`.

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Scoring.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Scoring

        /// <summary>"You win" but "Raphael wins".</summary>
        private static string Verb(GinRummyPlayer player, string third, string second) =>
            player is GinRummyNPCPlayer ? third : second;

        private void CalculateScores()
        {
            var knocker = Players.OfType<GinRummyPlayer>().FirstOrDefault(p => p.HasKnocked || p.HasGin);

            if (knocker == null)
                return;

            // Get opponents
            var opponents = Players.OfType<GinRummyPlayer>().Where(p => p != knocker).ToList();

            if (knocker.HasGin)
            {
                // Gin: Knocker gets all opponents' deadwood + 25 bonus
                int totalOpponentDeadwood = opponents.Sum(opp => opp.Deadwood);
                knocker.RoundScore = totalOpponentDeadwood + 25;

                statusText = $"{knocker.Name} {Verb(knocker, "wins", "win")} with Gin!\n" +
                            $"Score: {knocker.RoundScore} points";
            }
            else
            {
                // Regular knock: Check for undercut
                bool undercut = false;

                foreach (var opponent in opponents)
                {
                    if (opponent.Deadwood <= knocker.Deadwood)
                    {
                        // Undercut! Opponent wins
                        undercut = true;
                        int difference = knocker.Deadwood - opponent.Deadwood;
                        opponent.RoundScore = difference + 25;

                        statusText = $"{opponent.Name} {Verb(opponent, "undercuts", "undercut")} {knocker.Name}!\n" +
                                    $"{opponent.Name} {Verb(opponent, "scores", "score")} {opponent.RoundScore} points";
                        break;
                    }
                }

                if (!undercut)
                {
                    // Knocker wins
                    int totalDifference = opponents.Sum(opp => opp.Deadwood) - knocker.Deadwood;
                    knocker.RoundScore = totalDifference;

                    statusText = $"{knocker.Name} {Verb(knocker, "wins", "win")}!\n" +
                                $"Score: {knocker.RoundScore} points";
                }
            }

            currentState = GinRummyGameState.RoundEnd;
        }

        private void ResetForNewRound()
        {
            // Close the NPCs' hands again
            for (int h = 0; h < animatedHands.Count; h++)
                animatedHands[h].Hold = false;
            for (int h = 1; h < animatedHands.Count; h++)
                animatedHands[h].Spread(false, 0f, 0f, Vector2.Zero);

            // Remove the pile visuals
            discardFan.Clear();
            stockPile.Clear();
            openingOffer = 0;
            reshuffling = false;

            // A card belongs to exactly one collection and can only move to a Hand, so
            // sweep every card into a throwaway Hand. Keep each player's own Hand object:
            // the animated hands listen to it and remove the card visuals as cards leave.
            Hand sink = new Hand();
            while (discardPile.Count > 0)
                discardPile[0].MoveToHand(sink);

            foreach (var player in Players)
            {
                if (player is GinRummyPlayer ginPlayer)
                {
                    while (ginPlayer.Hand.Count > 0)
                        ginPlayer.Hand[0].MoveToHand(sink);

                    ginPlayer.ResetForNewRound();
                }
            }

            // Fresh, shuffled deck
            dealer = new CardPacket(1, 0, CardSuit.AllSuits, CardEngine.CardValue.NonJokers);
            dealer.Shuffle();

            currentPlayerIndex = 0;
            statusText = "";
        }

        /// <summary>
        /// At the end of the round the NPCs' cards turn face up, and each hand opens out and sorts itself into its
        /// melds, with the leftover cards (deadwood) at the end, so a person can see at a glance how it scored.
        /// </summary>
        private void RevealHands()
        {
            handsRevealed = true;
            int screenWidth = screenManager.SafeArea.Width;

            for (int h = 1; h < animatedHands.Count; h++)
            {
                GinRummyAnimatedHand hand = animatedHands[h];
                if (Players[h] is GinRummyPlayer player)
                    ArrangeByMelds(hand, player);

                // Each NPC's hand opens out above its own half of the table. The spacing is as wide as it can be
                // without the hand (leaning cards and the gaps between melds included) leaving its half, so an
                // 11 card hand is a little tighter than a 10 card one.
                const float HalfWidth = 540f;   // 1280 wide: from the border to the middle of the table
                float spacing = Math.Min(46f, (HalfWidth - 120f - hand.GroupGaps * GinRummyAnimatedHand.GroupGap) / (hand.Hand.Count - 1));
                float centre = h == 1 ? screenWidth * 0.26f : screenWidth * 0.74f;
                hand.Spread(true, spacing, 0.03f, new Vector2(centre - 40f, 84f));

                for (int c = 0; c < hand.Hand.Count; c++)
                {
                    AnimatedCardsGameComponent card = hand.GetCardGameComponent(hand.Hand[c]);
                    if (card != null && card.IsFaceDown)
                    {
                        card.AddAnimation(new FlipGameComponentAnimation
                        {
                            IsFromFaceDownToFaceUp = true,
                            StartDelay = TimeSpan.FromMilliseconds(hand.SlotOf(hand.Hand[c]) * 60),
                            Duration = TimeSpan.FromMilliseconds(450)
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Lays a hand out as its melds, a small gap between each, then the deadwood in suit and rank order.
        /// </summary>
        private static void ArrangeByMelds(GinRummyAnimatedHand hand, GinRummyPlayer player)
        {
            player.AnalyzeHand();

            var arranged = new List<TraditionalCard>(hand.Hand.Count);
            var groupStarts = new List<int>();
            var used = new HashSet<TraditionalCard>();

            foreach (Meld meld in player.Melds)
            {
                int first = arranged.Count;
                foreach (TraditionalCard card in meld.Cards)
                    if (used.Add(card))
                        arranged.Add(card);
                if (first > 0 && arranged.Count > first)
                    groupStarts.Add(first);
            }

            var deadwood = new List<TraditionalCard>();
            for (int i = 0; i < hand.Hand.Count; i++)
                if (!used.Contains(hand.Hand[i]))
                    deadwood.Add(hand.Hand[i]);

            if (deadwood.Count > 0)
            {
                if (arranged.Count > 0)
                    groupStarts.Add(arranged.Count);
                arranged.AddRange(HandOrganizer.OrganizeHand(deadwood, new List<Meld>()));
            }

            hand.SetOrder(arranged, groupStarts);
        }

        private string turnTextName, turnText;

        /// <summary>"Raphael's turn": built once per player, not every frame.</summary>

        #endregion
    }
}
```

`CalculateScores` is the table from the start of the tutorial, in code: Gin is the others' deadwood plus 25, a knock scores the difference, and an opponent who ties or beats the knocker has undercut them. Because the knocker discarded first, the deadwood being counted is that of the ten cards they kept.

At the end of the round `RevealHands` turns the computer players' cards face up, opens each fan and uses `HandOrganizer` to group it into its melds with the deadwood at the end. The spacing is worked out so that a ten card hand or an eleven card hand fits inside its half of the table.

### Step 7.8: Text and Drawing

**Create:** `Samples/GinRummy/Core/GinRummy/Core/GinRummyCardGame.Drawing.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CardEngine;
using CardEngine.Core;

namespace GinRummy
{
    public partial class GinRummyCardGame
    {
        #region Utilities

        public override int CardValue(TraditionalCard card)
        {
            return Meld.GetCardPoints(card);
        }

        // The status text sits at the bottom, centred, clear of the hands. It is split into lines and measured
        // only when it changes, so drawing it allocates nothing.
        private string laidOutText;
        private string[] statusLines = new string[0];
        private Vector2[] statusPositions = new Vector2[0];

        private void LayOutStatusText()
        {
            laidOutText = statusText;
            if (string.IsNullOrEmpty(statusText) || gameFont == null)
            {
                statusLines = new string[0];
                statusPositions = new Vector2[0];
                return;
            }

            statusLines = statusText.Split('\n');
            statusPositions = new Vector2[statusLines.Length];

            int screenWidth = screenManager.SafeArea.Width;
            int screenHeight = screenManager.SafeArea.Height;
            float lineHeight = gameFont.LineSpacing;
            float top = screenHeight - 24f - lineHeight * statusLines.Length;
            for (int i = 0; i < statusLines.Length; i++)
            {
                float width = gameFont.MeasureString(statusLines[i]).X;
                statusPositions[i] = new Vector2((screenWidth - width) / 2f, top + lineHeight * i);
            }
        }

        // The rules shown on the Start screen
        private static readonly string[] RulesTitle = { "Gin Rummy" };
        private static readonly string[] RulesLines =
        {
            "Make melds, and keep the cards left over (your deadwood) as low as you can.",
            "A meld is 3 or 4 cards of one rank, or 3 or more in a row in one suit.",
            "Each turn: draw from the stock or the discard pile, then discard one card.",
            "Aces count 1, picture cards 10, the rest their number.",
            "Knock when your deadwood is 10 or less. All melds and no deadwood is Gin.",
            "The knocker scores the deadwood difference. An opponent who ties or beats it scores +25.",
            "Drag the cards in your hand to put them in the order you like."
        };
        private Texture2D panelTexture;
        private Rectangle panelBounds;
        private Vector2[] rulesPositions;
        private float rulesScale, titleScale;

        private const int PanelCorner = 20;

        private void LayOutRules()
        {
            // A 64 x 64 rounded square, stretched in nine pieces so its corners stay round at any size
            panelTexture = new Texture2D(Game.GraphicsDevice, 64, 64);
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = Math.Max(Math.Max(PanelCorner - x - 0.5f, x + 0.5f - (64 - PanelCorner)), 0f);
                    float dy = Math.Max(Math.Max(PanelCorner - y - 0.5f, y + 0.5f - (64 - PanelCorner)), 0f);
                    float a = MathHelper.Clamp(PanelCorner - MathF.Sqrt(dx * dx + dy * dy) + 0.5f, 0f, 1f);
                    pixels[y * 64 + x] = new Color(a, a, a, a);
                }
            panelTexture.SetData(pixels);

            int screenWidth = screenManager.SafeArea.Width;
            float maxWidth = 0f;
            foreach (string line in RulesLines)
                maxWidth = Math.Max(maxWidth, gameFont.MeasureString(line).X);

            rulesScale = Math.Min(0.8f, 1120f / maxWidth);
            titleScale = 1.6f;
            float lineHeight = gameFont.LineSpacing * rulesScale * 1.35f;
            float titleHeight = gameFont.LineSpacing * titleScale;

            float width = maxWidth * rulesScale + 70f;
            float height = titleHeight + 24f + lineHeight * RulesLines.Length + 44f;
            panelBounds = new Rectangle((int)((screenWidth - width) / 2f), 52, (int)width, (int)height);

            rulesPositions = new Vector2[RulesLines.Length + 1];
            float titleWidth = gameFont.MeasureString(RulesTitle[0]).X * titleScale;
            rulesPositions[0] = new Vector2((screenWidth - titleWidth) / 2f, panelBounds.Y + 22f);
            for (int i = 0; i < RulesLines.Length; i++)
                rulesPositions[i + 1] = new Vector2(panelBounds.X + 35f, panelBounds.Y + 22f + titleHeight + 22f + lineHeight * i);
        }

        private void DrawPanel(SpriteBatch spriteBatch, Rectangle bounds, Color color)
        {
            int c = PanelCorner;
            int[] xs = { bounds.X, bounds.X + c, bounds.Right - c, bounds.Right };
            int[] ys = { bounds.Y, bounds.Y + c, bounds.Bottom - c, bounds.Bottom };
            int[] sx = { 0, c, 64 - c, 64 };
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    spriteBatch.Draw(panelTexture,
                        new Rectangle(xs[col], ys[row], xs[col + 1] - xs[col], ys[row + 1] - ys[row]),
                        new Rectangle(sx[col], sx[row], sx[col + 1] - sx[col], sx[row + 1] - sx[row]), color);
        }

        private void DrawRules(SpriteBatch spriteBatch)
        {
            if (rulesPositions == null)
                LayOutRules();

            // A gold edge: the same panel, a little bigger, behind the dark one
            Rectangle edge = panelBounds;
            edge.Inflate(2, 2);
            DrawPanel(spriteBatch, edge, new Color(212, 175, 55) * 0.9f);
            DrawPanel(spriteBatch, panelBounds, new Color(8, 32, 24) * 0.96f);

            spriteBatch.DrawString(gameFont, RulesTitle[0], rulesPositions[0], new Color(212, 175, 55), 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
            for (int i = 0; i < RulesLines.Length; i++)
                spriteBatch.DrawString(gameFont, RulesLines[i], rulesPositions[i + 1], Color.White, 0f, Vector2.Zero, rulesScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// A name above each NPC's hand and "You" under the human's. Positions follow the hands, so the labels
        /// move with them when the NPCs' hands open at the end of a round.
        /// </summary>
        private void DrawNameLabels(SpriteBatch spriteBatch)
        {
            float lineHeight = gameFont.LineSpacing;
            for (int h = 0; h < animatedHands.Count && h < Players.Count; h++)
            {
                GinRummyAnimatedHand hand = animatedHands[h];
                if (hand.Hand.Count == 0)
                    continue;

                string name = Players[h].Name;
                Vector2 first = hand.SlotPosition(0);
                Vector2 last = hand.SlotPosition(hand.Hand.Count - 1);
                float width = gameFont.MeasureString(name).X;
                float centreX = (first.X + last.X) / 2f + 40f - width / 2f;
                Vector2 position = h == 0
                    ? new Vector2(centreX, screenManager.SafeArea.Height - 164f)                         // under the human's hand, centred
                    : new Vector2(centreX, Math.Min(first.Y, last.Y) - lineHeight - 8f);                  // above an NPC's hand, centred

                spriteBatch.DrawString(gameFont, name, position + new Vector2(2, 2), Color.Black);
                spriteBatch.DrawString(gameFont, name, position, new Color(212, 175, 55));
            }
        }

        public void Draw(GameTime gameTime)
        {
            if (!string.Equals(statusText, laidOutText))
                LayOutStatusText();

            SpriteBatch spriteBatch = screenManager.SpriteBatch;
            if (spriteBatch == null)
                return;

            if (currentState == GinRummyGameState.NotStarted && gameFont != null)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, screenManager.GlobalTransformation);
                DrawRules(spriteBatch);
                spriteBatch.End();
            }

            if (currentState != GinRummyGameState.NotStarted && gameFont != null)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, screenManager.GlobalTransformation);
                DrawNameLabels(spriteBatch);
                spriteBatch.End();
            }

            if (statusLines.Length == 0)
                return;

            // Draw with shadow
            spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null,
                screenManager.GlobalTransformation);
            for (int i = 0; i < statusLines.Length; i++)
            {
                spriteBatch.DrawString(gameFont, statusLines[i], statusPositions[i] + new Vector2(2, 2), Color.Black);
                spriteBatch.DrawString(gameFont, statusLines[i], statusPositions[i], Color.White);
            }
            spriteBatch.End();
        }

        #endregion
    }
}
```

Two small ideas:

- **No garbage per frame.** The status text is split into lines and measured only when it changes, not every frame, and the computers' turn texts are cached. Drawing runs sixty times a second, so anything that allocates there makes the garbage collector hitch.
- **The Start screen's rules panel** is the nine slice trick: a 64 by 64 rounded square made in code, drawn as nine stretched pieces so its corners stay round at any size. A slightly larger copy behind it gives the gold edge.

---

## Part 8: The Screen and the Game's Entry Point

### Step 8.1: The Gameplay Screen

The screen builds the game, adds the three players, and passes input and drawing to the game.

**Create:** `Samples/GinRummy/Core/GinRummy/Core/Screens/GinRummyGameplayScreen.cs`

```csharp
using System;
using Microsoft.Xna.Framework;
using GinRummy;
using CardEngine;
using CardEngine.Core;

namespace Blank
{
    public class GinRummyGameplayScreen : GameScreen
    {
        private GinRummyCardGame ginRummyGame;

        public GinRummyGameplayScreen()
        {
            EnabledGestures = Microsoft.Xna.Framework.Input.Touch.GestureType.Tap;
        }

        public override void LoadContent()
        {
            base.LoadContent();

            // Create game table (4 player positions)
            GameTable gameTable = new GameTable(ScreenManager.Game, ScreenManager.SpriteBatch, 4);

            // Create game
            ginRummyGame = new GinRummyCardGame(gameTable, ScreenManager);
            ginRummyGame.Initialize();
            ginRummyGame.LoadContent();

            // Add players
            GinRummyPlayer humanPlayer = new GinRummyPlayer("You", ginRummyGame);
            ginRummyGame.AddPlayer(humanPlayer);

            GinRummyNPCPlayer npc1 = new GinRummyNPCPlayer("NPC 1", ginRummyGame);
            ginRummyGame.AddPlayer(npc1);

            GinRummyNPCPlayer npc2 = new GinRummyNPCPlayer("NPC 2", ginRummyGame);
            ginRummyGame.AddPlayer(npc2);

            // The game waits for its Start button before it shuffles and deals
        }

        public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
        {
            base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
            ginRummyGame?.Update(gameTime);
        }

        public override void Draw(GameTime gameTime)
        {
            base.Draw(gameTime);
            ginRummyGame?.Draw(gameTime);
        }

        public override void HandleInput(InputState input)
        {
            base.HandleInput(input);

            if (input.IsPauseGame(null))
            {
                ScreenManager.AddScreen(new PauseScreen(), null);
            }

            // Mouse and touch: tap the piles to draw, drag the cards in your hand (the Knock, Gin! and
            // New Round buttons handle their own input)
            ginRummyGame.HandlePointer(input);
        }

        public override void UnloadContent()
        {
            base.UnloadContent();
        }
    }
}
```

The player names matter: `"You"` is what makes the status text say "Your turn". `EnabledGestures` lets touch taps reach the game.

### Step 8.2: Start the Game From the Intro

**Modify:** `Samples/GinRummy/Core/BlankGame.cs`

In the constructor, give the window its title right after the `GraphicsDeviceManager` is created, and replace the line that adds Blank's main menu so that the CardEngine intro hands over to the game:

```csharp
graphicsDeviceManager = new GraphicsDeviceManager(this);

Window.Title = "Gin Rummy";
```

```csharp
// The CardEngine intro plays first (it is part of the engine), then straight into the game
screenManager.AddScreen(new CardEngineIntroScreen(() => new GameScreen[] { new GinRummyGameplayScreen() }), null);
```

### Step 8.3: The Pause Screen

**Modify:** `Samples/GinRummy/Core/Screens/PauseScreen.cs`

Blank's pause screen has "Resume" and "Quit to Main Menu" entries. There is no menu now, so the second one becomes "Exit", and it is left out in the browser, where a tab cannot quit:

```csharp
//-----------------------------------------------------------------------------
// PauseScreen.cs
//
// Pause screen: resume or exit
//-----------------------------------------------------------------------------


using Microsoft.Xna.Framework;
using CardEngine.Core;

namespace Blank
{
    /// <summary>
    /// Simple pause screen.
    /// </summary>
    class PauseScreen : MenuScreen
    {
        public PauseScreen()
            : base("Paused")
        {
            IsPopup = true;
        }

        public override void LoadContent()
        {
            MenuEntries.Clear();

            MenuEntry resumeMenuEntry = new MenuEntry("Resume");
            MenuEntry quitMenuEntry = new MenuEntry("Exit");

            resumeMenuEntry.Selected += OnCancel;
            quitMenuEntry.Selected += QuitMenuEntrySelected;

            MenuEntries.Add(resumeMenuEntry);

            // A browser tab cannot exit the game
            if (!System.OperatingSystem.IsBrowser())
                MenuEntries.Add(quitMenuEntry);

            base.LoadContent();
        }

        void QuitMenuEntrySelected(object sender, PlayerIndexEventArgs e)
        {
            ScreenManager.Game.Exit();
        }

        protected override void OnCancel(PlayerIndex playerIndex)
        {
            ExitScreen();
        }
    }
}
```

---

## Part 9: Test It Out

```bash
cd Samples/GinRummy/Desktop
dotnet run
```

After the CardEngine intro you see the Start screen with the rules panel. Press **Start** and check each of these:

1. **Names and the first player.** `PickOpponentsAndFirstPlayer` (in `Dealing.cs`) gives the two computer players two different names from a list of turtles and Renaissance painters, and picks who plays first, you included. Each round is different.
2. **The deck riffle shuffles, then the cards deal** one at a time to you and the two computer players. Yours turn face up as they land; the computers' stay face down. The next card starts the discard pile.
3. **The opening offer.** You may tap the upcard to take it, or tap the stock to pass. Each player in turn gets the same choice.
4. **Drawing.** Tap the stock and the card flies into your hand. Or drag the top discard into the exact slot you want.
5. **Rearranging.** Drag a card; the others make room. Drop it between two cards.
6. **Discarding.** Drag a card onto the gold outline, or double tap (double click) a card to send it there. A name shows above each computer player and "You" under your hand. Try it when the pile is empty to confirm the "Discarded" marker works.
7. **Knocking.** When some discard leaves you 10 or less deadwood, the **Knock** button appears (or **Gin!** for none). Press it and your card goes face down.
8. **The end of the round.** The computers' hands turn over, open out and group into melds. Check the score by hand once: it is the others' deadwood minus the knocker's (plus the rules above for Gin and undercuts).
9. **A long game.** Keep drawing without knocking until the stock is gone. The discards should shuffle back in and play should continue.

If a step does not work, the Troubleshooting section lists what to check.

---

## Part 10: Name and Icon

### Step 10.1: Window Title and Names

The window title is the one line you added in Step 8.2. The name the operating system shows comes from the project files. In `Desktop/Blank.csproj` (and `Windows/Blank.csproj`) set:

```xml
<AssemblyName>GinRummy</AssemblyName>
<AssemblyTitle>Gin Rummy</AssemblyTitle>
<Description>DesktopGL platform for Gin Rummy.</Description>
```

On macOS, in `Desktop/Info.plist` set `CFBundleName` and `CFBundleDisplayName` to "Gin Rummy", `CFBundleExecutable` to `GinRummy` (it must match the assembly name), `CFBundleIconFile` to `GinRummy.icns` and `CFBundleIdentifier` to your own, for example `com.cartblanche.GinRummy`. In the project, link the icon as `GinRummy.icns`. The Android and iOS projects only need `AssemblyTitle` and `Description` changed.

### Step 10.2: An Icon of Your Own

Blank uses the engine's icons from `2-Core/Resources/Icons`. A game with its own identity brings its own set. Make `Samples/GinRummy/Resources/Icons` with the same layout, and draw the icon once as a 1024 by 1024 PNG with a transparent background (here: three fanned cards, a diamond, a spade and a heart, with gold sparkles). Everything else is generated from that master with ImageMagick: the Windows `.ico`, the macOS `.icns` (built from an `.iconset` with `iconutil`), the Android launcher PNGs in five sizes, and the iOS PNGs. iOS must not have transparency, so flatten those onto a solid colour (`-background '#0b2a1f' -alpha remove -alpha off`).

Then repoint the four platform projects: in each `Blank.csproj`, replace `..\..\..\2-Core\Resources\Icons\` with `..\Resources\Icons\`. Leave the engine's own icons alone, and do not make `Desktop/GinRummy.icns` a symlink to the engine's file (a copy through it would overwrite the engine's icon).

---

## Part 11: Make It Your Own

Each of these builds on something you wrote. They are in rough order of difficulty.

### Enhancement 1: A Running Score and a Target

At the moment each round stands alone. Real games are played to a target, often 100. Add `TotalScore` to the round end (the property already exists on `GinRummyPlayer`):

1. In `CalculateScores`, after setting `RoundScore` on the winner, add it to `TotalScore`.
2. Draw the three totals in a corner while playing (in `GinRummyCardGame.Drawing.cs`, with the same shadowed text as the status line, and cache the strings so `Draw` does not allocate).
3. When a total reaches 100, show "Game over" instead of **New Round**, and let **New Round** reset the totals.

### Enhancement 2: Laying Off

When someone knocks, the others may add their unmatched cards to the knocker's melds before counting (a 4♠ onto 5♠ 6♠ 7♠). Add a step to `CalculateScores` that, for each opponent, removes any deadwood card that extends one of the knocker's melds. `Meld` and `MeldDetector` already know what extends what.

### Enhancement 3: A More 3D Look

The hands are flat on purpose. To make an opponent's hand look as if it were standing up, the engine's `CardQuadDrawer` and `CardPose` can draw a card as a quad in perspective. The Nine Card Trick uses them for its reveal (Step 5.7 of that tutorial). Draw the computers' face-down cards with a slight `CardPose` tilt so that they lean back from you.

### Enhancement 4: Smarter Opponents

`GinRummyNPC` forgets everything. Teach it to remember the cards the others have picked up from the discard pile (they probably want that rank or suit), and to avoid discarding cards that would help them.

### Enhancement 5: Sound

Gin Rummy has no sound. Play a soft shuffle, a card slap on every draw and discard, and a chime on Gin. `AudioManager.LoadSound` and `AudioManager.PlaySound` are already initialised in `BlankGame`.

---

## Key Takeaways

You built a complete card game with real opponents. Here is what you now know.

**The framework:**
- Extend `CardsGame` to make a game, and split it across `partial` files to keep each one short.
- `GameRule` classes watch the game and raise an event; the game decides what to do. Use them for "this just became true", and keep the rest in the game.
- A `Hand` holds the model, and an `AnimatedHandGameComponent` draws it. Extend the component to change the layout (here, a fan).
- `ICardDealAnimation` and `RiffleShuffleAnimation` give you the shuffle and the deal for free. Do the real shuffle first, then the animation.
- `InputState` gives one pointer for mouse and touch, so drag and drop works on every device with one piece of code.

**The patterns:**
- A state enum, and a method that turns the state into what is on screen.
- Delays are timers in `Update`, not threads.
- Keep the model and the picture separate, and keep them in step in one place.
- Do not allocate in `Update` and `Draw`.

---

## Troubleshooting

**Melds are not detected.** Check `MeldDetector.FindOptimalMelds` with a hand you can verify by eye. Aces are low in runs, and a run needs three cards in the same suit. Check that `AnalyzeHand()` is called after every change to a hand.

**The computer players do nothing.** `ProcessAITurns` only acts in `Drawing` and `Discarding`, on the current player's turn, after a 1.6 second pause. Check that `IsMyTurn` is true for the first player (`BeginPlay`).

**The turn does not pass on.** `TurnCompleteRule` fires on a hand going from 11 cards to 10 after a draw. If a discard does not remove the card from the `Hand` (use `card.MoveToHand(discardPile)`), the count never changes.

**A card will not drop on the discard pile.** You must have drawn first (state `Discarding`), and the pointer has to be over the pile. The gold outline shows where it is.

**The score is wrong.** Check that the knocker discarded before the count. With eleven cards the deadwood is too high. `FindBestDiscard` and `DiscardCard(card, declare: true)` do this.

**The window stays black on macOS when launched from a tool or script.** Some environments block the window while presenting. Start the game from a Terminal window instead.

---

## Complete File Checklist

| File | Created in |
|------|------------|
| `AI/GinRummyNPC.cs` | Step 4.2 |
| `Core/GinRummyCardGame.Dealing.cs` | Step 7.2 |
| `Core/GinRummyCardGame.Drawing.cs` | Step 7.8 |
| `Core/GinRummyCardGame.Events.cs` | Step 7.5 |
| `Core/GinRummyCardGame.Flow.cs` | Step 7.3 |
| `Core/GinRummyCardGame.Input.cs` | Step 7.4 |
| `Core/GinRummyCardGame.Reshuffle.cs` | Step 7.6 |
| `Core/GinRummyCardGame.Scoring.cs` | Step 7.7 |
| `Core/GinRummyCardGame.cs` | Step 7.1 |
| `Core/GinRummyGameState.cs` | Step 3.1 |
| `Core/Meld.cs` | Step 3.2 |
| `Core/MeldDetector.cs` | Step 3.3 |
| `Core/Screens/GinRummyGameplayScreen.cs` | Step 8.1 |
| `Players/GinRummyNPCPlayer.cs` | Step 4.2 |
| `Players/GinRummyPlayer.cs` | Step 4.1 |
| `Rules/GinRule.cs` | Step 5.2 |
| `Rules/KnockRule.cs` | Step 5.1 |
| `Rules/TurnCompleteRule.cs` | Step 5.3 |
| `UI/CardFanPile.cs` | Step 6.3 |
| `UI/DiscardTarget.cs` | Step 6.4 |
| `UI/GinRummyAnimatedHand.cs` | Step 6.2 |
| `UI/HandOrganizer.cs` | Step 6.1 |
| `Samples/GinRummy/Core/BlankGame.cs` | Step 8.2 (modified) |
| `Samples/GinRummy/Core/Screens/PauseScreen.cs` | Step 8.3 (modified) |
| `Samples/GinRummy/Web/GinRummy.Web.csproj`, `Program.cs` | Extra 1 |


---

## Conclusion

You now have a complete Gin Rummy game, and more importantly, a set of building blocks: a fan layout, drag and drop for cards, piles you can tap, shuffles and deals, a rule-driven round, and opponents. Most card games are some mixture of these.

The next part puts it in a browser and on itch.io.

---

## Extras

These are optional and go beyond the game: running it in a browser, and publishing it.

### Extra 1: Run It in the Browser (WebGL)

The same game runs in a browser tab through MonoGame's WebGL2 runtime. It needs one more small project beside `Desktop`, `Android` and the others. If you did the Nine Card Trick tutorial, this is the same project with a different name.

**Create:** `Samples/GinRummy/Web/GinRummy.Web.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.WebAssembly">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <RuntimeIdentifier>browser-wasm</RuntimeIdentifier>
    <Nullable>disable</Nullable>
    <WasmBuildNative>true</WasmBuildNative>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <AssemblyName>GinRummyWeb</AssemblyName>
    <RootNamespace>GinRummy.Web</RootNamespace>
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

**Create:** `Samples/GinRummy/Web/Program.cs`

```csharp
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Blank;
using MonoGame.Runtime.Browser.WebGL2;

namespace GinRummy.Web;

/// <summary>Gin Rummy (WebGL): entry point, based on the MonoGame.Application.Web template.</summary>
[SupportedOSPlatform("browser")]
internal static class Program
{
    private static async Task Main() => await BrowserGame.RunAsync(new BlankGame());
}
```

Also in the `Web` folder:

- `Properties/launchSettings.json`: the local address (`http://localhost:8000`).
- `wwwroot/index.html` and `wwwroot/mglogo.svg`: the page. Copy them from the MonoGame web template (or from the Nine Card Trick sample) and replace the title and loading text with "Gin Rummy". The page needs only a `<canvas id="canvas">` and the loader script.
- `wwwroot/favicon.ico`: the icon from Part 10 scaled to 48, 32 and 16 pixels.
- `.gitignore`: `bin/`, `obj/`, `wwwroot/Content/`, `publish/` and `*.zip`, because they are all generated.

How it fits together:

- The project uses `Microsoft.NET.Sdk.WebAssembly` and references the same `Blank.Core` project as every other head. Only the entry point and the MonoGame package differ.
- The content is built straight into `wwwroot/Content` by a target that runs MonoGame's content tool with `/platform:WebGL2` against the same `Content.mgcb`, so the cards and fonts are shared with the desktop build.
- The engine treats a browser as a desktop for input, so the mouse and keyboard work, and touch works through the same unified pointer as everything in Part 7.4. The engine's `Button` and `MenuScreen` read that pointer too, which is what makes the Start button and the pause menu tappable on a phone's browser.
- The pause screen drops the Exit entry in the browser (Step 8.3).
- Nothing else is needed in `BlankGame`: the intro already hands over to the game.

Build and serve it locally:

```bash
cd Samples/GinRummy/Web
dotnet run
```

Open `http://localhost:8000`. The first build installs the content tool and links the WebAssembly runtime, so it takes a minute or two.

### Extra 2: Publish It to itch.io

itch.io plays an HTML5 game from a zip whose root holds `index.html`. The Web project produces exactly that.

**1. Publish a Release build**

```bash
cd Samples/GinRummy/Web
dotnet publish -c Release -o publish
```

The page and everything it loads end up in `publish/wwwroot`: `index.html`, `_framework`, `_monogame`, `Content`, the favicon and the logo. A Release publish also links and trims the WebAssembly runtime, so it takes a few minutes the first time.

**2. Zip the contents of `wwwroot`**

Zip the files, not the folder, so `index.html` sits at the root. The publish also writes `.br` and `.gz` copies of every file; itch.io does not use them, so leave them out:

```bash
cd publish/wwwroot
zip -r ../../GinRummy-web.zip . -x '*.br' -x '*.gz'
cd ../..
unzip -l GinRummy-web.zip | grep index.html
```

The last line must show `index.html` with no folder in front of it.

**3. Create the page and upload**

On itch.io choose **Create new project** and set:

| Setting | Value |
|---|---|
| Kind of project | HTML |
| Uploads | the zip, with **This file will be played in the browser** ticked |
| Embed options | a fixed size of 1280 x 720 (the game's base size); tick the **Fullscreen button** |
| Genre | Card Game |

Uploads can also be scripted with itch's `butler` tool: `butler push GinRummy-web.zip your-user/your-game:html5`.

**4. Cover image, screenshots and text**

itch.io wants a cover image of 630 x 500 and a few screenshots. Capture the screenshots from the running game. Build the cover from the engine's own art (the velvet table, a few card faces, the icon, the title in a font whose licence allows it, such as Libre Baskerville under the SIL Open Font License). The description is a few short paragraphs: what the game is, how to play it, which controls work (mouse and touch), and that it is a small demo of CardEngine. Suggested tags: `Card Game, Singleplayer, Casual, Touch-Friendly, MonoGame, Tutorial, 2D, Gin Rummy`.

**5. Test the hosted page**

Open the page in a private window before sharing it, on a desktop browser and on a phone. Check that the intro plays, that Start shuffles and deals, that you can drag cards with a mouse and with a finger, that a round ends in a score, and that the browser console shows no failed requests for `Content/...` files.
