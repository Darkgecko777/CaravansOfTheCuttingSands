using NUnit.Framework;
using UnityEngine;

namespace Caravans.Play.Tests
{
    public class AgentTests
    {
        [Test]
        public void AgentRatesComeFromTheConfig()
        {
            Assert.AreEqual(500, EconomyRates.HagglerHire);
            Assert.AreEqual(12, EconomyRates.HagglerWage);
            Assert.AreEqual(500, EconomyRates.SmugglerHire);
            Assert.AreEqual(10, EconomyRates.SmugglerWage);
            Assert.AreEqual(500, EconomyRates.SurvivalistHire);
            Assert.AreEqual(8, EconomyRates.SurvivalistWage);
            Assert.AreEqual(0.05f, EconomyRates.HagglerSpread, 0.0001f);
            Assert.AreEqual(0.25f, EconomyRates.RushCargoLossChance, 0.0001f);
            Assert.AreEqual(0.08f, EconomyRates.MerchantSpread, 0.0001f);
        }

        [Test]
        public void EachRoleHiresOnceAtKharunAndDismissDoesNotRefund()
        {
            var blocked = new CaravanSession();
            Assert.AreEqual(2, blocked.AgentCap);
            int held = blocked.Coin;
            blocked.ShotOfferAgent("Survivalist");
            Assert.IsFalse(blocked.CanHireAgent("Haggler"));
            Assert.IsFalse(blocked.TryHireAgent("Scout"));
            Assert.IsFalse(blocked.TryHireAgent("Haggler"));
            Assert.IsFalse(blocked.TryHireAgent("Guard"));
            Assert.AreEqual(held, blocked.Coin);

            var session = new CaravanSession();
            Assert.AreEqual(2, session.AgentCap);
            FundHire(session);
            int start = session.Coin;
            Assert.IsFalse(session.TryHireAgent("Scout"));
            Assert.AreEqual(start, session.Coin);
            HireOnce(session, "Haggler", EconomyRates.HagglerHire);
            HireOnce(session, "Guard", EconomyRates.SmugglerHire);
            Assert.AreEqual(2, session.AgentCount);
            Assert.AreEqual(start - EconomyRates.HagglerHire - EconomyRates.SmugglerHire, session.Coin);
            int paid = session.Coin;
            Assert.IsFalse(session.TryDismissAgent("Scout"));
            Assert.IsTrue(session.TryDismissAgent("Haggler"));
            Assert.IsTrue(session.TryDismissAgent("Guard"));
            Assert.AreEqual(paid, session.Coin);
            Assert.AreEqual(0, session.AgentCount);

            Assert.AreEqual(2, session.AgentCap);
            FundHire(session);
            session.ShotOfferAgent("Haggler");
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            session.ShotOfferAgent("Guard");
            Assert.IsTrue(session.TryHireAgent("Guard"));
            Assert.AreEqual(2, session.AgentCount);

            var narrow = new CaravanSession();
            Assert.AreEqual(2, narrow.AgentCap);
            FundHire(narrow);
            narrow.ShotOfferAgent("Guard");
            Assert.IsTrue(narrow.TryHireAgent("Guard"));
            narrow.ShotOfferAgent("Haggler");
            Assert.IsTrue(narrow.TryHireAgent("Haggler"));
            Assert.AreEqual(2, narrow.AgentCount);
        }

        [Test]
        public void HireAndDismissFailAwayFromKharunAndWhileTraveling()
        {
            var away = new CaravanSession();
            away.ShotDockAt(PlaceId.Draven);
            away.ShotOfferAgent("Survivalist");
            int coin = away.Coin;
            Assert.IsFalse(away.TryHireAgent("Scout"));
            Assert.IsFalse(away.TryHireAgent("Haggler"));
            Assert.IsFalse(away.TryHireAgent("Guard"));
            Assert.IsFalse(away.TryDismissAgent("Haggler"));
            Assert.AreEqual(coin, away.Coin);

            var riding = new CaravanSession();
            FundHire(riding);
            riding.ShotOfferAgent("Haggler");
            Assert.IsTrue(riding.TryHireAgent("Haggler"));
            int left = riding.Coin;
            Assert.IsTrue(riding.DepartTo(PlaceId.Draven));
            Assert.IsTrue(riding.Traveling);
            Assert.IsFalse(riding.TryHireAgent("Guard"));
            Assert.IsFalse(riding.TryDismissAgent("Haggler"));
            Assert.AreEqual(left, riding.Coin);
            Assert.IsTrue(riding.HagglerHired);
            Assert.IsFalse(riding.GuardHired);
        }

        [Test]
        public void DawnPaysTheScoutAndAnUnpaidAgentLeaves()
        {
            var paid = new CaravanSession();
            paid.SetCoin(EconomyRates.HagglerHire + 20);
            paid.ShotOfferAgent("Haggler");
            Assert.IsTrue(paid.TryHireAgent("Haggler"));
            Assert.AreEqual(20, paid.Coin);
            paid.TickMorning();
            Assert.AreEqual(8, paid.Coin);
            Assert.IsTrue(paid.HagglerHired);
            Assert.AreEqual(string.Empty, paid.AgentNotice);

            var broke = new CaravanSession();
            broke.SetCoin(EconomyRates.HagglerHire);
            broke.ShotOfferAgent("Haggler");
            Assert.IsTrue(broke.TryHireAgent("Haggler"));
            broke.SetCoin(5);
            broke.TickMorning();
            Assert.IsFalse(broke.HagglerHired);
            Assert.AreEqual(5, broke.Coin);
            Assert.AreEqual("Your haggler left. You couldn't pay the day's wage.", broke.AgentNotice);
        }

        [Test]
        public void UnpaidAgentsLeaveInHireOrder()
        {
            var pair = new CaravanSession();
            FundHire(pair);
            pair.ShotOfferAgent("Haggler");
            Assert.IsTrue(pair.TryHireAgent("Haggler"));
            pair.ShotOfferAgent("Guard");
            Assert.IsTrue(pair.TryHireAgent("Guard"));
            pair.SetCoin(5);
            pair.TickMorning();
            Assert.IsFalse(pair.HagglerHired);
            Assert.IsFalse(pair.GuardHired);
            Assert.AreEqual(5, pair.Coin);
            Assert.AreEqual("Your haggler and smuggler left. You couldn't pay the day's wage.", pair.AgentNotice);

            var ordered = new CaravanSession();
            FundHire(ordered);
            ordered.ShotOfferAgent("Haggler");
            Assert.IsTrue(ordered.TryHireAgent("Haggler"));
            ordered.ShotOfferAgent("Guard");
            Assert.IsTrue(ordered.TryHireAgent("Guard"));
            ordered.SetCoin(12);
            ordered.TickMorning();
            Assert.IsTrue(ordered.HagglerHired);
            Assert.IsFalse(ordered.GuardHired);
            Assert.AreEqual(0, ordered.Coin);
            Assert.AreEqual("Your smuggler left. You couldn't pay the day's wage.", ordered.AgentNotice);

            var parked = new CaravanSession();
            FundHire(parked);
            parked.ShotOfferAgent("Guard");
            Assert.IsTrue(parked.TryHireAgent("Guard"));
            parked.SetCoin(5);
            parked.TickMorning();
            Assert.IsFalse(parked.GuardHired);
            Assert.AreEqual("Your smuggler left. You couldn't pay the day's wage.", parked.AgentNotice);
        }

        [Test]
        public void AHagglerCutsBothSidesOfTheSpread()
        {
            var plain = new CaravanSession();
            Assert.AreEqual(0.08f, plain.MerchantSpread(), 0.0001f);
            Assert.AreEqual(EconomyRates.MerchantSpread, plain.MerchantSpread(), 0.0001f);

            var session = new CaravanSession();
            FundHire(session);
            session.ShotOfferAgent("Haggler");
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            Assert.AreEqual(0.05f, session.MerchantSpread(), 0.0001f);
            int stock = session.StockOf(PlaceId.Kharun, GoodId.ShimmersteelJars);
            int buyMid = Shelf(GoodId.ShimmersteelJars, stock - 1);
            int ask = Mathf.RoundToInt(buyMid * 1.05f);
            if (ask < 1)
                ask = 1;
            Assert.AreEqual(ask, session.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars));
            session.GiveCargo(GoodId.ShimmersteelJars, 1f);
            int sellMid = Shelf(GoodId.ShimmersteelJars, stock + 1);
            int net = Mathf.Max(0, Mathf.RoundToInt(sellMid * 0.95f));
            Assert.AreEqual(net, session.SellValue(PlaceId.Kharun, GoodId.ShimmersteelJars));

            Assert.IsTrue(session.TryDismissAgent("Haggler"));
            Assert.AreEqual(0.08f, session.MerchantSpread(), 0.0001f);
            var fresh = new CaravanSession();
            Assert.AreEqual(fresh.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars), session.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars));
        }

        [Test]
        public void AGuardCleansTheFirstBadOutcomeAndANewLegRestoresIt()
        {
            var session = new CaravanSession();
            FundHire(session);
            session.ShotOfferAgent("Guard");
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ResumeRoad();
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            float water = session.WaterLitres;
            float food = session.RationKg;
            int coin = session.Coin;
            session.ForceRushCargoLossChance(0f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.IsTrue(session.HasRunFlag("prophet_ignored"));
            Assert.AreEqual(water, session.WaterLitres, 0.001f);
            Assert.AreEqual(food, session.RationKg, 0.001f);
            Assert.AreEqual(coin, session.Coin);
            Assert.AreEqual(0, session.RoadNoteCount);
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));

            session.ResolveOutcome(0, "b1");
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));

            session.ShotDockAt(PlaceId.Kharun);
            Assert.IsTrue(session.HasSkill("Guard"));
            session.ResumeRoad();
            session.ForceRushCargoLossChance(1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));
            Assert.AreEqual(0, session.RoadNoteCount);
        }

        [Test]
        public void WithoutAGuardTheBadOutcomeApplies()
        {
            var session = new CaravanSession();
            session.ResumeRoad();
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over.", session.EncounterResult);
            Assert.IsTrue(session.HasRunFlag("prophet_ignored"));
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
        }

        [Test]
        public void TheWestmarkGateRestoresTheGuardSave()
        {
            var session = new CaravanSession();
            FundHire(session);
            session.ShotOfferAgent("Guard");
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ResumeRoad();
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.ForceRushCargoLossChance(0f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            session.ShotOwnPieces(5, true);
            session.ShotDockAt(PlaceId.Westmark);
            session.ResumeRoad();
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));
            Assert.IsTrue(session.TryStartGateRoad());
            session.ResumeRoad();
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
        }

        [Test]
        public void HiredRolesSatisfyOnlyTheirOwnSkill()
        {
            var session = new CaravanSession();
            FundHire(session);
            Assert.IsFalse(session.HasSkill("Scout"));
            Assert.IsFalse(session.HasSkill("Guard"));
            Assert.IsFalse(session.HasSkill("Haggler"));
            Assert.IsFalse(session.HasSkill("Handler"));
            Assert.IsFalse(session.HasSkill("Gossip"));
            Assert.IsFalse(session.TryHireAgent("Scout"));
            session.ShotOfferAgent("Guard");
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ShotOfferAgent("Haggler");
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            Assert.IsFalse(session.HasSkill("Scout"));
            Assert.IsTrue(session.HasSkill("Guard"));
            Assert.IsTrue(session.HasSkill("Haggler"));
            Assert.IsFalse(session.HasSkill("Handler"));
            Assert.IsFalse(session.HasSkill("Gossip"));
            Assert.IsTrue(session.TryDismissAgent("Haggler"));
            Assert.IsFalse(session.HasSkill("Haggler"));
            Assert.IsTrue(session.HasSkill("Guard"));

            var hands = new CaravanSession();
            float before = hands.DailyWater;
            hands.SetCaravan(2, 2);
            Assert.AreNotEqual(before, hands.DailyWater);
            Assert.IsFalse(hands.HasSkill("Scout"));
            Assert.IsFalse(hands.HasSkill("Guard"));
            Assert.IsFalse(hands.HasSkill("Haggler"));
        }

        [Test]
        public void TwoHiresMatchThatKitAndDismissReturnsToNone()
        {
            var hired = new CaravanSession();
            FundHire(hired);
            hired.ShotOfferAgent("Haggler");
            Assert.IsTrue(hired.TryHireAgent("Haggler"));
            hired.ShotOfferAgent("Guard");
            Assert.IsTrue(hired.TryHireAgent("Guard"));
            var match = new CaravanSession();
            match.SetCaravan(hired.MerchantMountTier, 2);
            Assert.AreEqual(match.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(match.DailyRations, hired.DailyRations, 0.001f);
            Assert.AreEqual(match.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.AreEqual(match.KitRationCapacity, hired.KitRationCapacity, 0.001f);
            Assert.IsTrue(hired.TryDismissAgent("Haggler"));
            var parked = new CaravanSession();
            parked.SetCaravan(hired.MerchantMountTier, 1);
            Assert.AreEqual(parked.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(parked.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.IsTrue(hired.TryDismissAgent("Guard"));
            var fresh = new CaravanSession();
            Assert.AreEqual(fresh.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(fresh.DailyRations, hired.DailyRations, 0.001f);
            Assert.AreEqual(fresh.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.AreEqual(fresh.KitRationCapacity, hired.KitRationCapacity, 0.001f);
            Assert.AreEqual(0, hired.AgentCount);
        }

        [Test]
        public void ABadOutcomeLeavesThePacksWhole()
        {
            var steady = Ride(RoadPace.Steady, GoodId.MorRoot, GoodId.MorRoot);
            steady.ForceRushCargoLossChance(1f);
            steady.ForceRushCargoIndex(0);
            ResolveBad(steady);
            Assert.AreEqual(2, steady.CargoCount);
            Assert.AreEqual(2, steady.CargoOf(GoodId.MorRoot));
            Assert.IsFalse(steady.EncounterResult.Contains("rush cost"));
            Assert.AreEqual(0, steady.RoadNoteCount);
            Assert.AreEqual(new CaravanSession().WaterLitres, steady.WaterLitres, 0.001f);
            Assert.AreEqual(new CaravanSession().RationKg, steady.RationKg, 0.001f);
        }

        [Test]
        public void AnEmptyHoldAMissAndAGoodOutcomeLeaveThePacksAlone()
        {
            var empty = new CaravanSession();
            int coin = empty.Coin;
            float water = empty.WaterLitres;
            float food = empty.RationKg;
            empty.ResumeRoad();
            Assert.IsTrue(empty.DepartTo(PlaceId.Draven));
            empty.OpenEncounter("CZ-03");
            empty.ResolveOutcome(0, "b1");
            Assert.AreEqual(0, empty.CargoCount);
            Assert.AreEqual(coin, empty.Coin);
            Assert.AreEqual(water, empty.WaterLitres, 0.001f);
            Assert.AreEqual(food, empty.RationKg, 0.001f);
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over.", empty.EncounterResult);
            Assert.AreEqual(0, empty.RoadNoteCount);

            var missed = Ride(RoadPace.Steady, GoodId.MorRoot, GoodId.MorRoot);
            missed.ForceRushCargoLossChance(0f);
            missed.ForceRushCargoIndex(0);
            ResolveBad(missed);
            Assert.AreEqual(2, missed.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, missed.RoadNoteCount);
            Assert.IsFalse(missed.EncounterResult.Contains("rush cost"));

            var waterPack = Ride(RoadPace.Steady, GoodId.Water);
            float litres = waterPack.WaterLitres;
            waterPack.ForceRushCargoLossChance(1f);
            waterPack.ForceRushCargoIndex(0);
            ResolveBad(waterPack);
            Assert.AreEqual(1, waterPack.CargoOf(GoodId.Water));
            Assert.AreEqual(litres, waterPack.WaterLitres, 0.001f);
            Assert.IsFalse(waterPack.EncounterResult.Contains("rush cost"));

            var good = Ride(RoadPace.Steady, GoodId.MorRoot, GoodId.MorRoot);
            int before = good.Coin;
            good.OpenEncounter("CA-01");
            good.ResolveOutcome(0, "a1");
            Assert.AreEqual(2, good.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(before + 15, good.Coin);
            Assert.AreEqual(0, good.RoadNoteCount);
            Assert.IsFalse(good.EncounterResult.Contains("rush cost"));
        }

        [Test]
        public void ADesertDeathKeepsTheRolesAndANewGameClearsThem()
        {
            var session = new CaravanSession();
            FundHire(session);
            session.ShotOfferAgent("Haggler");
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            session.ShotOfferAgent("Guard");
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ResumeRoad();
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.ForceRushCargoLossChance(1f);
            session.ForceRushCargoIndex(0);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
            Assert.AreEqual(0, session.RoadNoteCount);
            string note = session.RoadNoteCount > 0 ? session.RoadNote(0) : "";
            session.SetKit(0f, 0f);
            session.SpendRoadHours(1f);
            Assert.IsFalse(session.DeathPending);
            session.ShotOpenDeath();
            Assert.IsTrue(session.DeathPending);
            session.ContinueDeath();
            Assert.IsTrue(session.HagglerHired);
            Assert.IsTrue(session.GuardHired);
            Assert.AreEqual(2, session.AgentCount);
            Assert.AreEqual(0, session.CargoCount);
            Assert.AreEqual(PlaceId.Kharun, session.Dock);
            Assert.AreEqual(0, session.RoadNoteCount);
            Assert.AreEqual(string.Empty, session.AgentNotice);
            var match = new CaravanSession();
            match.SetCaravan(session.MerchantMountTier, 2);
            Assert.AreEqual(match.DailyWater, session.DailyWater, 0.001f);

            var born = new CaravanSession();
            Assert.IsFalse(born.HagglerHired);
            Assert.IsFalse(born.GuardHired);
            Assert.AreEqual(0, born.AgentCount);
            Assert.AreEqual(0, born.RoadNoteCount);
            var none = new CaravanSession();
            none.SetCaravan(born.MerchantMountTier, 0);
            Assert.AreEqual(none.DailyWater, born.DailyWater, 0.001f);
            Assert.AreEqual(none.KitRationCapacity, born.KitRationCapacity, 0.001f);
        }

        static void FundHire(CaravanSession session)
        {
            int need = EconomyRates.HagglerHire + EconomyRates.SmugglerHire;
            if (session.Coin < need)
                session.SetCoin(need);
        }

        static void HireOnce(CaravanSession session, string role, int cost)
        {
            session.ShotOfferAgent(role);
            int before = session.Coin;
            Assert.IsTrue(session.TryHireAgent(role));
            Assert.AreEqual(before - cost, session.Coin);
            Assert.IsTrue(session.AgentHired(role));
            Assert.IsFalse(session.TryHireAgent(role));
            Assert.AreEqual(before - cost, session.Coin);
        }

        static int Shelf(GoodId good, int stock)
        {
            if (stock < 0)
                stock = 0;
            int quote = EconomyCatalog.ShelfPrice(EconomyCatalog.BasePrice(good), stock, EconomyCatalog.DepthUnit(PlaceId.Kharun, good));
            float appetite = EconomyCatalog.Appetite(PlaceId.Kharun, good);
            if (appetite != 1f)
                quote = Mathf.Max(1, Mathf.RoundToInt(quote * appetite));
            return quote;
        }

        static CaravanSession Ride(RoadPace pace, params GoodId[] goods)
        {
            var session = new CaravanSession();
            session.ResumeRoad();
            for (int i = 0; i < goods.Length; i++)
                session.GiveCargo(goods[i], 1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            return session;
        }

        static void ResolveBad(CaravanSession session)
        {
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(0, "b1");
        }
    }
}
