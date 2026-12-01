using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Demo-only travel events. Live encounters stay untouched.
    public sealed class TravelDemoEvents
    {
        const int ChoiceSlots = 3;

        readonly TravelDemo host;
        readonly List<Piece> cargo = new List<Piece>();
        EventRow[] live = new EventRow[0];
        System.Random random = new System.Random(112);
        RectTransform card;
        GameObject[] choiceRoots;
        TextMeshProUGUI[] choiceLabels;
        TextMeshProUGUI[] hints;
        GameObject resultRoot;
        TextMeshProUGUI resultLabel;
        TextMeshProUGUI summaryLabel;
        int openIndex = -1;
        bool resolved;
        int coin;
        float secondsPerHour = 2.5f;
        float beatFirst = 4.5f;
        float beatEvery = 9f;
        float odds = 0.6f;
        float roadHours;
        float nextBeat = 4.5f;

        public TravelDemoEvents(TravelDemo demo)
        {
            host = demo;
        }

        public bool Auto { get; set; }

        public bool CardOpen
        {
            get { return card != null && card.gameObject.activeSelf; }
        }

        public int Count
        {
            get { return live.Length; }
        }

        public float SecondsPerRoadHour
        {
            get { return secondsPerHour; }
        }

        public void Load()
        {
            EconomyCatalog.EnsureLoaded();
            EventFile file = GameConfig.ReadFile<EventFile>("travel_events.json", "events", "choices");
            TuningFile tuning = GameConfig.ReadFile<TuningFile>(
                "travel_events_tuning.json",
                "clock", "eventOdds", "realSecondsPerRoadHour", "beatFirstHour", "beatEveryHours", "base");
            var kept = new List<EventRow>();
            if (file.events != null)
            {
                for (int i = 0; i < file.events.Length; i++)
                {
                    EventRow row = file.events[i];
                    if (row != null && row.status == "live")
                        kept.Add(row);
                }
            }

            live = kept.ToArray();
            if (tuning.clock != null)
            {
                if (tuning.clock.realSecondsPerRoadHour > 0f)
                    secondsPerHour = tuning.clock.realSecondsPerRoadHour;
                if (tuning.clock.beatFirstHour > 0f)
                    beatFirst = tuning.clock.beatFirstHour;
                if (tuning.clock.beatEveryHours > 0f)
                    beatEvery = tuning.clock.beatEveryHours;
            }

            if (tuning.eventOdds != null && tuning.eventOdds.@base > 0f)
                odds = tuning.eventOdds.@base;
            nextBeat = beatFirst;
        }

        public List<string> Labels()
        {
            var labels = new List<string>();
            for (int i = 0; i < live.Length; i++)
            {
                string title = string.IsNullOrEmpty(live[i].title) ? "" : live[i].title;
                labels.Add(live[i].id + " " + title);
            }

            return labels;
        }

        public void BuildCard(RectTransform canvas)
        {
            card = FrontUi.Box(canvas, "EventCard", new Vector2(760f, 520f));
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 38f);
            FrontUi.FrameSheet(card);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 24);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var width = card.gameObject.AddComponent<LayoutElement>();
            width.preferredWidth = 760f;

            TextMeshProUGUI title = Label(card, "Title", "", UiType.Header, FrontUi.Gold, TextAlignmentOptions.Center);
            title.textWrappingMode = TextWrappingModes.Normal;
            Prefer(title, 700f, 48f);
            TextMeshProUGUI scene = Label(card, "Scene", "", UiType.Body, UiType.Cream, TextAlignmentOptions.Center);
            scene.textWrappingMode = TextWrappingModes.Normal;
            Prefer(scene, 700f, 150f);
            titleLabel = title;
            sceneLabel = scene;

            choiceRoots = new GameObject[ChoiceSlots];
            choiceLabels = new TextMeshProUGUI[ChoiceSlots];
            hints = new TextMeshProUGUI[ChoiceSlots];
            for (int i = 0; i < ChoiceSlots; i++)
            {
                var root = FrontUi.Box(card, "Choice" + i, new Vector2(472f, 96f));
                var rootFit = root.gameObject.AddComponent<LayoutElement>();
                rootFit.preferredWidth = 472f;
                rootFit.minWidth = 200f;
                rootFit.preferredHeight = 96f;
                var column = root.gameObject.AddComponent<VerticalLayoutGroup>();
                column.spacing = 2f;
                column.childAlignment = TextAnchor.UpperCenter;
                column.childControlWidth = true;
                column.childControlHeight = true;
                column.childForceExpandWidth = false;
                column.childForceExpandHeight = false;
                int captured = i;
                choiceLabels[i] = Plate(root, "Choice", delegate { Choose(captured); }, 472f, 56f);
                hints[i] = Label(root, "Hint", "", UiType.Small, UiType.Cream, TextAlignmentOptions.Center);
                Prefer(hints[i], 472f, 32f);
                choiceRoots[i] = root.gameObject;
            }

            resultRoot = FrontUi.Box(card, "Result", new Vector2(700f, 220f)).gameObject;
            var resultRect = resultRoot.GetComponent<RectTransform>();
            var resultFit = resultRoot.AddComponent<LayoutElement>();
            resultFit.preferredWidth = 700f;
            resultFit.preferredHeight = 220f;
            var resultColumn = resultRoot.AddComponent<VerticalLayoutGroup>();
            resultColumn.spacing = 8f;
            resultColumn.childAlignment = TextAnchor.UpperCenter;
            resultColumn.childControlWidth = true;
            resultColumn.childControlHeight = true;
            resultColumn.childForceExpandWidth = false;
            resultColumn.childForceExpandHeight = false;
            resultLabel = Label(resultRect, "ResultText", "", UiType.Body, UiType.Cream, TextAlignmentOptions.Center);
            resultLabel.textWrappingMode = TextWrappingModes.Normal;
            Prefer(resultLabel, 700f, 110f);
            summaryLabel = Label(resultRect, "Summary", "", UiType.Small, FrontUi.Gold, TextAlignmentOptions.Center);
            summaryLabel.textWrappingMode = TextWrappingModes.Normal;
            Prefer(summaryLabel, 700f, 36f);
            Plate(resultRect, "Continue", Continue, 472f, 56f);
            resultRoot.SetActive(false);
            Transform edge = card.Find("Edge");
            if (edge != null)
                edge.SetAsLastSibling();
            card.gameObject.SetActive(false);
        }

        static TextMeshProUGUI Plate(RectTransform parent, string caption, UnityAction action, float width, float height)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = 200f;
            element.preferredHeight = height;
            element.minHeight = 56f;
            TextMeshProUGUI text = Label(go.GetComponent<RectTransform>(), "Text", caption, 26f, ButtonSkin.LabelNormal, TextAlignmentOptions.Center);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 4f);
            textRect.offsetMax = new Vector2(-16f, -4f);
            text.raycastTarget = false;
            if (action != null)
                button.onClick.AddListener(action);
            ButtonSkin.ApplyCompact(button);
            ButtonSkin.Fit(button);
            return text;
        }

        TextMeshProUGUI titleLabel;
        TextMeshProUGUI sceneLabel;

        public void TickTravel(float dt, bool moving, string terrain)
        {
            if (dt > 0f)
                Decay(dt);
            if (!moving || dt <= 0f || beatEvery <= 0f)
                return;
            roadHours += dt / secondsPerHour;
            int guard = 0;
            while (roadHours + 0.0001f >= nextBeat && guard < 24)
            {
                guard++;
                nextBeat += beatEvery;
                if (!Auto || CardOpen || random == null || odds <= 0f)
                    continue;
                if (random.NextDouble() < odds)
                    ShowRandom(terrain);
            }
        }

        public void ShowRandom(string terrain)
        {
            int index = Draw(terrain);
            if (index >= 0)
                Show(index);
        }

        public void ShowAt(int index)
        {
            if (index < 0 || index >= live.Length)
                return;
            Show(index);
        }

        public bool AddRandom()
        {
            EconomyCatalog.EnsureLoaded();
            int used = Used();
            var fits = new List<GoodId>();
            Array values = Enum.GetValues(typeof(GoodId));
            for (int i = 0; i < values.Length; i++)
            {
                GoodId good = (GoodId)values.GetValue(i);
                if (!CargoGood(good))
                    continue;
                int space = EconomyCatalog.Space(good);
                if (used + space <= host.CargoSpace)
                    fits.Add(good);
            }

            if (fits.Count == 0)
            {
                host.Notice = "Hold full";
                return false;
            }

            if (random == null)
                random = new System.Random(112);
            GoodId pick = fits[random.Next(fits.Count)];
            cargo.Add(new Piece { Good = pick, Integrity = 1f });
            if (host.Notice == "Hold full")
                host.Notice = "";
            return true;
        }

        public void ClearCargo()
        {
            cargo.Clear();
            if (host.Notice == "Hold full")
                host.Notice = "";
        }

        public void SeedCargo(int seed, int count)
        {
            random = new System.Random(seed);
            cargo.Clear();
            coin = 0;
            host.Notice = "";
            Hide();
            for (int i = 0; i < count; i++)
                AddRandom();
            host.Notice = "";
        }

        public void ResetState()
        {
            cargo.Clear();
            coin = 0;
            host.Notice = "";
            Hide();
            roadHours = 0f;
            nextBeat = beatFirst;
        }

        public int Coin
        {
            get { return coin; }
        }

        public int CargoUsed
        {
            get { return Used(); }
        }

        public string CargoLine()
        {
            if (cargo.Count == 0)
                return "";
            var labels = new List<string>();
            var counts = new List<int>();
            for (int i = 0; i < cargo.Count; i++)
            {
                int percent = Mathf.Clamp(Mathf.RoundToInt(cargo[i].Integrity * 100f), 0, 100);
                string name = EconomyCatalog.GoodName(cargo[i].Good);
                string label = percent < 100 ? name + " (" + percent + "%)" : name;
                int found = -1;
                for (int g = 0; g < labels.Count; g++)
                {
                    if (labels[g] == label)
                    {
                        found = g;
                        break;
                    }
                }

                if (found >= 0)
                    counts[found]++;
                else
                {
                    labels.Add(label);
                    counts.Add(1);
                }
            }

            var text = new StringBuilder();
            for (int g = 0; g < labels.Count; g++)
            {
                if (g > 0)
                    text.Append(", ");
                text.Append(counts[g]);
                text.Append(' ');
                text.Append(labels[g]);
            }

            return text.ToString();
        }

        void Show(int index)
        {
            if (card == null || index < 0 || index >= live.Length)
                return;
            openIndex = index;
            resolved = false;
            EventRow row = live[index];
            if (titleLabel != null)
                titleLabel.text = Fill(row.title);
            if (sceneLabel != null)
                sceneLabel.text = Fill(row.scene);
            int count = row.choices == null ? 0 : Mathf.Min(ChoiceSlots, row.choices.Length);
            for (int i = 0; i < ChoiceSlots; i++)
            {
                bool on = i < count && row.choices[i] != null;
                if (choiceRoots[i] != null)
                    choiceRoots[i].SetActive(on);
                if (!on)
                    continue;
                if (choiceLabels[i] != null)
                    choiceLabels[i].text = Fill(row.choices[i].label);
                hints[i].text = Fill(row.choices[i].hint);
            }

            if (resultRoot != null)
                resultRoot.SetActive(false);
            card.gameObject.SetActive(true);
            card.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        void Choose(int index)
        {
            if (resolved || openIndex < 0 || openIndex >= live.Length)
                return;
            EventRow row = live[openIndex];
            if (row.choices == null || index < 0 || index >= row.choices.Length)
                return;
            Outcome outcome = Roll(row.choices[index]);
            string resultText = outcome == null ? "" : Fill(outcome.result);
            string summary = outcome == null || outcome.effects == null ? "" : Apply(outcome.effects);
            string title = Fill(row.title);
            if (string.IsNullOrEmpty(summary))
                host.LogRoad(title);
            else
                host.LogRoad(title + ": " + summary);
            for (int i = 0; i < ChoiceSlots; i++)
            {
                if (choiceRoots[i] != null)
                    choiceRoots[i].SetActive(false);
            }

            if (resultRoot != null)
                resultRoot.SetActive(true);
            if (resultLabel != null)
                resultLabel.text = resultText;
            if (summaryLabel != null)
                summaryLabel.text = summary;
            resolved = true;
            if (card != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        public void Continue()
        {
            Hide();
        }

        void Hide()
        {
            resolved = false;
            openIndex = -1;
            if (card != null)
                card.gameObject.SetActive(false);
        }

        int Draw(string terrain)
        {
            var pool = new List<int>();
            for (int i = 0; i < live.Length; i++)
            {
                if (Matches(live[i], terrain))
                    pool.Add(i);
            }

            if (pool.Count == 0)
            {
                for (int i = 0; i < live.Length; i++)
                    pool.Add(i);
            }

            if (pool.Count == 0)
                return -1;
            if (random == null)
                random = new System.Random(112);
            return pool[random.Next(pool.Count)];
        }

        static bool Matches(EventRow row, string terrain)
        {
            if (row == null || row.draw == null || row.draw.biomes == null)
                return false;
            for (int i = 0; i < row.draw.biomes.Length; i++)
            {
                string biome = row.draw.biomes[i];
                if (biome == "any" || biome == terrain)
                    return true;
            }

            return false;
        }

        Outcome Roll(Choice choice)
        {
            if (choice == null || choice.outcomes == null || choice.outcomes.Length == 0)
                return null;
            float sum = 0f;
            for (int i = 0; i < choice.outcomes.Length; i++)
            {
                Outcome outcome = choice.outcomes[i];
                if (outcome != null && outcome.weight > 0f)
                    sum += outcome.weight;
            }

            if (sum <= 0f)
                return choice.outcomes[0];
            if (random == null)
                random = new System.Random(112);
            double roll = random.NextDouble() * sum;
            float acc = 0f;
            Outcome last = choice.outcomes[0];
            for (int i = 0; i < choice.outcomes.Length; i++)
            {
                Outcome outcome = choice.outcomes[i];
                if (outcome == null || outcome.weight <= 0f)
                    continue;
                last = outcome;
                acc += outcome.weight;
                if (roll < acc)
                    return outcome;
            }

            return last;
        }

        string Apply(Effects effects)
        {
            EconomyCatalog.EnsureLoaded();
            var notes = new List<string>();
            if (effects.camp)
            {
                host.SetPace(0);
                notes.Add("Camp");
            }

            if (effects.delayHours != 0f)
            {
                host.ShiftClock(effects.delayHours);
                host.DrainForHours(effects.delayHours);
                notes.Add(Signed(effects.delayHours, " h"));
            }

            if (effects.shortcutHours != 0f)
            {
                host.ShiftClock(-effects.shortcutHours);
                notes.Add(Signed(-effects.shortcutHours, " h"));
            }

            if (effects.waterDays != 0f && host.FullBarDays > 0f)
            {
                host.Water += effects.waterDays / host.FullBarDays;
                notes.Add(Signed(effects.waterDays, " day water"));
            }

            if (effects.rationDays != 0f && host.FullBarDays > 0f)
            {
                host.Food += effects.rationDays / host.FullBarDays;
                notes.Add(Signed(effects.rationDays, " day food"));
            }

            if (effects.waterLitres != 0f && host.FullWaterLitres > 0f)
            {
                host.Water += effects.waterLitres / host.FullWaterLitres;
                notes.Add(Signed(effects.waterLitres, " L water"));
            }

            if (effects.rationKg != 0f && host.FullRationKg > 0f)
            {
                host.Food += effects.rationKg / host.FullRationKg;
                notes.Add(Signed(effects.rationKg, " kg food"));
            }

            if (effects.fillKit)
            {
                host.Food = 1f;
                host.Water = 1f;
                notes.Add("kit full");
            }

            if (effects.coin != 0)
            {
                coin += effects.coin;
                notes.Add(Signed(effects.coin, " coin"));
            }

            if (effects.ageDays != 0f)
            {
                Age(effects.ageDays);
                notes.Add("aged " + Num(effects.ageDays) + " day");
            }

            if (effects.cargo != null)
            {
                for (int i = 0; i < effects.cargo.Length; i++)
                {
                    if (effects.cargo[i] != null)
                        ApplyOp(effects.cargo[i], notes);
                }
            }

            return string.Join(", ", notes.ToArray());
        }

        void ApplyOp(CargoOp op, List<string> notes)
        {
            string select = op.select ?? "";
            if (op.units > 0)
            {
                GoodId good;
                if (select != "good" || !TryGood(op.good, out good))
                    return;
                int added = 0;
                bool paid = false;
                for (int i = 0; i < op.units; i++)
                {
                    if (!RoomFor(good))
                    {
                        if (!paid && op.fallbackCoin != 0)
                        {
                            coin += op.fallbackCoin;
                            notes.Add(Signed(op.fallbackCoin, " coin"));
                            paid = true;
                        }

                        break;
                    }

                    cargo.Add(new Piece { Good = good, Integrity = 1f });
                    added++;
                }

                if (added > 0)
                    notes.Add("+" + added + " " + EconomyCatalog.GoodName(good));
                return;
            }

            if (op.units < 0)
            {
                int lose = -op.units;
                var counts = new int[WorldIds.GoodCount];
                int removed = 0;
                if (select == "all" || select == "food")
                {
                    List<int> targets = Targets(op);
                    targets.Sort();
                    for (int i = targets.Count - 1; i >= 0; i--)
                    {
                        int index = targets[i];
                        counts[(int)cargo[index].Good]++;
                        cargo.RemoveAt(index);
                        removed++;
                    }
                }
                else
                {
                    for (int n = 0; n < lose; n++)
                    {
                        List<int> targets = Targets(op);
                        if (targets.Count == 0)
                            break;
                        int index = targets[0];
                        counts[(int)cargo[index].Good]++;
                        cargo.RemoveAt(index);
                        removed++;
                    }
                }

                NoteCounts(notes, counts, false);
                if (removed == 0 && op.fallbackCoin != 0)
                {
                    coin -= op.fallbackCoin;
                    notes.Add(Signed(-op.fallbackCoin, " coin"));
                }
            }

            if (op.integrityHit > 0f)
                Damage(op, notes);
        }

        void Damage(CargoOp op, List<string> notes)
        {
            List<int> targets = Targets(op);
            targets.Sort();
            var ruined = new int[WorldIds.GoodCount];
            var buckets = new List<Bucket>();
            for (int n = targets.Count - 1; n >= 0; n--)
            {
                int index = targets[n];
                if (index < 0 || index >= cargo.Count)
                    continue;
                Piece piece = cargo[index];
                piece.Integrity -= op.integrityHit;
                if (piece.Integrity <= 0.001f)
                {
                    ruined[(int)piece.Good]++;
                    cargo.RemoveAt(index);
                    continue;
                }

                if (piece.Integrity > 1f)
                    piece.Integrity = 1f;
                cargo[index] = piece;
                int percent = Mathf.Clamp(Mathf.RoundToInt(piece.Integrity * 100f), 0, 100);
                if (percent >= 100)
                    continue;
                Bump(buckets, EconomyCatalog.GoodName(piece.Good) + " " + percent + "%");
            }

            NoteCounts(notes, ruined, false);
            for (int i = 0; i < buckets.Count; i++)
            {
                string count = buckets[i].Count > 1 ? buckets[i].Count + " " : "";
                notes.Add(count + buckets[i].Label);
            }
        }

        List<int> Targets(CargoOp op)
        {
            var indexes = new List<int>();
            string select = op.select ?? "";
            if (select == "all")
            {
                for (int i = 0; i < cargo.Count; i++)
                    indexes.Add(i);
                return indexes;
            }

            if (select == "food")
            {
                for (int i = 0; i < cargo.Count; i++)
                {
                    if (EconomyCatalog.DecayOf(cargo[i].Good) > 0f)
                        indexes.Add(i);
                }

                return indexes;
            }

            if (select == "good")
            {
                GoodId good;
                if (!TryGood(op.good, out good))
                    return indexes;
                for (int i = 0; i < cargo.Count; i++)
                {
                    if (cargo[i].Good == good)
                        indexes.Add(i);
                }

                return indexes;
            }

            if (select == "random")
            {
                if (cargo.Count == 0)
                    return indexes;
                if (random == null)
                    random = new System.Random(112);
                indexes.Add(random.Next(cargo.Count));
                return indexes;
            }

            if (select == "heaviest" || select == "mostValuable")
            {
                int best = -1;
                int score = int.MinValue;
                for (int i = 0; i < cargo.Count; i++)
                {
                    int value = select == "heaviest"
                        ? EconomyCatalog.Weight(cargo[i].Good)
                        : EconomyCatalog.BasePrice(cargo[i].Good);
                    if (value > score)
                    {
                        score = value;
                        best = i;
                    }
                }

                if (best >= 0)
                    indexes.Add(best);
            }

            return indexes;
        }

        void Decay(float dt)
        {
            float hours = dt / secondsPerHour;
            if (hours <= 0f)
                return;
            for (int i = cargo.Count - 1; i >= 0; i--)
            {
                float rate = EconomyCatalog.DecayOf(cargo[i].Good);
                if (rate <= 0f)
                    continue;
                Piece piece = cargo[i];
                piece.Integrity -= rate / 24f * hours;
                if (piece.Integrity <= 0.001f)
                    cargo.RemoveAt(i);
                else
                    cargo[i] = piece;
            }
        }

        void Age(float days)
        {
            for (int i = cargo.Count - 1; i >= 0; i--)
            {
                float rate = EconomyCatalog.DecayOf(cargo[i].Good);
                if (rate <= 0f)
                    continue;
                Piece piece = cargo[i];
                piece.Integrity -= rate * days;
                if (piece.Integrity <= 0.001f)
                    cargo.RemoveAt(i);
                else
                    cargo[i] = piece;
            }
        }

        int Used()
        {
            int used = 0;
            for (int i = 0; i < cargo.Count; i++)
                used += EconomyCatalog.Space(cargo[i].Good);
            return used;
        }

        bool RoomFor(GoodId good)
        {
            int space = EconomyCatalog.Space(good);
            return space > 0 && Used() + space <= host.CargoSpace;
        }

        static bool CargoGood(GoodId good)
        {
            return good != GoodId.Water && good != GoodId.Rations && good != GoodId.SeaWater
                && EconomyCatalog.Space(good) > 0;
        }

        static bool TryGood(string name, out GoodId good)
        {
            good = default;
            if (string.IsNullOrEmpty(name))
                return false;
            if (Enum.TryParse(name, false, out good))
                return true;
            if (name == "LurkthornFlesh")
                return Enum.TryParse("TigerCactusFlesh", false, out good);
            return false;
        }

        string Fill(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            string origin = host.OriginName();
            string dest = host.DestName();
            text = text.Replace("{mount}", "thrask");
            text = text.Replace("{origin}", string.IsNullOrEmpty(origin) ? "the last post" : origin);
            text = text.Replace("{dest}", string.IsNullOrEmpty(dest) ? "the next post" : dest);
            text = text.Replace("{good}", "goods");
            text = text.Replace("{place}", "a settlement");
            return text;
        }

        static void NoteCounts(List<string> notes, int[] counts, bool gain)
        {
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] <= 0)
                    continue;
                string sign = gain ? "+" : "\u2212";
                notes.Add(sign + counts[i] + " " + EconomyCatalog.GoodName((GoodId)i));
            }
        }

        static void Bump(List<Bucket> buckets, string label)
        {
            for (int i = 0; i < buckets.Count; i++)
            {
                if (buckets[i].Label != label)
                    continue;
                Bucket bucket = buckets[i];
                bucket.Count++;
                buckets[i] = bucket;
                return;
            }

            buckets.Add(new Bucket { Label = label, Count = 1 });
        }

        static string Signed(float value, string suffix)
        {
            if (value > 0f)
                return "+" + Num(value) + suffix;
            if (value < 0f)
                return "\u2212" + Num(value) + suffix;
            return "";
        }

        static string Num(float value)
        {
            float abs = Mathf.Abs(value);
            if (Mathf.Abs(abs - Mathf.Round(abs)) < 0.001f)
                return Mathf.RoundToInt(abs).ToString(CultureInfo.InvariantCulture);
            return abs.ToString("0.##", CultureInfo.InvariantCulture);
        }

        static TextMeshProUGUI Label(RectTransform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
        {
            var rect = FrontUi.Box(parent, name, new Vector2(40f, 28f));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = FrontArt.Regular();
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        static void Prefer(TextMeshProUGUI label, float width, float height)
        {
            var fit = label.rectTransform.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.preferredHeight = height;
        }

        struct Piece
        {
            public GoodId Good;
            public float Integrity;
        }

        struct Bucket
        {
            public string Label;
            public int Count;
        }

        [Serializable]
        class EventFile
        {
            public EventRow[] events;
        }

        [Serializable]
        class EventRow
        {
            public string id;
            public string status;
            public string title;
            public string scene;
            public BiomeDraw draw;
            public Choice[] choices;
        }

        [Serializable]
        class BiomeDraw
        {
            public string[] biomes;
        }

        [Serializable]
        class Choice
        {
            public string label;
            public string hint;
            public Outcome[] outcomes;
        }

        [Serializable]
        class Outcome
        {
            public float weight;
            public string tone;
            public string result;
            public Effects effects;
        }

        [Serializable]
        class Effects
        {
            public float waterDays;
            public float rationDays;
            public float waterLitres;
            public float rationKg;
            public bool fillKit;
            public bool camp;
            public float delayHours;
            public float shortcutHours;
            public int coin;
            public float ageDays;
            public CargoOp[] cargo;
        }

        [Serializable]
        class CargoOp
        {
            public string select;
            public string good;
            public int units;
            public float integrityHit;
            public int fallbackCoin;
        }

        [Serializable]
        class TuningFile
        {
            public Clock clock;
            public Odds eventOdds;
        }

        [Serializable]
        class Clock
        {
            public float realSecondsPerRoadHour;
            public float beatFirstHour;
            public float beatEveryHours;
        }

        [Serializable]
        class Odds
        {
            public float @base;
        }
    }
}
