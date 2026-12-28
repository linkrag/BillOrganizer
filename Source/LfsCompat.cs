using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BillOrganizer
{
    /// <summary>
    /// [LFS] UI Rethemed (LazyFridayStudio) draws its own auto-slaughter window (UIRethemed.Animals.AutoSlaughterWindow) and its own
    /// Work tab (prefix on MainTabWindow_Work.DoWindowContents -> UIRethemed.Work.WorkTable), so our vanilla postfixes do not show there.
    /// Everything here is by reflection (no reference to its DLLs; read in the 1.7 decompile, 17/dec): the patch classes below have a
    /// Prepare() that skips them when the type is missing, so without LFS nothing is patched. Drawing goes through its Core widgets
    /// (UIRethemed.Core.CoreWidgets/Theme) to look native, with vanilla fallbacks if a member was renamed.
    /// Its failsafe turns a theme part off when a Log.Error happens while it draws, unless ModCode.Inside: our drawing runs between
    /// ModCode.Enter/Exit and only logs warnings.
    /// </summary>
    public static class LfsCompat
    {
        static readonly Type widgets = AccessTools.TypeByName("UIRethemed.Core.CoreWidgets");
        static readonly Type theme = AccessTools.TypeByName("UIRethemed.Core.Theme");
        static readonly Type modCode = AccessTools.TypeByName("UIRethemed.Core.ModCode");
        static readonly Type failsafe = AccessTools.TypeByName("UIRethemed.Core.Failsafe");

        static readonly MethodInfo mEnter = M(modCode, "Enter", Type.EmptyTypes);
        static readonly MethodInfo mExit = M(modCode, "Exit", Type.EmptyTypes);
        static readonly MethodInfo mLater = M(failsafe, "Later", new[] { typeof(Action) });
        static readonly MethodInfo mLine = M(widgets, "Line", new[] { typeof(Rect), typeof(string), typeof(Color), typeof(GameFont), typeof(TextAnchor) });
        static readonly MethodInfo mWidth = M(widgets, "Width", new[] { typeof(string), typeof(GameFont) });
        static readonly MethodInfo mTip = M(widgets, "Tip", new[] { typeof(Rect), typeof(string), typeof(string), typeof(string), typeof(Color?) });
        static readonly MethodInfo mTick = M(widgets, "Tick", new[] { typeof(Rect), typeof(object), typeof(bool), typeof(Color), typeof(bool), typeof(bool), typeof(bool), typeof(float), typeof(string), typeof(string) });
        static readonly MethodInfo mButton = M(widgets, "Button", new[] { typeof(Rect), typeof(string), typeof(Texture), typeof(Color?), typeof(bool), typeof(string), typeof(GameFont), typeof(string), typeof(bool), typeof(bool) });
        static readonly MethodInfo mButtonWidth = M(widgets, "ButtonWidth", new[] { typeof(string), typeof(bool), typeof(GameFont) });

        static MethodInfo M(Type t, string name, Type[] args)
        {
            if (t == null) return null;
            try { return AccessTools.Method(t, name, args); }
            catch { return null; }
        }

        static Color ThemeColor(string name, Color fallback)
        {
            try
            {
                MethodInfo g = theme == null ? null : AccessTools.PropertyGetter(theme, name);
                if (g != null && g.ReturnType == typeof(Color)) return (Color)g.Invoke(null, null);
            }
            catch { }
            return fallback;
        }

        public static Color TextDim => ThemeColor("TextDim", new Color(0.7f, 0.7f, 0.7f));
        public static Color TextFaint => ThemeColor("TextFaint", new Color(0.45f, 0.45f, 0.45f));
        public static Color HighlightGreen => ThemeColor("HighlightGreen", new Color(0.35f, 0.7f, 0.4f));

        /// <summary>Marks our drawing as another mod's code for their failsafe (a log line from us does not turn their theme off).</summary>
        public static void Enter() { try { mEnter?.Invoke(null, null); } catch { } }
        public static void Exit() { try { mExit?.Invoke(null, null); } catch { } }

        /// <summary>Runs after their window finished drawing (how they open windows from inside a themed draw); direct otherwise.</summary>
        public static void Later(Action a)
        {
            if (mLater != null) { try { mLater.Invoke(null, new object[] { a }); return; } catch { } }
            a();
        }

        public static void Line(Rect r, string s, Color c, GameFont f = GameFont.Small, TextAnchor a = TextAnchor.MiddleLeft)
        {
            if (mLine != null) { try { mLine.Invoke(null, new object[] { r, s, c, f, a }); return; } catch { } }
            Ui.Text_(r, s, c, a, f);
        }

        public static float Width(string s, GameFont f = GameFont.Small)
        {
            if (mWidth != null) { try { return (float)mWidth.Invoke(null, new object[] { s, f }); } catch { } }
            GameFont of = Text.Font; Text.Font = f; float w = Text.CalcSize(s).x; Text.Font = of; return w;
        }

        public static void Tip(Rect r, string title, string body)
        {
            if (mTip != null) { try { mTip.Invoke(null, new object[] { r, title, body, null, null }); return; } catch { } }
            TooltipHandler.TipRegion(r, title.NullOrEmpty() ? body : title + "\n\n" + body);
        }

        /// <summary>Their themed checkbox; null = not clicked. Fallback: vanilla checkbox.</summary>
        public static bool? Tick(Rect r, object group, bool value, Color accent, string tipTitle, string tip)
        {
            if (mTick != null)
            {
                try { return (bool?)mTick.Invoke(null, new object[] { r, group, value, accent, true, false, false, -1f, tipTitle, tip }); }
                catch { }
            }
            bool v = value;
            Widgets.Checkbox(r.x, r.y, ref v, r.height, disabled: false, paintable: true);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return v != value ? v : (bool?)null;
        }

        /// <summary>Their text button (on = lit with the accent, like "Only animals you have"). Fallback: vanilla button.</summary>
        public static bool Button(Rect r, string label, string tip, bool on = false, Color? accent = null)
        {
            if (mButton != null)
            {
                try { return (bool)mButton.Invoke(null, new object[] { r, label, null, accent, true, tip, GameFont.Small, null, on, false }); }
                catch { }
            }
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return Widgets.ButtonText(r, label);
        }

        public static float ButtonWidth(string label)
        {
            if (mButtonWidth != null) { try { return (float)mButtonWidth.Invoke(null, new object[] { label, false, GameFont.Small }); } catch { } }
            GameFont of = Text.Font; Text.Font = GameFont.Small; float w = Text.CalcSize(label).x + 20f; Text.Font = of; return w;
        }

        // ---------- Work module ----------
        static readonly Type workTab = AccessTools.TypeByName("UIRethemed.Work.WorkTab");
        static readonly MethodInfo mWorkThemed = M(workTab, "Themed", new[] { typeof(Window) });

        /// <summary>The Work tab is drawn by UI Rethemed right now (their own check; fallback: they switch the window background off when themed).</summary>
        public static bool WorkThemed(Window w)
        {
            if (workTab == null || w == null) return false;
            if (mWorkThemed != null) { try { return (bool)mWorkThemed.Invoke(null, new object[] { w }); } catch { } }
            return !w.doWindowBackground;
        }

        static readonly Type workSchedules = AccessTools.TypeByName("UIRethemed.Work.WorkSchedules");
        static readonly MethodInfo mSchedulesOf = workSchedules == null ? null : AccessTools.PropertyGetter(workSchedules, "Of");
        static readonly MethodInfo mSchedulesAny = workSchedules == null ? null : AccessTools.PropertyGetter(workSchedules, "Any");

        /// <summary>UI Rethemed - Work has 24-hour schedules saved: its WorkSchedules component (GameComponentTick, every 250 ticks)
        /// sets those priorities again whenever any schedule exists, whatever its "timed" view setting says.</summary>
        public static bool WorkSchedulesActive
        {
            get
            {
                try
                {
                    object of = mSchedulesOf?.Invoke(null, null);
                    return of != null && mSchedulesAny != null && (bool)mSchedulesAny.Invoke(of, null);
                }
                catch { return false; }
            }
        }

        public static float StaticFloat(Type t, string prop, float fallback)
        {
            try
            {
                MethodInfo g = t == null ? null : AccessTools.PropertyGetter(t, prop);
                if (g != null && g.ReturnType == typeof(float)) return (float)g.Invoke(null, null);
            }
            catch { }
            return fallback;
        }

        public static int StaticCount(Type t, string prop)
        {
            try
            {
                MethodInfo g = t == null ? null : AccessTools.PropertyGetter(t, prop);
                return g?.Invoke(null, null) is ICollection c ? c.Count : 0;
            }
            catch { return 0; }
        }

        public static readonly Type WorkTabType = workTab;
        public static readonly Type PawnGroupsType = AccessTools.TypeByName("UIRethemed.Work.PawnGroups");
    }

    // ======================================================================================================
    // Auto slaughter: "Babies" column in UIRethemed.Animals.AutoSlaughterWindow
    // Layout (1.7 decompile): icon 30 | name = NameWidth(w) | 5 limit groups x 120 | Pregnant 112 | Bonded 112 | Going 64, from x + 4.
    // We take ColW from the name (NameWidth redirected in Head/Row) and draw at the right end, after Going.
    // ======================================================================================================
    public static class LfsSlaughter
    {
        public const float ColW = 140f, CurW = 60f, AllowW = 72f, MinName = 40f;
        /// <summary>Icon slot (4 + 30) and everything right of the name: 5 x 120 + 112 + 112 + 64.</summary>
        const float BeforeName = 34f, AfterName = 888f;
        const string Group = "BillOrganizer_SlBabies";

        public static readonly Type Window = AccessTools.TypeByName("UIRethemed.Animals.AutoSlaughterWindow");
        static readonly MethodInfo mNameWidth = Window == null ? null : AccessTools.Method(Window, "NameWidth", new[] { typeof(float) });
        static readonly MethodInfo mChanged = Window == null ? null : AccessTools.Method(Window, "Changed");
        static readonly MethodInfo mBand = Window == null ? null : AccessTools.Method(Window, "Band", new[] { typeof(Rect), typeof(string), typeof(bool) });
        static readonly MethodInfo mSubHead = Window == null ? null : AccessTools.Method(Window, "SubHead", new[] { typeof(Rect), typeof(string), typeof(string) });
        static readonly FieldInfo fMap = Window == null ? null : AccessTools.Field(Window, "map");
        static readonly FieldInfo fCounts = Window == null ? null : AccessTools.Field(Window, "counts");
        static readonly FieldInfo fOrdered = Window == null ? null : AccessTools.Field(Window, "ordered");
        static readonly FieldInfo fShown = Window == null ? null : AccessTools.Field(Window, "shown");

        // patch targets, resolved once: a [HarmonyPatch] class whose TargetMethod returns null makes PatchAll throw and
        // stop every patch after it, so each class's Prepare() checks its own target (LFS 1.6 builds were not decompiled)
        static MethodBase Find(string name) { try { return Window == null ? null : AccessTools.Method(Window, name); } catch { return null; } }
        public static readonly MethodBase HeadM = Find("Head"), RowM = Find("Row"), RecountM = Find("Recount");
        public static readonly MethodBase SizeM = Window == null ? null : AccessTools.PropertyGetter(Window, "InitialSize");
        static readonly MethodInfo mSlaughterColor = AccessTools.TypeByName("UIRethemed.Animals.AnimalsWidgets") is Type aw ? AccessTools.PropertyGetter(aw, "SlaughterColor") : null;

        /// <summary>Methods whose NameWidth call was redirected. Both Head and Row are needed, or the column would cover "Going".
        /// A set, not a counter: Harmony runs the transpiler again each time another patch lands on the same method.</summary>
        static readonly HashSet<string> redirected = new HashSet<string>();
        internal static bool layoutOk => redirected.Contains("Head") && redirected.Contains("Row");

        public static bool Active => AutoSlaughterBabies.On && layoutOk;

        public static void Fail(string where, Exception e)
        {
            Patch_AutoSlaughterDialog.failed = true; // protection off too: never babies protected without the checkbox to undo it
            AutoSlaughterBabies.DirtyAllMaps();
            Log.Warning("[BillOrganizer] 'Babies' column in UI Rethemed's auto-slaughter window failed (" + where + "); babies follow the vanilla rules again: " + e);
        }

        static Color SlaughterColor
        {
            get
            {
                try { if (mSlaughterColor != null) return (Color)mSlaughterColor.Invoke(null, null); } catch { }
                return new Color(0.85f, 0.35f, 0.3f);
            }
        }

        static float Original(object win, float width)
        {
            try { if (mNameWidth != null) return (float)mNameWidth.Invoke(win, new object[] { width }); } catch { }
            return width - 926f;
        }

        /// <summary>Replaces the window's NameWidth(width) call in Head and Row (static: the instance is already on the stack).</summary>
        public static float NameWidth(object win, float width)
        {
            float w = Original(win, width);
            return Active ? Mathf.Max(MinName, w - ColW) : w;
        }

        /// <summary>Left edge of our column: same sum the window uses, with the name already narrowed.</summary>
        static float ColX(object win, Rect r, float width) => r.x + BeforeName + NameWidth(win, width) + AfterName;

        public static IEnumerable<CodeInstruction> RedirectNameWidth(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            List<CodeInstruction> list = instructions.ToList();
            MethodInfo ours = AccessTools.Method(typeof(LfsSlaughter), nameof(NameWidth));
            List<CodeInstruction> hits = list.Where(ci => mNameWidth != null && ci.Calls(mNameWidth)).ToList();
            if (hits.Count != 1)
            {
                Log.Warning("[BillOrganizer] UI Rethemed auto-slaughter " + original?.Name + ": expected 1 NameWidth call, found " + hits.Count + ". The 'Babies' column stays off in that window (babies follow the vanilla rules).");
                Patch_AutoSlaughterDialog.failed = true;
                return list;
            }
            hits[0].opcode = OpCodes.Call;
            hits[0].operand = ours;
            if (original != null) redirected.Add(original.Name);
            return list;
        }

        public static void Recount(object win)
        {
            if (!Active) return;
            Map map = fMap?.GetValue(win) as Map;
            IDictionary counts = fCounts?.GetValue(win) as IDictionary;
            if (map?.autoSlaughterManager == null || counts == null) return;
            Type ct = null; FieldInfo fTotal = null, fMaleY = null, fFemaleY = null;
            bool changed = false;
            foreach (AutoSlaughterConfig config in map.autoSlaughterManager.configs)
            {
                if (config?.animal == null) continue;
                int babies = AutoSlaughterBabies.CountBabies(map, config.animal, config.allowSlaughterBonded, out int males, out int females);
                AutoSlaughterBabies.babyCounts[config.animal] = babies;
                if (babies == 0 || MapComponent_SlaughterBabies.Allowed(map, config.animal) || !counts.Contains(config.animal)) continue;
                object box = counts[config.animal]; // boxed private struct Counts
                if (ct == null)
                {
                    ct = box.GetType();
                    fTotal = AccessTools.Field(ct, "total"); fMaleY = AccessTools.Field(ct, "maleYoung"); fFemaleY = AccessTools.Field(ct, "femaleYoung");
                    if (fTotal == null || fMaleY == null || fFemaleY == null) throw new MissingFieldException(ct.FullName, "total/maleYoung/femaleYoung");
                }
                // the window counted the protected babies as young and in the total, like vanilla before our CountPlayerAnimals postfix
                fTotal.SetValue(box, (int)fTotal.GetValue(box) - babies);
                fMaleY.SetValue(box, (int)fMaleY.GetValue(box) - males);
                fFemaleY.SetValue(box, (int)fFemaleY.GetValue(box) - females);
                counts[config.animal] = box;
                changed = true;
            }
            if (!changed) return;
            // the window sorted with the old totals: same order rule again (total desc, label). Its Filter is NOT run again: it
            // already chose the rows with the babies counted, so an animal that only has protected babies keeps its row (and the
            // checkbox that lets them out); "Only animals you have" with corrected totals would hide it
            if (fOrdered?.GetValue(win) is List<AutoSlaughterConfig> ordered)
            {
                int Total(AutoSlaughterConfig c) => counts.Contains(c.animal) ? (int)fTotal.GetValue(counts[c.animal]) : 0;
                List<AutoSlaughterConfig> sorted = ordered.OrderByDescending(Total).ThenBy(c => c.animal.label).ToList();
                ordered.Clear(); ordered.AddRange(sorted);
                if (fShown?.GetValue(win) is List<AutoSlaughterConfig> shown)
                {
                    var keep = new HashSet<AutoSlaughterConfig>(shown);
                    shown.Clear(); shown.AddRange(sorted.Where(keep.Contains));
                }
            }
        }

        public static void Head(object win, Rect rect, float scrollBar)
        {
            if (!Active) return;
            float x0 = ColX(win, rect, rect.width - scrollBar);
            float y1 = rect.y + 3f, h = 22f, y2 = y1 + h;
            var band = new Rect(x0, y1, ColW, h);
            string title = "BO_SlBabies".Translate();
            if (mBand != null) mBand.Invoke(null, new object[] { band, title, true });
            else Line(band, title, Color.white, GameFont.Small, TextAnchor.MiddleCenter);
            LfsCompat.Tip(band, title, "BO_SlBabiesTip".Translate());
            SubHead(new Rect(x0 + 4f, y2, CurW, h), "AutoSlaugtherHeaderColCurrent".Translate(), "BO_SlCurrentTip".Translate());
            SubHead(new Rect(x0 + 8f + CurW, y2, AllowW, h), "AllowSlaughter".Translate(), "BO_SlAllowTip".Translate());
        }

        static void SubHead(Rect r, string label, string tip)
        {
            if (mSubHead != null) { mSubHead.Invoke(null, new object[] { r, label, tip }); return; }
            Line(r, label, LfsCompat.TextDim, GameFont.Tiny, TextAnchor.MiddleCenter);
            LfsCompat.Tip(r, label, tip);
        }

        static void Line(Rect r, string s, Color c, GameFont f, TextAnchor a) => LfsCompat.Line(r, s, c, f, a);

        public static void Row(object win, Rect row, AutoSlaughterConfig config)
        {
            if (!Active || config?.animal == null) return;
            Map map = fMap?.GetValue(win) as Map;
            if (map == null) return;
            float x0 = ColX(win, row, row.width);
            AutoSlaughterBabies.babyCounts.TryGetValue(config.animal, out int babies);
            Line(new Rect(x0 + 4f, row.y, CurW, row.height), babies.ToString(), babies == 0 ? LfsCompat.TextFaint : Color.white, GameFont.Small, TextAnchor.MiddleCenter);

            var cell = new Rect(x0 + 8f + CurW, row.y, AllowW, row.height);
            bool allowed = MapComponent_SlaughterBabies.Allowed(map, config.animal);
            string title = "AllowSlaughter".Translate();
            bool? v = LfsCompat.Tick(new Rect(cell.center.x - 12f, cell.center.y - 12f, 24f, 24f), Group, allowed, SlaughterColor, title,
                Mouse.IsOver(cell) ? "BO_SlAllowTip".Translate().ToString() : null);
            if (v.HasValue && v.Value != allowed)
            {
                MapComponent_SlaughterBabies.Set(map, config.animal, v.Value);
                mChanged?.Invoke(win, null); // their refresh: Notify_ConfigChanged + recount next frame
            }
        }
    }

    /// <summary>Patches on UIRethemed.Animals.AutoSlaughterWindow (all skipped without UI Rethemed - Animals).</summary>
    [HarmonyPatch]
    public static class Patch_LfsSlaughterSize
    {
        static bool Prepare() => LfsSlaughter.SizeM != null;
        static MethodBase TargetMethod() => LfsSlaughter.SizeM;

        static void Postfix(ref Vector2 __result)
        {
            if (!LfsSlaughter.Active) return;
            __result.x += Mathf.Clamp(UI.screenWidth - 40f - __result.x, 0f, LfsSlaughter.ColW);
        }
    }

    [HarmonyPatch]
    public static class Patch_LfsSlaughterNameWidth
    {
        /// <summary>Both or none: one without the other would misplace the column (layoutOk needs both anyway).</summary>
        static bool Prepare() => LfsSlaughter.HeadM != null && LfsSlaughter.RowM != null;

        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return LfsSlaughter.HeadM;
            yield return LfsSlaughter.RowM;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            LfsSlaughter.RedirectNameWidth(instructions, original);
    }

    [HarmonyPatch]
    public static class Patch_LfsSlaughterRecount
    {
        static bool Prepare() => LfsSlaughter.RecountM != null;
        static MethodBase TargetMethod() => LfsSlaughter.RecountM;

        static void Postfix(object __instance)
        {
            if (!LfsSlaughter.Active) return;
            LfsCompat.Enter();
            try { LfsSlaughter.Recount(__instance); }
            catch (Exception e) { LfsSlaughter.Fail("count", e); }
            finally { LfsCompat.Exit(); }
        }
    }

    [HarmonyPatch]
    public static class Patch_LfsSlaughterHead
    {
        static bool Prepare() => LfsSlaughter.HeadM != null;
        static MethodBase TargetMethod() => LfsSlaughter.HeadM;

        static void Postfix(object __instance, Rect rect, float scrollBar)
        {
            if (!LfsSlaughter.Active) return;
            LfsCompat.Enter();
            try { LfsSlaughter.Head(__instance, rect, scrollBar); }
            catch (Exception e) { LfsSlaughter.Fail("header", e); }
            finally { LfsCompat.Exit(); }
        }
    }

    [HarmonyPatch]
    public static class Patch_LfsSlaughterRow
    {
        static bool Prepare() => LfsSlaughter.RowM != null;
        static MethodBase TargetMethod() => LfsSlaughter.RowM;

        static void Postfix(object __instance, Rect row, AutoSlaughterConfig config)
        {
            if (!LfsSlaughter.Active) return;
            LfsCompat.Enter();
            try { LfsSlaughter.Row(__instance, row, config); }
            catch (Exception e) { LfsSlaughter.Fail("row", e); }
            finally { LfsCompat.Exit(); }
        }
    }

    // ======================================================================================================
    // Work tab: "Task force" button in the title bar of UIRethemed.Work.WorkTable (after its toggles, before the Sort/Undo tools)
    // ======================================================================================================
    [HarmonyPatch]
    public static class Patch_LfsWorkTaskForce
    {
        static readonly MethodBase target = AccessTools.TypeByName("UIRethemed.Work.WorkTable") is Type t ? AccessTools.Method(t, "GroupsButton", new[] { typeof(Rect), typeof(float) }) : null;

        static bool Prepare() => target != null;
        static MethodBase TargetMethod() => target;

        /// <summary>Runs also when GroupsButton returns early (no pawn group sources): then it drew nothing at x.</summary>
        static void Postfix(Rect titleBar, float x)
        {
            if (BillOrganizerMod.Settings == null || !BillOrganizerMod.Settings.taskForce || Event.current.type == EventType.Layout) return;
            LfsCompat.Enter();
            try { Draw(titleBar, x); }
            catch (Exception e) { Log.WarningOnce("[BillOrganizer] Task force button in UI Rethemed's Work tab failed: " + e, 0x0B110050); }
            finally { LfsCompat.Exit(); }
        }

        static void Draw(Rect titleBar, float x)
        {
            float left = x + (LfsCompat.StaticCount(LfsCompat.PawnGroupsType, "Sources") > 0 ? 28f : 0f) + 8f;
            // right tools: colonist count text (<= 200, right aligned), Undo 24, Sort button
            float sortW = LfsCompat.StaticFloat(LfsCompat.WorkTabType, "SortButtonWidth", 140f);
            float right = titleBar.xMax - 10f - 200f - 8f - 24f - 4f - sortW - 8f;
            float y = Mathf.Round(titleBar.center.y - 12f);

            IReadOnlyList<TaskForce> active = TaskForceManager.Active;
            string label = Patch_WorkTab.ButtonLabel(active);
            float bw = LfsCompat.ButtonWidth(label);
            if (right - left < bw) return; // no room in the title bar: the vanilla tab (theme off) still has the button
            var btn = new Rect(left, y, bw, 24f);
            if (LfsCompat.Button(btn, label, Patch_WorkTab.ButtonTip(active), on: active.Count > 0, accent: LfsCompat.HighlightGreen))
                LfsCompat.Later(() => Find.WindowStack.Add(new Dialog_TaskForce()));

            if (active.Count == 0) return;
            TaskForce first = Patch_WorkTab.First(active);
            string endLabel = "BO_TFEnd".Translate();
            float ew = LfsCompat.ButtonWidth(endLabel);
            float textX = btn.xMax + 8f, textW = right - ew - 6f - textX;
            if (textW < 120f) return;
            var textR = new Rect(textX, titleBar.y, textW, titleBar.height);
            Ui.TextFit(textR, Patch_WorkTab.StatusLine(active, first), LfsCompat.TextDim);
            TooltipHandler.TipRegion(textR, string.Join("\n\n", active.Select(f => f.Tip())));
            var endBtn = new Rect(right - ew, y, ew, 24f);
            if (LfsCompat.Button(endBtn, endLabel, "BO_TFEndTip".Translate(first.WorksLabel)))
                LfsCompat.Later(() => TaskForceManager.Instance?.End(first, true));
        }
    }
}
