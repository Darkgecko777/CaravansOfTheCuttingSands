using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        const ulong TavernOfferSalt = 0x7A7E12A1UL;
        const int AgentSlots = 2;

        bool hagglerHired;
        bool smugglerHired;
        bool survivalistHired;
        readonly List<string> roadNotes = new List<string>();
        string agentNotice;
        bool rushChanceForced;
        float rushChanceValue;
        int rushCargoIndex = -1;
        int[] tavernOffers;
        int tavernOfferMonth = -1;
        RunRandom tavernOfferRandom;

        public bool HagglerHired
        {
            get { return hagglerHired; }
        }

        public bool SmugglerHired
        {
            get { return smugglerHired; }
        }

        public bool SurvivalistHired
        {
            get { return survivalistHired; }
        }

        public bool GuardHired
        {
            get { return smugglerHired; }
        }

        public int AgentCount
        {
            get { return agents; }
        }

        public string AgentNotice
        {
            get { return agentNotice ?? string.Empty; }
        }

        public int RoadNoteCount
        {
            get { return roadNotes.Count; }
        }

        public int AgentCap
        {
            get { return AgentSlots; }
        }

        public bool TryHireAgent(string role)
        {
            if (!TryRole(role, out int slot))
                return false;
            if (Traveling || Hired(slot))
                return false;
            if (CountingAgents() >= AgentSlots)
                return false;
            if (!TavernOffers(Dock, slot))
                return false;
            int cost = HireCost(slot);
            if (Coin < cost)
                return false;
            Coin -= cost;
            SetHired(slot, true);
            SyncHiredCount();
            Touch();
            MarkSaveDue();
            return true;
        }

        public bool CanHireAgent(string role)
        {
            if (!TryRole(role, out int slot))
                return false;
            if (Traveling || Hired(slot))
                return false;
            if (CountingAgents() >= AgentSlots)
                return false;
            return TavernOffers(Dock, slot);
        }

        public bool TryDismissAgent(string role)
        {
            if (!TryRole(role, out int slot))
                return false;
            if (Traveling || !Hired(slot))
                return false;
            SetHired(slot, false);
            SyncHiredCount();
            Touch();
            return true;
        }

        public int AgentHireCost(string role)
        {
            return TryRole(role, out int slot) ? HireCost(slot) : 0;
        }

        public int AgentWage(string role)
        {
            return TryRole(role, out int slot) ? Wage(slot) : 0;
        }

        public bool AgentHired(string role)
        {
            return TryRole(role, out int slot) && Hired(slot);
        }

        public string TavernOfferRole()
        {
            EnsureTavernOffers();
            int place = (int)Dock;
            if (tavernOffers == null || place < 0 || place >= tavernOffers.Length)
                return "";
            return RoleName(tavernOffers[place]);
        }

        public void ClearAgentNotice()
        {
            agentNotice = null;
        }

        public string RoadNote(int index)
        {
            if (index < 0 || index >= roadNotes.Count)
                return string.Empty;
            return roadNotes[index];
        }

        public string RoadNotesBlock()
        {
            if (roadNotes.Count == 0)
                return "No road notes yet.";
            var builder = new StringBuilder();
            builder.Append("Road notes");
            for (int i = 0; i < roadNotes.Count; i++)
            {
                builder.Append('\n');
                builder.Append(roadNotes[i]);
            }

            return builder.ToString();
        }

        internal void ForceRushCargoLossChance(float chance)
        {
            rushChanceForced = true;
            rushChanceValue = chance;
        }

        internal void ClearRushCargoLossChance()
        {
            rushChanceForced = false;
        }

        internal void ForceRushCargoIndex(int index)
        {
            rushCargoIndex = index;
        }

        internal void ShotOfferAgent(string role)
        {
            if (!TryRole(role, out int slot))
                return;
            EnsureTavernOffers();
            int place = (int)Dock;
            if (tavernOffers == null || place < 0 || place >= tavernOffers.Length)
                return;
            tavernOffers[place] = slot;
        }

        internal void BindTavernOfferStream(int seed)
        {
            tavernOfferRandom = RunRandom.ForStream(seed, TavernOfferSalt);
        }

        internal void EnsureTavernOffers()
        {
            int month = MonthIndex(Day);
            if (tavernOffers != null && tavernOffers.Length == WorldIds.PlaceCount && tavernOfferMonth == month)
                return;
            RollTavernOffers(month);
        }

        void RollTavernOffers(int month)
        {
            if (tavernOfferRandom == null)
                tavernOfferRandom = RunRandom.ForStream(runSeed == 0 ? 1 : runSeed, TavernOfferSalt);
            var next = new int[WorldIds.PlaceCount];
            for (int i = 0; i < next.Length; i++)
            {
                if (tavernOfferRandom.NextDouble() >= 0.5)
                {
                    next[i] = -1;
                    continue;
                }

                next[i] = tavernOfferRandom.Next(3);
            }

            tavernOffers = next;
            tavernOfferMonth = month;
        }

        void CaptureTavernOffers(RunSave save)
        {
            EnsureTavernOffers();
            save.tavernOfferMonth = tavernOfferMonth;
            save.tavernOfferRngState = tavernOfferRandom != null ? tavernOfferRandom.State : 0L;
            if (tavernOffers == null)
            {
                save.tavernOffers = new int[0];
                return;
            }

            save.tavernOffers = (int[])tavernOffers.Clone();
        }

        void ApplyTavernOffers(RunSave save)
        {
            bool kept = save.tavernOffers != null && save.tavernOffers.Length == WorldIds.PlaceCount;
            if (kept)
            {
                if (tavernOfferRandom != null)
                    tavernOfferRandom.State = save.tavernOfferRngState;
                tavernOfferMonth = save.tavernOfferMonth;
                tavernOffers = (int[])save.tavernOffers.Clone();
                return;
            }

            tavernOffers = null;
            tavernOfferMonth = -1;
            EnsureTavernOffers();
        }

        bool TavernOffers(PlaceId place, int slot)
        {
            EnsureTavernOffers();
            int index = (int)place;
            if (tavernOffers == null || index < 0 || index >= tavernOffers.Length)
                return false;
            return tavernOffers[index] == slot;
        }

        void PayWages()
        {
            var left = new List<string>();
            bool paid = false;
            if (hagglerHired)
            {
                if (PayWage(EconomyRates.HagglerWage))
                    paid = true;
                else
                {
                    SetHired(1, false);
                    left.Add("haggler");
                }
            }

            if (smugglerHired)
            {
                if (PayWage(EconomyRates.SmugglerWage))
                    paid = true;
                else
                {
                    SetHired(0, false);
                    left.Add("smuggler");
                }
            }

            if (survivalistHired)
            {
                if (PayWage(EconomyRates.SurvivalistWage))
                    paid = true;
                else
                {
                    SetHired(2, false);
                    left.Add("survivalist");
                }
            }

            if (left.Count == 0)
            {
                if (paid)
                    Touch();
                return;
            }

            SyncHiredCount();
            agentNotice = LeaveLine(left);
            if (Traveling)
                lastNotice = agentNotice;
            Touch();
        }

        bool PayWage(int wage)
        {
            if (Coin < wage)
                return false;
            Coin -= wage;
            return true;
        }

        static string LeaveLine(List<string> names)
        {
            string who;
            if (names.Count <= 1)
                who = names[0];
            else if (names.Count == 2)
                who = names[0] + " and " + names[1];
            else
            {
                var builder = new StringBuilder();
                for (int i = 0; i < names.Count; i++)
                {
                    if (i > 0)
                        builder.Append(i == names.Count - 1 ? ", and " : ", ");
                    builder.Append(names[i]);
                }

                who = builder.ToString();
            }

            return "Your " + who + " left. You couldn't pay the day's wage.";
        }

        void CommitOutcome(EncounterOutcome outcome)
        {
            ApplyOutcome(outcome);
            ApplyRushCargo(outcome);
        }

        void ApplyRushCargo(EncounterOutcome outcome)
        {
            if (outcome == null || !IsBad(outcome.tone) || ChosenPace != RoadPace.Rush)
                return;
            if (stacks.Count == 0)
                return;
            if (encounterRandom.NextDouble() >= RushChance())
                return;

            int index = rushCargoIndex;
            if (index < 0 || index >= stacks.Count)
                index = encounterRandom.Next(stacks.Count);
            GoodId good = stacks[index].Good;
            stacks.RemoveAt(index);
            rushCargoIndex = -1;
            string name = GoodName(good);
            string extra = " The rush cost you one " + name + ".";
            EncounterResult = string.IsNullOrEmpty(EncounterResult) ? extra.Substring(1) : EncounterResult + extra;
            roadNotes.Insert(0, WorldClock.Date(Day) + ": The rush cost you one " + name + " on the road to " + PlaceName(travelTo) + ".");
            Touch();
        }

        float RushChance()
        {
            return rushChanceForced ? rushChanceValue : EconomyRates.RushCargoLossChance;
        }

        static bool IsBad(string tone)
        {
            return string.Equals(tone, "bad", System.StringComparison.OrdinalIgnoreCase);
        }

        void SyncHiredCount()
        {
            int count = 0;
            if (hagglerHired)
                count++;
            if (smugglerHired)
                count++;
            if (survivalistHired)
                count++;
            agents = count;
            ReapplyStable();
        }

        void ClearAgentRoles()
        {
            hagglerHired = false;
            smugglerHired = false;
            survivalistHired = false;
            roadNotes.Clear();
            messengerReports.Clear();
            rumoursHeard.Clear();
            agentNotice = null;
            rushChanceForced = false;
            rushCargoIndex = -1;
        }

        int CountingAgents()
        {
            int count = 0;
            if (hagglerHired)
                count++;
            if (smugglerHired)
                count++;
            if (survivalistHired)
                count++;
            return count;
        }

        bool Hired(int slot)
        {
            if (slot == 0)
                return smugglerHired;
            if (slot == 1)
                return hagglerHired;
            if (slot == 2)
                return survivalistHired;
            return false;
        }

        void SetHired(int slot, bool hired)
        {
            if (slot == 0)
                smugglerHired = hired;
            else if (slot == 1)
                hagglerHired = hired;
            else if (slot == 2)
                survivalistHired = hired;
        }

        bool PricesLiveAt(PlaceId place)
        {
            return !Traveling && Dock == place;
        }

        static int HireCost(int slot)
        {
            if (slot == 0)
                return EconomyRates.SmugglerHire;
            if (slot == 1)
                return EconomyRates.HagglerHire;
            return EconomyRates.SurvivalistHire;
        }

        static int Wage(int slot)
        {
            if (slot == 0)
                return EconomyRates.SmugglerWage;
            if (slot == 1)
                return EconomyRates.HagglerWage;
            return EconomyRates.SurvivalistWage;
        }

        static bool TryRole(string role, out int slot)
        {
            if (string.Equals(role, "Smuggler", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "Guard", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 0;
                return true;
            }

            if (string.Equals(role, "Haggler", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 1;
                return true;
            }

            if (string.Equals(role, "Survivalist", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 2;
                return true;
            }

            slot = -1;
            return false;
        }

        static string RoleName(int slot)
        {
            if (slot == 0)
                return "Smuggler";
            if (slot == 1)
                return "Haggler";
            if (slot == 2)
                return "Survivalist";
            return "";
        }
    }
}
