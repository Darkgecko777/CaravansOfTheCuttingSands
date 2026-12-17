using NUnit.Framework;
using UnityEngine;

namespace Caravans.Play.Tests
{
    public class AgentTests
    {
        [Test]
        public void AgentRatesComeFromTheConfig()
        {
            Assert.AreEqual(40, EconomyRates.ScoutHire);
            Assert.AreEqual(6, EconomyRates.ScoutWage);
            Assert.AreEqual(80, EconomyRates.HagglerHire);
            Assert.AreEqual(12, EconomyRates.HagglerWage);
            Assert.AreEqual(60, EconomyRates.GuardHire);
            Assert.AreEqual(8, EconomyRates.GuardWage);
            Assert.AreEqual(0.10f, EconomyRates.HagglerSpread, 0.0001f);
            Assert.AreEqual(0.25f, EconomyRates.RushCargoLossChance, 0.0001f);
            Assert.AreEqual(0.15f, EconomyRates.MerchantSpread, 0.0001f);
        }

        [Test]
        public void EachRoleHiresOnceAtKharunAndDismissDoesNotRefund()
        {
            var blocked = new CaravanSession();
            Assert.AreEqual(0, blocked.GetKharunRank());
            Assert.AreEqual(0, blocked.AgentCap);
            int held = blocked.Coin;
            Assert.IsFalse(blocked.CanHireAgent("Haggler"));
            Assert.IsFalse(blocked.TryHireAgent("Scout"));
            Assert.IsFalse(blocked.TryHireAgent("Haggler"));
            Assert.IsFalse(blocked.TryHireAgent("Guard"));
            Assert.AreEqual(held, blocked.Coin);
            Assert.IsFalse(blocked.ScoutHired);

            var session = new CaravanSession();
            session.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.AreEqual(2, session.AgentCap);
            int start = session.Coin;
            Assert.IsFalse(session.TryHireAgent("Scout"));
            Assert.AreEqual(start, session.Coin);
            HireOnce(session, "Haggler", EconomyRates.HagglerHire);
            HireOnce(session, "Guard", EconomyRates.GuardHire);
            Assert.AreEqual(2, session.AgentCount);
            Assert.AreEqual(start - 80 - 60, session.Coin);
            int paid = session.Coin;
            Assert.IsFalse(session.TryDismissAgent("Scout"));
            Assert.IsTrue(session.TryDismissAgent("Haggler"));
            Assert.IsTrue(session.TryDismissAgent("Guard"));
            Assert.AreEqual(paid, session.Coin);
            Assert.AreEqual(0, session.AgentCount);
            Assert.IsFalse(session.ScoutHired);

            session.SetKharunPoints(0f);
            Assert.AreEqual(0, session.GetKharunRank());
            Assert.AreEqual(2, session.AgentCap);
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            Assert.IsTrue(session.TryHireAgent("Guard"));
            Assert.AreEqual(2, session.AgentCount);

            var narrow = new CaravanSession();
            narrow.SetKharunPoints(2 * EconomyRates.StandingPointsPerRank);
            Assert.AreEqual(1, narrow.AgentCap);
            Assert.IsTrue(narrow.TryHireAgent("Guard"));
            Assert.IsFalse(narrow.TryHireAgent("Haggler"));
            Assert.AreEqual(1, narrow.AgentCount);
        }

        [Test]
        public void HireAndDismissFailAwayFromKharunAndWhileTraveling()
        {
            var away = new CaravanSession();
            away.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            away.ShotDockAt(PlaceId.Draven);
            int coin = away.Coin;
            Assert.IsFalse(away.TryHireAgent("Scout"));
            Assert.IsFalse(away.TryHireAgent("Haggler"));
            Assert.IsFalse(away.TryHireAgent("Guard"));
            Assert.IsFalse(away.TryDismissAgent("Haggler"));
            Assert.AreEqual(coin, away.Coin);
            Assert.IsFalse(away.ScoutHired);

            var riding = new CaravanSession();
            riding.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(riding.TryHireAgent("Haggler"));
            int left = riding.Coin;
            Assert.IsTrue(riding.DepartTo(PlaceId.Draven));
            Assert.IsTrue(riding.Traveling);
            Assert.IsFalse(riding.TryHireAgent("Guard"));
            Assert.IsFalse(riding.TryDismissAgent("Haggler"));
            Assert.IsFalse(riding.TryParkAgent("Haggler"));
            Assert.AreEqual(left, riding.Coin);
            Assert.IsTrue(riding.HagglerHired);
            Assert.IsFalse(riding.ScoutHired);
            Assert.IsFalse(riding.GuardHired);
        }

        [Test]
        public void DawnPaysTheScoutAndAnUnpaidAgentLeaves()
        {
            var paid = new CaravanSession();
            paid.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            paid.SetCoin(100);
            Assert.IsTrue(paid.TryHireAgent("Haggler"));
            Assert.AreEqual(20, paid.Coin);
            paid.TickMorning();
            Assert.AreEqual(8, paid.Coin);
            Assert.IsTrue(paid.HagglerHired);
            Assert.AreEqual(string.Empty, paid.AgentNotice);

            var broke = new CaravanSession();
            broke.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            broke.SetCoin(80);
            Assert.IsTrue(broke.TryHireAgent("Haggler"));
            broke.SetCoin(5);
            broke.TickMorning();
            Assert.IsFalse(broke.HagglerHired);
            Assert.AreEqual(5, broke.Coin);
            Assert.AreEqual("Your haggler left. You couldn't pay the day's wage.", broke.AgentNotice);

            var inert = new CaravanSession();
            inert.KeepScout();
            inert.SetCoin(5);
            inert.TickMorning();
            Assert.IsTrue(inert.ScoutHired);
            Assert.AreEqual(5, inert.Coin);
            Assert.AreEqual(string.Empty, inert.AgentNotice);
            Assert.IsFalse(inert.HasSkill("Scout"));
            Assert.AreEqual(0, inert.AgentCount);
        }

        [Test]
        public void UnpaidAgentsLeaveInHireOrder()
        {
            var pair = new CaravanSession();
            pair.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(pair.TryHireAgent("Haggler"));
            Assert.IsTrue(pair.TryHireAgent("Guard"));
            pair.SetCoin(5);
            pair.TickMorning();
            Assert.IsFalse(pair.HagglerHired);
            Assert.IsFalse(pair.GuardHired);
            Assert.AreEqual(5, pair.Coin);
            Assert.AreEqual("Your haggler and guard left. You couldn't pay the day's wage.", pair.AgentNotice);

            var ordered = new CaravanSession();
            ordered.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(ordered.TryHireAgent("Haggler"));
            Assert.IsTrue(ordered.TryHireAgent("Guard"));
            ordered.KeepScout();
            ordered.SetCoin(12);
            ordered.TickMorning();
            Assert.IsTrue(ordered.HagglerHired);
            Assert.IsFalse(ordered.GuardHired);
            Assert.IsTrue(ordered.ScoutHired);
            Assert.AreEqual(0, ordered.Coin);
            Assert.AreEqual("Your guard left. You couldn't pay the day's wage.", ordered.AgentNotice);

            var parked = new CaravanSession();
            parked.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(parked.TryHireAgent("Guard"));
            Assert.IsTrue(parked.TryParkAgent("Guard"));
            parked.SetCoin(5);
            parked.TickMorning();
            Assert.IsFalse(parked.GuardHired);
            Assert.IsFalse(parked.AgentParked("Guard"));
            Assert.AreEqual("Your guard left. You couldn't pay the day's wage.", parked.AgentNotice);
        }

        [Test]
        public void AScoutReadsThePaceChance()
        {
            var session = new CaravanSession();
            Assert.AreEqual(string.Empty, session.ScoutLine(RoadPace.Rush, true));
            session.KeepScout();
            Assert.AreEqual(string.Empty, session.ScoutLine(RoadPace.Careful, true));
            Assert.AreEqual(string.Empty, session.ScoutLine(RoadPace.Steady, true));
            Assert.AreEqual(string.Empty, session.ScoutLine(RoadPace.Rush, false));
            Assert.IsFalse(session.HasSkill("Scout"));
            Assert.AreEqual(0, session.AgentCount);
        }

        [Test]
        public void AHagglerCutsBothSidesOfTheSpread()
        {
            var plain = new CaravanSession();
            Assert.AreEqual(0.15f, plain.MerchantSpread(), 0.0001f);
            Assert.AreEqual(EconomyRates.MerchantSpread, plain.MerchantSpread(), 0.0001f);

            var session = new CaravanSession();
            session.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            Assert.AreEqual(0.10f, session.MerchantSpread(), 0.0001f);
            int stock = session.StockOf(PlaceId.Kharun, GoodId.ShimmersteelJars);
            int buyMid = Shelf(GoodId.ShimmersteelJars, stock - 1);
            int ask = Mathf.RoundToInt(buyMid * 1.10f);
            if (ask < 1)
                ask = 1;
            Assert.AreEqual(ask, session.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars));
            session.GiveCargo(GoodId.ShimmersteelJars, 1f);
            int sellMid = Shelf(GoodId.ShimmersteelJars, stock + 1);
            int net = Mathf.Max(0, Mathf.RoundToInt(sellMid * 0.90f));
            Assert.AreEqual(net, session.SellValue(PlaceId.Kharun, GoodId.ShimmersteelJars));

            Assert.IsTrue(session.TryParkAgent("Haggler"));
            Assert.AreEqual(0.15f, session.MerchantSpread(), 0.0001f);
            Assert.AreEqual(0, session.AgentCount);
            Assert.IsFalse(session.HasSkill("Haggler"));
            var parked = new CaravanSession();
            Assert.AreEqual(parked.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars), session.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars));
            Assert.IsTrue(session.TryRecallAgent("Haggler"));
            Assert.AreEqual(0.10f, session.MerchantSpread(), 0.0001f);
            Assert.AreEqual(1, session.AgentCount);
            Assert.IsTrue(session.HasSkill("Haggler"));

            Assert.IsTrue(session.TryDismissAgent("Haggler"));
            Assert.AreEqual(0.15f, session.MerchantSpread(), 0.0001f);
            var fresh = new CaravanSession();
            Assert.AreEqual(fresh.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars), session.BuyCost(PlaceId.Kharun, GoodId.ShimmersteelJars));
        }

        [Test]
        public void AGuardCleansTheFirstBadOutcomeAndANewLegRestoresIt()
        {
            var session = new CaravanSession();
            session.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ChooseRoadPace(RoadPace.Rush);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            float water = session.WaterLitres;
            float food = session.RationKg;
            int coin = session.Coin;
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over until the wind carries it off.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.IsTrue(session.HasRunFlag("prophet_ignored"));
            Assert.AreEqual(water, session.WaterLitres, 0.001f);
            Assert.AreEqual(food, session.RationKg, 0.001f);
            Assert.AreEqual(coin, session.Coin);
            Assert.AreEqual(0, session.RoadNoteCount);
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));

            session.ResolveOutcome(1, "b1");
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));

            session.ShotDockAt(PlaceId.Kharun);
            Assert.IsTrue(session.TryParkAgent("Guard"));
            Assert.IsFalse(session.HasSkill("Guard"));
            session.ChooseRoadPace(RoadPace.Rush);
            session.ForceRushCargoLossChance(1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual(1, session.CargoOf(GoodId.MorRoot));
            Assert.IsTrue(session.EncounterResult.EndsWith(" The rush cost you one Mor Root."));
            Assert.AreEqual(1, session.RoadNoteCount);
        }

        [Test]
        public void WithoutAGuardTheBadOutcomeApplies()
        {
            var session = new CaravanSession();
            session.ChooseRoadPace(RoadPace.Steady);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over until the wind carries it off.", session.EncounterResult);
            Assert.IsTrue(session.HasRunFlag("prophet_ignored"));
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
        }

        [Test]
        public void TheWestmarkGateRestoresTheGuardSave()
        {
            var session = new CaravanSession();
            session.SetKharunPoints(EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(session.TryHireAgent("Guard"));
            session.ChooseRoadPace(RoadPace.Rush);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over until the wind carries it off.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            session.ShotOwnPieces(5, true);
            session.ShotDockAt(PlaceId.Westmark);
            session.ChooseRoadPace(RoadPace.Rush);
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.IsFalse(session.EncounterResult.Contains("rush cost"));
            Assert.IsTrue(session.TryStartGateRoad());
            session.ChooseRoadPace(RoadPace.Rush);
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over until the wind carries it off.", session.EncounterResult);
            Assert.AreEqual(2, session.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, session.RoadNoteCount);
        }

        [Test]
        public void HiredRolesSatisfyOnlyTheirOwnSkill()
        {
            var session = new CaravanSession();
            session.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.IsFalse(session.HasSkill("Scout"));
            Assert.IsFalse(session.HasSkill("Guard"));
            Assert.IsFalse(session.HasSkill("Haggler"));
            Assert.IsFalse(session.HasSkill("Handler"));
            Assert.IsFalse(session.HasSkill("Gossip"));
            Assert.IsFalse(session.TryHireAgent("Scout"));
            Assert.IsTrue(session.TryHireAgent("Guard"));
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            session.KeepScout();
            Assert.IsFalse(session.HasSkill("Scout"));
            Assert.IsTrue(session.HasSkill("Guard"));
            Assert.IsTrue(session.HasSkill("Haggler"));
            Assert.IsFalse(session.HasSkill("Handler"));
            Assert.IsFalse(session.HasSkill("Gossip"));
            Assert.IsTrue(session.TryParkAgent("Haggler"));
            Assert.IsFalse(session.HasSkill("Haggler"));
            Assert.IsTrue(session.HasSkill("Guard"));
            Assert.IsFalse(session.TryParkAgent("Guard"));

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
            hired.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(hired.TryHireAgent("Haggler"));
            Assert.IsTrue(hired.TryHireAgent("Guard"));
            var match = new CaravanSession();
            match.SetCaravan(hired.MerchantMountTier, 2);
            Assert.AreEqual(match.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(match.DailyRations, hired.DailyRations, 0.001f);
            Assert.AreEqual(match.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.AreEqual(match.KitRationCapacity, hired.KitRationCapacity, 0.001f);
            Assert.IsTrue(hired.TryParkAgent("Haggler"));
            var parked = new CaravanSession();
            parked.SetCaravan(hired.MerchantMountTier, 1);
            Assert.AreEqual(parked.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(parked.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.IsTrue(hired.TryDismissAgent("Haggler"));
            Assert.IsTrue(hired.TryDismissAgent("Guard"));
            var fresh = new CaravanSession();
            Assert.AreEqual(fresh.DailyWater, hired.DailyWater, 0.001f);
            Assert.AreEqual(fresh.DailyRations, hired.DailyRations, 0.001f);
            Assert.AreEqual(fresh.KitWaterCapacity, hired.KitWaterCapacity, 0.001f);
            Assert.AreEqual(fresh.KitRationCapacity, hired.KitRationCapacity, 0.001f);
            Assert.AreEqual(0, hired.AgentCount);
        }

        [Test]
        public void RushDropsOnePackUnitAndQuieterPacesDoNot()
        {
            var rush = Ride(RoadPace.Rush, GoodId.MorRoot, GoodId.MorRoot);
            rush.ForceRushCargoLossChance(1f);
            rush.ForceRushCargoIndex(0);
            ResolveBad(rush);
            Assert.AreEqual(1, rush.CargoCount);
            Assert.AreEqual(1, rush.CargoOf(GoodId.MorRoot));
            Assert.IsTrue(rush.EncounterResult.EndsWith(" The rush cost you one Mor Root."));
            Assert.AreEqual(1, rush.RoadNoteCount);
            Assert.AreEqual(
                WorldClock.Date(rush.Day) + ": The rush cost you one Mor Root on the road to Draven.",
                rush.RoadNote(0));
            Assert.AreEqual(new CaravanSession().WaterLitres, rush.WaterLitres, 0.001f);
            Assert.AreEqual(new CaravanSession().RationKg, rush.RationKg, 0.001f);

            var careful = Ride(RoadPace.Careful, GoodId.MorRoot, GoodId.MorRoot);
            ResolveBad(careful);
            Assert.AreEqual(2, careful.CargoOf(GoodId.MorRoot));
            Assert.IsFalse(careful.EncounterResult.Contains("rush cost"));
            Assert.AreEqual(0, careful.RoadNoteCount);

            var steady = Ride(RoadPace.Steady, GoodId.MorRoot, GoodId.MorRoot);
            ResolveBad(steady);
            Assert.AreEqual(2, steady.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, steady.RoadNoteCount);
        }

        [Test]
        public void RushLeavesAnEmptyHoldAndAMissAndAGoodOutcomeAlone()
        {
            var empty = new CaravanSession();
            int coin = empty.Coin;
            float water = empty.WaterLitres;
            float food = empty.RationKg;
            empty.ChooseRoadPace(RoadPace.Rush);
            Assert.IsTrue(empty.DepartTo(PlaceId.Draven));
            empty.OpenEncounter("CZ-03");
            empty.ResolveOutcome(1, "b1");
            Assert.AreEqual(0, empty.CargoCount);
            Assert.AreEqual(coin, empty.Coin);
            Assert.AreEqual(water, empty.WaterLitres, 0.001f);
            Assert.AreEqual(food, empty.RationKg, 0.001f);
            Assert.AreEqual("You can hear her voice a long way down the road, saying the same thing over and over until the wind carries it off.", empty.EncounterResult);
            Assert.AreEqual(0, empty.RoadNoteCount);

            var missed = Ride(RoadPace.Rush, GoodId.MorRoot, GoodId.MorRoot);
            missed.ForceRushCargoLossChance(0f);
            missed.ForceRushCargoIndex(0);
            ResolveBad(missed);
            Assert.AreEqual(2, missed.CargoOf(GoodId.MorRoot));
            Assert.AreEqual(0, missed.RoadNoteCount);
            Assert.IsFalse(missed.EncounterResult.Contains("rush cost"));

            var waterPack = Ride(RoadPace.Rush, GoodId.Water);
            float litres = waterPack.WaterLitres;
            waterPack.ForceRushCargoLossChance(1f);
            waterPack.ForceRushCargoIndex(0);
            ResolveBad(waterPack);
            Assert.AreEqual(0, waterPack.CargoOf(GoodId.Water));
            Assert.AreEqual(litres, waterPack.WaterLitres, 0.001f);
            Assert.IsTrue(waterPack.EncounterResult.EndsWith(" The rush cost you one Water."));

            var good = Ride(RoadPace.Rush, GoodId.MorRoot, GoodId.MorRoot);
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
            session.SetKharunPoints(3 * EconomyRates.StandingPointsPerRank);
            Assert.IsTrue(session.TryHireAgent("Haggler"));
            Assert.IsTrue(session.TryHireAgent("Guard"));
            Assert.IsTrue(session.TryParkAgent("Guard"));
            session.KeepScout();
            session.ChooseRoadPace(RoadPace.Rush);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.GiveCargo(GoodId.MorRoot, 1f);
            session.ForceRushCargoLossChance(1f);
            session.ForceRushCargoIndex(0);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
            Assert.AreEqual(1, session.RoadNoteCount);
            string note = session.RoadNote(0);
            session.SetKit(0f, 0f);
            session.SpendRoadHours(1f);
            Assert.IsFalse(session.DeathPending);
            session.ShotOpenDeath();
            Assert.IsTrue(session.DeathPending);
            session.ContinueDeath();
            Assert.IsTrue(session.ScoutHired);
            Assert.IsTrue(session.HagglerHired);
            Assert.IsTrue(session.GuardHired);
            Assert.IsTrue(session.AgentParked("Guard"));
            Assert.AreEqual(1, session.AgentCount);
            Assert.AreEqual(0, session.CargoCount);
            Assert.AreEqual(PlaceId.Kharun, session.Dock);
            Assert.AreEqual(1, session.RoadNoteCount);
            Assert.AreEqual(note, session.RoadNote(0));
            Assert.AreEqual(string.Empty, session.AgentNotice);
            var match = new CaravanSession();
            match.SetCaravan(session.MerchantMountTier, 1);
            Assert.AreEqual(match.DailyWater, session.DailyWater, 0.001f);

            var born = new CaravanSession();
            Assert.IsFalse(born.ScoutHired);
            Assert.IsFalse(born.HagglerHired);
            Assert.IsFalse(born.GuardHired);
            Assert.AreEqual(0, born.AgentCount);
            Assert.AreEqual(0, born.RoadNoteCount);
            var none = new CaravanSession();
            none.SetCaravan(born.MerchantMountTier, 0);
            Assert.AreEqual(none.DailyWater, born.DailyWater, 0.001f);
            Assert.AreEqual(none.KitRationCapacity, born.KitRationCapacity, 0.001f);
        }

        static void HireOnce(CaravanSession session, string role, int cost)
        {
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
            return EconomyCatalog.ShelfPrice(EconomyCatalog.BasePrice(good), stock, EconomyCatalog.DayUnit(PlaceId.Kharun, good));
        }

        static CaravanSession Ride(RoadPace pace, params GoodId[] goods)
        {
            var session = new CaravanSession();
            session.ChooseRoadPace(pace);
            for (int i = 0; i < goods.Length; i++)
                session.GiveCargo(goods[i], 1f);
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            return session;
        }

        static void ResolveBad(CaravanSession session)
        {
            session.OpenEncounter("CZ-03");
            session.ResolveOutcome(1, "b1");
        }
    }
}
