using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const float BandLeft = 24f;
        const float BandInner = 241f;
        // The band grows so the portrait, standing line, and greeting stay their size inside the hide-bar frame.
        static float BandHeight
        {
            get
            {
                FrontUi.HideBarContent(TopBarHeight, out _, out _, out float top, out float bottom);
                return BandInner + top + bottom;
            }
        }
        static float BandBottom => DockHeight + 1f;
        const float FrameSize = 188f;
        const float FrameInset = 14f;
        const float FrameHole = 160f;
        const float PortraitPad = 30f;
        const float NameGap = 40f;
        const float NameWidth = 500f;
        const float TalkLeft = 782f;
        const float TalkRight = 36f;
        const float NameSize = 52f;
        const float RoleSize = 32f;
        const float TalkSize = 36f;

        RectTransform speakerRoot;
        Image speakerPortrait;
        TextMeshProUGUI speakerName;
        TextMeshProUGUI speakerRole;
        TextMeshProUGUI speakerBody;
        string speakerVisit = "";
        bool speakerPicked;
        bool speakerHeld;
        bool speakerShown;
        CharacterLines.Spoken speakerSpoken;

        void BuildSpeaker(RectTransform parent)
        {
            speakerRoot = Child(parent, "Speaker");
            speakerRoot.anchorMin = new Vector2(0f, 0f);
            speakerRoot.anchorMax = new Vector2(1f, 0f);
            speakerRoot.pivot = new Vector2(0.5f, 0f);
            speakerRoot.anchoredPosition = new Vector2(0f, BandBottom);
            speakerRoot.sizeDelta = new Vector2(-BandLeft * 2f, BandHeight);
            var speakerImage = speakerRoot.gameObject.AddComponent<Image>();
            FrontUi.HideBar(speakerImage, TopBarHeight);
            speakerImage.raycastTarget = true;

            var content = Child(speakerRoot, "Content");
            FrontUi.HideBarContent(TopBarHeight, out float contentLeft, out float contentRight, out float contentTop, out float contentBottom);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(contentLeft, contentBottom);
            content.offsetMax = new Vector2(-contentRight, -contentTop);

            var frame = Child(content, "Frame");
            frame.anchorMin = new Vector2(0f, 0.5f);
            frame.anchorMax = new Vector2(0f, 0.5f);
            frame.pivot = new Vector2(0f, 0.5f);
            frame.anchoredPosition = new Vector2(PortraitPad, 0f);
            frame.sizeDelta = new Vector2(FrameSize, FrameSize);

            var window = Child(frame, "Window");
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(FrameInset, FrameInset);
            window.offsetMax = new Vector2(-FrameInset, -FrameInset);
            window.gameObject.AddComponent<RectMask2D>();
            var portrait = Child(window, "Portrait");
            portrait.anchorMin = new Vector2(0.5f, 1f);
            portrait.anchorMax = new Vector2(0.5f, 1f);
            portrait.pivot = new Vector2(0.5f, 1f);
            portrait.anchoredPosition = Vector2.zero;
            portrait.sizeDelta = new Vector2(FrameHole, FrameHole);
            speakerPortrait = portrait.gameObject.AddComponent<Image>();
            speakerPortrait.preserveAspect = false;
            speakerPortrait.raycastTarget = false;

            var frameFace = Child(frame, "Bone");
            Stretch(frameFace);
            var bone = frameFace.gameObject.AddComponent<Image>();
            bone.sprite = Resources.Load<Sprite>("Ui/portrait_frame_b_square_2x");
            bone.preserveAspect = false;
            bone.raycastTarget = false;
            bone.color = Color.white;

            var names = Child(content, "Names");
            names.anchorMin = new Vector2(0f, 0.5f);
            names.anchorMax = new Vector2(0f, 0.5f);
            names.pivot = new Vector2(0f, 0.5f);
            names.anchoredPosition = new Vector2(PortraitPad + FrameSize + NameGap, 0f);
            names.sizeDelta = new Vector2(NameWidth, 120f);
            var nameColumn = names.gameObject.AddComponent<VerticalLayoutGroup>();
            nameColumn.spacing = 4f;
            nameColumn.padding = new RectOffset(0, 12, 0, 0);
            nameColumn.childAlignment = TextAnchor.MiddleLeft;
            nameColumn.childControlWidth = true;
            nameColumn.childControlHeight = true;
            nameColumn.childForceExpandWidth = true;
            nameColumn.childForceExpandHeight = false;

            speakerName = Body(names, NameSize, TextAlignmentOptions.MidlineLeft);
            speakerName.font = FrontArt.Display();
            speakerName.fontStyle = FontStyles.UpperCase;
            speakerName.color = FrontUi.Gold;
            speakerName.textWrappingMode = TextWrappingModes.NoWrap;
            speakerName.overflowMode = TextOverflowModes.Ellipsis;
            var nameFit = speakerName.gameObject.AddComponent<LayoutElement>();
            // One display line at 52 is 62.4 px. Ellipsis drops the line when the rect is shorter.
            nameFit.preferredHeight = 70f;
            nameFit.minHeight = 70f;

            speakerRole = Body(names, RoleSize, TextAlignmentOptions.MidlineLeft);
            speakerRole.color = Ink;
            speakerRole.textWrappingMode = TextWrappingModes.NoWrap;
            speakerRole.overflowMode = TextOverflowModes.Ellipsis;
            var roleFit = speakerRole.gameObject.AddComponent<LayoutElement>();
            roleFit.preferredHeight = 40f;
            roleFit.minHeight = 40f;
            speakerRole.gameObject.SetActive(false);

            speakerBody = Body(content, TalkSize, TextAlignmentOptions.MidlineLeft);
            speakerBody.color = Ink;
            speakerBody.textWrappingMode = TextWrappingModes.Normal;
            speakerBody.overflowMode = TextOverflowModes.Overflow;
            var talk = speakerBody.rectTransform;
            talk.anchorMin = new Vector2(0f, 0.5f);
            talk.anchorMax = new Vector2(1f, 0.5f);
            talk.pivot = new Vector2(0f, 0.5f);
            talk.anchoredPosition = Vector2.zero;
            talk.offsetMin = new Vector2(TalkLeft, -48f);
            talk.offsetMax = new Vector2(-TalkRight, 48f);

            var standing = Child(content, "Standing");
            standing.anchorMin = new Vector2(0f, 1f);
            standing.anchorMax = new Vector2(1f, 1f);
            standing.pivot = new Vector2(0.5f, 1f);
            standing.offsetMin = new Vector2(TalkLeft, -68f);
            standing.offsetMax = new Vector2(-TalkRight, -12f);
            housePageText = Body(standing, UiType.Small, TextAlignmentOptions.TopLeft);
            housePageText.color = Ink;
            housePageText.textWrappingMode = TextWrappingModes.Normal;
            housePageText.overflowMode = TextOverflowModes.Overflow;
            Stretch(housePageText.rectTransform);
            houseStanding = standing.gameObject;
            houseStanding.SetActive(false);

            speakerRoot.gameObject.SetActive(false);
        }

        void SyncHouseStanding()
        {
            if (houseStanding == null)
                return;
            bool show = page == Page.House
                && speakerRoot != null
                && speakerRoot.gameObject.activeSelf;
            houseStanding.SetActive(show);
        }

        void SyncSpeaker()
        {
            if (speakerRoot == null || session == null)
                return;
#if UNITY_EDITOR
            // Trailer remake, editor-only. A speaker band would cover the caravan or the ledger.
            if (TravelRoad.BarePicture || remakeQuietSpeaker
                || (shotStore && plazaSpot == PlazaSpot.Tavern))
            {
                speakerRoot.gameObject.SetActive(false);
                return;
            }
#endif
            string screen = SpeakerScreen();
            string key = string.IsNullOrEmpty(screen) ? "" : session.Dock + ":" + screen;
            if (key != speakerVisit)
            {
                speakerVisit = key;
                speakerPicked = false;
                speakerHeld = false;
                speakerShown = false;
            }

            if (string.IsNullOrEmpty(key) || SpeakerCovered())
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

            speakerRoot.gameObject.SetActive(true);
        }

        void PaintSpeaker()
        {
            string line = speakerSpoken.speakerLine ?? "";
            string name = line;
            string role = "";
            int split = line.IndexOf(", ", System.StringComparison.Ordinal);
            if (split >= 0)
            {
                name = line.Substring(0, split);
                role = line.Substring(split + 2);
            }

            if (speakerName != null)
                speakerName.text = name;
            if (speakerRole != null)
            {
                speakerRole.text = role;
                speakerRole.gameObject.SetActive(role.Length > 0);
            }

            if (speakerBody != null)
                speakerBody.text = speakerSpoken.text ?? "";
            if (speakerPortrait == null)
                return;
            Sprite face = null;
            if (!string.IsNullOrEmpty(speakerSpoken.portrait))
                face = Resources.Load<Sprite>(speakerSpoken.portrait);
            speakerPortrait.sprite = face;
            speakerPortrait.enabled = face != null;
            FitPortrait(face);
        }

        void FitPortrait(Sprite face)
        {
            if (speakerPortrait == null || face == null)
                return;
            float width = face.rect.width;
            float height = face.rect.height;
            if (width < 1f || height < 1f)
                return;
            float scale = Mathf.Max(FrameHole / width, FrameHole / height);
            var rect = speakerPortrait.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width * scale, height * scale);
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
    }
}
