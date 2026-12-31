using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        struct PassNote
        {
            public int Index;
            public string Line;
            public bool FromAhead;
        }

        readonly Queue<PassNote> passQueue = new Queue<PassNote>();
        bool passWatch;
        float passP0;
        float passP1;
        float passHours;
        float passCursor;

        public int NpcCargoOf(int index, GoodId good)
        {
            if (index < 0 || index >= npcs.Count)
                return 0;
            int id = (int)good;
            int[] cargo = npcs[index].Cargo;
            if (id < 0 || id >= cargo.Length)
                return 0;
            return cargo[id];
        }

        public int NpcCargoUnits(int index)
        {
            if (index < 0 || index >= npcs.Count)
                return 0;
            int total = 0;
            int[] cargo = npcs[index].Cargo;
            for (int i = 0; i < cargo.Length; i++)
            {
                if (cargo[i] > 0)
                    total += cargo[i];
            }

            return total;
        }

        internal bool TakePass(out string line, out int index, out bool fromAhead)
        {
            if (passQueue.Count == 0)
            {
                line = null;
                index = -1;
                fromAhead = false;
                return false;
            }

            PassNote note = passQueue.Dequeue();
            line = note.Line;
            index = note.Index;
            fromAhead = note.FromAhead;
            return true;
        }

        internal void ClearPasses()
        {
            passQueue.Clear();
        }

        internal string ShotRivalLine()
        {
            if (npcs.Count == 0)
                return "";
            NpcCaravan npc = npcs[0];
            for (int i = 0; i < npc.Cargo.Length; i++)
                npc.Cargo[i] = 0;
            npc.Cargo[(int)GoodId.ShimmersteelJars] = 2;
            npc.Cargo[(int)GoodId.LurkthornFlesh] = 1;
            return PassLine(npc);
        }

        void WatchPass(float from, float to, float hours)
        {
            passP0 = from;
            passP1 = to;
            passHours = hours;
            passCursor = 0f;
            passWatch = Traveling && hours > 0.00001f && edgeLength > 0.000001f;
        }

        void EndPass()
        {
            passWatch = false;
        }

        void NoteNpcPass(NpcCaravan npc, int index, float startDist, float endDist, float t0, float t1)
        {
            if (!passWatch || npc == null)
                return;
            if (edgeLength <= 0.000001f || npc.EdgeLength <= 0.000001f)
                return;
            bool same = npc.From == travelFrom && npc.To == travelTo;
            bool flip = npc.From == travelTo && npc.To == travelFrom;
            if (!same && !flip)
                return;
            float n0 = AlongRival(flip, startDist, npc.EdgeLength);
            float n1 = AlongRival(flip, endDist, npc.EdgeLength);
            float p0 = PlayerAlong(t0);
            float p1 = PlayerAlong(t1);
            if (!OrdersCross(n0, n1, p0, p1))
                return;
            passQueue.Enqueue(new PassNote
            {
                Index = index,
                Line = PassLine(npc),
                FromAhead = n0 > p0
            });
            FireRival(index);
        }

        float AlongRival(bool flip, float distance, float npcLength)
        {
            float span = npcLength > 0.000001f ? npcLength : edgeLength;
            float raw = flip ? span - distance : distance;
            if (span > 0.000001f && Mathf.Abs(span - edgeLength) > 0.001f)
                raw = raw / span * edgeLength;
            return raw;
        }

        float PlayerAlong(float t)
        {
            if (passHours <= 0.00001f)
                return passP1;
            float u = t / passHours;
            if (u < 0f)
                u = 0f;
            if (u > 1f)
                u = 1f;
            return Mathf.Lerp(passP0, passP1, u);
        }

        static bool OrdersCross(float n0, float n1, float p0, float p1)
        {
            float d0 = n0 - p0;
            float d1 = n1 - p1;
            if (Mathf.Abs(d0) <= 0.0001f)
                return false;
            if (d0 > 0f && d1 > 0f)
                return false;
            if (d0 < 0f && d1 < 0f)
                return false;
            return true;
        }

        string PassLine(NpcCaravan npc)
        {
            string master = string.IsNullOrEmpty(npc.Master) ? EconomyCatalog.HouseName(npc.House) : npc.Master;
            string label = master + ", House " + EconomyCatalog.HouseName(npc.House) + " \u00b7 " + TopGoods(npc);
            string spoken = RivalSpoken(npc);
            if (string.IsNullOrEmpty(spoken))
                return label;
            return label + " \u00b7 " + spoken;
        }

        string RivalSpoken(NpcCaravan npc)
        {
            if (npc == null || string.IsNullOrEmpty(npc.Master) || GameConfig.Rivals == null || GameConfig.Rivals.masters == null)
                return string.Empty;
            RivalMaster[] masters = GameConfig.Rivals.masters;
            for (int i = 0; i < masters.Length; i++)
            {
                RivalMaster master = masters[i];
                if (master == null || master.name != npc.Master || master.lines == null || master.lines.Length == 0)
                    continue;
                int pick = LineRoll(master.lines.Length);
                return master.lines[pick] ?? string.Empty;
            }

            return string.Empty;
        }

        static string TopGoods(NpcCaravan npc)
        {
            int first = -1;
            int second = -1;
            float firstScore = 0f;
            float secondScore = 0f;
            bool any = false;
            for (int i = 0; i < npc.Cargo.Length; i++)
            {
                int units = npc.Cargo[i];
                if (units <= 0)
                    continue;
                any = true;
                float score = units * EconomyCatalog.BasePrice((GoodId)i);
                if (first < 0 || score > firstScore)
                {
                    second = first;
                    secondScore = firstScore;
                    first = i;
                    firstScore = score;
                }
                else if (second < 0 || score > secondScore)
                {
                    second = i;
                    secondScore = score;
                }
            }

            if (!any || first < 0)
                return "empty packs";
            string lead = EconomyCatalog.GoodName((GoodId)first);
            if (second < 0)
                return lead;
            return lead + ", " + EconomyCatalog.GoodName((GoodId)second);
        }
    }
}
