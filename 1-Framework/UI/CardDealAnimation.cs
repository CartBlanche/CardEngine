//-----------------------------------------------------------------------------
// CardDealAnimation.cs
//
// The engine's deal and collect animations. A game deals with cardsGame.DealAnimation:
// the stock one, or its own ICardDealAnimation. A game calls Deal for each card with a
// growing delay (a wave of cards), and Collect to sweep them back to the deck.
//-----------------------------------------------------------------------------

using System;
using Microsoft.Xna.Framework;

namespace CardEngine
{
    /// <summary>
    /// How a game moves its cards between the deck and the table. <see cref="CardsGame.DealAnimation"/> holds the one in
    /// use: the engine's <see cref="StockCardDealAnimation"/> unless the game assigns its own (a slide, a fan, a throw).
    /// </summary>
    public interface ICardDealAnimation
    {
        /// <summary>Deals a card from <paramref name="from"/> to <paramref name="to"/>, starting after <paramref name="startDelay"/>. Returns when it has finished, counted from now.</summary>
        TimeSpan Deal(AnimatedGameComponent card, Vector2 from, Vector2 to, TimeSpan startDelay, bool flipFaceUp = true);

        /// <summary>Sweeps a card back to <paramref name="to"/>, starting after <paramref name="startDelay"/>. Returns when it has finished, counted from now.</summary>
        TimeSpan Collect(AnimatedGameComponent card, Vector2 to, TimeSpan startDelay, bool flipFaceDown = true);
    }

    /// <summary>
    /// The engine's default deal and collect: a card waits hidden at the deck, swoops to its place and flips face up;
    /// collecting does the reverse. Presentation only: it moves and flips the component and never touches the cards in a hand.
    /// </summary>
    public sealed class StockCardDealAnimation : ICardDealAnimation
    {
        /// <summary>A shared instance with the default timings.</summary>
        public static StockCardDealAnimation Instance { get; } = new StockCardDealAnimation();

        /// <summary>How long a card takes to travel between the deck and its place.</summary>
        public TimeSpan Travel { get; set; } = TimeSpan.FromMilliseconds(600);

        /// <summary>How long a flip takes.</summary>
        public TimeSpan Flip { get; set; } = TimeSpan.FromMilliseconds(450);

        private static readonly Action<object> Show = component => ((AnimatedGameComponent)component).Visible = true;

        public TimeSpan Deal(AnimatedGameComponent card, Vector2 from, Vector2 to, TimeSpan startDelay, bool flipFaceUp = true)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));

            card.CurrentPosition = from;
            card.Visible = false;
            if (flipFaceUp) card.IsFaceDown = true;

            card.AddAnimation(new TransitionGameComponentAnimation(from, to)
            {
                StartDelay = startDelay,
                Duration = Travel,
                PerformBeforeStart = Show,
                PerformBeforeStartArgs = card
            });

            if (!flipFaceUp)
                return startDelay + Travel;

            card.AddAnimation(new FlipGameComponentAnimation
            {
                IsFromFaceDownToFaceUp = true,
                StartDelay = startDelay + Travel,
                Duration = Flip
            });
            return startDelay + Travel + Flip;
        }

        public TimeSpan Collect(AnimatedGameComponent card, Vector2 to, TimeSpan startDelay, bool flipFaceDown = true)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));

            card.Visible = true;
            card.AddAnimation(new TransitionGameComponentAnimation(card.CurrentPosition, to)
            {
                StartDelay = startDelay,
                Duration = Travel
            });

            if (!flipFaceDown)
                return startDelay + Travel;

            card.AddAnimation(new FlipGameComponentAnimation
            {
                IsFromFaceDownToFaceUp = false,
                StartDelay = startDelay,
                Duration = Flip
            });
            return startDelay + (Travel > Flip ? Travel : Flip);
        }
    }
}
