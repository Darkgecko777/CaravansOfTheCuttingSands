using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        bool scoutHired;
        bool hagglerHired;
        bool guardHired;
        bool hagglerParked;
        bool guardParked;
        int hagglerPark;
        int guardPark;
        int agentCap;
        readonly List<string> roadNotes = new List<string>();
        string agentNotice;
        bool rushChanceForced;
        float rushChanceValue;
        int rushCargoIndex = -1;

        public bool ScoutHired
        {
            get { return scoutHired; }
        }

        public bool HagglerHired
        {
            get { return hagglerHired; }
        }

        public bool GuardHired
        {
            get { return guardHired; }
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
            get
            {
                RaiseAgentCap();
                return agentCap;
            }
        }

        public bool TryHireAgent(string role)
        {
            if (!TryRole(role, out int slot) || slot == 0)
                return false;
            if (Dock != PlaceId.Kharun || Traveling || Hired(slot))
                return false;
            RaiseAgentCap();
            if (CountingAgents() >= agentCap)
                return false;
            int cost = HireCost(slot);
            if (Coin < cost)
                return false;
            Coin -= cost;
            SetHired(slot, true);
            SyncHiredCount();
            Touch();
            return true;
        }

        public bool CanHireAgent(string role)
        {
            if (!TryRole(role, out int slot) || slot == 0)
                return false;
            if (Dock != PlaceId.Kharun || Traveling || Hired(slot))
                return false;
            RaiseAgentCap();
            return CountingAgents() < agentCap;
        }

        public bool TryDismissAgent(string role)
        {
            if (!TryRole(role, out int slot) || slot == 0)
                return false;
            if (Dock != PlaceId.Kharun || Traveling || !Hired(slot))
                return false;
            SetHired(slot, false);
            SyncHiredCount();
            Touch();
            return true;
        }

        public bool TryParkAgent(string role)
        {
            if (!CanParkAgent(role) || !TryRole(role, out int slot))
                return false;
            SetParked(slot, true, Dock);
            SyncHiredCount();
            Touch();
            return true;
        }

        public bool CanParkAgent(string role)
        {
            if (!TryRole(role, out int slot) || slot == 0)
                return false;
            if (Traveling || !Hired(slot) || Parked(slot))
                return false;
            return !TownHoldsOther(slot);
        }

        public bool TryRecallAgent(string role)
        {
            if (!CanRecallAgent(role) || !TryRole(role, out int slot))
                return false;
            SetParked(slot, false, Dock);
            SyncHiredCount();
            Touch();
            return true;
        }

        public bool CanRecallAgent(string role)
        {
            if (!TryRole(role, out int slot) || slot == 0)
                return false;
            if (Traveling || !Hired(slot) || !Parked(slot))
                return false;
            return ParkPlace(slot) == Dock;
        }

        public bool AgentParked(string role)
        {
            return TryRole(role, out int slot) && Parked(slot);
        }

        public PlaceId AgentParkPlace(string role)
        {
            if (!TryRole(role, out int slot) || !Parked(slot))
                return Dock;
            return ParkPlace(slot);
        }

        public int AgentHireCost(string role)
        {
            return TryRole(role, out int slot) && slot != 0 ? HireCost(slot) : 0;
        }

        public int AgentWage(string role)
        {
            return TryRole(role, out int slot) && slot != 0 ? Wage(slot) : 0;
        }

        public bool AgentHired(string role)
        {
            return TryRole(role, out int slot) && Hired(slot);
        }

        public string ScoutLine(RoadPace pace, bool roadLit)
        {
            return string.Empty;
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

        internal void KeepScout()
        {
            scoutHired = true;
        }

#if UNITY_EDITOR
        internal void ShotClearAgents()
        {
            ClearAgentRoles();
            agents = 0;
        }
#endif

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

            if (guardHired)
            {
                if (PayWage(EconomyRates.GuardWage))
                    paid = true;
                else
                {
                    SetHired(2, false);
                    left.Add("guard");
                }
            }

            if (left.Count == 0)
            {
                if (paid)
                    Touch();
                return;
            }

            // Hands who leave drop out of the headcount. The mount does not put them back.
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
            if (outcome == null || !IsBad(outcome.tone) || ChosenPace != RoadPace.Rush || pushHours > 0.00001f)
                return;
            if (guardHired && !guardParked)
                return;
            // An empty hold must not spend the chance roll or a forced index.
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
            if (hagglerHired && !hagglerParked)
                count++;
            if (guardHired && !guardParked)
                count++;
            agents = count;
            ReapplyStable();
        }

        void ClearAgentRoles()
        {
            scoutHired = false;
            hagglerHired = false;
            guardHired = false;
            hagglerParked = false;
            guardParked = false;
            roadNotes.Clear();
            messengerReports.Clear();
            rumoursHeard.Clear();
            agentNotice = null;
            rushChanceForced = false;
            rushCargoIndex = -1;
        }

        void RaiseAgentCap()
        {
            int rank = GetKharunRank();
            int cap = rank <= 0 ? 0 : rank <= 2 ? 1 : 2;
            if (cap > agentCap)
                agentCap = cap;
        }

        int CountingAgents()
        {
            int count = 0;
            if (hagglerHired)
                count++;
            if (guardHired)
                count++;
            return count;
        }

        bool Hired(int slot)
        {
            if (slot == 0)
                return scoutHired;
            if (slot == 1)
                return hagglerHired;
            return guardHired;
        }

        void SetHired(int slot, bool hired)
        {
            if (slot == 0)
                scoutHired = hired;
            else if (slot == 1)
                hagglerHired = hired;
            else
                guardHired = hired;
            if (!hired)
                SetParked(slot, false, Dock);
        }

        bool Parked(int slot)
        {
            if (slot == 1)
                return hagglerParked;
            if (slot == 2)
                return guardParked;
            return false;
        }

        PlaceId ParkPlace(int slot)
        {
            if (slot == 1)
                return (PlaceId)hagglerPark;
            if (slot == 2)
                return (PlaceId)guardPark;
            return Dock;
        }

        void SetParked(int slot, bool parked, PlaceId place)
        {
            if (slot == 1)
            {
                hagglerParked = parked;
                hagglerPark = (int)place;
            }
            else if (slot == 2)
            {
                guardParked = parked;
                guardPark = (int)place;
            }
        }

        bool TownHoldsOther(int slot)
        {
            if (slot != 1 && hagglerHired && hagglerParked && (PlaceId)hagglerPark == Dock)
                return true;
            if (slot != 2 && guardHired && guardParked && (PlaceId)guardPark == Dock)
                return true;
            return false;
        }

        bool PricesLiveAt(PlaceId place)
        {
            if (!Traveling && Dock == place)
                return true;
            if (hagglerHired && hagglerParked && (PlaceId)hagglerPark == place)
                return true;
            if (guardHired && guardParked && (PlaceId)guardPark == place)
                return true;
            return false;
        }

        static int HireCost(int slot)
        {
            if (slot == 0)
                return EconomyRates.ScoutHire;
            if (slot == 1)
                return EconomyRates.HagglerHire;
            return EconomyRates.GuardHire;
        }

        static int Wage(int slot)
        {
            if (slot == 0)
                return EconomyRates.ScoutWage;
            if (slot == 1)
                return EconomyRates.HagglerWage;
            return EconomyRates.GuardWage;
        }

        static bool TryRole(string role, out int slot)
        {
            if (string.Equals(role, "Scout", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 0;
                return true;
            }

            if (string.Equals(role, "Haggler", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 1;
                return true;
            }

            if (string.Equals(role, "Guard", System.StringComparison.OrdinalIgnoreCase))
            {
                slot = 2;
                return true;
            }

            slot = -1;
            return false;
        }
    }
}
