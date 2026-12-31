using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Caravans.Play
{
    // Tunable numbers live in data/config. The play assembly reads them from disk.
    public static class GameConfig
    {
        static bool loaded;
        static ConsumptionFile consumption;
        static DecayFile decay;
        static PriceFile prices;
        static WeatherFile weather;
        static TravelFile travel;
        static RivalFile rivals;
        static EncounterFile encounters;
        static Recipe[] workshops;
        static AbundanceTable abundance;
        static KitFile kit;
        static SoftResetFile softReset;
        static RescueFile rescue;
        static MapPieceFile mapPieces;
        static EndScreenFile endScreen;
        static AgentFile agents;
        static TavernEntriesFile tavernEntries;
        static DocumentFile documents;
        static PlaceBlurbsFile placeBlurbs;
        static LoreBookFile loreBook;
        static WeatherLookFile weatherLook;
        static ClimateFile climate;
        static MapTokenFile mapTokens;
        static ActionsFile actions;
        static MountCatalog mounts;
        static CharacterLinesFile characterLines;
        static GoodsTooltipsFile goodsTooltips;
        static MountLoreFile mountLore;
        static AmbientRoadLinesFile ambientRoadLines;
        static TownRumoursFile townRumours;
        static SfxFile sfx;
        static MarketShocksFile marketShocks;
        static MarketRegion[] marketRegions;

        public static ConsumptionFile Consumption
        {
            get { EnsureLoaded(); return consumption; }
        }

        public static DecayFile Decay
        {
            get { EnsureLoaded(); return decay; }
        }

        public static PriceFile Prices
        {
            get { EnsureLoaded(); return prices; }
        }

        public static WeatherFile Weather
        {
            get { EnsureLoaded(); return weather; }
        }

        public static ClimateFile Climate
        {
            get { EnsureLoaded(); return climate; }
        }

        public static TravelFile Travel
        {
            get { EnsureLoaded(); return travel; }
        }

        public static RivalFile Rivals
        {
            get { EnsureLoaded(); return rivals; }
        }

        public static EncounterFile Encounters
        {
            get { EnsureLoaded(); return encounters; }
        }

        public static Recipe[] Workshops
        {
            get { EnsureLoaded(); return workshops; }
        }

        public static AbundanceTable Abundance
        {
            get { EnsureLoaded(); return abundance; }
        }

        public static KitFile Kit
        {
            get { EnsureLoaded(); return kit; }
        }

        public static SoftResetFile SoftReset
        {
            get { EnsureLoaded(); return softReset; }
        }

        public static RescueFile Rescue
        {
            get { EnsureLoaded(); return rescue; }
        }

        public static MapPieceFile MapPieces
        {
            get { EnsureLoaded(); return mapPieces; }
        }

        public static EndScreenFile EndScreen
        {
            get { EnsureLoaded(); return endScreen; }
        }

        public static AgentFile Agents
        {
            get { EnsureLoaded(); return agents; }
        }

        public static ActionsFile Actions
        {
            get { EnsureLoaded(); return actions; }
        }

        public static MountCatalog Mounts
        {
            get { EnsureLoaded(); return mounts; }
        }

        public static TavernEntriesFile TavernEntries
        {
            get { EnsureLoaded(); return tavernEntries; }
        }

        public static string TavernEntry(PlaceId dock, string watch)
        {
            EnsureLoaded();
            if (tavernEntries == null || tavernEntries.places == null)
                return string.Empty;
            string place = dock.ToString();
            TavernEntriesFile.Place row = null;
            for (int i = 0; i < tavernEntries.places.Length; i++)
            {
                TavernEntriesFile.Place candidate = tavernEntries.places[i];
                if (candidate != null && candidate.place == place)
                {
                    row = candidate;
                    break;
                }
            }

            if (row == null)
                return string.Empty;
            string[] lines = row.night;
            if (watch == "dawn")
                lines = row.dawn;
            else if (watch == "midday")
                lines = row.midday;
            else if (watch == "dusk")
                lines = row.dusk;
            if (lines == null || lines.Length == 0)
                return string.Empty;
            if (lines.Length == 1)
                return lines[0] ?? string.Empty;
            return (lines[0] ?? string.Empty) + "\n\n" + (lines[1] ?? string.Empty);
        }

        public static DocumentFile.Entry Document(string id)
        {
            EnsureLoaded();
            if (documents == null || documents.documents == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < documents.documents.Length; i++)
            {
                DocumentFile.Entry row = documents.documents[i];
                if (row != null && row.id == id)
                    return row;
            }

            return null;
        }

        public static string PlaceLine(PlaceId dock)
        {
            EnsureLoaded();
            if (placeBlurbs == null || placeBlurbs.places == null)
                return string.Empty;
            string place = dock.ToString();
            for (int i = 0; i < placeBlurbs.places.Length; i++)
            {
                PlaceBlurbsFile.Place candidate = placeBlurbs.places[i];
                if (candidate != null && candidate.place == place)
                    return candidate.line ?? string.Empty;
            }

            return string.Empty;
        }

        public static LoreBookFile LoreBook
        {
            get { EnsureLoaded(); return loreBook; }
        }

        public static int LoreTier(int visits)
        {
            EnsureLoaded();
            if (loreBook == null || visits < 0)
                visits = 0;
            int tier = 0;
            if (loreBook != null && visits >= loreBook.tier1Visits)
                tier = 1;
            if (loreBook != null && visits >= loreBook.tier2Visits)
                tier = 2;
            if (loreBook != null && visits >= loreBook.tier3Visits)
                tier = 3;
            return tier;
        }

        public static LoreBookFile.Good LoreGood(GoodId good)
        {
            EnsureLoaded();
            if (loreBook == null || loreBook.goods == null)
                return null;
            string name = good.ToString();
            for (int i = 0; i < loreBook.goods.Length; i++)
            {
                LoreBookFile.Good row = loreBook.goods[i];
                if (row != null && row.good == name)
                    return row;
            }

            return null;
        }

        public static LoreBookFile.Place LorePlace(PlaceId place)
        {
            EnsureLoaded();
            if (loreBook == null || loreBook.places == null)
                return null;
            string name = place.ToString();
            for (int i = 0; i < loreBook.places.Length; i++)
            {
                LoreBookFile.Place row = loreBook.places[i];
                if (row != null && row.place == name)
                    return row;
            }

            return null;
        }

        public static WeatherLookFile WeatherLook
        {
            get { EnsureLoaded(); return weatherLook; }
        }

        public static MapTokenFile MapTokens
        {
            get { EnsureLoaded(); return mapTokens; }
        }

        public static CharacterLinesFile CharacterLines
        {
            get { EnsureLoaded(); return characterLines; }
        }

        public static SfxFile Sfx
        {
            get { EnsureLoaded(); return sfx; }
        }

        public static MarketShocksFile MarketShocks
        {
            get { EnsureLoaded(); return marketShocks; }
        }

        public static T ReadFile<T>(string file, params string[] keys) where T : class
        {
            return Read<T>(file, keys);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            loaded = false;
            decay = null;
            mapPieces = null;
            endScreen = null;
            agents = null;
            tavernEntries = null;
            documents = null;
            placeBlurbs = null;
            loreBook = null;
            weatherLook = null;
            climate = null;
            mapTokens = null;
            actions = null;
            mounts = null;
            characterLines = null;
            goodsTooltips = null;
            mountLore = null;
            ambientRoadLines = null;
            townRumours = null;
            sfx = null;
            marketShocks = null;
            marketRegions = null;
            global::Caravans.Play.WeatherLook.Forget();
            EconomyCatalog.ForgetLoaded();
            EncounterCards.ForgetLoaded();
            TravelEvents.ForgetLoaded();
        }

        public static void EnsureLoaded()
        {
            if (loaded)
                return;
            consumption = Read<ConsumptionFile>("consumption.json",
                "rationEat",
                "waterLitresPerDay", "rationsKgPerDay",
                "canteenLitres", "rationBagKg",
                "waterLitresPerUnit", "rationsKgPerUnit");
            decay = Read<DecayFile>("decay.json",
                "schemaVersion", "cap", "rows",
                "Spoils", "Cracks", "Fouls", "Damp", "Hardy", "SweetBliss");
            prices = Read<PriceFile>("prices.json",
                "fullCoverDays", "ordinaryCoverDays", "emptyMultiplier", "fullMultiplier", "merchantSpread", "tavernPayRate", "productionScale",
                "cityDepth", "villageDepth", "postDepth", "producerDepth",
                "makeAppetite", "zeroAppetite", "lowAppetite", "cravingAppetite", "strongCravingAppetite",
                "distanceStep", "distanceCapHops",
                "waterBasePrice", "waterWeight", "waterSpace",
                "rationBasePrice", "rationWeight", "rationSpace",
                "tavernStock", "cityCap", "villagePostCap", "refillDays",
                "salePitchLow", "salePitchHigh", "salePitchLowCoin", "salePitchHighCoin");
            weather = Read<WeatherFile>("weather.json",
                "heatStretch", "windStretch", "sandstormStretch", "fogStretch",
                "heatWaterLight", "heatWaterHeavy",
                "visionDay", "visionNight", "visionSandstorm",
                "sandstormNearStartChance", "mildNearStartChance", "massMinSeparation",
                "sandstormNearHours", "mildNearHours");
            climate = Read<ClimateFile>("climate.json",
                "schemaVersion", "forecastAccuracy", "forecastLikelyHours",
                "lightChance", "heavyChance", "lightScale", "heavyScale", "clearFloor",
                "hotHeat", "windyWind", "windySandstorm", "coolFog", "coolHeat",
                "hotMonths", "windyMonths", "biomes", "biome",
                "clear", "heat", "wind", "sandstorm", "fog");
            travel = Read<TravelFile>("travel.json",
                "startingCoin", "wagonSpace", "wagonWeight",
                "dayHours", "morningHour", "nightHour", "realSeconds", "seaHourFloor",
                "townRestHours", "campHours",
                "steadySpeed", "steadyKit",
                "dayKit", "pushCost", "pushHours", "pushSpeed");
            rivals = Read<RivalFile>("rivals.json", "hopLimit", "minMarginPct", "dockRestHours", "habitualChance", "sweepChance", "masters", "name", "house", "home", "route", "mount", "rider");
            encounters = Read<EncounterFile>("encounters.json",
                "baseChance", "carefulOffset", "rushOffset", "floorChance",
                "fireHourMin", "fireHourMax");
            workshops = ReadWorkshops();
            abundance = ReadAbundance();
            kit = TryRead<KitFile>("kit_consumption.json",
                "schemaVersion", "merchant", "tiers", "defaultCaravan", "units", "autoPour", "warning", "departureCheck");
            softReset = Read<SoftResetFile>("soft_reset.json",
                "schemaVersion", "carriedCoinFraction", "paupersPurse", "pauperFloorCoin", "kitOnWakingDays", "returnTo");
            rescue = Read<RescueFile>("rescue_texts.json",
                "schemaVersion", "title", "lead", "regions", "rescueDays", "texts", "roads");
            mapPieces = Read<MapPieceFile>("map_pieces.json",
                "schemaVersion", "piecesRequired", "sellerPlace", "seller", "pieceText",
                "firstAchievement", "embarkAchievement", "pieces", "id", "price", "name", "text", "documentId",
                "gatePlace", "destinationLandmark", "gateSteadyHours", "finalSteadyHours",
                "arrivalId", "arrivalTitle", "arrivalScene", "arrivalLockedLine", "arrivalReadyLine", "embarkLabel", "embarkResult", "returnLabel", "returnResult",
                "finalCards", "title", "line", "fraction");
            endScreen = Read<EndScreenFile>("end_screen.json",
                "schemaVersion", "title", "lines", "footer", "statsHeading", "stats", "key", "label", "buttons", "action",
                "credits", "creditHeaders");
            agents = Read<AgentFile>("agents.json",
                "hagglerHire", "hagglerWage",
                "smugglerHire", "smugglerWage", "survivalistHire", "survivalistWage",
                "hagglerSpread", "rushCargoLossChance");
            actions = Read<ActionsFile>("actions.json",
                "maxPoints", "socialize", "haggle", "scout", "forage",
                "haggleSpread", "haggleTravellingSpread",
                "forageWaterLitres", "forageRationKg", "forageBetter", "foragePoorer");
            mounts = Read<MountCatalog>("mounts.json", "rows", "id", "name", "cargoSpace", "cargoWeight", "rationKg", "waterLitres", "price", "rarity", "speed", "dailyWater", "dailyRations");
            tavernEntries = Read<TavernEntriesFile>("tavern_entries.json",
                "schemaVersion", "places", "place", "dawn", "midday", "dusk", "night");
            documents = Read<DocumentFile>("documents.json",
                "schemaVersion", "documents", "id", "kind", "title", "author", "place", "date", "lines", "unlock");
            placeBlurbs = Read<PlaceBlurbsFile>("place_blurbs.json",
                "schemaVersion", "places", "place", "line", "approach");
            loreBook = Read<LoreBookFile>("lore_book.json",
                "status", "tier1Visits", "tier2Visits", "tier3Visits",
                "goods", "places", "good", "title", "text", "place", "tier1", "tier2", "tier3");
            CheckLore(loreBook);
            weatherLook = Read<WeatherLookFile>("weather_look.json",
                "schemaVersion", "fadeSeconds", "showMasses",
                "sandstormGrade", "sandstormGradeStrength", "sandstormHaze", "sandstormHazeAlpha",
                "heatGrade", "heatGradeStrength", "heatHaze", "heatHazeAlpha",
                "windGrade", "windGradeStrength", "windHaze", "windHazeAlpha",
                "fogGrade", "fogGradeStrength", "fogHaze", "fogHazeAlpha",
                "hazeCenterRatio",
                "massSandstorm", "massSandstormAlpha", "massHeat", "massHeatAlpha", "massWind", "massWindAlpha",
                "massFog", "massFogAlpha", "fogBankNearSpeed", "fogBankMidSpeed", "fogBankFarSpeed",
                "massCore", "noiseScale", "noiseStrength", "noiseSeed",
                "roadStormSky", "roadStormSkyAlpha", "roadStormHaze", "roadStormHazeAlpha",
                "roadStormGroundKeep", "roadStormGustFloor", "roadGrainColour", "roadWindGrainFade",
                "roadFogHazeAlpha", "roadFogBankAlpha", "roadFogFigureTint", "roadFogFarTint",
                "roadStormFigureTint", "roadStormFarTint", "fogPulseSeconds", "fogPulseMin", "fogPulseMax");
            global::Caravans.Play.WeatherLook.Validate(weatherLook);
            mapTokens = TryRead<MapTokenFile>("map_tokens.json", "schemaVersion", "pixelSize");
            characterLines = Read<CharacterLinesFile>("character_lines.json", "schemaVersion", "characters", "pools", "venues");
            goodsTooltips = Read<GoodsTooltipsFile>("goods_tooltips.json",
                "schemaVersion", "goods", "good", "title", "tooltip");
            CheckGoodsTooltips(goodsTooltips);
            mountLore = Read<MountLoreFile>("mount_lore.json",
                "schemaVersion", "types", "type", "text", "variants", "id", "name", "sold", "phrase");
            CheckMountLore(mountLore);
            ambientRoadLines = Read<AmbientRoadLinesFile>("ambient_road_lines.json",
                "schemaVersion", "lines", "id", "biome", "weather", "seasons", "text");
            CheckAmbientRoadLines(ambientRoadLines);
            townRumours = Read<TownRumoursFile>("town_rumours.json", "schemaVersion", "rumours", "place", "text");
            CheckTownRumours(townRumours);
            marketShocks = ReadMarketShocks();
            sfx = Read<SfxFile>("sfx.json",
                "bedGain", "crossfadeSeconds", "townFadeSeconds",
                "breathLow", "breathHigh", "gustLow", "gustHigh",
                "breathSecondsMin", "breathSecondsMax",
                "coinTrim", "bookOpenTrim", "bookCloseTrim",
                "clearGain", "heatGain", "windGain", "sandstormGain", "fogGain");
            EncounterCards.EnsureLoaded();
            TravelEvents.EnsureLoaded();
            loaded = true;
            EconomyCatalog.BindDecay();
        }

        public static string GoodsTooltip(GoodId good)
        {
            EnsureLoaded();
            if (goodsTooltips == null || goodsTooltips.goods == null)
                return string.Empty;
            string key = good.ToString();
            for (int i = 0; i < goodsTooltips.goods.Length; i++)
            {
                GoodsTooltipsFile.Good row = goodsTooltips.goods[i];
                if (row != null && row.good == key)
                    return row.tooltip ?? string.Empty;
            }

            return string.Empty;
        }

        public static bool MountSold(string id)
        {
            MountLoreFile.Variant row = FindMountVariant(id);
            return row == null || row.sold;
        }

        public static string MountTip(string id)
        {
            EnsureLoaded();
            MountCatalog.Row mount = MountCatalog.Find(id);
            MountLoreFile.Variant variant = FindMountVariant(id);
            string name = mount != null ? DisplayMountName(mount.name) : (variant != null ? DisplayMountName(variant.name) : "");
            string typeText = "";
            if (variant != null)
                typeText = MountTypeText(variant.type);
            string phrase = variant != null ? variant.phrase ?? "" : "";
            if (!string.IsNullOrEmpty(phrase) && phrase[phrase.Length - 1] != '.')
                phrase += ".";
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            if (string.IsNullOrEmpty(typeText) && string.IsNullOrEmpty(phrase))
                return name;
            if (string.IsNullOrEmpty(phrase))
                return name + "\n" + typeText;
            if (string.IsNullOrEmpty(typeText))
                return name + "\n" + phrase;
            return name + "\n" + typeText + "\n" + phrase;
        }

        public static bool IsAmbientLine(string line)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(line) || ambientRoadLines == null || ambientRoadLines.lines == null)
                return false;
            for (int i = 0; i < ambientRoadLines.lines.Length; i++)
            {
                if (ambientRoadLines.lines[i] != null && ambientRoadLines.lines[i].text == line)
                    return true;
            }

            return false;
        }

        public static string AmbientLine(string biome, string weather, string season, string last, int pick)
        {
            EnsureLoaded();
            if (ambientRoadLines == null || ambientRoadLines.lines == null)
                return string.Empty;
            int count = 0;
            for (int i = 0; i < ambientRoadLines.lines.Length; i++)
            {
                if (AmbientFits(ambientRoadLines.lines[i], biome, weather, season))
                    count++;
            }

            if (count == 0)
                return string.Empty;
            var texts = new string[count];
            int n = 0;
            for (int i = 0; i < ambientRoadLines.lines.Length; i++)
            {
                AmbientRoadLinesFile.Line row = ambientRoadLines.lines[i];
                if (!AmbientFits(row, biome, weather, season))
                    continue;
                texts[n++] = row.text ?? string.Empty;
            }

            int usable = count;
            int skip = -1;
            if (!string.IsNullOrEmpty(last) && count > 1)
            {
                for (int i = 0; i < count; i++)
                {
                    if (texts[i] == last)
                    {
                        skip = i;
                        usable--;
                        break;
                    }
                }
            }

            if (usable <= 0)
                return texts[0];
            if (pick < 0)
                pick = 0;
            int want = pick % usable;
            for (int i = 0; i < count; i++)
            {
                if (i == skip)
                    continue;
                if (want == 0)
                    return texts[i];
                want--;
            }

            return texts[0];
        }

        static bool AmbientFits(AmbientRoadLinesFile.Line row, string biome, string weather, string season)
        {
            if (row == null || string.IsNullOrEmpty(row.text))
                return false;
            if (!string.Equals(row.biome, biome, StringComparison.Ordinal))
                return false;
            if (!string.Equals(row.weather, weather, StringComparison.Ordinal))
                return false;
            if (row.seasons == null || row.seasons.Length == 0)
                return true;
            if (string.IsNullOrEmpty(season))
                return false;
            for (int i = 0; i < row.seasons.Length; i++)
            {
                if (string.Equals(row.seasons[i], season, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        static MountLoreFile.Variant FindMountVariant(string id)
        {
            EnsureLoaded();
            if (mountLore == null || mountLore.variants == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < mountLore.variants.Length; i++)
            {
                MountLoreFile.Variant row = mountLore.variants[i];
                if (row != null && row.id == id)
                    return row;
            }

            return null;
        }

        public static string TownRumour(PlaceId place)
        {
            EnsureLoaded();
            if (townRumours == null || townRumours.rumours == null)
                return string.Empty;
            string key = place.ToString();
            for (int i = 0; i < townRumours.rumours.Length; i++)
            {
                TownRumoursFile.Rumour row = townRumours.rumours[i];
                if (row != null && row.place == key)
                    return row.text ?? string.Empty;
            }

            return string.Empty;
        }

        static void CheckTownRumours(TownRumoursFile file)
        {
            if (file == null || file.rumours == null || file.rumours.Length != WorldIds.PlaceCount)
                throw new InvalidOperationException("town_rumours.json needs one rumour for every place.");
            var seen = new bool[WorldIds.PlaceCount];
            for (int i = 0; i < file.rumours.Length; i++)
            {
                TownRumoursFile.Rumour row = file.rumours[i];
                PlaceId place;
                if (row == null || string.IsNullOrEmpty(row.text) || !Enum.TryParse(row.place, false, out place))
                    throw new InvalidOperationException("town_rumours.json has an unknown place.");
                if (seen[(int)place])
                    throw new InvalidOperationException("town_rumours.json repeats " + row.place + ".");
                seen[(int)place] = true;
            }
        }

        public static string MountTypeLore(string type)
        {
            EnsureLoaded();
            return MountTypeText(type);
        }

        public static int MountLoreCount
        {
            get
            {
                EnsureLoaded();
                return mountLore != null && mountLore.types != null ? mountLore.types.Length : 0;
            }
        }

        public static string MountLoreType(int index)
        {
            EnsureLoaded();
            if (mountLore == null || mountLore.types == null || index < 0 || index >= mountLore.types.Length)
                return "";
            MountLoreFile.Type row = mountLore.types[index];
            return row != null ? row.type ?? "" : "";
        }

        static string MountTypeText(string type)
        {
            if (mountLore == null || mountLore.types == null || string.IsNullOrEmpty(type))
                return string.Empty;
            for (int i = 0; i < mountLore.types.Length; i++)
            {
                MountLoreFile.Type row = mountLore.types[i];
                if (row != null && row.type == type)
                    return row.text ?? string.Empty;
            }

            return string.Empty;
        }

        static string DisplayMountName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "";
            string[] parts = name.Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0)
                    continue;
                parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }

            return string.Join(" ", parts);
        }

        static void CheckGoodsTooltips(GoodsTooltipsFile file)
        {
            if (file == null || file.goods == null || file.goods.Length != WorldIds.GoodCount)
                throw new InvalidOperationException("goods_tooltips.json needs one row for every good.");
            var seen = new bool[WorldIds.GoodCount];
            for (int i = 0; i < file.goods.Length; i++)
            {
                GoodsTooltipsFile.Good row = file.goods[i];
                if (row == null || !Enum.TryParse(row.good, false, out GoodId good))
                    throw new InvalidOperationException("goods_tooltips.json has an unknown good.");
                if (string.IsNullOrEmpty(row.tooltip))
                    throw new InvalidOperationException("goods_tooltips.json has an empty tooltip.");
                if (seen[(int)good])
                    throw new InvalidOperationException("goods_tooltips.json repeats " + row.good + ".");
                seen[(int)good] = true;
            }
        }

        static void CheckMountLore(MountLoreFile file)
        {
            if (file == null || file.types == null || file.types.Length == 0)
                throw new InvalidOperationException("mount_lore.json needs the mount types.");
            if (file.variants == null || mounts == null || mounts.rows == null || file.variants.Length != mounts.rows.Length)
                throw new InvalidOperationException("mount_lore.json needs one row for every mount.");
            var seen = new bool[mounts.rows.Length];
            for (int i = 0; i < file.variants.Length; i++)
            {
                MountLoreFile.Variant row = file.variants[i];
                if (row == null || string.IsNullOrEmpty(row.id))
                    throw new InvalidOperationException("mount_lore.json has an empty mount id.");
                int index = -1;
                for (int m = 0; m < mounts.rows.Length; m++)
                {
                    if (mounts.rows[m] != null && mounts.rows[m].id == row.id)
                    {
                        index = m;
                        break;
                    }
                }

                if (index < 0)
                    throw new InvalidOperationException("mount_lore.json has an unknown mount.");
                if (seen[index])
                    throw new InvalidOperationException("mount_lore.json repeats " + row.id + ".");
                seen[index] = true;
                if (string.IsNullOrEmpty(row.phrase))
                    throw new InvalidOperationException("mount_lore.json has an empty phrase.");
                if (string.IsNullOrEmpty(MountTypeText(row.type)))
                    throw new InvalidOperationException("mount_lore.json has an unknown mount type.");
            }
        }

        static void CheckAmbientRoadLines(AmbientRoadLinesFile file)
        {
            if (file == null || file.lines == null || file.lines.Length == 0)
                throw new InvalidOperationException("ambient_road_lines.json has no lines.");
            string[] biomes = { "Dune Sea", "Salt Flats", "Badlands", "Dry Scrub", "Highlands", "Coast" };
            string[] weathers = { "Clear", "Heat", "Wind", "Sandstorm", "Fog" };
            for (int b = 0; b < biomes.Length; b++)
            {
                for (int w = 0; w < weathers.Length; w++)
                {
                    int count = 0;
                    for (int i = 0; i < file.lines.Length; i++)
                    {
                        AmbientRoadLinesFile.Line row = file.lines[i];
                        if (row != null && row.biome == biomes[b] && row.weather == weathers[w] && !string.IsNullOrEmpty(row.text))
                            count++;
                    }

                    if (count == 0)
                        throw new InvalidOperationException("ambient_road_lines.json needs a line for " + biomes[b] + " and " + weathers[w] + ".");
                }
            }
        }

        static void CheckLore(LoreBookFile file)
        {
            if (file == null || file.goods == null || file.goods.Length != WorldIds.GoodCount)
                throw new InvalidOperationException("lore_book.json needs one row for every good.");
            if (file.places == null || file.places.Length != WorldIds.PlaceCount)
                throw new InvalidOperationException("lore_book.json needs one row for every place.");
            if (file.tier1Visits < 1 || file.tier2Visits < file.tier1Visits || file.tier3Visits < file.tier2Visits)
                throw new InvalidOperationException("lore_book.json visit tiers must rise.");
            var seenGood = new bool[WorldIds.GoodCount];
            for (int i = 0; i < file.goods.Length; i++)
            {
                LoreBookFile.Good row = file.goods[i];
                if (row == null || !Enum.TryParse(row.good, false, out GoodId good))
                    throw new InvalidOperationException("lore_book.json has an unknown good.");
                if (seenGood[(int)good])
                    throw new InvalidOperationException("lore_book.json repeats " + row.good + ".");
                seenGood[(int)good] = true;
            }

            var seenPlace = new bool[WorldIds.PlaceCount];
            for (int i = 0; i < file.places.Length; i++)
            {
                LoreBookFile.Place row = file.places[i];
                if (row == null || !Enum.TryParse(row.place, false, out PlaceId place))
                    throw new InvalidOperationException("lore_book.json has an unknown place.");
                if (seenPlace[(int)place])
                    throw new InvalidOperationException("lore_book.json repeats " + row.place + ".");
                seenPlace[(int)place] = true;
            }
        }

        static Recipe[] ReadWorkshops()
        {
            WorkshopFile file = Read<WorkshopFile>("workshops.json", "recipes", "place", "output", "inputA", "countA", "inputB", "countB");
            if (file.recipes == null || file.recipes.Length == 0)
                throw new InvalidOperationException("workshops.json has no recipes.");
            var recipes = new Recipe[file.recipes.Length];
            for (int i = 0; i < file.recipes.Length; i++)
            {
                WorkshopRow row = file.recipes[i];
                if (row == null || row.countA <= 0)
                    throw new InvalidOperationException("workshops.json recipe " + i + " has no first input count.");
                float trickleA = row.trickleA;
                float trickleB = row.trickleB;
                if (trickleA < 0f || trickleA > 1f || trickleB < 0f || trickleB > 1f)
                    throw new InvalidOperationException("workshops.json recipe " + i + " trickle must be from 0 to 1.");
                recipes[i] = new Recipe(
                    Parse<PlaceId>(row.place, "place"),
                    Parse<GoodId>(row.output, "output"),
                    Parse<GoodId>(row.inputA, "inputA"),
                    row.countA,
                    Parse<GoodId>(row.inputB, "inputB"),
                    row.countB,
                    trickleA,
                    trickleB);
            }

            return recipes;
        }

        static MarketShocksFile ReadMarketShocks()
        {
            MarketShocksFile file = Read<MarketShocksFile>("market_shocks.json",
                "schemaVersion", "minActive", "maxActive", "checkIntervalDays", "cooldownDays", "rumourMaxHops",
                "shocks", "id", "type", "good", "targetKind", "target", "magnitude", "minDays", "maxDays", "weight",
                "marketLine", "rumourLine", "demandPriceMult", "supplyCollapseStockMult", "supplyGlutStockAddFrac");
            if (file.shocks == null || file.shocks.Length == 0)
                throw new InvalidOperationException("market_shocks.json has no shocks.");
            marketRegions = ParseMarketRegions();
            return file;
        }

        static MarketRegion[] ParseMarketRegions()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "config", "market_shocks.json"));
            string text = File.ReadAllText(path);
            int start = text.IndexOf("\"regions\"", StringComparison.Ordinal);
            int end = text.IndexOf("\"shocks\"", StringComparison.Ordinal);
            if (start < 0 || end <= start)
                throw new InvalidOperationException("market_shocks.json is missing regions.");
            string block = text.Substring(start, end - start);
            var regions = new List<MarketRegion>();
            int cursor = 0;
            while (cursor < block.Length)
            {
                int nameStart = block.IndexOf('"', cursor);
                if (nameStart < 0)
                    break;
                int nameEnd = block.IndexOf('"', nameStart + 1);
                if (nameEnd < 0)
                    break;
                string name = block.Substring(nameStart + 1, nameEnd - nameStart - 1);
                cursor = nameEnd + 1;
                if (name == "regions")
                    continue;
                int arrayStart = block.IndexOf('[', cursor);
                int arrayEnd = arrayStart >= 0 ? block.IndexOf(']', arrayStart) : -1;
                if (arrayStart < 0 || arrayEnd < 0)
                    break;
                string array = block.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
                var places = new List<string>();
                int p = 0;
                while (p < array.Length)
                {
                    int a = array.IndexOf('"', p);
                    if (a < 0)
                        break;
                    int b = array.IndexOf('"', a + 1);
                    if (b < 0)
                        break;
                    places.Add(array.Substring(a + 1, b - a - 1));
                    p = b + 1;
                }

                regions.Add(new MarketRegion { Name = name, Places = places.ToArray() });
                cursor = arrayEnd + 1;
            }

            if (regions.Count == 0)
                throw new InvalidOperationException("market_shocks.json has no regions.");
            return regions.ToArray();
        }

        public static bool RegionContains(string region, PlaceId place)
        {
            EnsureLoaded();
            if (marketRegions == null || string.IsNullOrEmpty(region))
                return false;
            string key = place.ToString();
            for (int i = 0; i < marketRegions.Length; i++)
            {
                if (!string.Equals(marketRegions[i].Name, region, StringComparison.Ordinal))
                    continue;
                string[] places = marketRegions[i].Places;
                if (places == null)
                    return false;
                for (int p = 0; p < places.Length; p++)
                {
                    if (places[p] == key)
                        return true;
                }
            }

            return false;
        }

        static AbundanceTable ReadAbundance()
        {
            AbundanceFile file = Read<AbundanceFile>("abundance.json",
                "gradeAStartDays", "gradeAMake",
                "gradeBStartDays", "gradeBMake",
                "gradeCStartDays", "gradeCMake",
                "gradeDStartDays", "gradeDMake",
                "seaStart", "seaMake", "seaCap",
                "rows", "place", "food", "water", "sea");
            if (file.rows == null || file.rows.Length != WorldIds.PlaceCount)
                throw new InvalidOperationException("abundance.json needs one row for every place.");
            if (file.seaStart <= 0 || file.seaMake <= 0f || file.seaCap <= 0)
                throw new InvalidOperationException("abundance.json sea supply must be above zero.");

            var table = new AbundanceTable
            {
                FoodDays = new float[WorldIds.PlaceCount],
                FoodMake = new float[WorldIds.PlaceCount],
                WaterDays = new float[WorldIds.PlaceCount],
                WaterMake = new float[WorldIds.PlaceCount],
                Sea = new bool[WorldIds.PlaceCount],
                SeaStart = file.seaStart,
                SeaMake = file.seaMake,
                SeaCap = file.seaCap
            };
            var seen = new bool[WorldIds.PlaceCount];
            for (int i = 0; i < file.rows.Length; i++)
            {
                AbundanceRow row = file.rows[i];
                if (row == null)
                    throw new InvalidOperationException("abundance.json row " + i + " is empty.");
                PlaceId place = Parse<PlaceId>(row.place, "place");
                if (seen[(int)place])
                    throw new InvalidOperationException("abundance.json repeats " + row.place + ".");
                seen[(int)place] = true;
                Grade(file, row.food, out float foodDays, out float foodMake);
                Grade(file, row.water, out float waterDays, out float waterMake);
                table.FoodDays[(int)place] = foodDays;
                table.FoodMake[(int)place] = foodMake;
                table.WaterDays[(int)place] = waterDays;
                table.WaterMake[(int)place] = waterMake;
                table.Sea[(int)place] = row.sea;
            }

            return table;
        }

        static void Grade(AbundanceFile file, string letter, out float days, out float make)
        {
            switch (letter)
            {
                case "A":
                    days = file.gradeAStartDays;
                    make = file.gradeAMake;
                    break;
                case "B":
                    days = file.gradeBStartDays;
                    make = file.gradeBMake;
                    break;
                case "C":
                    days = file.gradeCStartDays;
                    make = file.gradeCMake;
                    break;
                case "D":
                    days = file.gradeDStartDays;
                    make = file.gradeDMake;
                    break;
                default:
                    throw new InvalidOperationException("abundance.json has an unknown grade: " + letter);
            }

            if (days <= 0f || make <= 0f)
                throw new InvalidOperationException("abundance.json grade " + letter + " must be above zero.");
        }

        static TEnum Parse<TEnum>(string name, string field) where TEnum : struct
        {
            if (!string.IsNullOrEmpty(name) && Enum.TryParse(name, false, out TEnum value))
                return value;
            throw new InvalidOperationException("workshops.json has an unknown " + field + ": " + name);
        }

        static T TryRead<T>(string file, params string[] keys) where T : class
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "config", file));
            if (!File.Exists(path))
                return null;
            return Read<T>(file, keys);
        }

        static T Read<T>(string file, params string[] keys) where T : class
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "config", file));
            if (!File.Exists(path))
                throw new FileNotFoundException("Config was not found.", path);
            string text = File.ReadAllText(path);
            for (int i = 0; i < keys.Length; i++)
            {
                if (text.IndexOf("\"" + keys[i] + "\"", StringComparison.Ordinal) < 0)
                    throw new InvalidOperationException(file + " is missing " + keys[i]);
            }

            T value = JsonUtility.FromJson<T>(text);
            if (value == null)
                throw new InvalidOperationException("Config did not parse: " + file);
            return value;
        }
    }

    [Serializable]
    public class ConsumptionFile
    {
        public float rationEat;
        public float waterLitresPerDay;
        public float rationsKgPerDay;
        public float canteenLitres;
        public float rationBagKg;
        public float waterLitresPerUnit;
        public float rationsKgPerUnit;
    }

    [Serializable]
    public class DecayFile
    {
        public int schemaVersion;
        public float cap;
        public DecayRow[] rows;
    }

    [Serializable]
    public class DecayRow
    {
        public string group;
        public string key;
        public float value;
        public string name;
    }

    [Serializable]
    public class PriceFile
    {
        public int fullCoverDays;
        public int ordinaryCoverDays;
        public float emptyMultiplier;
        public float fullMultiplier;
        public float merchantSpread;
        public float tavernPayRate;
        public float productionScale;
        public float cityDepth;
        public float villageDepth;
        public float postDepth;
        public float producerDepth;
        public float makeAppetite;
        public float zeroAppetite;
        public float lowAppetite;
        public float cravingAppetite;
        public float strongCravingAppetite;
        public float distanceStep;
        public int distanceCapHops;
        public int waterBasePrice;
        public int waterWeight;
        public int waterSpace;
        public int rationBasePrice;
        public int rationWeight;
        public int rationSpace;
        public TavernStockFile tavernStock;
        public float salePitchLow;
        public float salePitchHigh;
        public int salePitchLowCoin;
        public int salePitchHighCoin;
    }

    [Serializable]
    public class TavernStockFile
    {
        public int cityCap;
        public int villagePostCap;
        public int refillDays;
    }

    [Serializable]
    public class ActionsFile
    {
        public int maxPoints;
        public int socialize;
        public int haggle;
        public int scout;
        public int forage;
        public float haggleSpread;
        public float haggleTravellingSpread;
        public float forageWaterLitres;
        public float forageRationKg;
        public float forageBetter;
        public float foragePoorer;
    }

    [Serializable]
    public class WeatherFile
    {
        public float heatStretch;
        public float windStretch;
        public float sandstormStretch;
        public float fogStretch;
        public float heatWaterLight;
        public float heatWaterHeavy;
        public float visionDay;
        public float visionNight;
        public float visionSandstorm;
        public float sandstormNearStartChance;
        public float mildNearStartChance;
        public float massMinSeparation;
        public float sandstormNearHours;
        public float mildNearHours;
    }

    [Serializable]
    public class TravelFile
    {
        public int startingCoin;
        public int wagonSpace;
        public int wagonWeight;
        public float dayHours;
        public int morningHour;
        public int nightHour;
        public float realSeconds;
        public float seaHourFloor;
        public float townRestHours;
        public float campHours;
        public float steadySpeed;
        public float steadyKit;
        public float dayKit;
        public int pushCost;
        public float pushHours;
        public float pushSpeed;
    }

    [Serializable]
    public class RivalMaster
    {
        public string name;
        public string house;
        public string home;
        public string[] route;
        public string mount;
        public string rider;
        public string[] lines;
    }

    [Serializable]
    public class RivalFile
    {
        public int hopLimit;
        public float minMarginPct;
        public float dockRestHours;
        public float habitualChance;
        public float sweepChance;
        public RivalMaster[] masters;
    }

    [Serializable]
    public class EncounterFile
    {
        public float baseChance;
        public float carefulOffset;
        public float rushOffset;
        public float floorChance;
        public int fireHourMin;
        public int fireHourMax;
    }

    [Serializable]
    public class WorkshopFile
    {
        public WorkshopRow[] recipes;
    }

    [Serializable]
    public class WorkshopRow
    {
        public string place;
        public string output;
        public string inputA;
        public int countA;
        public string inputB;
        public int countB;
        public float trickleA;
        public float trickleB;
    }

    [Serializable]
    public class AbundanceFile
    {
        public float gradeAStartDays;
        public float gradeAMake;
        public float gradeBStartDays;
        public float gradeBMake;
        public float gradeCStartDays;
        public float gradeCMake;
        public float gradeDStartDays;
        public float gradeDMake;
        public int seaStart;
        public float seaMake;
        public int seaCap;
        public AbundanceRow[] rows;
    }

    [Serializable]
    public class AbundanceRow
    {
        public string place;
        public string food;
        public string water;
        public bool sea;
    }

    public sealed class AbundanceTable
    {
        public float[] FoodDays;
        public float[] FoodMake;
        public float[] WaterDays;
        public float[] WaterMake;
        public bool[] Sea;
        public int SeaStart;
        public float SeaMake;
        public int SeaCap;
    }

    [Serializable]
    public class KitFile
    {
        public int schemaVersion;
        public KitPerson merchant;
        public KitPerson agent;
        public KitTier[] tiers;
        public KitCaravan defaultCaravan;
        public KitUnits units;
        public KitAutoPour autoPour;
        public KitWarning warning;
        public KitDeparture departureCheck;
    }

    [Serializable]
    public class KitPerson
    {
        public float waterPerDay;
        public float rationsPerDay;
        public float kitWater;
        public float kitRations;
        public int mountTier;
    }

    [Serializable]
    public class KitTier
    {
        public int tier;
        public string id;
        public float waterPerDay;
        public float rationsPerDay;
        public float kitWater;
        public float kitRations;
        public int cargoSpace;
        public int cargoWeight;
        public int price;
    }

    [Serializable]
    public class KitCaravan
    {
        public int merchantMountTier;
        public int[] packBeasts;
        public int agents;
    }

    [Serializable]
    public class KitUnits
    {
        public float waterLitresPerUnit;
        public float rationsKgPerUnit;
    }

    [Serializable]
    public class KitAutoPour
    {
        public bool enabled;
    }

    [Serializable]
    public class KitWarning
    {
        public float lowHours;
        public float criticalHours;
    }

    [Serializable]
    public class KitDeparture
    {
        public float amber;
    }

    [Serializable]
    public class SoftResetFile
    {
        public int schemaVersion;
        public float carriedCoinFraction;
        public bool paupersPurse;
        public int pauperFloorCoin;
        public float kitOnWakingDays;
        public string returnTo;
    }

    [Serializable]
    public class RescueFile
    {
        public int schemaVersion;
        public string title;
        public string lead;
        public RescueRegion[] regions;
    }

    [Serializable]
    public class RescueRegion
    {
        public string id;
        public int rescueDays;
        public string[] roads;
        public string[] texts;
    }
}
