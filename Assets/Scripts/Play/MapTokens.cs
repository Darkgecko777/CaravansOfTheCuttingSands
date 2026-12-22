using UnityEngine;

namespace Caravans.Play
{
    public static class MapTokens
    {
        public const float DefaultPixelSize = 96f;

        public static float PixelSize
        {
            get
            {
                MapTokenFile file = GameConfig.MapTokens;
                if (file == null || file.pixelSize <= 0f)
                    return DefaultPixelSize;
                float size = file.pixelSize;
                if (size < 24f)
                    size = 24f;
                if (size > 192f)
                    size = 192f;
                return size;
            }
        }
        public static readonly Vector2 Pivot = new Vector2(0.5f, 0.0625f);

        public static string BareSpriteName(string mountId)
        {
            if (string.IsNullOrEmpty(mountId))
                mountId = "thrask_1";
            return mountId + "_bare";
        }

        public static string RiderType(string mountId)
        {
            if (!string.IsNullOrEmpty(mountId) && mountId.StartsWith("pincer"))
                return "pincer_beast";
            if (!string.IsNullOrEmpty(mountId) && mountId.StartsWith("duzhu"))
                return "duzhu";
            return "thrask";
        }

        public static string RiderSpriteName(string mountId, string rider)
        {
            string who = string.IsNullOrEmpty(rider) ? "player" : rider;
            return RiderType(mountId) + "_rider_" + who;
        }

        public static void RivalLook(int index, out string mount, out string rider)
        {
            mount = "thrask_1";
            rider = "A";
            RivalMaster[] masters = GameConfig.Rivals != null ? GameConfig.Rivals.masters : null;
            if (masters == null || index < 0 || index >= masters.Length || masters[index] == null)
                return;
            if (!string.IsNullOrEmpty(masters[index].mount))
                mount = masters[index].mount;
            if (!string.IsNullOrEmpty(masters[index].rider))
                rider = masters[index].rider;
        }

        public static string ResourcePath(string spriteName)
        {
            return "MapMarkers/" + spriteName;
        }

        public static float FacingSign(float headingX, float previous)
        {
            if (headingX > 0.0008f)
                return -1f;
            if (headingX < -0.0008f)
                return 1f;
            return previous < 0f ? -1f : 1f;
        }
    }
}
