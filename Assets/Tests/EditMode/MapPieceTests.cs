using NUnit.Framework;

namespace Caravans.Play.Tests
{
    public class MapPieceTests
    {
        [Test]
        public void EachCitySellsItsOwnFragmentAtAFixedPrice()
        {
            var session = new CaravanSession();
            Assert.IsTrue(session.MapPieceOnSale(1));
            Assert.IsFalse(session.MapPieceOnSale(2));
            Assert.AreEqual(600, session.NextMapPiecePrice());
            Assert.AreEqual(string.Empty, session.MapPieceLock(1));
            Assert.AreEqual("Tamsa, Kharûn tavern keeper", session.MapPieceSeller());

            session.SetCoin(20000);
            int coin = session.Coin;
            int cargo = session.CargoCount;
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(600, coin - session.Coin);
            Assert.AreEqual(cargo, session.CargoCount);
            Assert.IsTrue(session.MapPieceOwned(1));
            Assert.IsFalse(session.TryBuyMapPiece(1));
            Assert.AreEqual(600, session.MapCoinPaid);

            session.ShotDockAt(PlaceId.Zamath);
            Assert.IsTrue(session.MapPieceOnSale(2));
            Assert.IsFalse(session.MapPieceOnSale(1));
            Assert.AreEqual(1900, session.MapPieceAsk(2));
            Assert.AreEqual("Lothe, Zamath tavern keeper", session.MapPieceSeller());

            var ghorath = new CaravanSession();
            ghorath.SetCoin(8000);
            ghorath.ShotDockAt(PlaceId.Ghorath);
            Assert.IsTrue(ghorath.MapPieceOnSale(5));
            Assert.IsFalse(ghorath.MapPieceOwned(1));
            Assert.AreEqual(8000, ghorath.MapPieceAsk(5));
            Assert.IsTrue(ghorath.TryBuyMapPiece(5));
            Assert.AreEqual(1, ghorath.OwnedMapPieces);

            var village = new CaravanSession();
            village.SetCoin(20000);
            village.ShotDockAt(PlaceId.Draven);
            Assert.AreEqual(0, village.MapPieceAtDock());
            Assert.IsFalse(village.MapPieceOnSale(1));
        }

        [Test]
        public void AFragmentSellsOnceAtItsListPrice()
        {
            var session = Ready();
            Assert.AreEqual(600, session.MapPieceAsk(1));
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(600, session.MapCoinPaid);
            Assert.IsFalse(session.MapPieceOnSale(1));
            Assert.IsFalse(session.TryBuyMapPiece(1));

            session.ShotDockAt(PlaceId.Thalor);
            Assert.AreEqual(3800, session.MapPieceAsk(3));
            Assert.AreEqual("Thalor tavern keeper", session.MapPieceSeller(3));
        }

        [Test]
        public void AShortPurseOrTheWrongDockCannotBuy()
        {
            var session = new CaravanSession();
            session.SetKharunPoints(100f);
            session.SetCoin(599);
            Assert.IsTrue(session.MapPieceOnSale(1));
            Assert.IsFalse(session.TryBuyMapPiece(1));
            Assert.AreEqual(599, session.Coin);
            Assert.IsFalse(session.MapPieceOwned(1));
            Assert.AreEqual(0, session.CargoCount);

            session.SetCoin(600);
            session.ShotDockAt(PlaceId.Draven);
            Assert.IsFalse(session.TryBuyMapPiece(1));
            Assert.AreEqual(600, session.Coin);
            Assert.IsFalse(session.MapPieceOwned(1));

            session.ShotDockAt(PlaceId.Kharun);
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(0, session.Coin);
            Assert.AreEqual(0, session.CargoCount);
            Assert.IsTrue(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
        }

        [Test]
        public void TheFirstPieceAchievementFiresOnce()
        {
            var session = Ready();
            Assert.IsFalse(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.AreEqual(0, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.IsTrue(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            session.ShotDockAt(PlaceId.Zamath);
            Assert.IsTrue(session.TryBuyMapPiece(2));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(session.AchievementUnlocked("ACH_SARNS_REST"));
        }

        [Test]
        public void AllFiveFragmentsOpenTheFinalRun()
        {
            var session = Ready();
            Assert.IsFalse(session.MapJourneyUnlocked);
            PlaceId[] cities =
            {
                PlaceId.Kharun, PlaceId.Zamath, PlaceId.Thalor, PlaceId.Veythar, PlaceId.Ghorath
            };
            for (int i = 0; i < cities.Length; i++)
            {
                session.ShotDockAt(cities[i]);
                Assert.IsTrue(session.TryBuyMapPiece(i + 1));
                if (i < cities.Length - 1)
                    Assert.IsFalse(session.MapJourneyUnlocked);
                session.AdvanceHours(24f);
            }

            Assert.IsTrue(session.MapJourneyUnlocked);
            Assert.AreEqual(20100, session.MapCoinPaid);
            Assert.IsFalse(session.TryStartGateRoad());

            session.ShotDockAt(PlaceId.Westmark);
            Assert.IsTrue(session.TryStartGateRoad());
            Assert.IsFalse(session.Traveling);
            Assert.IsTrue(session.RestPending);
            Assert.AreEqual("Sarn's Rest", session.RestTitle);
            Assert.AreEqual("Sarn's Rest", session.BoundLabel());
            Assert.IsTrue(session.RestScene.Contains("Plain lilies grow at the water's edge"));
            Assert.AreEqual("Embark", session.RestEmbarkLabel);
            Assert.AreEqual("Return later", session.RestReturnLabel);
            Assert.IsTrue(session.RestResult(0).Contains("ride out along the line"));
            Assert.IsTrue(session.RestResult(1).Contains("turn back for Westmark"));

            Assert.IsTrue(session.TryStartReturn());
            Assert.IsFalse(session.Traveling);
            Assert.AreEqual(PlaceId.Westmark, session.Dock);
            Assert.IsFalse(session.RestPending);
            Assert.IsTrue(session.MapJourneyUnlocked);

            Assert.IsTrue(session.TryStartGateRoad());
            Assert.IsTrue(session.RestPending);
            Assert.IsTrue(session.TryStartFinalRun());
            Assert.AreEqual("Road to Sarn's Rest", session.BoundLabel());
            session.CompleteMapLeg();
            Assert.IsTrue(session.EndScreenUp);
            Assert.IsTrue(session.AchievementUnlocked("ACH_SARNS_REST"));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_SARNS_REST"));
            Assert.IsFalse(session.EndLedger().Contains("Standing with House Kharûn"));
            Assert.AreEqual("0 of 15", session.EndStat("placesWon"));
            Assert.AreEqual("20100 coin", session.EndStat("mapCoin"));
            Assert.IsTrue(session.EndStat("mapDays").Contains("1 Vekmar, Year 112"));
            Assert.IsTrue(session.EndStat("mapDays").Contains(WorldClock.Date(session.MapPieceDay(5))));
            Assert.IsFalse(session.EndLedger().Contains("Leads followed"));
            Assert.AreEqual("Embarked", session.EndTitle);
            Assert.AreEqual("Return to the title", session.EndButtonLabel);
            Assert.IsTrue(session.EndLedger().Contains("The ledger"));
            Assert.IsTrue(session.EndLedger().Contains("Every road has a price."));
            Assert.AreEqual(0, session.CargoCount);
        }

        [Test]
        public void ADeathOnTheLandmarkKeepsThePieces()
        {
            var gate = Bought();
            int day = gate.MapPieceDay(1);
            gate.GiveCargo(GoodId.MorRoot, 1f);
            gate.ShotDockAt(PlaceId.Westmark);
            Assert.IsTrue(gate.TryStartGateRoad());
            gate.SetKit(0.05f, 0.05f);
            gate.SpendRoadHours(1f);
            Assert.IsFalse(gate.DeathPending);
            gate.ShotOpenDeath();
            Assert.IsTrue(gate.DeathPending);
            int coin = gate.Coin;
            gate.ContinueDeath();
            Assert.IsFalse(gate.DeathPending);
            Assert.AreEqual(PlaceId.Kharun, gate.Dock);
            Assert.AreEqual(0, gate.CargoCount);
            Assert.AreEqual(coin / 2, gate.Coin);
            Assert.AreEqual(5, gate.OwnedMapPieces);
            Assert.AreEqual(day, gate.MapPieceDay(1));
            Assert.IsTrue(gate.MapJourneyUnlocked);
            Assert.IsTrue(gate.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(gate.EndScreenUp);

            var finalRun = Bought();
            finalRun.ShotDockAt(PlaceId.Westmark);
            Assert.IsTrue(finalRun.TryStartGateRoad());
            finalRun.CompleteMapLeg();
            Assert.IsTrue(finalRun.TryStartFinalRun());
            finalRun.SetKit(0.05f, 0.05f);
            finalRun.SpendRoadHours(1f);
            Assert.IsFalse(finalRun.DeathPending);
            finalRun.ShotOpenDeath();
            Assert.IsTrue(finalRun.DeathPending);
            finalRun.ContinueDeath();
            Assert.AreEqual(PlaceId.Kharun, finalRun.Dock);
            Assert.AreEqual(5, finalRun.OwnedMapPieces);
            Assert.IsTrue(finalRun.MapJourneyUnlocked);
            Assert.IsFalse(finalRun.EndScreenUp);
            Assert.IsFalse(finalRun.AchievementUnlocked("ACH_SARNS_REST"));
        }

        [Test]
        public void ANewGameHasNoPiecesAndNoJourney()
        {
            var played = Bought();
            Assert.IsTrue(played.MapJourneyUnlocked);
            var fresh = new CaravanSession();
            Assert.AreEqual(0, fresh.OwnedMapPieces);
            Assert.AreEqual(0, fresh.MapCoinPaid);
            Assert.IsFalse(fresh.MapJourneyUnlocked);
            Assert.IsFalse(fresh.MapPieceOwned(1));
            Assert.IsFalse(fresh.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(fresh.AchievementUnlocked("ACH_SARNS_REST"));
            Assert.IsTrue(fresh.MapLogbookBlock().Contains("No Sarn Heirlooms yet."));
        }

        [Test]
        public void MapPieceCaptionsAndLeaves()
        {
            var session = new CaravanSession();
            Assert.AreEqual("Tamsa, Kharûn tavern keeper", session.MapPieceSeller());
            string caption = session.MapPieceCaption(1);
            Assert.IsTrue(caption.Contains("Draven caves"));
            Assert.AreNotEqual(session.MapPieceBody(), caption);
            Assert.IsFalse(session.CanReadMapLeaf(1));

            session.SetKharunPoints(1000f);
            session.SetCoin(20000);
            Assert.IsTrue(session.TryBuyMapPiece(1));
            string title;
            string byline;
            string body;
            Assert.IsTrue(session.TryMapLeaf(1, out title, out byline, out body));
            Assert.AreEqual("The caves of Draven", title);
            Assert.IsTrue(byline.Contains("Sarn"));
            Assert.IsTrue(byline.Contains("Draven"));
            Assert.IsTrue(byline.Contains("9 Morvek, Year 31"));
            Assert.IsTrue(body.EndsWith("The cold put it out."));
            Assert.IsFalse(session.CanReadMapLeaf(2));
        }

        [Test]
        public void ASavedContrabandRumourIsDropped()
        {
            var session = new CaravanSession();
            session.PlantShotRumour(PlaceId.Thalor, GoodId.DreamLotusNectar);
            session.PlantShotRumour(PlaceId.Zamath, GoodId.ShimmersteelJars);
            RunSave save = session.CaptureSave();
            save.rumours = new[]
            {
                new RunSave.RumourRow
                {
                    good = (int)GoodId.DreamLotusNectar,
                    town = (int)PlaceId.Thalor,
                    buy = 1,
                    sell = 1,
                    expiry = 9
                }
            };
            save.rumourActive = true;
            CaravanSession restored;
            Assert.IsTrue(CaravanSession.TryRestore(save, out restored));
            Assert.IsTrue(string.IsNullOrEmpty(restored.RumourPopupLine()));
        }

        [Test]
        public void LurkthornBedAddsLurkthornFlesh()
        {
            var session = new CaravanSession();
            session.OpenEncounter("TE-SC-01");
            session.ResolveOutcome(0, "a1");
            Assert.AreEqual(1, session.CargoOf(GoodId.LurkthornFlesh));
        }

        static CaravanSession Ready()
        {
            var session = new CaravanSession();
            session.SetKharunPoints(1000f);
            session.SetCoin(40000);
            return session;
        }

        static CaravanSession Bought()
        {
            var session = Ready();
            PlaceId[] cities =
            {
                PlaceId.Kharun, PlaceId.Zamath, PlaceId.Thalor, PlaceId.Veythar, PlaceId.Ghorath
            };
            for (int i = 0; i < cities.Length; i++)
            {
                session.ShotDockAt(cities[i]);
                Assert.IsTrue(session.TryBuyMapPiece(i + 1));
            }

            return session;
        }
    }
}
