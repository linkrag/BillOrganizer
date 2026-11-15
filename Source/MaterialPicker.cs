using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BillOrganizer
{
    /// <summary>Several-material choice shared by the recipe detail and the queue card: labels, normalisation, right-click helper.</summary>
    public static class Mats
    {
        /// <summary>"Any", "None", "Steel", "Steel, Plasteel" or "Steel + 2". <paramref name="picked"/> null = any material.</summary>
        public static string Label(List<ThingDef> picked)
        {
            if (picked == null) return "BO_MatAny".Translate();
            if (picked.Count == 0) return "BO_MatNone".Translate();
            if (picked.Count == 1) return picked[0].LabelCap;
            if (picked.Count == 2) return picked[0].LabelCap + ", " + picked[1].LabelCap;
            return "BO_MatPlus".Translate(picked[0].LabelCap, picked.Count - 1);
        }

        /// <summary>
        /// The set as the detail keeps it: null when every candidate is picked (that is "any": the default filter), otherwise the picked
        /// ones in the candidates' order (empty = none).
        /// </summary>
        public static List<ThingDef> Normalize(ICollection<ThingDef> set, List<ThingDef> candidates)
        {
            if (set == null || candidates.All(set.Contains)) return null;
            return candidates.Where(set.Contains).ToList();
        }

        /// <summary>
        /// True on a right press over <paramref name="r"/>, and the event is used. Call it BEFORE the chip's own button: Widgets.ButtonInvisible
        /// (GUI.Button) answers every mouse button, so without this a right click would also open the one-material menu.
        /// </summary>
        public static bool RightClicked(Rect r)
        {
            Event ev = Event.current;
            if (ev.type != EventType.MouseDown || ev.button != 1 || !Mouse.IsOver(r)) return false;
            ev.Use();
            return true;
        }
    }

    /// <summary>
    /// Small popup with one checkbox per material (stock on the right) and All / None / Default. Every click applies at once through
    /// <c>onChange</c>, so the chip and the "can make" line follow live; a click outside closes it (FloatMenu layer, above our windows
    /// and the vanilla bill dialog).
    /// </summary>
    public class Window_MaterialPicker : Window
    {
        const float RowH = 24f, Wd = 290f, FootH = 30f, HeadH = 24f;
        const int MaxRows = 12;

        readonly List<ThingDef> candidates;
        readonly HashSet<ThingDef> set;
        readonly HashSet<ThingDef> defaults;
        readonly Func<ThingDef, int> stock;
        readonly Action<HashSet<ThingDef>> onChange;
        readonly object target;
        Vector2 scroll;

        // the click outside that closes the popup reaches the chip in the same event: a right click on the same chip only closes it
        static object lastClosedTarget;
        static int lastClosedFrame = -10;

        public override Vector2 InitialSize =>
            new Vector2(Wd, HeadH + Mathf.Min(candidates.Count, MaxRows) * RowH + 6f + FootH + Margin * 2f);

        protected override float Margin => 10f;

        Window_MaterialPicker(List<ThingDef> candidates, IEnumerable<ThingDef> picked, IEnumerable<ThingDef> defaults,
            Func<ThingDef, int> stock, Action<HashSet<ThingDef>> onChange, object target)
        {
            this.stock = stock ?? (_ => -1);
            this.candidates = candidates.OrderByDescending(d => this.stock(d)).ThenBy(d => d.label).ToList();
            set = new HashSet<ThingDef>(picked ?? candidates);
            this.defaults = new HashSet<ThingDef>(defaults ?? candidates);
            this.onChange = onChange;
            this.target = target;
            layer = WindowLayer.Super;
            closeOnClickedOutside = true;
            closeOnCancel = true;
            doCloseX = false;
            doCloseButton = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            forcePause = false;
            onlyOneOfTypeAllowed = true;
            drawShadow = true;
            soundAppear = SoundDefOf.FloatMenu_Open;
        }

        /// <summary>
        /// Opens the popup next to the mouse. <paramref name="picked"/> null = every candidate. Does nothing when this same chip's popup was
        /// just closed by this very click (right click on the chip again = close).
        /// </summary>
        public static void Open(object target, List<ThingDef> candidates, IEnumerable<ThingDef> picked, IEnumerable<ThingDef> defaults,
            Func<ThingDef, int> stock, Action<HashSet<ThingDef>> onChange)
        {
            if (candidates == null || candidates.Count == 0) return;
            if (target != null && Equals(lastClosedTarget, target) && Time.frameCount - lastClosedFrame <= 1) return;
            Window_MaterialPicker open = Find.WindowStack.WindowOfType<Window_MaterialPicker>();
            if (open != null)
            {
                bool same = Equals(open.target, target);
                open.Close(false);
                if (same) return;
            }
            Find.WindowStack.Add(new Window_MaterialPicker(candidates, picked, defaults, stock, onChange, target));
        }

        protected override void SetInitialSizeAndPosition()
        {
            Vector2 size = InitialSize;
            Vector2 mouse = UI.MousePositionOnUIInverted;
            float x = Mathf.Clamp(mouse.x + 4f, 0f, UI.screenWidth - size.x);
            float y = Mathf.Clamp(mouse.y + 4f, 0f, UI.screenHeight - size.y);
            windowRect = new Rect(x, y, size.x, size.y).Rounded();
        }

        public override void PostClose()
        {
            base.PostClose();
            lastClosedTarget = target;
            lastClosedFrame = Time.frameCount;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Verse.Text.Font = GameFont.Small;
            int picked = candidates.Count(set.Contains);
            Ui.Text_(new Rect(0f, 0f, inRect.width, HeadH - 2f),
                "BO_MatTipHead".Translate() + " (" + picked + "/" + candidates.Count + ")", picked == 0 ? Ui.Bad : Ui.Dim);

            var outR = new Rect(0f, HeadH, inRect.width, inRect.height - HeadH - FootH - 6f);
            var view = new Rect(0f, 0f, outR.width - (candidates.Count > MaxRows ? 16f : 0f), candidates.Count * RowH);
            Widgets.BeginScrollView(outR, ref scroll, view);
            for (int i = 0; i < candidates.Count; i++)
            {
                ThingDef d = candidates[i];
                var row = new Rect(0f, i * RowH, view.width, RowH);
                bool on = set.Contains(d);
                if (Mouse.IsOver(row)) Ui.Box(row, Ui.Hover);
                Widgets.CheckboxDraw(row.x + 2f, row.y + 2f, on, false, 20f);
                Widgets.ThingIcon(new Rect(row.x + 28f, row.y + 3f, 18f, 18f), d);
                int have = stock(d);
                string count = have >= 0 ? Ui.Thousands(have) : "";
                Verse.Text.Font = GameFont.Small;
                float cw = count.Length > 0 ? Verse.Text.CalcSize(count).x + 4f : 0f;
                Ui.TextFit(new Rect(row.x + 52f, row.y, row.width - 52f - cw - 4f, RowH), d.LabelCap, on ? Color.white : Ui.Dim);
                if (cw > 0f) Ui.Text_(new Rect(row.xMax - cw - 2f, row.y, cw, RowH), count, have > 0 ? Ui.Dim : Ui.Faint, TextAnchor.MiddleRight);
                if (Widgets.ButtonInvisible(row))
                {
                    if (on) set.Remove(d); else set.Add(d);
                    (on ? SoundDefOf.Checkbox_TurnedOff : SoundDefOf.Checkbox_TurnedOn).PlayOneShotOnCamera();
                    Changed();
                }
            }
            Widgets.EndScrollView();

            float bw = (inRect.width - 8f) / 3f, by = inRect.height - FootH + 2f;
            if (Ui.Chip(new Rect(0f, by, bw, FootH - 4f), "BO_MatAllBtn".Translate(), picked == candidates.Count))
            { set.Clear(); set.UnionWith(candidates); Changed(); }
            if (Ui.Chip(new Rect(bw + 4f, by, bw, FootH - 4f), "BO_MatNoneBtn".Translate(), picked == 0))
            { set.Clear(); Changed(); }
            bool isDefault = candidates.All(c => set.Contains(c) == defaults.Contains(c));
            if (Ui.Chip(new Rect((bw + 4f) * 2f, by, bw, FootH - 4f), "BO_MatDefaultBtn".Translate(), isDefault))
            { set.Clear(); set.UnionWith(candidates.Where(defaults.Contains)); Changed(); }
        }

        void Changed()
        {
            try { onChange?.Invoke(new HashSet<ThingDef>(set)); }
            catch (Exception ex) { Log.Warning("[BillOrganizer] Could not apply the materials: " + ex.Message); }
        }
    }
}
