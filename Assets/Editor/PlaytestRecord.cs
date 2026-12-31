using System.Collections.Generic;

// One finished playtest run, plus the day-by-day timeline rows it wrote.
public sealed class PlaytestRecord
{
    public string Style;
    public int Seed;
    public string End;
    public string DeathCause;
    public int Day;
    public int Coin;
    public int CargoValue;
    public string Location;
    public int Heirlooms;
    public int EndingDay;
    public bool RanOutFood;
    public bool RanOutWater;
    public string EmptySupplyNote;
    public int HaggleUses;
    public int HaggleSaved;
    public int Fines;
    public int Confiscations;
    public int FineCoin;
    public int MarketBuyCoin;
    public int MarketSellCoin;
    public int TavernSellCoin;
    public int FillCoin;
    public int HeirloomCoin;
    public int MountCoin;
    public int AgentCoin;
    public int WageCoin;
    public int EventCoin;
    public string Exception;
    public string Impossible;
    public readonly List<string> Timeline = new List<string>();
    public readonly HashSet<string> Events = new HashSet<string>();
    public readonly HashSet<string> Goods = new HashSet<string>();
    public readonly HashSet<string> Towns = new HashSet<string>();
    public readonly HashSet<string> Mounts = new HashSet<string>();
    public readonly HashSet<string> Agents = new HashSet<string>();
    public readonly HashSet<string> Achievements = new HashSet<string>();
    public PlaytestWatch Watch;
    public bool TradeLoop;
    public bool BuyLowMarket;
    public bool BuyLowTavern;
    public int TriggerWeather;
    public int TriggerBiome;
    public int TriggerTransition;
    public int TriggerRival;
    public int TriggerScripted;
    public int Guard0;
    public int Guard1;
    public int Guard2;
    public int DecayCoinLost;
    public int ShortDeparts;
}
