using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BillOrganizer
{
    /// <summary>One ingredient line of a recipe that offers a choice (fine meal: "Protein", "Vegetarian") and the choices it takes.</summary>
    public class ChoiceLine
    {
        public string label;
        public HashSet<ThingDef> defs = new HashSet<ThingDef>();
    }

    /// <summary>Material / ingredient choice shared by the recipe detail and the queue card: labels, normalisation, right-click helper.</summary>
    public static class Mats
    {
        /// <summary>"Pork, Celery, Rice +12": at most <paramref name="cap"/> names, the rest as a count (long lists filled the screen).</summary>
        public static string List(IEnumerable<ThingDef> defs, int cap = 10)
        {
            List<ThingDef> l = defs.ToList();
            string s = string.Join(", ", l.Take(cap).Select(d => d.LabelCap.ToString()));
            return l.Count > cap ? s + " +" + (l.Count - cap) : s;
        }

        /// <summary>
        /// What the lines restrict: the allowed choices of every line that does NOT allow exactly its default (fine meal with only pork
        /// in the meat line and every vegetable: [Pork]). Empty when every line is at its default.
        /// </summary>
        public static List<ThingDef> Restricted(List<ChoiceLine> lines, ICollection<ThingDef> allowed, Func<ThingDef, bool> isDefault)
        {
            var res = new List<ThingDef>();
            foreach (ChoiceLine l in lines)
            {
                bool atDefault = l.defs.All(d => allowed.Contains(d) == isDefault(d));
                if (atDefault) continue;
                foreach (ThingDef d in l.defs) if (allowed.Contains(d) && !res.Contains(d)) res.Add(d);
            }
            return res;
        }

        /// <summary>One line per ingredient line: "Protein: Pork" / "Vegetarian: any (default)" / "...: none".</summary>
        public static string LinesTip(List<ChoiceLine> lines, ICollection<ThingDef> allowed, Func<ThingDef, bool> isDefault)
        {
            var sb = new System.Text.StringBuilder();
            foreach (ChoiceLine l in lines)
            {
                List<ThingDef> on = l.defs.Where(allowed.Contains).ToList();
                bool atDefault = l.defs.All(d => allowed.Contains(d) == isDefault(d));
                string v = atDefault ? "BO_IngLineAny".Translate().ToString() : on.Count == 0 ? "BO_MatNone".Translate().ToString() : List(on);
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(l.label.CapitalizeFirst()).Append(": ").Append(v);
            }
            return sb.ToString();
        }

        /// <summary>"Any", "None", "Steel", "Steel, Plasteel" or "Steel + 2". <paramref name="picked"/> null = any.</summary>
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
        /// (GUI.Button) answers every mouse button, so without this a right click would also run the left-click action.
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
    /// Compact popup for the materials (or ingredients) of a bill, in two modes:
    /// - single (left click): "Any (default)" on top, one row per choice with icon and stock; a click picks it and closes.
    ///   "Several..." in the footer switches to the multi mode in place;
    /// - multi (right click, or "Several..."): one checkbox per choice and All / None / Default; every click applies at once.
    /// Long lists (meals, drugs: 100+ ingredients) get a search box and category headers (a header click toggles its group).
    /// A click outside closes it (FloatMenu layer, above our windows and the vanilla bill dialog).
    /// </summary>
    public class Window_MaterialPicker : Window
    {
        const float RowH = 24f, Wd = 300f, FootH = 30f, HeadH = 24f, SearchH = 28f;
        const int MaxRows = 14, SearchFrom = 12;

        readonly string title;
        readonly List<ThingDef> candidates;
        readonly HashSet<ThingDef> set, defaults;
        readonly Func<ThingDef, int> stock;
        readonly Action<HashSet<ThingDef>> onChange;
        readonly object target;
        readonly bool grouped, searchable;
        /// <summary>Ingredient lines of the recipe (each = the choices it takes), when there are 2+: a single pick narrows only its line.</summary>
        readonly List<HashSet<ThingDef>> lines;
        readonly Dictionary<ThingDef, string> groupOf = new Dictionary<ThingDef, string>();
        bool multi;
        string search = "";
        bool focusSearch = true;
        Vector2 scroll;

        // the click outside that closes the popup reaches the chip in the same event: a click on the same chip only closes it
        /// <summary>Collapsed group headers (by label), kept for the session so "Meat" stays folded on every meal bill.</summary>
        static readonly HashSet<string> collapsed = new HashSet<string>();

        static object lastClosedTarget;
        static int lastClosedFrame = -10;
        static float lastClosedTime = -10f;

        int RowCount
        {
            get
            {
                int groups = grouped ? candidates.Select(d => groupOf[d]).Distinct().Count() : 0;
                return candidates.Count + groups + 1; // +1: "Any (default)" of the single mode
            }
        }

        public override Vector2 InitialSize =>
            new Vector2(Wd, HeadH + (searchable ? SearchH : 0f) + Mathf.Min(RowCount, MaxRows) * RowH + 6f + FootH + Margin * 2f);

        protected override float Margin => 10f;

        Window_MaterialPicker(string title, List<ThingDef> candidates, IEnumerable<ThingDef> picked, IEnumerable<ThingDef> defaults,
            Func<ThingDef, int> stock, Action<HashSet<ThingDef>> onChange, object target, bool multi, List<HashSet<ThingDef>> lines)
        {
            this.lines = lines != null && lines.Count > 1 ? lines : null;
            this.title = title;
            this.stock = stock ?? (_ => -1);
            foreach (ThingDef d in candidates) groupOf[d] = d.FirstThingCategory?.LabelCap.ToString() ?? "";
            searchable = candidates.Count > SearchFrom;
            grouped = searchable && groupOf.Values.Distinct().Count() > 1;
            // groups by total stock (what you have first), inside a group by stock then name
            Dictionary<string, int> groupStock = grouped
                ? candidates.GroupBy(d => groupOf[d]).ToDictionary(g => g.Key, g => g.Sum(d => Mathf.Max(this.stock(d), 0)))
                : null;
            this.candidates = candidates
                .OrderByDescending(d => grouped ? groupStock[groupOf[d]] : 0).ThenBy(d => grouped ? groupOf[d] : "")
                .ThenByDescending(d => this.stock(d)).ThenBy(d => d.label).ToList();
            set = new HashSet<ThingDef>(picked ?? candidates);
            this.defaults = new HashSet<ThingDef>(defaults ?? candidates);
            this.onChange = onChange;
            this.target = target;
            this.multi = multi;
            layer = WindowLayer.Super;
            closeOnClickedOutside = true;
            closeOnCancel = true;
            doCloseX = false;
            doCloseButton = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = true; // the search box takes letters: WASD must not pan the map behind it (the bill tab does not block it)
            forcePause = false;
            onlyOneOfTypeAllowed = true;
            drawShadow = true;
            soundAppear = SoundDefOf.FloatMenu_Open;
        }

        /// <summary>
        /// Opens the popup next to the mouse. <paramref name="picked"/> null = every candidate; <paramref name="defaults"/> = what "Any
        /// (default)" / "Default" restore. <paramref name="lines"/>: the recipe's ingredient lines (null for materials), so a single pick of
        /// rice in a fine meal keeps the meat line. Does nothing when this same chip's popup was just closed by this very click (click again =
        /// close): the click outside closes it on MouseDown, the right click reopens on that same MouseDown and the left click (GUI.Button) on
        /// the MouseUp a few frames later.
        /// </summary>
        public static void Open(object target, string title, List<ThingDef> candidates, IEnumerable<ThingDef> picked, IEnumerable<ThingDef> defaults,
            Func<ThingDef, int> stock, Action<HashSet<ThingDef>> onChange, bool multi, List<HashSet<ThingDef>> lines = null)
        {
            if (candidates == null || candidates.Count == 0) return;
            if (target != null && Equals(lastClosedTarget, target)
                && (Time.frameCount - lastClosedFrame <= 1
                    || (Event.current != null && Event.current.type == EventType.MouseUp && Time.realtimeSinceStartup - lastClosedTime < 0.6f)))
            {
                lastClosedTarget = null; // only this one click
                return;
            }
            Window_MaterialPicker open = Find.WindowStack.WindowOfType<Window_MaterialPicker>();
            if (open != null)
            {
                bool same = Equals(open.target, target);
                open.Close(false);
                if (same) return;
            }
            Find.WindowStack.Add(new Window_MaterialPicker(title, candidates, picked, defaults, stock, onChange, target, multi, lines));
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
            lastClosedTime = Time.realtimeSinceStartup;
        }

        bool IsDefaultSet => candidates.All(c => set.Contains(c) == defaults.Contains(c));

        List<ThingDef> Visible()
        {
            if (search.NullOrEmpty()) return candidates;
            string q = search.Trim().ToLowerInvariant();
            return candidates.Where(d => d.label.ToLowerInvariant().Contains(q) || groupOf[d].ToLowerInvariant().Contains(q)).ToList();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Verse.Text.Font = GameFont.Small;
            int picked = candidates.Count(set.Contains);
            string head = multi ? title + " (" + picked + "/" + candidates.Count + ")" : title;
            Ui.Text_(new Rect(0f, 0f, inRect.width, HeadH - 2f), head, multi && picked == 0 ? Ui.Bad : Ui.Dim);
            if (lines != null) TooltipHandler.TipRegion(new Rect(0f, 0f, inRect.width, HeadH - 2f), "BO_IngLinesTip".Translate());
            float y = HeadH;

            if (searchable)
            {
                GUI.SetNextControlName("BO_MatSearch");
                search = Widgets.TextField(new Rect(0f, y, inRect.width, SearchH - 4f), search);
                if (search.NullOrEmpty()) Ui.Text_(new Rect(6f, y, inRect.width - 12f, SearchH - 4f), "BO_MatSearchHint".Translate(), Ui.Faint);
                if (focusSearch && Event.current.type == EventType.Repaint) { GUI.FocusControl("BO_MatSearch"); focusSearch = false; }
                y += SearchH;
            }

            List<ThingDef> vis = Visible();
            var rows = new List<object>(); // string = group header, ThingDef = choice, null = "Any (default)"
            if (!multi && search.NullOrEmpty()) rows.Add(null);
            string last = null;
            bool searching = !search.NullOrEmpty(); // a search shows every match, folded groups included
            foreach (ThingDef d in vis)
            {
                if (grouped && groupOf[d] != last) { last = groupOf[d]; rows.Add(last); }
                if (grouped && !searching && collapsed.Contains(groupOf[d])) continue;
                rows.Add(d);
            }

            var outR = new Rect(0f, y, inRect.width, inRect.height - y - FootH - 6f);
            var view = new Rect(0f, 0f, outR.width - (rows.Count * RowH > outR.height ? 16f : 0f), rows.Count * RowH);
            Widgets.BeginScrollView(outR, ref scroll, view);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = new Rect(0f, i * RowH, view.width, RowH);
                if (row.yMax < scroll.y || row.y > scroll.y + outR.height) continue; // only what is on screen
                object o = rows[i];
                if (o == null) DrawAnyRow(row);
                else if (o is string g) DrawGroupRow(row, g, vis);
                else DrawChoiceRow(row, (ThingDef)o);
            }
            Widgets.EndScrollView();

            float by = inRect.height - FootH + 2f, bh = FootH - 4f;
            if (!multi)
            {
                var multiR = new Rect(0f, by, inRect.width, bh);
                TooltipHandler.TipRegion(multiR, "BO_MatMultiTip".Translate()); // Ui.Chip hides tips while this popup is open
                if (Ui.Chip(multiR, "BO_MatMulti".Translate(), false)) { multi = true; SoundDefOf.Tick_Tiny.PlayOneShotOnCamera(); }
                return;
            }
            // All / None act on what the search shows; Default always on the whole list
            float bw = (inRect.width - 8f) / 3f;
            bool allVis = vis.All(set.Contains), noneVis = !vis.Any(set.Contains);
            if (Ui.Chip(new Rect(0f, by, bw, bh), "BO_MatAllBtn".Translate(), allVis)) { set.UnionWith(vis); Changed(); }
            if (Ui.Chip(new Rect(bw + 4f, by, bw, bh), "BO_MatNoneBtn".Translate(), noneVis)) { set.ExceptWith(vis); Changed(); }
            if (Ui.Chip(new Rect((bw + 4f) * 2f, by, bw, bh), "BO_MatDefaultBtn".Translate(), IsDefaultSet))
            { set.Clear(); set.UnionWith(candidates.Where(defaults.Contains)); Changed(); }
        }

        void DrawAnyRow(Rect row)
        {
            bool cur = IsDefaultSet;
            if (cur) Ui.Box(row, Ui.Selected); else if (Mouse.IsOver(row)) Ui.Box(row, Ui.Hover);
            Ui.TextFit(new Rect(row.x + 6f, row.y, row.width - 12f, RowH), "BO_MatAny".Translate(), Color.white);
            if (Widgets.ButtonInvisible(row))
            {
                set.Clear(); set.UnionWith(candidates.Where(defaults.Contains));
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Changed();
                Close();
            }
        }

        void DrawGroupRow(Rect row, string g, List<ThingDef> vis)
        {
            List<ThingDef> members = vis.Where(d => groupOf[d] == g).ToList();
            int on = members.Count(set.Contains);
            if (Mouse.IsOver(row)) Ui.Box(row, Ui.Hover);
            float x = row.x + 2f;

            // collapse arrow first (it sits on top of the header's own click): click = this group, Shift+click = every group
            bool folded = collapsed.Contains(g) && search.NullOrEmpty();
            var arrow = new Rect(x, row.y, 18f, RowH);
            Ui.Glyph(new Rect(arrow.x + 3f, arrow.y + 6f, 12f, 12f), folded ? Tex.ArrowR : Tex.ArrowD, Mouse.IsOver(arrow) ? Color.white : Ui.Dim);
            TooltipHandler.TipRegion(arrow, "BO_MatCollapseTip".Translate());
            x += 20f;
            if (Widgets.ButtonInvisible(arrow) || (!multi && Widgets.ButtonInvisible(row)))
            {
                ToggleCollapse(g);
                return;
            }
            if (multi)
            {
                // tri-state: full = all, empty = none, partial = the vanilla "partial" box (as in the game's filter tree) + the count
                bool partial = on > 0 && on < members.Count;
                Widgets.CheckboxDraw(x, row.y + 2f, on == members.Count, false, 20f, null, partial ? Widgets.CheckboxPartialTex : null);
                x += 26f;
            }
            string cnt = multi ? on + "/" + members.Count : members.Count.ToString();
            Verse.Text.Font = GameFont.Small;
            float cw = Verse.Text.CalcSize(cnt).x + 4f;
            Ui.TextFit(new Rect(x, row.y, row.xMax - x - cw - 4f, RowH), (g.NullOrEmpty() ? "BO_MatOtherGroup".Translate().ToString() : g).ToUpperInvariant(), Ui.Accent);
            Ui.Text_(new Rect(row.xMax - cw - 2f, row.y, cw, RowH), cnt, Ui.Faint, TextAnchor.MiddleRight);
            if (multi)
            {
                // paintable like the rows (vanilla filter tree): a click or a drag across the header sets the whole group. Partial
                // counts as "off", so a click on a partial group allows all of it, as before. The arrow area is left to the collapse
                bool all = on == members.Count, v = all;
                Widgets.ToggleInvisibleDraggable(new Rect(row.x + 20f, row.y, row.width - 20f, RowH), ref v, true, true);
                if (v != all)
                {
                    if (v) set.UnionWith(members); else set.ExceptWith(members);
                    Changed();
                }
            }
        }

        /// <summary>Folds or unfolds one group; with Shift, every group follows the new state of this one.</summary>
        void ToggleCollapse(string g)
        {
            bool fold = !collapsed.Contains(g);
            IEnumerable<string> which = Event.current.shift ? groupOf.Values.Distinct() : new[] { g };
            foreach (string k in which) { if (fold) collapsed.Add(k); else collapsed.Remove(k); }
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        }

        void DrawChoiceRow(Rect row, ThingDef d)
        {
            bool on = set.Contains(d);
            bool current = !multi && IsSolePick(d);
            if (current) Ui.Box(row, Ui.Selected); else if (Mouse.IsOver(row)) Ui.Box(row, Ui.Hover);
            float x = row.x + (grouped ? 10f : 2f);
            if (multi) { Widgets.CheckboxDraw(x, row.y + 2f, on, false, 20f); x += 26f; }
            Widgets.ThingIcon(new Rect(x, row.y + 3f, 18f, 18f), d);
            x += 24f;
            int have = stock(d);
            string count = have >= 0 ? Ui.Thousands(have) : "";
            Verse.Text.Font = GameFont.Small;
            float cw = count.Length > 0 ? Verse.Text.CalcSize(count).x + 4f : 0f;
            Ui.TextFit(new Rect(x, row.y, row.xMax - x - cw - 4f, RowH), d.LabelCap, !multi || on ? Color.white : Ui.Dim);
            if (cw > 0f) Ui.Text_(new Rect(row.xMax - cw - 2f, row.y, cw, RowH), count, have > 0 ? Ui.Dim : Ui.Faint, TextAnchor.MiddleRight);
            if (multi)
            {
                // the vanilla paintable toggle (same as the game's filter tree): click flips it, press and drag "paints" the new state
                // over every row the mouse crosses; it plays the checkbox sounds and draws the box at the cursor while painting
                bool v = on;
                Widgets.ToggleInvisibleDraggable(row, ref v, true, true);
                if (v != on)
                {
                    if (v) set.Add(d); else set.Remove(d);
                    Changed();
                }
                return;
            }
            if (!Widgets.ButtonInvisible(row)) return;
            if (Event.current.control)
            {
                // Ctrl+click (same as the detail's materials table): add / remove this one and stay open in the multi mode. From "any",
                // it starts with only this one (in its line), like the table does
                if (IsDefaultSet) PickOnly(d);
                else if (on) set.Remove(d);
                else set.Add(d);
                multi = true;
                (on && !IsDefaultSet ? SoundDefOf.Checkbox_TurnedOff : SoundDefOf.Checkbox_TurnedOn).PlayOneShotOnCamera();
                Changed();
            }
            else
            {
                PickOnly(d);
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Changed();
                Close();
            }
        }

        /// <summary>Single pick: only <paramref name="d"/> in the line(s) that take it; the other ingredient lines keep what they allow.</summary>
        void PickOnly(ThingDef d)
        {
            if (lines == null) { set.Clear(); set.Add(d); return; }
            foreach (HashSet<ThingDef> line in lines)
                if (line.Contains(d)) set.ExceptWith(line);
            set.Add(d);
        }

        /// <summary>The row the single mode marks as current: <paramref name="d"/> is the only one allowed in its line(s), and not the default.</summary>
        bool IsSolePick(ThingDef d)
        {
            if (!set.Contains(d) || IsDefaultSet) return false;
            if (lines == null) return set.Count == 1;
            bool inAny = false;
            foreach (HashSet<ThingDef> line in lines)
            {
                if (!line.Contains(d)) continue;
                inAny = true;
                if (line.Count(set.Contains) != 1) return false;
            }
            return inAny;
        }

        void Changed()
        {
            try { onChange?.Invoke(new HashSet<ThingDef>(set)); }
            catch (Exception ex) { Log.Warning("[BillOrganizer] Could not apply the materials: " + ex.Message); }
        }
    }
}
