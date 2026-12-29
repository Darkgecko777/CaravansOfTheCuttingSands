using System.Collections.Generic;
using Caravans.Steam;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        const int HoardCoin = 12000;
        const int SwiftDays = 100;

        readonly bool[] visitedPlaces = new bool[WorldIds.PlaceCount];

        void ClearVisitedPlaces()
        {
            for (int i = 0; i < visitedPlaces.Length; i++)
                visitedPlaces[i] = false;
        }

        void NoteVisit(PlaceId place)
        {
            int index = (int)place;
            if (index < 0 || index >= visitedPlaces.Length)
                return;
            visitedPlaces[index] = true;
            NoteEveryRoad();
        }

        void NoteEveryRoad()
        {
            for (int i = 0; i < visitedPlaces.Length; i++)
            {
                if (!visitedPlaces[i])
                    return;
            }

            achievements.Unlock(RunAchievements.EveryRoad);
        }

        void NoteHoard()
        {
            if (Coin >= HoardCoin)
                achievements.Unlock(RunAchievements.ScrubstoneHoard);
        }

        void NoteBuyLow(int basis, int net)
        {
            if (basis > 0 && net >= 2 * basis)
                achievements.Unlock(RunAchievements.BuyLow);
        }

        void NoteOwnedHeirloom()
        {
            if (OwnedMapPieces >= 1)
                achievements.Unlock(FirstAchievement());
        }

        void NoteEndingAchievements()
        {
            if (OwnedMapPieces < PiecesRequired())
                return;
            MapPieceFile file = GameConfig.MapPieces;
            if (file != null)
                achievements.Unlock(file.embarkAchievement);
            if (embarkedDay - 1 <= SwiftDays)
                achievements.Unlock(RunAchievements.SwiftHands);
        }

        int[] CaptureVisitedPlaces()
        {
            var list = new List<int>();
            for (int i = 0; i < visitedPlaces.Length; i++)
            {
                if (visitedPlaces[i])
                    list.Add(i);
            }

            return list.ToArray();
        }

        void ApplyVisitedPlaces(RunSave save)
        {
            ClearVisitedPlaces();
            if (save.visitedPlaces != null)
            {
                for (int i = 0; i < save.visitedPlaces.Length; i++)
                    NoteVisit((PlaceId)save.visitedPlaces[i]);
                return;
            }

            NoteVisit(PlaceId.Kharun);
            NoteVisit(Dock);
            EnsureHeld();
            for (int i = 0; i < held.Length; i++)
            {
                if (held[i].Owned)
                    NoteVisit(PieceSellerPlace(i));
            }
        }

        internal void PushAchievementsToSteam()
        {
            string[] ids;
            int[] counts;
            achievements.Export(out ids, out counts);
            var live = new List<string>();
            if (ids != null)
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    if (RunAchievements.IsLive(ids[i]))
                        live.Add(ids[i]);
                }
            }

            SteamAchievements.Push(live.ToArray());
            RunAchievements.PushLocal();
        }
    }
}
