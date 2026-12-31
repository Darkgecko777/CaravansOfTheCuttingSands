using System;
using System.Reflection;
using Caravans.Play;
using UnityEngine;

// Plays one seeded run on CaravanSession and records how it ended.
public static class PlaytestRun
{
    const int StepCap = 20000;

    public static PlaytestRecord Play(PlaytestBot.Style style, int seed, int maxDays)
    {
        var record = new PlaytestRecord
        {
            Style = StyleName(style),
            Seed = seed,
            End = "day-limit",
            DeathCause = "",
            Exception = "",
            Impossible = "",
            EmptySupplyNote = "",
            Location = "Kharûn"
        };

        CaravanSession session = null;
        try
        {
            session = Open(seed);
            session.TravelConsequences = true;
            record.Watch = new PlaytestWatch();
            record.Watch.Begin(session);
            var bot = new PlaytestBot(style, seed);
            int lastDay = session.Day;
            int lastCoin = session.Coin;
            int idle = 0;
            int lastMark = Mark(session);
            NoteDay(session, record, true);

            for (int step = 0; step < StepCap; step++)
            {
                CheckImpossible(session, record);
                NoteSupply(session, record);
                if (record.Watch != null)
                    record.Watch.Observe(session);
                if (session.EndScreenUp)
                {
                    record.End = "ending";
                    record.EndingDay = session.Day;
                    break;
                }

                if (session.DeathPending)
                {
                    record.End = "death";
                    record.DeathCause = DeathCause(session);
                    if (IsBroke(session))
                    {
                        record.End = "broke";
                        record.DeathCause = "broke";
                    }

                    break;
                }

                if (session.Day >= maxDays)
                {
                    record.End = "day-limit";
                    break;
                }

                bool acted = bot.Act(session, record);
                if (session.Day != lastDay)
                {
                    NoteDay(session, record, false);
                    lastDay = session.Day;
                    idle = 0;
                }

                int mark = Mark(session);
                if (!acted || mark == lastMark)
                    idle++;
                else
                    idle = 0;
                lastMark = mark;
                if (idle > 48)
                {
                    if (IsBroke(session))
                    {
                        record.End = "broke";
                        record.DeathCause = "broke";
                    }
                    else
                    {
                        record.End = "stuck";
                        record.DeathCause = "no legal move";
                    }

                    break;
                }

                if (step == StepCap - 1)
                {
                    record.End = "stuck";
                    record.DeathCause = "step cap";
                }

                lastCoin = session.Coin;
            }

            if (record.End == "day-limit" && session.Day <= maxDays && !session.EndScreenUp && !session.DeathPending)
            {
                if (session.Day > maxDays)
                    record.End = "day-limit";
            }

            if (record.Watch != null)
                record.Watch.Finish(session);
            Finish(session, record);
        }
        catch (Exception ex)
        {
            record.End = "exception";
            record.Exception = ex.GetType().Name + ": " + ex.Message;
            if (session != null)
            {
                if (record.Watch != null)
                    record.Watch.Finish(session);
                Finish(session, record);
            }
        }

        return record;
    }

    static CaravanSession Open(int seed)
    {
        ConstructorInfo ctor = typeof(CaravanSession).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[] { typeof(int) },
            null);
        if (ctor == null)
            throw new InvalidOperationException("Seeded CaravanSession constructor is missing.");
        return (CaravanSession)ctor.Invoke(new object[] { seed });
    }

    static void Finish(CaravanSession session, PlaytestRecord record)
    {
        record.Day = session.Day;
        record.Coin = session.Coin;
        record.CargoValue = CargoValue(session);
        record.Location = Location(session);
        record.Heirlooms = session.OwnedMapPieces;
        NoteAchievements(session, record);
        if (!string.IsNullOrEmpty(session.StableId))
            record.Mounts.Add(session.StableId);
        if (record.Watch != null)
        {
            record.DecayCoinLost = record.Watch.DecayCoinLost;
            record.ShortDeparts = record.Watch.ShortDeparts;
        }
        if (session.HagglerHired)
            record.Agents.Add("Haggler");
        if (session.SmugglerHired)
            record.Agents.Add("Smuggler");
        if (session.SurvivalistHired)
            record.Agents.Add("Survivalist");
    }

    static void NoteDay(CaravanSession session, PlaytestRecord record, bool first)
    {
        if (!first && record.Timeline.Count > 0)
        {
            string last = record.Timeline[record.Timeline.Count - 1];
            if (last.StartsWith(record.Style + "," + record.Seed + "," + session.Day + ","))
                return;
        }

        record.Timeline.Add(
            record.Style + "," + record.Seed + "," + session.Day + "," + session.Coin + ","
            + CargoValue(session) + "," + Csv(Location(session)));
        record.Towns.Add(Location(session));
    }

    static void NoteSupply(CaravanSession session, PlaytestRecord record)
    {
        bool waterEmpty = session.WaterLitres <= 0.0001f && session.CargoOf(GoodId.Water) == 0;
        bool foodEmpty = session.RationKg <= 0.0001f && session.CargoOf(GoodId.Rations) == 0;
        if (!waterEmpty && !foodEmpty)
            return;
        if (waterEmpty)
            record.RanOutWater = true;
        if (foodEmpty)
            record.RanOutFood = true;
        string leg = session.Traveling
            ? CaravanSession.PlaceName(session.LegOrigin) + "-" + CaravanSession.PlaceName(session.LegDestination)
            : CaravanSession.PlaceName(session.Dock);
        string weather = session.Traveling ? session.LegWeather.ToString() : "dock";
        string bit = (waterEmpty ? "water" : "") + (waterEmpty && foodEmpty ? "+" : "") + (foodEmpty ? "food" : "")
            + " on " + leg + " / " + weather + " day " + session.Day;
        if (record.EmptySupplyNote.IndexOf(bit, StringComparison.Ordinal) < 0)
        {
            if (record.EmptySupplyNote.Length > 0)
                record.EmptySupplyNote += "; ";
            record.EmptySupplyNote += bit;
        }
    }

    static void CheckImpossible(CaravanSession session, PlaytestRecord record)
    {
        if (!string.IsNullOrEmpty(record.Impossible))
            return;
        if (session.Coin < 0)
            record.Impossible = "negative coin";
        else if (session.CargoSpace() > session.CargoSpaceCap)
            record.Impossible = "overpacked cargo";
        else if (session.CargoWeight() > session.CargoWeightCap)
            record.Impossible = "overweight cargo";
        else if (session.WaterLitres < -0.001f || session.RationKg < -0.001f)
            record.Impossible = "negative supplies";
        else if (UnpaidCargo(session))
            record.Impossible = "item held without being paid for";
    }

    static bool UnpaidCargo(CaravanSession session)
    {
        MethodInfo basis = typeof(CaravanSession).GetMethod("BasisAt", BindingFlags.Instance | BindingFlags.NonPublic);
        if (basis == null)
            return false;
        for (int i = 0; i < session.CargoCount; i++)
        {
            object value = basis.Invoke(session, new object[] { i });
            if (value is int && (int)value < 0)
                return true;
        }

        return false;
    }

    static bool IsBroke(CaravanSession session)
    {
        bool canFill = session.CanFillWater() || session.CanFillFood();
        bool cargoToSell = false;
        if (!session.Traveling)
        {
            for (int i = 0; i < session.CargoCount; i++)
            {
                if (session.CanSell(session.CargoGoodAt(i)) || session.CanTavernSell(session.CargoGoodAt(i)))
                {
                    cargoToSell = true;
                    break;
                }
            }
        }
        else
            cargoToSell = session.CargoCount > 0;
        int water = session.BuyCost(session.Dock, GoodId.Water);
        int food = session.BuyCost(session.Dock, GoodId.Rations);
        int need = water;
        if (food > 0 && (need <= 0 || food < need))
            need = food;
        if (need < 1)
            need = 1;
        return !canFill && !cargoToSell && session.Coin < need;
    }

    static string DeathCause(CaravanSession session)
    {
        bool water = session.WaterLitres <= 0.0001f && session.CargoOf(GoodId.Water) == 0;
        bool food = session.RationKg <= 0.0001f && session.CargoOf(GoodId.Rations) == 0;
        if (water && food)
            return "thirst and starvation";
        if (water)
            return "thirst";
        if (food)
            return "starvation";
        if (!string.IsNullOrEmpty(session.RescueTitle))
            return session.RescueTitle;
        return "death";
    }

    static int CargoValue(CaravanSession session)
    {
        int sum = 0;
        for (int i = 0; i < session.CargoCount; i++)
            sum += Math.Max(0, session.SellValueAt(i));
        return sum;
    }

    static string Location(CaravanSession session)
    {
        if (session.EndScreenUp)
            return "Embarked";
        if (session.RestPending)
            return "Sarn's Rest";
        if (session.Traveling)
            return "Road to " + CaravanSession.PlaceName(session.LegDestination);
        return CaravanSession.PlaceName(session.Dock);
    }

    static int Mark(CaravanSession session)
    {
        unchecked
        {
            int hash = session.Day * 397 + Mathf.RoundToInt(session.Hour * 10f);
            hash = hash * 397 + session.Coin;
            hash = hash * 397 + (int)session.Dock;
            hash = hash * 397 + session.CargoCount;
            hash = hash * 397 + Mathf.RoundToInt(session.TravelDistance * 100f);
            hash = hash * 397 + (session.EncounterPending ? 1 : 0);
            hash = hash * 397 + session.ActionPoints;
            hash = hash * 397 + Mathf.RoundToInt(session.RationKg * 10f);
            hash = hash * 397 + Mathf.RoundToInt(session.WaterLitres * 10f);
            return hash;
        }
    }

    static void NoteAchievements(CaravanSession session, PlaytestRecord record)
    {
        string[] ids =
        {
            RunAchievements.FirstHeirloom,
            RunAchievements.SarnsRest,
            RunAchievements.EveryRoad,
            RunAchievements.ScrubstoneHoard,
            RunAchievements.BuyLow
        };
        for (int i = 0; i < ids.Length; i++)
        {
            if (session.AchievementUnlocked(ids[i]))
                record.Achievements.Add(ids[i]);
        }
    }

    public static string StyleName(PlaytestBot.Style style)
    {
        switch (style)
        {
            case PlaytestBot.Style.Cautious: return "cautious";
            case PlaytestBot.Style.Reckless: return "reckless";
            case PlaytestBot.Style.Smuggler: return "smuggler";
            case PlaytestBot.Style.Sarn: return "sarn";
            case PlaytestBot.Style.Planner: return "planner";
            default: return "greedy";
        }
    }

    public static bool TryStyle(string name, out PlaytestBot.Style style)
    {
        style = PlaytestBot.Style.Greedy;
        if (string.IsNullOrEmpty(name))
            return false;
        switch (name.Trim().ToLowerInvariant())
        {
            case "greedy": style = PlaytestBot.Style.Greedy; return true;
            case "cautious": style = PlaytestBot.Style.Cautious; return true;
            case "reckless": style = PlaytestBot.Style.Reckless; return true;
            case "smuggler": style = PlaytestBot.Style.Smuggler; return true;
            case "sarn": style = PlaytestBot.Style.Sarn; return true;
            case "planner": style = PlaytestBot.Style.Planner; return true;
            default: return false;
        }
    }

    static string Csv(string text)
    {
        if (text == null)
            return "";
        if (text.IndexOf(',') < 0 && text.IndexOf('"') < 0)
            return text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
