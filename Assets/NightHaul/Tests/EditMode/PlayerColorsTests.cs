using System.Linq;
using NightHaul.Core;
using NUnit.Framework;

namespace NightHaul.Tests
{
    public class PlayerColorsTests
    {
        [Test]
        public void EveryPlayerInAFullTeamGetsADifferentColour()
        {
            var colors = new PlayerColors();
            var worn = Enumerable.Range(1, 4).Select(id => colors.Join(id, 3)).ToList();
            Assert.AreEqual(3, worn[0], "The first player gets the colour they asked for.");
            CollectionAssert.AllItemsAreUnique(worn);
        }

        [Test]
        public void TakingATeammatesColourSwapsWithThem()
        {
            var colors = new PlayerColors();
            colors.Join(1, 0);
            colors.Join(2, 7);
            Assert.IsTrue(colors.Change(1, 7));
            Assert.AreEqual(7, colors.Of(1));
            Assert.AreEqual(0, colors.Of(2));
        }

        [Test]
        public void ASavedColourOutsideThePaletteFallsBackToAValidOne()
        {
            var colors = new PlayerColors();
            Assert.AreEqual(0, colors.Join(1, 99));
            Assert.AreEqual(1, colors.Join(2, -5));
            Assert.IsFalse(colors.Change(1, 99));
            Assert.AreEqual(0, colors.Of(1));
        }

        [Test]
        public void PaletteColoursAreDistinct()
        {
            CollectionAssert.AllItemsAreUnique(PlayerColors.Palette.Select(c => c.Name));
            CollectionAssert.AllItemsAreUnique(PlayerColors.Palette.Select(c => (c.R, c.G, c.B)));
        }
    }
}
