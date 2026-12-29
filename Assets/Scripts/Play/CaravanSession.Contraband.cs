using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        internal enum InspectionForce
        {
            Random,
            Pass,
            Confiscate,
            Fine
        }

        InspectionForce inspectionForce;
        string inspectionNotice = "";

        public string InspectionNotice
        {
            get { return inspectionNotice; }
        }

        public void DismissInspection()
        {
            if (string.IsNullOrEmpty(inspectionNotice))
                return;
            inspectionNotice = "";
            Touch();
        }

        internal void ForceInspection(InspectionForce force)
        {
            inspectionForce = force;
        }

        internal void ShotArrive(PlaceId place)
        {
            Arrive(place);
        }

        public int TavernSellPrice(GoodId good)
        {
            int ask = AskFromStock(Dock, good, StockOf(Dock, good), EconomyRates.MerchantSpread);
            return Mathf.Max(1, RoundHalfUp(ask * 1.5f));
        }

        public int TavernBuyPrice(GoodId good)
        {
            int index = WorstStack(good);
            float integrity = index >= 0 ? stacks[index].Integrity : 1f;
            return TavernPay(Dock, good, StockOf(Dock, good), integrity);
        }

        public bool CanTavernBuy(GoodId good)
        {
            if (Traveling || !EconomyCatalog.IsContraband(Dock, good))
                return false;
            if (Coin < TavernSellPrice(good))
                return false;
            if (CargoSpace() + EconomyCatalog.Space(good) > CargoSpaceCap)
                return false;
            if (CargoWeight() + EconomyCatalog.Weight(good) > CargoWeightCap)
                return false;
            if (StockOf(Dock, good) <= 0)
                return false;
            return true;
        }

        public bool TryTavernBuy(GoodId good)
        {
            if (!CanTavernBuy(good))
                return false;
            int price = TavernSellPrice(good);
            int stock = StockOf(Dock, good);
            PutStock(Dock, good, stock - 1);
            stacks.Add(new CargoUnit
            {
                Good = good,
                Integrity = 1f,
                DecayedOnDay = DecayStamp(),
                Basis = price
            });
            Coin -= price;
            NoteBuyCoin(price);
            NoteVisitBuy(good);
            Touch();
            return true;
        }

        public bool CanTavernSell(GoodId good)
        {
            if (Traveling || !EconomyCatalog.IsContraband(Dock, good))
                return false;
            return WorstStack(good) >= 0;
        }

        public bool TryTavernSell(GoodId good)
        {
            if (!CanTavernSell(good))
                return false;
            int index = WorstStack(good);
            float integrity = stacks[index].Integrity;
            int price = TavernPay(Dock, good, StockOf(Dock, good), integrity);
            LastSoldNet = price;
            LastSoldBasis = stacks[index].Basis;
            int basis = stacks[index].Basis;
            stacks.RemoveAt(index);
            PutStock(Dock, good, StockOf(Dock, good) + 1);
            Coin += price;
            NoteSale(good, price, Dock);
            NoteBuyLow(basis, price);
            Touch();
            return true;
        }

        public static string TavernOfferLine(GoodId good, int coin)
        {
            string name = EconomyCatalog.GoodName(good);
            int which = (int)good % 3;
            if (which < 0)
                which = -which;
            if (which == 0)
                return "The market here doesn't sell " + name + ", but I can. It'll cost you " + coin + " coin, and we didn't talk about it.";
            if (which == 1)
                return "Keep your voice down. I've got " + name + ", but it's banned here, so the price is higher.";
            return "Looking for " + name + "? It's not on the market here. I can get you some, for a price.";
        }

        public static string TavernBuyLine(GoodId good, int coin)
        {
            return "I'll take " + EconomyCatalog.GoodName(good) + " off your hands, quietly. I'll give you " + coin + " coin for it.";
        }

        int TavernPay(PlaceId place, GoodId good, int stock, float integrity)
        {
            int gross = GrossFromStock(place, good, stock, integrity, EconomyRates.MerchantSpread);
            return Mathf.Max(0, RoundHalfUp(gross * 1.25f));
        }

        void InspectOnArrival()
        {
            inspectionNotice = "";
            var goods = new List<GoodId>();
            var names = new List<string>();
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                var good = (GoodId)i;
                if (!EconomyCatalog.IsContraband(Dock, good) || CargoOf(good) <= 0)
                    continue;
                goods.Add(good);
                names.Add(EconomyCatalog.GoodName(good));
            }

            if (goods.Count == 0)
            {
                inspectionForce = InspectionForce.Random;
                return;
            }

            bool hit;
            bool fine;
            InspectionForce force = inspectionForce;
            inspectionForce = InspectionForce.Random;
            if (force == InspectionForce.Pass)
            {
                hit = false;
                fine = false;
            }
            else if (force == InspectionForce.Confiscate)
            {
                hit = true;
                fine = false;
            }
            else if (force == InspectionForce.Fine)
            {
                hit = true;
                fine = true;
            }
            else
            {
                int roll = InspectionRoll();
                int chance = EconomyCatalog.IsCity(Dock) ? 150 : 80;
                hit = roll % 1000 < chance;
                fine = (roll / 1000) % 2 == 1;
            }

            string joined = JoinGoods(names);
            if (!hit)
            {
                inspectionNotice = "The gate guards look through your packs and wave you on. Nothing's missing.";
                return;
            }

            if (fine)
            {
                int due = Mathf.RoundToInt(TavernValue(goods) * 0.5f);
                if (Coin >= due)
                {
                    Coin -= due;
                    inspectionNotice = "The gate guards find " + joined + " in your packs. They let you keep it, but you pay a fine of " + due + " coin.";
                    return;
                }

                TakeBannedCargo();
                inspectionNotice = "You can't pay the fine, so the guards take the " + joined + " instead.";
                return;
            }

            TakeBannedCargo();
            inspectionNotice = "The gate guards find " + joined + " in your packs and take it. You're free to go.";
        }

        int TavernValue(List<GoodId> goods)
        {
            int sum = 0;
            for (int g = 0; g < goods.Count; g++)
            {
                GoodId good = goods[g];
                int stock = StockOf(Dock, good);
                for (int i = 0; i < stacks.Count; i++)
                {
                    if (stacks[i].Good != good)
                        continue;
                    sum += TavernPay(Dock, good, stock, stacks[i].Integrity);
                    stock++;
                }
            }

            return sum;
        }

        void TakeBannedCargo()
        {
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                if (EconomyCatalog.IsContraband(Dock, stacks[i].Good))
                    stacks.RemoveAt(i);
            }
        }

        int InspectionRoll()
        {
            unchecked
            {
                uint hash = (uint)runSeed;
                hash = hash * 16777619u ^ (uint)legsTravelled;
                hash = hash * 16777619u ^ (uint)Dock;
                return (int)(hash % 1000000u);
            }
        }

        static int RoundHalfUp(float value)
        {
            if (value <= 0f)
                return 0;
            return Mathf.FloorToInt(value + 0.5f);
        }

        static string JoinGoods(List<string> names)
        {
            if (names.Count <= 1)
                return names.Count == 0 ? "" : names[0];
            if (names.Count == 2)
                return names[0] + " and " + names[1];
            string text = names[0];
            for (int i = 1; i < names.Count - 1; i++)
                text += ", " + names[i];
            return text + " and " + names[names.Count - 1];
        }
    }
}
