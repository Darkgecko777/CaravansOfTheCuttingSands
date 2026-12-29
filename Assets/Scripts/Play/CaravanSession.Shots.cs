#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        internal const int EditorShotSeed = 4817;

        internal void ShotPinRun()
        {
            OpenShelves();
            BindStreams(EditorShotSeed);
            SpawnNpcs();
            SeedFixedWeather();
        }

        PlaceId[] shotNpcDock;
        PlaceId[] shotNpcFrom;
        PlaceId[] shotNpcTo;
        float[] shotNpcDistance;
        bool[] shotNpcTraveling;
        bool shotNpcsMoved;

        internal void ShotShowNpcTokens()
        {
            if (npcs.Count < 3)
                return;
            if (!shotNpcsMoved)
            {
                shotNpcDock = new PlaceId[3];
                shotNpcFrom = new PlaceId[3];
                shotNpcTo = new PlaceId[3];
                shotNpcDistance = new float[3];
                shotNpcTraveling = new bool[3];
                for (int i = 0; i < 3; i++)
                {
                    shotNpcDock[i] = npcs[i].Dock;
                    shotNpcFrom[i] = npcs[i].From;
                    shotNpcTo[i] = npcs[i].To;
                    shotNpcDistance[i] = npcs[i].Distance;
                    shotNpcTraveling[i] = npcs[i].Traveling;
                }

                shotNpcsMoved = true;
            }

            float length = RoadGraph.Length(PlaceId.Kharun, PlaceId.Draven);
            for (int i = 0; i < 3; i++)
            {
                NpcCaravan npc = npcs[i];
                npc.Traveling = true;
                npc.From = PlaceId.Kharun;
                npc.To = PlaceId.Draven;
                npc.Distance = length * (0.22f + 0.22f * i);
                npc.EdgeLength = length;
            }
        }

        internal void ShotClearNpcTokens()
        {
            if (!shotNpcsMoved || shotNpcDock == null || npcs.Count < 3)
                return;
            for (int i = 0; i < 3; i++)
            {
                NpcCaravan npc = npcs[i];
                npc.Dock = shotNpcDock[i];
                npc.From = shotNpcFrom[i];
                npc.To = shotNpcTo[i];
                npc.Distance = shotNpcDistance[i];
                npc.Traveling = shotNpcTraveling[i];
                npc.EdgeLength = npc.Traveling ? RoadGraph.Length(npc.From, npc.To) : 0f;
            }

            shotNpcsMoved = false;
        }

        public void ShotSeed()
        {
            bool live = loreNoticesLive;
            loreNoticesLive = false;
            int bought = 0;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                if (StockOf(Dock, good) > 0)
                    NoteShownBuy(good);
                if (bought < 4 && TryBuy(good))
                    bought++;
            }

            for (int i = 0; i < CargoCount; i++)
                NoteShownSale(i);
            ShotDressStore();
            loreNoticesLive = live;
            loreAdded.Clear();
        }

        bool storeDressed;

        internal bool ShotStoreDressed
        {
            get { return storeDressed; }
        }

        internal void ShotHoldStore()
        {
            if (!storeDressed)
                return;
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            if (WaterLitres < KitWaterCapacity)
                WaterLitres = KitWaterCapacity;
            if (RationKg < KitRationCapacity)
                RationKg = KitRationCapacity;
            Coin = TravelScale.StartingCoin + 400;
            actionPoints = 2;
            RestoreStorePacks();
            RememberTown(PlaceId.Zamath);
            RememberTown(PlaceId.Thalor);
            RememberTown(PlaceId.Veythar);
            RememberTown(PlaceId.Westmark);
            StampQuote(PlaceId.Zamath, Day - 1);
            StampQuote(PlaceId.Thalor, Day - 3);
            StampQuote(PlaceId.Veythar, Day - 6);
            ShotPlantStoreRumours();
            // Store capture, editor-only. The review screenshots leave this flag off.
            if (storeCapture)
                ShotApplyStoreCapture();
        }

        bool storeCapture;

        // Store capture, editor-only. Rank, lore, the map piece, and the fifth pack sit on top of ShotSeed.
        internal void ShotArmStoreCapture()
        {
            storeCapture = true;
            if (!storeDressed)
            {
                ShotPinRun();
                ShotSeed();
            }

            ShotApplyStoreCapture();
        }

        // Store capture, editor-only. Draven pays above the stored basis so the sell still is a profit.
        internal int ShotStoreSellReady()
        {
            ShotDockAt(PlaceId.Draven);
            int pick = -1;
            for (int i = 0; i < CargoCount; i++)
            {
                if (!Sells(PlaceId.Draven, stacks[i].Good))
                    continue;
                int worth = SellValueAt(i);
                if (worth <= 8)
                    continue;
                CargoUnit unit = stacks[i];
                unit.Basis = worth - 8;
                stacks[i] = unit;
                if (pick < 0)
                    pick = i;
            }

            RememberStorePacks();
            Touch();
            if (Dock != PlaceId.Draven || pick < 0 || SellValueAt(pick) <= stacks[pick].Basis)
                return -1;
            return pick;
        }

        void ShotApplyStoreCapture()
        {
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            if (WaterLitres < KitWaterCapacity)
                WaterLitres = KitWaterCapacity;
            if (RationKg < KitRationCapacity)
                RationKg = KitRationCapacity;
            if (Coin < TravelScale.StartingCoin + 400)
                Coin = TravelScale.StartingCoin + 400;
            if (actionPoints < 2)
                actionPoints = 2;
            SetKharunPoints(3f * EconomyRates.StandingPointsPerRank);
            ShotDressLore();
            ShotPlantLogNotes();
            ShotPlantStoreRumours();
            if (!MapPieceOwned(1))
                ShotOwnPieces(1, true);
            EnsureStorePacks();
        }

        void EnsureStorePacks()
        {
            int guard = 0;
            while (CargoCount < 5 && guard++ < WorldIds.GoodCount)
            {
                if (!AddStorePack())
                    break;
            }

            RememberStorePacks();
        }

        bool AddStorePack()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < WorldIds.GoodCount; i++)
                {
                    GoodId good = (GoodId)i;
                    if (good == GoodId.Rations || good == GoodId.Water || good == GoodId.SeaWater)
                        continue;
                    if (CargoOf(good) > 0)
                        continue;
                    if (pass == 0)
                    {
                        if (TryBuy(good))
                            return true;
                        continue;
                    }

                    GiveCargo(good, 1f);
                    return true;
                }
            }

            return false;
        }

        void ShotDressStore()
        {
            storeDressed = true;
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            WaterLitres = KitWaterCapacity;
            RationKg = KitRationCapacity;
            Coin = TravelScale.StartingCoin + 400;
            actionPoints = 2;
            RememberTown(PlaceId.Zamath);
            RememberTown(PlaceId.Thalor);
            RememberTown(PlaceId.Veythar);
            RememberTown(PlaceId.Westmark);
            StampQuote(PlaceId.Zamath, Day - 1);
            StampQuote(PlaceId.Thalor, Day - 3);
            StampQuote(PlaceId.Veythar, Day - 6);
            ShotPlantStoreRumours();
            RememberStorePacks();
        }

        struct ShotPack
        {
            public GoodId Good;
            public float Integrity;
            public int DecayedOnDay;
            public int Basis;
        }

        readonly List<ShotPack> storePacks = new List<ShotPack>();

        void RememberStorePacks()
        {
            storePacks.Clear();
            for (int i = 0; i < stacks.Count; i++)
            {
                CargoUnit unit = stacks[i];
                storePacks.Add(new ShotPack
                {
                    Good = unit.Good,
                    Integrity = unit.Integrity,
                    DecayedOnDay = unit.DecayedOnDay,
                    Basis = unit.Basis
                });
            }
        }

        void RestoreStorePacks()
        {
            if (storePacks.Count == 0)
                return;
            stacks.Clear();
            for (int i = 0; i < storePacks.Count; i++)
            {
                ShotPack pack = storePacks[i];
                stacks.Add(new CargoUnit
                {
                    Good = pack.Good,
                    Integrity = pack.Integrity,
                    DecayedOnDay = pack.DecayedOnDay,
                    Basis = pack.Basis
                });
            }

            Touch();
        }

        void StampQuote(PlaceId place, int day)
        {
            int index = (int)place;
            if (index < 0 || index >= townQuotes.Length || !townQuotes[index].Known)
                return;
            TownQuote quote = townQuotes[index];
            quote.Day = day;
            for (int good = 0; good < WorldIds.GoodCount; good++)
            {
                if (quote.Buy[good] >= 0)
                    quote.BuyDay[good] = day;
                if (quote.Sell[good] >= 0)
                    quote.SellDay[good] = day;
            }
        }

        public void ShotDockAt(PlaceId place)
        {
            ClearVisitBuys();
            ClearMapTravel();
            Dock = place;
            Traveling = false;
            HoldTravel = false;
            CampPending = false;
            AwaitingPace = false;
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            encounterArmed = false;
            Pace = 1;
            TravelDistance = 0f;
            Touch();
        }

        public bool ShotDepartPaused(PlaceId destination)
        {
            if (!DepartTo(destination))
                return false;
            Pace = 0;
            HoldTravel = false;
            Touch();
            return Traveling && TravelDistance <= 0.000001f;
        }

        public void ShotEncounter(string id)
        {
            OpenEncounter(id);
        }

        public void ShotCamp()
        {
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            encounterArmed = false;
            if (!Traveling)
                ShotDepartPaused(PlaceId.Draven);
            MakeCamp();
        }

        public void ShotResumePace()
        {
            if (!AwaitingPace)
                ShotCamp();
            ChooseRoadPace(RoadPace.Steady);
            SetPaused(true);
        }

        internal bool ShotPlaceWeather(WeatherKind kind, Vector2 center, float radius)
        {
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass mass = masses[i];
                if (mass.Kind != kind)
                    continue;
                mass.Center = center;
                mass.Radius = radius;
                Touch();
                return true;
            }

            return false;
        }

        internal void ShotResetWeather()
        {
            SeedFixedWeather();
            Touch();
        }

        internal void ShotEnsureClear()
        {
            Vector2 point = CaravanPoint;
            bool moved = false;
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass mass = masses[i];
                if (RoadPath.MapDistance(point, mass.Center) > mass.Radius)
                    continue;
                mass.Center = new Vector2(0.04f + 0.08f * i, 0.04f);
                moved = true;
            }

            if (moved)
                Touch();
        }

        internal void ShotDressLore()
        {
            bool live = loreNoticesLive;
            loreNoticesLive = false;
            UnlockLoreGood(GoodId.ShimmersteelJars);
            UnlockLoreGood(GoodId.FingerFungus);
            UnlockLoreGood(GoodId.Water);
            UnlockLoreGood(GoodId.LurkthornFlesh);
            UnlockLoreGood(GoodId.ScrubcastResin);
            UnlockLoreGood(GoodId.LivingLumber);
            UnlockLoreGood(GoodId.FireSalt);
            tavernVisits[(int)PlaceId.Kharun] = 3;
            tavernVisits[(int)PlaceId.Draven] = 1;
            loreNoticesLive = live;
            loreAdded.Clear();
            Touch();
        }

        internal void ShotClearMapState()
        {
            ClearMapProgress();
            SetKharunPoints(0f);
            SetCoin(TravelScale.StartingCoin);
            Traveling = false;
            HoldTravel = false;
            CampPending = false;
            AwaitingPace = false;
            Pace = 1;
            TravelDistance = 0f;
        }

        internal void ShotShowEnd()
        {
            ShowEnd();
        }

        public void ShotOpenCritical()
        {
            if (!Traveling)
                ShotDepartPaused(PlaceId.Draven);
            criticalPending = true;
            criticalShown = true;
            HoldTravel = true;
            Touch();
        }

        public void ShotOpenDeath()
        {
            if (!Traveling)
                ShotDepartPaused(PlaceId.Draven);
            rescueTitle = "Dry";
            rescueLead = "Your skins are empty, and out here there's no water to fill them.";
            rescueBody = HighlandsText();
            lastRescueText = rescueBody;
            pendingRescueDays = 2;
            deathPending = true;
            criticalPending = false;
            HoldTravel = true;
            Touch();
        }

        public void ShotClearSupply()
        {
            if (!deathPending && !criticalPending)
                return;
            deathPending = false;
            criticalPending = false;
            if (!CampPending && !AwaitingPace && !EncounterPending)
                HoldTravel = false;
        }

        public void ShotDropDrinkPacks()
        {
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                GoodId good = stacks[i].Good;
                if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                    stacks.RemoveAt(i);
            }
        }

        string HighlandsText()
        {
            RescueFile file = GameConfig.Rescue;
            if (file == null || file.regions == null)
                return "The road brought you back to Kharûn.";
            for (int i = 0; i < file.regions.Length; i++)
            {
                RescueRegion region = file.regions[i];
                if (region == null || region.id != "highlands" || region.texts == null || region.texts.Length == 0)
                    continue;
                return region.texts[0];
            }

            return "The road brought you back to Kharûn.";
        }

        internal void ShotPlantStoreRumours()
        {
            if (actionPoints < GameConfig.Actions.socialize)
                actionPoints = GameConfig.Actions.socialize;
            if (!TrySocialize())
                PlantShotRumour(PlaceId.Zamath, GoodId.ShimmersteelJars);
        }

        internal void ShotPlantLogNotes()
        {
            messengerReports.Clear();
            rumoursHeard.Clear();
            RecordMarket(PlaceId.Draven);
        }

        internal void ShotPlantPriceInfo()
        {
            TrailerSetClock(4, Hour);
            RecordMarket(PlaceId.Kharun);
            RecordMarket(PlaceId.Draven);
            StampQuote(PlaceId.Draven, Day - 3);
            RecordMarket(PlaceId.Zamath);
            StampQuote(PlaceId.Zamath, Day - 1);
            actionPoints = ActionMax();
            TryScoutMarket(PlaceId.Kaleth);
            TrySocialize();
        }

        internal void ShotEnsureScoutPoints()
        {
            int cost = GameConfig.Actions.scout;
            if (cost < 1)
                cost = 2;
            if (actionPoints < cost)
                actionPoints = cost;
        }

        internal void ShotClearAgents()
        {
            ClearAgentRoles();
            agents = 0;
        }
    }
}
#endif
