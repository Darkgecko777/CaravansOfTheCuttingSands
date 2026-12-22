using NUnit.Framework;

namespace Caravans.Play.Tests
{
    public class MapTokenTests
    {
        [Test]
        public void PlayerTokenFollowsTheMount()
        {
            Assert.AreEqual("thrask_1_bare", MapTokens.BareSpriteName("thrask_1"));
            Assert.AreEqual("thrask_rider_player", MapTokens.RiderSpriteName("thrask_1", "player"));
            Assert.AreEqual("duzhu_3_bare", MapTokens.BareSpriteName("duzhu_3"));
            Assert.AreEqual("duzhu_rider_player", MapTokens.RiderSpriteName("duzhu_3", "player"));
            Assert.AreEqual("pincer_3_bare", MapTokens.BareSpriteName("pincer_3"));
            Assert.AreEqual("pincer_beast_rider_player", MapTokens.RiderSpriteName("pincer_3", "player"));
        }

        [Test]
        public void NpcTokenCyclesPackColour()
        {
            string mount;
            string rider;
            MapTokens.RivalLook(0, out mount, out rider);
            Assert.AreEqual("duzhu_4", mount);
            Assert.AreEqual("D", rider);
            Assert.AreEqual("duzhu_4_bare", MapTokens.BareSpriteName(mount));
            Assert.AreEqual("duzhu_rider_D", MapTokens.RiderSpriteName(mount, rider));
            MapTokens.RivalLook(1, out mount, out rider);
            Assert.AreEqual("thrask_5", mount);
            Assert.AreEqual("A", rider);
            MapTokens.RivalLook(2, out mount, out rider);
            Assert.AreEqual("pincer_3", mount);
            Assert.AreEqual("B", rider);
            Assert.AreEqual("pincer_beast_rider_B", MapTokens.RiderSpriteName(mount, rider));
        }

        [Test]
        public void TokensReadAboutNinetySixPixels()
        {
            Assert.AreEqual(96f, MapTokens.DefaultPixelSize);
            Assert.GreaterOrEqual(MapTokens.PixelSize, 24f);
            Assert.LessOrEqual(MapTokens.PixelSize, 192f);
        }
    }
}
