namespace Caravans.Play
{
    // Balancing levers live in data/config. This type is the read path.
    // FullCoverDays is the shelf that sells at FullMultiplier. OrdinaryCoverDays sells at the base.
    // EmptyMultiplier is the ceiling. ProductionScale is nightly make against world eat.
    // A sea opening adds no clock time. NPC profit still divides by SeaHourFloor.
    public static class EconomyRates
    {
        public static int FullCoverDays
        {
            get { return GameConfig.Prices.fullCoverDays; }
        }

        public static int OrdinaryCoverDays
        {
            get { return GameConfig.Prices.ordinaryCoverDays; }
        }

        public static float EmptyMultiplier
        {
            get { return GameConfig.Prices.emptyMultiplier; }
        }

        public static float FullMultiplier
        {
            get { return GameConfig.Prices.fullMultiplier; }
        }

        public static float MerchantSpread
        {
            get { return GameConfig.Prices.merchantSpread; }
        }

        public static float TavernPayRate
        {
            get { return GameConfig.Prices.tavernPayRate; }
        }

        public static float ProductionScale
        {
            get { return GameConfig.Prices.productionScale; }
        }

        public static float CityDepth
        {
            get { return GameConfig.Prices.cityDepth > 0f ? GameConfig.Prices.cityDepth : 2.8f; }
        }

        public static float VillageDepth
        {
            get { return GameConfig.Prices.villageDepth > 0f ? GameConfig.Prices.villageDepth : 1.5f; }
        }

        public static float PostDepth
        {
            get { return GameConfig.Prices.postDepth > 0f ? GameConfig.Prices.postDepth : 0.9f; }
        }

        public static float ProducerDepth
        {
            get { return GameConfig.Prices.producerDepth > 0f ? GameConfig.Prices.producerDepth : 2.5f; }
        }

        public static float MakeAppetite
        {
            get { return GameConfig.Prices.makeAppetite > 0f ? GameConfig.Prices.makeAppetite : 0.85f; }
        }

        public static float ZeroAppetite
        {
            get { return GameConfig.Prices.zeroAppetite > 0f ? GameConfig.Prices.zeroAppetite : 0.65f; }
        }

        public static float LowAppetite
        {
            get { return GameConfig.Prices.lowAppetite > 0f ? GameConfig.Prices.lowAppetite : 0.8f; }
        }

        public static float CravingAppetite
        {
            get { return GameConfig.Prices.cravingAppetite > 0f ? GameConfig.Prices.cravingAppetite : 1.15f; }
        }

        public static float StrongCravingAppetite
        {
            get { return GameConfig.Prices.strongCravingAppetite > 0f ? GameConfig.Prices.strongCravingAppetite : 1.28f; }
        }

        public static float DistanceStep
        {
            get { return GameConfig.Prices.distanceStep > 0f ? GameConfig.Prices.distanceStep : 0.06f; }
        }

        public static int DistanceCapHops
        {
            get { return GameConfig.Prices.distanceCapHops > 0 ? GameConfig.Prices.distanceCapHops : 4; }
        }

        public static int MorningHour
        {
            get { return GameConfig.Travel.morningHour; }
        }

        public static int NightHour
        {
            get { return GameConfig.Travel.nightHour; }
        }

        public static float DayHours
        {
            get { return GameConfig.Travel.dayHours; }
        }

        public static int WagonSpace
        {
            get { return GameConfig.Travel.wagonSpace; }
        }

        public static int WagonWeight
        {
            get { return GameConfig.Travel.wagonWeight; }
        }

        public static int WaterBasePrice
        {
            get { return GameConfig.Prices.waterBasePrice; }
        }

        public static int WaterWeight
        {
            get { return GameConfig.Prices.waterWeight; }
        }

        public static int WaterSpace
        {
            get { return GameConfig.Prices.waterSpace; }
        }

        public static int RationBasePrice
        {
            get { return GameConfig.Prices.rationBasePrice; }
        }

        public static int RationWeight
        {
            get { return GameConfig.Prices.rationWeight; }
        }

        public static int RationSpace
        {
            get { return GameConfig.Prices.rationSpace; }
        }

        public static float RationEat
        {
            get { return GameConfig.Consumption.rationEat; }
        }

        public static float WaterLitresPerDay
        {
            get { return GameConfig.Consumption.waterLitresPerDay; }
        }

        public static float RationsKgPerDay
        {
            get { return GameConfig.Consumption.rationsKgPerDay; }
        }

        public static float CanteenLitres
        {
            get { return GameConfig.Consumption.canteenLitres; }
        }

        public static float RationBagKg
        {
            get { return GameConfig.Consumption.rationBagKg; }
        }

        public static float WaterLitresPerUnit
        {
            get { return GameConfig.Consumption.waterLitresPerUnit; }
        }

        public static float RationsKgPerUnit
        {
            get { return GameConfig.Consumption.rationsKgPerUnit; }
        }

        public static int NpcHopLimit
        {
            get { return GameConfig.Rivals.hopLimit; }
        }

        public static float NpcMinMargin
        {
            get { return GameConfig.Rivals.minMarginPct; }
        }

        public static float NpcDockRestHours
        {
            get { return GameConfig.Rivals.dockRestHours > 0f ? GameConfig.Rivals.dockRestHours : 48f; }
        }

        public static float NpcHabitualChance
        {
            get { return GameConfig.Rivals.habitualChance; }
        }

        public static float NpcSweepChance
        {
            get { return GameConfig.Rivals.sweepChance; }
        }

        public static float SeaHourFloor
        {
            get { return GameConfig.Travel.seaHourFloor; }
        }

        public static Recipe[] Recipes
        {
            get { return GameConfig.Workshops; }
        }

        public static int SeaStart
        {
            get { return GameConfig.Abundance.SeaStart; }
        }

        public static float SeaMake
        {
            get { return GameConfig.Abundance.SeaMake; }
        }

        public static int SeaCap
        {
            get { return GameConfig.Abundance.SeaCap; }
        }

        public static bool MakesSea(PlaceId place)
        {
            return GameConfig.Abundance.Sea[(int)place];
        }

        public static float GradeStartDays(PlaceId place, GoodId good)
        {
            AbundanceTable table = GameConfig.Abundance;
            if (good == GoodId.Rations)
                return table.FoodDays[(int)place];
            return table.WaterDays[(int)place];
        }

        public static float GradeMake(PlaceId place, GoodId good)
        {
            AbundanceTable table = GameConfig.Abundance;
            if (good == GoodId.Rations)
                return table.FoodMake[(int)place];
            return table.WaterMake[(int)place];
        }

        public static int HagglerHire
        {
            get { return GameConfig.Agents.hagglerHire; }
        }

        public static int HagglerWage
        {
            get { return GameConfig.Agents.hagglerWage; }
        }

        public static int SmugglerHire
        {
            get { return GameConfig.Agents.smugglerHire; }
        }

        public static int SmugglerWage
        {
            get { return GameConfig.Agents.smugglerWage; }
        }

        public static int SurvivalistHire
        {
            get { return GameConfig.Agents.survivalistHire; }
        }

        public static int SurvivalistWage
        {
            get { return GameConfig.Agents.survivalistWage; }
        }

        public static float HagglerSpread
        {
            get { return GameConfig.Agents.hagglerSpread; }
        }

        public static float RushCargoLossChance
        {
            get { return GameConfig.Agents.rushCargoLossChance; }
        }
    }

    public struct Recipe
    {
        public PlaceId Place;
        public GoodId Output;
        public GoodId InputA;
        public int CountA;
        public GoodId InputB;
        public int CountB;
        public float TrickleA;
        public float TrickleB;

        public Recipe(PlaceId place, GoodId output, GoodId inputA, int countA, GoodId inputB, int countB)
            : this(place, output, inputA, countA, inputB, countB, 0f, 0f)
        {
        }

        public Recipe(PlaceId place, GoodId output, GoodId inputA, int countA, GoodId inputB, int countB, float trickleA, float trickleB)
        {
            Place = place;
            Output = output;
            InputA = inputA;
            CountA = countA;
            InputB = inputB;
            CountB = countB;
            TrickleA = trickleA;
            TrickleB = trickleB;
        }

        public bool HasSecond
        {
            get { return CountB > 0; }
        }
    }
}
