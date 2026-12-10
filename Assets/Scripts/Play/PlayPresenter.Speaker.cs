using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const int SpeakerSort = 14;
        const float FrameNativeW = 188f;
        const float FrameNativeH = 222f;
        const float FrameWindow = 14f;
        const float FrameHole = 160f;

        RectTransform speakerRoot;
        Image speakerPortrait;
        TextMeshProUGUI speakerName;
        TextMeshProUGUI speakerBody;
        string speakerVisit = "";
        bool speakerPicked;
        bool speakerHeld;
        bool speakerShown;
        bool speakerDismissed;
        CharacterLines.Spoken speakerSpoken;

        void BuildSpeaker(RectTransform parent)
        {
            speakerRoot = Child(parent, "Speaker");
            speakerRoot.anchorMin = Vector2.zero;
            speakerRoot.anchorMax = Vector2.zero;
            speakerRoot.pivot = Vector2.zero;
            speakerRoot.sizeDelta = new Vector2(420f, 240f);
            var hit = speakerRoot.gameObject.AddComponent<Image>();
            hit.sprite = quad;
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            var button = speakerRoot.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(DismissSpeaker);
            RaiseCanvas(speakerRoot.gameObject, SpeakerSort);

            var frame = Child(speakerRoot, "Frame");
            frame.anchorMin = new Vector2(0f, 1f);
            frame.anchorMax = new Vector2(0f, 1f);
            frame.pivot = new Vector2(0f, 1f);
            frame.sizeDelta = new Vector2(FrameNativeW, FrameNativeH);
            var portrait = Child(frame, "Portrait");
            speakerPortrait = portrait.gameObject.AddComponent<Image>();
            speakerPortrait.preserveAspect = true;
            speakerPortrait.raycastTarget = false;
            var frameFace = Child(frame, "Bone");
            Stretch(frameFace);
            var bone = frameFace.gameObject.AddComponent<Image>();
            bone.sprite = Resources.Load<Sprite>("Ui/portrait_frame_b_2x");
            bone.preserveAspect = false;
            bone.raycastTarget = false;
            bone.color = Color.white;

            var sheet = Child(speakerRoot, "Sheet");
            sheet.anchorMin = new Vector2(0f, 1f);
            sheet.anchorMax = new Vector2(0f, 1f);
            sheet.pivot = new Vector2(0f, 1f);
            FrameSheet(sheet, false);
            speakerName = Body(sheet, UiType.Header, TextAlignmentOptions.TopLeft);
            speakerName.color = FrontUi.Gold;
            speakerName.textWrappingMode = TextWrappingModes.Normal;
            speakerName.overflowMode = TextOverflowModes.Ellipsis;
            speakerBody = Body(sheet, UiType.Body, TextAlignmentOptions.TopLeft);
            speakerBody.color = Ink;
            speakerBody.textWrappingMode = TextWrappingModes.Normal;
            speakerBody.overflowMode = TextOverflowModes.Ellipsis;

            var close = Child(speakerRoot, "Close");
            close.anchorMin = new Vector2(1f, 1f);
            close.anchorMax = new Vector2(1f, 1f);
            close.pivot = new Vector2(1f, 1f);
            close.sizeDelta = new Vector2(32f, 32f);
            close.anchoredPosition = new Vector2(-6f, -6f);
            var closeImage = close.gameObject.AddComponent<Image>();
            closeImage.sprite = quad;
            closeImage.color = new Color(1f, 1f, 1f, 0f);
            closeImage.raycastTarget = true;
            var closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;
            closeButton.transition = Selectable.Transition.None;
            var closeNav = closeButton.navigation;
            closeNav.mode = Navigation.Mode.None;
            closeButton.navigation = closeNav;
            closeButton.onClick.AddListener(DismissSpeaker);
            var mark = Body(close, UiType.Body, TextAlignmentOptions.Center);
            mark.text = "\u00d7";
            mark.color = Ink;
            Stretch(mark.rectTransform);

            speakerRoot.gameObject.SetActive(false);
        }

        void DismissSpeaker()
        {
            speakerDismissed = true;
            if (speakerRoot != null)
                speakerRoot.gameObject.SetActive(false);
        }

        void SyncSpeaker()
        {
            if (speakerRoot == null || session == null)
                return;
            string screen = SpeakerScreen();
            string key = string.IsNullOrEmpty(screen) ? "" : session.Dock + ":" + screen;
            if (key != speakerVisit)
            {
                speakerVisit = key;
                speakerPicked = false;
                speakerHeld = false;
                speakerShown = false;
                speakerDismissed = false;
            }

            if (string.IsNullOrEmpty(key) || speakerDismissed || SpeakerCovered())
            {
                speakerRoot.gameObject.SetActive(false);
                return;
            }

            if (SpeakerBlocked())
            {
                speakerRoot.gameObject.SetActive(false);
                return;
            }

            if (!speakerPicked)
            {
                speakerPicked = true;
                speakerHeld = CharacterLines.TryPick(session, screen, out speakerSpoken);
            }

            if (!speakerHeld)
            {
                speakerRoot.gameObject.SetActive(false);
                return;
            }

            if (!speakerShown)
            {
                session.CommitSpoken(speakerSpoken.characterId, speakerSpoken.lineId, speakerSpoken.intro, speakerSpoken.kharunTavern);
                PaintSpeaker();
                speakerShown = true;
            }

            PlaceSpeaker(screen);
            speakerRoot.gameObject.SetActive(true);
        }

        void PaintSpeaker()
        {
            if (speakerName != null)
                speakerName.text = speakerSpoken.speakerLine ?? "";
            if (speakerBody != null)
                speakerBody.text = speakerSpoken.text ?? "";
            if (speakerPortrait == null)
                return;
            Sprite face = null;
            if (!string.IsNullOrEmpty(speakerSpoken.portrait))
                face = Resources.Load<Sprite>(speakerSpoken.portrait);
            speakerPortrait.sprite = face;
            speakerPortrait.enabled = face != null;
        }

        string SpeakerScreen()
        {
            if (session == null || session.Traveling || lookingAtMap)
                return "";
            if (page == Page.Market)
                return "market";
            if (page == Page.House && (session.Dock == PlaceId.Kharun || ShowUnfinishedFeatures))
                return "house";
            if (page != Page.Plaza)
                return "";
            if (plazaSpot == PlazaSpot.Gates)
                return "gates";
            if (plazaSpot == PlazaSpot.Tavern)
                return "tavern";
            if (plazaSpot == PlazaSpot.Stables && EconomyCatalog.IsCity(session.Dock))
                return "stables";
            return "";
        }

        bool SpeakerCovered()
        {
            return logbookOpen || loreOpen || optionsOpen;
        }

        bool SpeakerBlocked()
        {
            if (introOpen || hintOpen || swiftOpen || departureOpen)
                return true;
            if (WantTavernEntry() || ShowMapLeaf())
                return true;
            if (session.EndScreenUp || session.RestPending || session.DeathPending || session.CriticalPending)
                return true;
            if (session.EncounterPending)
                return true;
            return cardRoot != null && cardRoot.gameObject.activeSelf;
        }

        void PlaceSpeaker(string screen)
        {
            float scale = 1.15f;
            float textW = 440f;
            float x = 40f;
            float y = 160f;
            float height = 300f;
            bool kharunTavern = screen == "tavern" && session.Dock == PlaceId.Kharun;
            if (screen == "market")
            {
                // Lower empty caravan frames, above the weight line. The shop, Haggle, and the weight stay clear.
                scale = 1f;
                textW = 214f;
                x = 1420f;
                y = 252f;
                height = 240f;
            }
            else if (screen == "gates")
            {
                // The road list fills the left sheet and the painted map fills the rest. This sits on open sand, off that list.
                scale = 1.15f;
                textW = 420f;
                float width = FrameNativeW * scale + 12f + textW;
                x = 1868f - width;
                y = 236f;
                height = 300f;
            }
            else if (screen == "house")
            {
                scale = 1.25f;
                textW = 460f;
                float width = FrameNativeW * scale + 12f + textW;
                x = (1920f - width) * 0.5f;
                y = 144f;
                height = 286f;
            }
            else if (screen == "stables")
            {
                // The left hide is empty under "Mounts for the road." A tall sheet keeps the line whole.
                scale = 1f;
                textW = 200f;
                x = 40f;
                y = 168f;
                height = 640f;
            }
            else if (kharunTavern)
            {
                // Empty hide above Rest, Socialize, and the waits. The hire board stays clear.
                scale = 1f;
                textW = 196f;
                x = 36f;
                y = 752f;
                height = 216f;
            }
            else
            {
                scale = 1.2f;
                textW = 400f;
                float width = FrameNativeW * scale + 12f + textW;
                x = 684f - width;
                if (x < 28f)
                    x = 28f;
                y = 400f;
                height = 340f;
            }

            ApplySpeakerBox(scale, textW, x, y, height);
        }

        void ApplySpeakerBox(float scale, float textW, float x, float y, float height)
        {
            float frameW = FrameNativeW * scale;
            float frameH = FrameNativeH * scale;
            if (height < frameH)
                height = frameH;
            float width = frameW + 12f + textW;
            speakerRoot.anchoredPosition = new Vector2(x, y);
            speakerRoot.sizeDelta = new Vector2(width, height);

            var frame = speakerRoot.Find("Frame") as RectTransform;
            if (frame != null)
            {
                frame.sizeDelta = new Vector2(frameW, frameH);
                var portrait = frame.Find("Portrait") as RectTransform;
                if (portrait != null)
                {
                    portrait.anchorMin = new Vector2(0f, 1f);
                    portrait.anchorMax = new Vector2(0f, 1f);
                    portrait.pivot = new Vector2(0f, 1f);
                    portrait.anchoredPosition = new Vector2(FrameWindow * scale, -FrameWindow * scale);
                    portrait.sizeDelta = new Vector2(FrameHole * scale, FrameHole * scale);
                }
            }

            var sheet = speakerRoot.Find("Sheet") as RectTransform;
            if (sheet != null)
            {
                sheet.anchoredPosition = new Vector2(frameW + 12f, 0f);
                sheet.sizeDelta = new Vector2(textW, height);
            }

            if (speakerName != null)
            {
                var name = speakerName.rectTransform;
                name.anchorMin = new Vector2(0f, 1f);
                name.anchorMax = new Vector2(1f, 1f);
                name.pivot = new Vector2(0f, 1f);
                name.offsetMin = new Vector2(16f, -104f);
                name.offsetMax = new Vector2(-36f, -12f);
            }

            if (speakerBody != null)
            {
                var body = speakerBody.rectTransform;
                body.anchorMin = Vector2.zero;
                body.anchorMax = Vector2.one;
                body.offsetMin = new Vector2(16f, 14f);
                body.offsetMax = new Vector2(-16f, -108f);
            }
        }
    }
}
