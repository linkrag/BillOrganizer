# Changelog - Colony Organizer

Versioning: SemVer. 1.0.0 = first Steam Workshop publication (2026-11-07). MINOR = new feature, PATCH = fixes/tweaks. Before each Workshop upload, bump `<modVersion>` in `About/About.xml`, this file and the Changelog section of `Docs/WORKSHOP_DESCRIPTION.txt` together (player-facing text, English).

## 1.4.6 (2026-12-29)
- "+N more materials" in the details is now a button: it opens the whole list, so you can click any material (cloth...) and see the item's stats with it.
- A material the recipe already takes as a fixed ingredient (devilstrand on the gorka) is no longer offered as the item's material, in the details or in the queue.
- Fixed: after picking materials for a bill in the queue, colonists could still use such a hidden material. Bills already in the queue keep their settings until you pick a material again.
- Fixed: Compare painted work and minimum skill the wrong way round. The lowest is now green.

## 1.4.5 (2026-12-28)
- New: apparel by layer. Torso, legs, hands, feet and accessories split by the game's own layers (skin, middle, outer, utility, modded ones) when the bench has enough of them; this replaces Armor / Outerwear / Clothes.
- New: "Layer" filter above the recipe list, with counts. An item shows in every layer it takes (marine armor in middle and in outer).
- Recipe rows, details and Compare show the layers of apparel; the details also list the body parts it covers.
- Fixed: "Do X times" in the recipe details kept the number of the previous recipe (50 on one drug became 50 on the next, also with the row "+"). Every recipe now starts at 1, or one batch in "Until X".
- The number you pick for a recipe is remembered for that recipe (and each mode) until you quit the game.
- Next to Copies, the details show how many items the bills make (7 copies of a x4 recipe "= 28 items"; copies and "Do X times" count bills and crafts, so they step by 1).
- Fixed with [LFS] UI Rethemed: its stretched inspect pane tabs and its Architect title bar still clicked the resource list under them.

## 1.4.4 (2026-12-27)
- Fixed: clicking the inspect pane tabs (Gear, Log, Social...) where they sit over the resource list clicked the resource under them (selecting a stack and moving the camera) instead of opening the tab.
- The resource list, the pinned panel and the vanilla readout no longer react (click, scroll, highlight, tooltip) under windows drawn on top of them, such as an open Gear tab or the Architect build buttons when the list is wide.

## 1.4.3 (2026-12-17)
- Compatibility with [LFS] UI Rethemed: the "Babies" column (auto slaughter) and the "Task force" button (Work tab) now show inside its themed windows, in its own style. Its auto-slaughter window also counts protected babies like the vanilla one (out of Total and Young).
- When UI Rethemed - Work has 24-hour schedules, the task force window warns that those schedules set the priority back for the colonists that have one.

## 1.4.2 (2026-12-07)
- Compatibility: when another mod already replaces the resource list on the left (e.g. Resource Readout+), the organized resource list and the pinned resources panel step aside instead of drawing on top of it. Detected automatically, for any such mod.
- The resource list option is now Automatic / Always this one / Off; the settings show which mod was detected. "Always this one" hides the other mod's list.

## 1.4.1 (2026-11-18)
- Fixed: "Until X" in the recipe details kept the target of the previous recipe (e.g. 200 from ammo made a x4 potion bill start at 200). Every recipe now starts at one batch of its own, and the presets and -/+ go from there.

## 1.4.0 (2026-11-15)
- New: allow several materials in a bill without opening the vanilla dialog. Right click the material button (recipe details or a queue card) for a checklist with your stock, plus All / None / Default.
- The material button opens a compact list with stock (replaces the long menu): click one to pick it, or "Pick several..." to switch to the checklist.
- Meals, drugs and other bills without a material can now choose their ingredients the same way (e.g. only berries in a dessert).
- Long lists (100+ ingredients) have a search box and category headers; a header click toggles the whole group, and a partly allowed group shows the game's "partial" box.
- Groups can be collapsed with the arrow on their header (Shift+click: all groups); collapsed groups are remembered for the session.
- Checkboxes can be dragged like the game's own filter: press on one and drag to set the rows (and group headers) you pass over.
- Meals with several ingredient lines (meat + vegetables) show what each line allows, e.g. "Pork" instead of a long list; picking one ingredient only narrows its own line.
- The materials list says how to click: one material, or Ctrl+click to add or remove. Ctrl+click also works in the compact list and switches it to checkboxes.
- In the materials list of the details, Ctrl+click adds or removes a material.
- "Can make" counts every allowed material or ingredient, and new bills get a name like "(Steel, Plasteel)".

## 1.3.1 (2026-11-15)
- Fixed: operations (e.g. peg leg) added from a colonist's Operations tab opened the recipe window and made a bill without a body part: the doctor used up the ingredients but no surgery happened.
- Operations now always use the vanilla menu, where you pick the body part (left/right leg...). Colonists, animals and mechs.
- Broken operation bills in existing saves are removed on load, with a message.

## 1.3.0 (2026-11-13)
- New Work task force: raise work types on many colonists for a set time, then priorities return automatically.
- Priorities you change by hand are kept; end it early or take out a single colonist. Saved with the game.
- Optional "interrupt current work" switches colonists over at once, never cutting rescues, treatment or firefighting.
- New Babies column in auto slaughter: babies are protected by default and left out of the limits.
- Until X now steps by what one craft makes (5 for x5 shells), also in vanilla and other mods' bill lists.
- Bill targets snap to whole batches, including new bills, saved bills and Max.
- Task force, baby column and batch stepping can each be turned off in mod settings.

## 1.2.1 (2026-11-12)
- Compact tab has its own paste button next to Actions and a header with a close button, no longer overlapping.
- Locked or removed recipes never show up; clicking such a bill just shows a message.
- Bonus columns now follow the current search and filters.
- Compare panel names are no longer cut short; items without armor no longer show zero armor rows.

## 1.2.0 (2026-11-11)
- New Bonuses and effects: stats when equipped (e.g. mechanitor bandwidth), abilities, shields, implants, mech and drug effects.
- Bonuses appear in details, compare, a list marker and sortable columns; search them with + (e.g. +bandwidth).
- Presets now set the value on first click and add it on repeat clicks; +/- moves one unit.
- Fixed Ctrl/Shift tooltips that had x10 and x100 swapped; they now show your own game keys.
- Queue card +/- moves by whole batches in Until X; minus no longer revives a finished bill.
- Clicking a queue card now opens its recipe more reliably; Until X can no longer go below one batch.

## 1.1.0 (2026-11-10)
- New Copy queue in the queue Actions menu: copy a whole bench queue and paste it on another bench.
- Quantity presets are now multiples (1x, 5x, 25x, 50x) of one repeat, or of the recipe step for Until X.
- Switching between Do X times and Until X now resets the amount instead of carrying it over.
- Fixed mod settings disappearing after toggling the resource list or compact tab.

## 1.0.0 (2026-11-07)
- Searchable recipe window replaces the Add bill menu, with recipes grouped in a tree (weapons, ammo by caliber, apparel by body part, and more).
- Sortable stat columns with bars, a detail panel with ingredients and armor per material, and side-by-side compare.
- Can make N: batches your stockpile allows, the limiting ingredient and a Max button.
- Compact bill tab with a card-style queue: drag to reorder, pause, copy, change material, batch actions.
- Queue templates saved across saves, linked benches sharing one queue, and bench priority in the Bills window.
- Organized resource list with search and sorting; Ctrl+click pins a resource with stock alerts.
- Combat Extended support (optional); a Recipes button on every bench keeps it working with Nice Bill Tab and Dubs Mint Menus.
