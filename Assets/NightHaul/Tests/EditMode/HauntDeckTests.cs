using System.Collections.Generic;
using NightHaul.Core;
using NUnit.Framework;

namespace NightHaul.Tests
{
    public class HauntDeckTests
    {
        static readonly Haunt[] Everything = { Haunt.StepsAbove, Haunt.Knocking, Haunt.Fall, Haunt.Whisper, Haunt.LightsOut, Haunt.Figure };

        [Test]
        public void TheSameThingNeverHappensTwiceWithinThree()
        {
            var deck = new HauntDeck(5);
            var drawn = new List<Haunt>();
            for (int i = 0; i < 200; i++)
            {
                drawn.Add(deck.Draw(Everything).Value);
            }
            for (int i = 2; i < drawn.Count; i++)
            {
                Assert.AreNotEqual(drawn[i], drawn[i - 1]);
                Assert.AreNotEqual(drawn[i], drawn[i - 2]);
            }
            CollectionAssert.IsSubsetOf(Everything, drawn);
        }

        [Test]
        public void ItRepeatsRatherThanDoingNothing()
        {
            var deck = new HauntDeck(1);
            var only = new[] { Haunt.Knocking };
            Assert.AreEqual(Haunt.Knocking, deck.Draw(only));
            Assert.AreEqual(Haunt.Knocking, deck.Draw(only));
            Assert.IsNull(deck.Draw(new Haunt[0]));
        }

        [Test]
        public void TheHouseGrowsRestless()
        {
            float Average(float progress)
            {
                var deck = new HauntDeck(3);
                float sum = 0f;
                for (int i = 0; i < 100; i++)
                {
                    float pause = deck.SecondsUntilNext(progress);
                    Assert.Greater(pause, 7f);
                    sum += pause;
                }
                return sum / 100f;
            }
            Assert.Less(Average(1f), Average(0f) * 0.7f);
        }
    }
}
