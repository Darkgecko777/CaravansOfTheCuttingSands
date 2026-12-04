using UnityEngine;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // Scales from the 16:9 letterbox, so a 1920×1080 layout fills that area and stops at its edge.
    public sealed class FrameScaler : CanvasScaler
    {
        const float LogBase = 2f;

        protected override void HandleScaleWithScreenSize()
        {
            Vector2 screenSize = DisplayFrame.UiPixels;
            if (screenSize.x < 1f || screenSize.y < 1f)
                screenSize = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

            float scaleFactor = 0f;
            switch (screenMatchMode)
            {
                case ScreenMatchMode.MatchWidthOrHeight:
                {
                    float logWidth = Mathf.Log(screenSize.x / referenceResolution.x, LogBase);
                    float logHeight = Mathf.Log(screenSize.y / referenceResolution.y, LogBase);
                    float logWeightedAverage = Mathf.Lerp(logWidth, logHeight, matchWidthOrHeight);
                    scaleFactor = Mathf.Pow(LogBase, logWeightedAverage);
                    break;
                }
                case ScreenMatchMode.Expand:
                    scaleFactor = Mathf.Min(screenSize.x / referenceResolution.x, screenSize.y / referenceResolution.y);
                    break;
                case ScreenMatchMode.Shrink:
                    scaleFactor = Mathf.Max(screenSize.x / referenceResolution.x, screenSize.y / referenceResolution.y);
                    break;
            }

            SetScaleFactor(scaleFactor);
            SetReferencePixelsPerUnit(referencePixelsPerUnit);
        }
    }
}
