using System.Collections.Generic;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Right-hand controls for the travel sandbox. TravelDemo builds it.
    public sealed class TravelDemoBench
    {
        static readonly string[] TimeLabels = { "\u00d71", "\u00d72", "\u00d74", "\u00d78", "Pause" };

        TravelDemo host;
        GameObject panel;
        MenuRow debugRow;
        MenuRow autoRow;
        MenuRow anyJumpRow;
        TMP_Dropdown eventDrop;
        readonly MenuRow[] timeRows = new MenuRow[5];
        bool open;

        public void Build(TravelDemo demo, RectTransform canvas, RectTransform bar)
        {
            host = demo;
            debugRow = FrontUi.MenuItem(bar, "DEBUG", true, Toggle, 120f, 64f);
            debugRow.transform.SetSiblingIndex(1);

            var rect = FrontUi.Box(canvas, "DebugPanel", new Vector2(360f, 900f));
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(-372f, 152f);
            rect.offsetMax = new Vector2(-12f, -234f);
            var back = rect.gameObject.AddComponent<Image>();
            back.color = new Color(0.08f, 0.05f, 0.03f, 0.92f);
            back.raycastTarget = true;
            var column = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(12, 12, 12, 12);
            column.spacing = 6f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            panel = rect.gameObject;

            const float width = 336f;
            const float height = 36f;
            FrontUi.MenuItem(rect, "Rations +", true, delegate { host.NudgeFood(1f); }, width, height);
            FrontUi.MenuItem(rect, "Rations \u2212", true, delegate { host.NudgeFood(-1f); }, width, height);
            FrontUi.MenuItem(rect, "Water +", true, delegate { host.NudgeWater(1f); }, width, height);
            FrontUi.MenuItem(rect, "Water \u2212", true, delegate { host.NudgeWater(-1f); }, width, height);
            FrontUi.MenuItem(rect, "Refill all", true, host.RefillBars, width, height);
            FrontUi.MenuItem(rect, "Empty all", true, host.EmptyBars, width, height);
            FrontUi.MenuItem(rect, "Add random cargo", true, host.AddRandomCargo, width, height);
            FrontUi.MenuItem(rect, "Clear cargo", true, host.ClearCargo, width, height);
            FrontUi.MenuItem(rect, "Random event", true, host.RandomEvent, width, height);
            eventDrop = host.MakeDropdown(rect, "Event", width);
            RectTransform template = eventDrop.template;
            template.anchorMin = new Vector2(0f, 1f);
            template.anchorMax = new Vector2(1f, 1f);
            template.pivot = new Vector2(0.5f, 0f);
            template.anchoredPosition = Vector2.zero;
            List<string> labels = host.EventLabels();
            if (labels.Count == 0)
                labels.Add("None");
            TravelDemo.FillDropdown(eventDrop, labels, 0);
            FrontUi.MenuItem(rect, "Fire", true, Fire, width, height);
            autoRow = FrontUi.MenuItem(rect, "Auto events", true, host.ToggleAuto, width, height);
            autoRow.SetChecked(host.Auto);
            anyJumpRow = FrontUi.MenuItem(rect, "Allow any jump", true, host.ToggleAnyJump, width, height);
            anyJumpRow.SetChecked(false);
            for (int i = 0; i < TimeLabels.Length; i++)
            {
                int captured = i;
                timeRows[i] = FrontUi.MenuItem(rect, TimeLabels[i], true, delegate { host.SetTimeIndex(captured); }, width, height);
            }

            FrontUi.MenuItem(rect, "Reset", true, host.ResetDemo, width, height);
            PaintTime(0);
            SetOpen(false);
            BringToFront();
        }

        public void BringToFront()
        {
            if (panel != null)
                panel.transform.SetAsLastSibling();
        }

        public void SetOpen(bool on)
        {
            open = on;
            if (panel != null)
                panel.SetActive(on);
            if (debugRow != null)
                debugRow.SetChecked(on);
        }

        public void Toggle()
        {
            SetOpen(!open);
        }

        public void PaintTime(int index)
        {
            for (int i = 0; i < timeRows.Length; i++)
            {
                if (timeRows[i] != null)
                    timeRows[i].SetChecked(i == index);
            }
        }

        public void PaintAuto(bool on)
        {
            if (autoRow != null)
                autoRow.SetChecked(on);
        }

        public void PaintAnyJump(bool on)
        {
            if (anyJumpRow != null)
                anyJumpRow.SetChecked(on);
        }

        void Fire()
        {
            if (host == null || eventDrop == null || host.EventCount == 0)
                return;
            host.FireEvent(eventDrop.value);
        }
    }
}
