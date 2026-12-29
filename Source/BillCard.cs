using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BillOrganizer
{
    /// <summary>What a queued bill is allowed to use: the materials of its ingredient filter compared with the recipe's default.</summary>
    public class MatInfo
    {
        public readonly List<ThingDef> allowed = new List<ThingDef>();
        /// <summary>Materials the player may pick for the product (empty when the product is not made from stuff).</summary>
        public List<ThingDef> stuffs = new List<ThingDef>();
        public bool isDefault = true, none;
        public int candidates;
        /// <summary>What the chip edits: the product's materials, or (meals, drugs...) every ingredient that offers a choice.</summary>
        public List<ThingDef> choices = new List<ThingDef>();
        public bool isStuff;
        /// <summary>Ingredient lines (choices each takes): a single pick narrows only its own line (fine meal: meat + plants).</summary>
        public List<HashSet<ThingDef>> lines = new List<HashSet<ThingDef>>();
        public List<ChoiceLine> lineInfo = new List<ChoiceLine>();
        /// <summary>Ingredient bills with 2+ lines: what the non-default lines allow (fine meal "only pork": [Pork]); null otherwise.</summary>
        public List<ThingDef> restricted;
        /// <summary>Materials never offered because the recipe already takes them as a fixed ingredient (RecipeEntry.HiddenStuffs).</summary>
        public HashSet<ThingDef> hidden = new HashSet<ThingDef>();
        public bool CanPick => choices.Count > 1;
    }

    /// <summary>
    /// Helpers of the queue card (QueuePanel.DrawRow): product icon, material chip (icon + name, icons only, or "n of m"), the menu
    /// that changes the material of a bill already in the queue, and the vanilla "Details" dialog. Everything null-safe.
    /// </summary>
    public static class BillCard
    {
        static readonly Dictionary<Bill, MatInfo> cache = new Dictionary<Bill, MatInfo>();
        static float cacheTime;

        public static void DrawProductIcon(Rect r, Bill b)
        {
            try
            {
                ThingDef d = b.recipe.UIIconThing ?? b.recipe.ProducedThingDef;
                if (d != null && d.uiIcon != null && d.uiIcon != BaseContent.BadTex) Widgets.ThingIcon(r, d);
                else if (b.recipe.UIIcon != null) Widgets.DrawTextureFitted(r, b.recipe.UIIcon, 1f);
            }
            catch (Exception) { /* icon is decoration only */ }
        }

        public static MatInfo Info(Bill b)
        {
            if (Time.realtimeSinceStartup - cacheTime > 0.5f) { cache.Clear(); cacheTime = Time.realtimeSinceStartup; }
            if (!cache.TryGetValue(b, out MatInfo m)) cache[b] = m = Compute(b);
            return m;
        }

        static MatInfo Compute(Bill b)
        {
            var m = new MatInfo();
            try
            {
                RecipeDef r = b.recipe;
                ThingFilter fixedF = r.fixedIngredientFilter, defF = r.defaultIngredientFilter, cur = b.ingredientFilter;
                if (cur == null) return m;
                // a fixed ingredient line (a filter of one def: steel, devilstrand...) never looks at the bill's filter (1.7), so only
                // the lines that offer a choice have "materials"
                var cands = new List<ThingDef>();
                var seen = new HashSet<ThingDef>();
                HashSet<ThingDef> fixedOk = RecipeEntry.FixedLineDefs(r); // never offered as a choice, see HiddenStuffs
                if (r.ingredients != null)
                    foreach (IngredientCount ing in r.ingredients)
                    {
                        if (ing?.filter == null || ing.IsFixedIngredient) continue;
                        var line = new HashSet<ThingDef>();
                        foreach (ThingDef d in ing.filter.AllowedThingDefs)
                        {
                            if ((fixedF != null && !fixedF.Allows(d)) || fixedOk.Contains(d)) continue;
                            line.Add(d);
                            if (seen.Add(d)) cands.Add(d);
                        }
                        if (line.Count > 0) { m.lines.Add(line); m.lineInfo.Add(new ChoiceLine { label = ing.filter.Summary ?? "", defs = line }); }
                    }
                if (cands.Count == 0) return m; // nothing to choose: no chip
                m.candidates = cands.Count;
                bool same = true;
                foreach (ThingDef d in cands)
                {
                    bool a = cur.Allows(d), def = defF == null || defF.Allows(d);
                    if (a) m.allowed.Add(d);
                    if (a != def) same = false;
                }
                m.isDefault = same;
                m.none = m.allowed.Count == 0;
                ThingDef prod = r.ProducedThingDef;
                m.hidden = RecipeEntry.HiddenStuffs(r, prod);
                if (!m.isDefault)
                {
                    // a hidden material still allowed (bill narrowed before 1.4.6, or set in the vanilla dialog) can be used: the chip
                    // shows it, so it never says "Hyperweave" or "None" while devilstrand is allowed too. Picking again switches it off
                    List<ThingDef> extra = m.hidden.Where(cur.Allows).ToList();
                    m.allowed.AddRange(extra);
                    m.candidates += extra.Count;
                    m.none = m.allowed.Count == 0;
                }
                if (prod != null && prod.MadeFromStuff)
                {
                    var set = new HashSet<ThingDef>(cands);
                    foreach (ThingDef s in GenStuff.AllowedStuffsFor(prod)) if (set.Contains(s)) m.stuffs.Add(s);
                }
                m.isStuff = m.stuffs.Count > 1;
                m.choices = m.isStuff ? m.stuffs : cands;
                if (!m.isStuff && m.lines.Count > 1 && !m.isDefault)
                {
                    var allowedSet = new HashSet<ThingDef>(m.allowed);
                    m.restricted = Mats.Restricted(m.lineInfo, allowedSet, d => defF == null || defF.Allows(d));
                    // one line with nothing allowed (every vegetable off) blocks the bill as much as an empty filter: red "None"
                    if (m.lines.Any(l => !l.Overlaps(allowedSet))) m.none = true;
                }
            }
            catch (Exception ex) { Log.WarningOnce("[BillOrganizer] Could not read the materials of a bill: " + ex.Message, 0x0B110010); }
            return m;
        }

        static int Stock(Map map, ThingDef d) => map != null && d.CountAsResource ? map.resourceCounter.GetCount(d) : -1;

        /// <summary>True when <see cref="DrawMaterial"/> will draw something for this bill (the queue card reserves room for it).</summary>
        public static bool HasMaterialChip(Bill b)
        {
            MatInfo m = Info(b);
            return !(m.isDefault && !(!m.none && m.CanPick));
        }

        /// <summary>
        /// Draws the material chip in <paramref name="area"/> (left aligned, never wider than the area) and returns the rect it used
        /// (width 0 when there is nothing to show: recipes without a material choice that are left at their default).
        /// </summary>
        public static Rect DrawMaterial(Rect area, Bill b, Map map)
        {
            MatInfo m = Info(b);
            bool showAny = m.isDefault && !m.none && m.CanPick;
            if (m.isDefault && !showAny) return new Rect(area.x, area.y, 0f, area.height);

            string text = null;
            int icons = 0;
            if (showAny) text = (m.isStuff ? "BO_MatAnyShort" : "BO_IngAnyShort").Translate();
            else if (m.none) text = "BO_MatNone".Translate();
            // 2+ ingredient lines: show what the narrowed line(s) allow (fine meal "only pork" = the pork icon, not "71 of 348")
            List<ThingDef> shown = m.restricted != null && m.restricted.Count > 0 && m.restricted.Count <= 3 ? m.restricted : m.allowed;
            if (showAny || m.none) { } // text already set above
            else if (shown.Count == 1) { icons = 1; text = shown[0].LabelCap; }
            else if (shown.Count <= 3) icons = shown.Count;
            else text = "BO_MatSome".Translate(m.allowed.Count, m.candidates);

            const float Ic = 18f, Pad = 5f;
            Color tc = m.none ? Ui.Bad : showAny ? Ui.Faint : Color.white;
            Verse.Text.Font = GameFont.Small;
            float w = Pad * 2f + icons * (Ic + 2f);
            float textW = 0f;
            if (text != null) { textW = Verse.Text.CalcSize(text).x; w += textW + 2f; }
            w = Mathf.Min(w, area.width);
            if (w < 24f) return new Rect(area.x, area.y, 0f, area.height);
            var r = new Rect(area.x, area.y, w, area.height);

            bool clickable = m.CanPick;
            bool over = Mouse.IsOver(r);
            Ui.Box(r, over && clickable ? Ui.Hover : Ui.PanelLight);
            if (!m.isDefault) Widgets.DrawBox(r, 1);
            float x = r.x + Pad;
            for (int i = 0; i < icons; i++)
            {
                Widgets.ThingIcon(new Rect(x, r.y + (r.height - Ic) / 2f, Ic, Ic), shown[i]);
                x += Ic + 2f;
            }
            if (text != null) Ui.TextFit(new Rect(x, r.y, r.xMax - x - Pad + 2f, r.height), text, tc);

            var tip = new System.Text.StringBuilder();
            tip.Append((m.isStuff ? "BO_MatTipHead" : "BO_IngTipHead").Translate());
            bool byLine = !m.isStuff && m.lineInfo.Count > 1;
            if (byLine)
            {
                ThingFilter defF = b.recipe.defaultIngredientFilter;
                tip.Append('\n').Append(Mats.LinesTip(m.lineInfo, new HashSet<ThingDef>(m.allowed), d => defF == null || defF.Allows(d)));
            }
            else
            {
                foreach (ThingDef d in m.allowed.Take(12))
                {
                    int have = Stock(map, d);
                    tip.Append("\n- ").Append(d.LabelCap);
                    if (have >= 0) tip.Append(" (").Append(have).Append(")");
                }
                if (m.allowed.Count > 12) tip.Append("\n+").Append(m.allowed.Count - 12);
            }
            if (clickable) tip.Append("\n\n").Append("BO_MatClickTip".Translate());
            if (byLine) tip.Append("\n\n").Append("BO_IngLinesTip".Translate());
            if (!Ui.PopupOpen) TooltipHandler.TipRegion(r, tip.ToString());
            // right click first: Widgets.ButtonInvisible answers every mouse button
            if (clickable && Mats.RightClicked(r)) OpenPicker(b, m, map, true);
            else if (clickable && Widgets.ButtonInvisible(r)) OpenPicker(b, m, map, false);
            return r;
        }

        /// <summary>
        /// The material/ingredient popup for a bill already in the queue: single mode (left click: one, or "Any (default)" = the recipe's
        /// default filter) or multi (right click / "Several..."). Every change goes straight to the bill's filter, only for the choices
        /// (fixed and non-choice ingredients are left as they are).
        /// </summary>
        public static void OpenPicker(Bill b, MatInfo m, Map map, bool multi)
        {
            if (b?.ingredientFilter == null || m == null || !m.CanPick) return;
            ThingFilter defF = b.recipe.defaultIngredientFilter;
            List<ThingDef> cands = m.choices.ToList();
            string title = (m.isStuff ? "BO_MatTipHead" : "BO_IngTipHead").Translate();
            Window_MaterialPicker.Open(b, title, cands, cands.Where(m.allowed.Contains), cands.Where(d => defF == null || defF.Allows(d)),
                d => Stock(map, d), set =>
                {
                    if (b.ingredientFilter == null) return;
                    foreach (ThingDef s in cands) b.ingredientFilter.SetAllow(s, set.Contains(s));
                    // a hidden material would stay allowed behind the pick: off with it, back to the recipe's default with "Any (default)"
                    bool any = cands.All(s => set.Contains(s) == (defF == null || defF.Allows(s)));
                    foreach (ThingDef s in m.hidden) b.ingredientFilter.SetAllow(s, any && (defF == null || defF.Allows(s)));
                    cacheTime = -999f;
                }, multi, m.isStuff ? null : m.lines);
        }

        /// <summary>The vanilla settings dialog (filters, quality, hit points, radius, zone, pawn...).</summary>
        public static void OpenDetails(BillStack stack, Bill b)
        {
            var bench = stack.billGiver as Thing;
            if (b is Bill_Production bp && bench != null) Find.WindowStack.Add(new Dialog_BillConfig(bp, bench.Position));
        }

        /// <summary>Count -> until X -> forever -> count. Keeps the numbers the player already had.</summary>
        public static void CycleMode(Bill_Production bp)
        {
            if (bp.repeatMode == BillRepeatModeDefOf.RepeatCount) { bp.repeatMode = BillRepeatModeDefOf.TargetCount; RecipeEntry.SetTarget(bp, RecipeEntry.SnapTarget(bp.targetCount, RecipeEntry.TargetStepOf(bp.recipe))); } // the hidden value (10 by default) on whole batches
            else if (bp.repeatMode == BillRepeatModeDefOf.TargetCount) bp.repeatMode = BillRepeatModeDefOf.Forever;
            else { bp.repeatMode = BillRepeatModeDefOf.RepeatCount; bp.repeatCount = Mathf.Max(bp.repeatCount, 1); }
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        }
    }
}
