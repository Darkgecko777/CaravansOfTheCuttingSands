using System;

namespace Caravans.Play
{
    // One autosave. JsonUtility reads public fields only, so every row is a flat array.
    [Serializable]
    public class RunSave
    {
        public const int CurrentVersion = 1;

        public int saveVersion;
        public string savedAtUtc;
        public string buildVersion;

        public int coin;
        public float waterLitres;
        public float rationKg;
        public int day;
        public float hour;
        public float travelHours;

        public int dock;
        public int travelFrom;
        public int travelTo;
        public int chosenPace;
        public int stretchChecks;

        public PackRow[] packs;

        public int merchantMountTier;
        public string stableId;
        public string[] seenCharacters;
        public int[] packBeasts;

        public bool scoutHired;
        public bool hagglerHired;
        public bool guardHired;
        public bool smugglerHired;
        public bool survivalistHired;
        public bool hagglerParked;
        public int hagglerPark;
        public bool guardParked;
        public int guardPark;
        public int agentCap;
        public int tavernOfferMonth;
        public int[] tavernOffers;
        public long tavernOfferRngState;
        public string[] roadNotes;
        public string[] messengerReports;
        public string[] rumoursHeard;

        public int[] shelfStock;
        public float[] eatAcc;
        public float[] makeAcc;
        public float[] trickleAccA;
        public float[] trickleAccB;
        public int[] boughtHere;
        public bool[] loreGoods;
        public bool[] loreMounts;
        public int[] tavernVisits;
        public bool sarnHookShown;

        public PriceRow[] loggedBuy;
        public PriceRow[] loggedSale;
        public TownPriceRow[] townPrices;
        public TradeRow[] trades;

        public NpcRow[] npcs;
        public WeatherRow[] weather;

        public string[] runFlags;
        public bool friendOfBandits;

        public int rescueCount;
        public string lastRescueText;

        public HeldRow[] held;
        public int mapCoin;
        public int legsTravelled;
        public int encountersResolved;
        public int buyCoin;
        public int saleCoin;
        public int unitsSold;
        public bool bestSaleSeen;
        public int bestSaleCoin;
        public int bestSaleGood;
        public int bestSalePlace;
        public int banditUnits;
        public int banditCoin;
        public int embarkedDay;

        public string[] achievementIds;
        public int[] achievementFires;
        public int[] visitedPlaces;

        public int runSeed;
        public long encounterRngState;
        public long rescueRngState;
        public long npcRngState;
        public long npcWeatherRngState;
        public long shockRngState;
        public ShockRow[] activeShocks;
        public ShockCooldownRow[] shockCooldowns;
        public int mountStockMonth;
        public CityStock[] mountStock;
        public long mountRngState;
        public int tavernStockWeek;

        public bool actionPointsKnown;
        public int actionPoints;
        public bool rumourActive;
        public int rumourGood;
        public int rumourTown;
        public int rumourBuy;
        public int rumourSell;
        public int rumourExpiry;
        public RumourRow[] rumours;
        public bool hagglePending;
        public int haggleDock;
        public float pushHours;
        public bool foragedThisCamp;
        public bool townRestFilledActions;
        public bool legCampFilledActions;

        public bool onRoad;
        public float roadEdge;
        public float travelDistance;
        public float legTravelHours;
        public int legWeather;
        public bool legHeavy;
        public bool legWeatherSet;
        public int weatherSegment;
        public int legSegments;
        public int legKind0;
        public int legKind1;
        public int legKind2;
        public bool legHeavy0;
        public bool legHeavy1;
        public bool legHeavy2;
        public float trailerStormHour;
        public float legScale;
        public bool spent;
        public bool awaitingPace;
        public bool campPending;
        public int playbackPace;
        public bool holdTravel;
        public bool encounterArmed;
        public float encounterHour;
        public string encounterId;
        public bool encounterPending;
        public bool encounterResolved;
        public string encounterResult;
        public bool beatSchedule;
        public bool beatRolling;
        public int beatIndex;
        public string pendingBeatId;
        public string heldArmId;
        public string[] drawnThisLeg;
        public int[] crossedBounds;
        public int mapLeg;
        public float mapFromX;
        public float mapFromY;
        public float mapToX;
        public float mapToY;
        public float mapSteadyHours;
        public bool atRest;
        public bool scriptCard;
        public string scriptTitle;
        public string scriptBody;
        public int cardIndex;
        public float previewSteady;
        public float previewScale;
        public PriceTipRow[] priceTips;
        public CooldownRow[] eventCooldowns;
        public bool rumourPicks;
        public int rumourPickPlace;
        public int rumourPickGood;
        public int rumourPickGood2;
        public int cargoMostGood;
        public bool campCardThisLeg;
        public bool triggerLive;
        public bool midpointFired;
        public bool scriptedThisLeg;
        public bool scriptedFired;
        public bool skipLegEvents;
        public int lastWeather;
        public bool eventDestKnown;
        public int eventDest;
        public int pendingMapJump;
        public string[] queuedCards;
        public GateCheckRow[] pendingGates;

        [Serializable]
        public class GateCheckRow
        {
            public int good;
            public string result;
        }

        [Serializable]
        public class PriceTipRow
        {
            public int place;
            public int good;
            public float pct;
            public int expiryDay;
        }

        [Serializable]
        public class CooldownRow
        {
            public string id;
            public int leg;
        }

        [Serializable]
        public class CityStock
        {
            public int place;
            public string[] ids;
        }

        [Serializable]
        public class PackRow
        {
            public int good;
            public float integrity;
            public int decayedOnDay;
            public int basis;
        }

        [Serializable]
        public class PriceRow
        {
            public bool seen;
            public int coin;
            public int place;
        }

        [Serializable]
        public class TradeRow
        {
            public int good;
            public int place;
            public int coin;
            public int day;
            public bool buy;
            public int saved;
        }

        [Serializable]
        public class RumourRow
        {
            public int good;
            public int town;
            public int buy;
            public int sell;
            public int expiry;
        }

        [Serializable]
        public class TownPriceRow
        {
            public bool known;
            public int day;
            public int[] buy;
            public int[] sell;
            public int[] buyDay;
            public int[] sellDay;
        }

        [Serializable]
        public class NpcRow
        {
            public int house;
            public int dock;
            public bool traveling;
            public int from;
            public int to;
            public float distance;
            public float edgeLength;
            public int[] path;
            public int[] cargo;
            public bool weatherSet;
            public int weatherSeg;
            public int weatherSegs;
            public int weatherKind0;
            public int weatherKind1;
            public int weatherKind2;
            public bool weatherHeavy0;
            public bool weatherHeavy1;
            public bool weatherHeavy2;
            public float restHours;
            public int masterIndex;
        }

        [Serializable]
        public class ShockRow
        {
            public string id;
            public int endDay;
        }

        [Serializable]
        public class ShockCooldownRow
        {
            public string id;
            public int untilDay;
        }

        [Serializable]
        public class WeatherRow
        {
            public int kind;
            public float centerX;
            public float centerY;
            public float radius;
            public float velocityX;
            public float velocityY;
        }

        [Serializable]
        public class HeldRow
        {
            public bool owned;
            public int day;
            public int listPrice;
            public int paid;
        }
    }
}
