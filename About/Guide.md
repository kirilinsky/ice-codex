# ICE: Codex: the guide for mod authors

**Give your mod a manual.** ICE: Codex is the picture guide behind the "Codex" button in the bottom bar. Any mod can add its own
chapter to it in plain XML: folders, articles, item pictures, arrow chains, recipes, tabs, tables, spoilers. No C#, no dependency,
nine languages for the Codex itself.

This file is the whole documentation: a tutorial (part A), a complete reference of every field (part B), the icon set (part C), the
C# API (part D), rules and troubleshooting (part E).

The Codex is **ICE: Codex** (`kir.ice.codex`): one mod, no requirements, works with any mod list.

The example used everywhere: **AnyMod**, a tiny mod with berry cider (`AnyMod_BerryCider`), a cider press (`AnyMod_CiderPress`) and a
recipe (`AnyMod_MakeCider`). **It ships with this mod: `About/Example/AnyMod`**, a complete working mod with one article per Codex
feature, comments on every line and a German translation. Fastest start: copy that folder into your `Mods`, play with it, then take
its `Codex/` folder and `LoadFolders.xml` into your own mod and rename `AnyMod` to your prefix.

---

# Part A. Tutorial: from zero to a full chapter

Every step shows the whole article, exactly as in AnyMod: the lines under `<!-- NEW in this step: -->` are what the step teaches,
the rest (title, folder, text) is the article around it.

## 0. How it works (30 seconds)

- A Codex article is an ordinary **Def**, like a ThingDef. RimWorld loads it from your mod's XML by itself. No scanning, no
  registration, no C#.
- The Codex reads every `ICE.CodexCardDef` the game loaded and files it under **your mod's chapter** (named after your mod, with your
  mod icon), automatically.
- You do **not** depend on the Codex: your articles sit in a folder that loads only when the Codex is there.

## 1. Folder layout

```
AnyMod/
  About/About.xml                 ← your mod, as always
  Defs/AnyMod_Cider.xml           ← your mod's items, as always (they know nothing about the Codex)
  LoadFolders.xml                 ← NEW: loads Codex/ only with a Codex
  Codex/                          ← NEW: everything about the Codex lives here
    Defs/AnyMod_Codex.xml
    Languages/German (Deutsch)/DefInjected/ICE.CodexFolderDef/AnyMod_Codex.xml
    Languages/German (Deutsch)/DefInjected/ICE.CodexCardDef/AnyMod_Codex.xml
    Textures/UI/AnyMod/…          ← only if you add your own icons / pictures
```

## 2. LoadFolders.xml: the no-dependency trick

```xml
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="kir.ice.codex">Codex</li>
  </v1.7>
</loadFolders>
```

- `kir.ice.codex` = ICE: Codex.
- No Codex → the `Codex/` folder is not read → no red errors, nothing changes for the player.
- ⚠ Your mod had no LoadFolders.xml before? Once it exists, the game reads ONLY the folders listed. Keep `/` (and your version
  folders like `1.7`, if you have them) in the list.
- ⚠ One `<v1.7>` block, no `<default>` block (1.7 shows a "deprecated" error for it).


## 3. The file, and folders (optional)

All Codex defs of your mod can live in one ordinary defs file, `Codex/Defs/AnyMod_Codex.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- folders and articles go here: every example below is pasted inside <Defs> -->
</Defs>
```

Folders:

```xml
<ICE.CodexFolderDef>
  <defName>AnyMod_Codex_Drinks</defName>
  <label>Drinks</label>
  <glyph>Mug</glyph>                      <!-- a Codex icon by name (step 12), or <icon>ThingDef</icon> -->
  <order>10</order>                       <!-- smaller = higher -->
</ICE.CodexFolderDef>

<ICE.CodexFolderDef>
  <defName>AnyMod_Codex_Secrets</defName>
  <label>Secrets</label>
  <glyph>Rare</glyph>
  <parent>AnyMod_Codex_Drinks</parent>    <!-- a subfolder: a caption inside Drinks -->
</ICE.CodexFolderDef>
```

In the game: the contents on the left are a short list, never a deep tree. **AnyMod** (your mod icon) is a heading, Drinks is a
row under it, a click opens it and shows its articles. A subfolder (Secrets) does not fold: it is a small caption inside Drinks
with its articles under it, however deep you nest. One folder is open at a time, and the folder of the article on the page opens
by itself. A folder with a single article is shown as that article. No folder at all? Articles sit right under your mod.


## 4. The smallest article

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Cider</defName>
  <label>Berry cider</label>
  <folder>AnyMod_Codex_Drinks</folder>
  <order>10</order>
  <icon>AnyMod_BerryCider</icon>          <!-- your ThingDef: small in the tree, big on the page -->
  <text>Pressed berries, a little fizz. Sweet, light, and colonists love it after a long day.</text>
</ICE.CodexCardDef>
```

In the game: the paper page: big cider icon, the title, the text. Under it, folded, **"More"**: made at the cider press, research
Brewing. The Codex read that from your RecipeDef / ThingDef, you wrote nothing.


## 5. A chain with arrows: `<steps>`

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Chain</defName>
  <label>From berries to cider</label>
  <folder>AnyMod_Codex_Drinks</folder>
  <order>20</order>
  <glyph>Chain</glyph>
  <text>Three steps, no magic.</text>
  <!-- NEW in this step: -->
  <steps>
    <li>
      <things><li><thing>RawBerries</thing><count>10</count></li></things>
      <label>Berries</label>                <!-- under the icons -->
      <arrow>press</arrow>                  <!-- on the arrow to the NEXT step -->
      <at>AnyMod_CiderPress</at>            <!-- a station drawn under that arrow -->
    </li>
    <li>
      <things><li><thing>AnyMod_BerryCider</thing><count>5</count></li></things>
      <label>Cider</label>
      <arrow>serve</arrow>
    </li>
    <li>
      <things><li>Beer</li><li>AnyMod_BerryCider</li></things>
      <join>/</join>                        <!-- "/" = one of them, "+" (default) = all of them -->
      <label>Party!</label>
    </li>
  </steps>
</ICE.CodexCardDef>
```

In the game: three big tiles joined by arrows, "×10" / "×5" on the tiles, the press under the first arrow. Wraps on a narrow window.


## 6. Facts with pictures: `<points>`

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Facts</defName>
  <label>Cider facts</label>
  <folder>AnyMod_Codex_Drinks</folder>
  <order>30</order>
  <glyph>Info</glyph>
  <!-- NEW in this step: -->
  <points>
    <li><glyph>Thermometer</glyph><text>Keep it cool: it spoils in the heat.</text></li>
    <li><glyph>MoodUp</glyph><text>A glass after work lifts the mood.</text></li>
    <li><thing>RawBerries</thing><text>Any berries will do.</text></li>      <!-- a real item icon, clickable -->
    <li><glyph>Bullet</glyph><text>Or a plain list,</text></li>             <!-- a dot, rows close together -->
    <li><glyph>Bullet</glyph><text>one dot per line.</text></li>
  </points>
</ICE.CodexCardDef>
```


## 7. A recipe in one line, a note, hide until researched

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Pressing</defName>
  <label>Pressing cider</label>
  <folder>AnyMod_Codex_Workshop</folder>
  <order>10</order>
  <glyph>Recipe</glyph>
  <!-- NEW in this step: -->
  <recipe>AnyMod_MakeCider</recipe>         <!-- ingredients → station → product, read from the RecipeDef: never out of date -->
  <tip>Build the press next to the freezer: fresh berries, no walking.</tip>   <!-- the yellow note -->
  <research><li>Brewing</li></research>      <!-- hidden while not researched -->
</ICE.CodexCardDef>
```

`<tipKind>` = the note's icon: `Tip` (bulb, default), `Info`, `Attention`, `Wip`. Hidden articles: the player sees "N hidden" by
the tick "Hide not researched" and can untick it (also in Mod settings → ICE: Codex). `<requiresMod>package.id</requiresMod>` hides
an article without some other mod.


## 8. Links: `<seeAlso>`, item icons

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Press</defName>
  <label>Cider press</label>
  <folder>AnyMod_Codex_Workshop</folder>
  <order>20</order>
  <icon>AnyMod_CiderPress</icon>
  <text>A wooden press for berries. Needs brewing research.</text>
  <tip>Attention: one press is enough for a whole colony.</tip>
  <tipKind>Attention</tipKind>
  <!-- NEW in this step: -->
  <seeAlso>
    <li>AnyMod_Codex_Pressing</li>
    <li>AnyMod_Codex_Cider</li>
  </seeAlso>
</ICE.CodexCardDef>
```

In the game: "See also" chips at the bottom. Links work **both ways**: "Berry cider" now shows "Cider press" too, even when the
link comes from another mod's chapter. Every item icon anywhere in the Codex opens that item's article (blue frame on hover;
`<about><li>ThingDef</li></about>` makes more items point to an article).


## 9. Tabs: `<tabs>`

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Year</defName>
  <label>Cider through the year</label>
  <folder>AnyMod_Codex_Drinks</folder>
  <order>40</order>
  <glyph>Calendar</glyph>
  <!-- NEW in this step: -->
  <text>Every season has its cider. Pick one.</text>
  <tabs>
    <li>
      <label>Summer</label>
      <text>Berries everywhere: press every day.</text>
      <points><li><glyph>Sun</glyph><text>Pick berries in the morning.</text></li></points>
    </li>
    <li><label>Autumn</label><text>The last berries make the sweetest cider.</text><tip>Fill the freezer now.</tip></li>
    <li><label>Winter</label><text>No berries outside: frozen ones work too.</text></li>
  </tabs>
</ICE.CodexCardDef>
```

A tab takes everything an article takes: text, image, steps, points, recipe, tip, table, secret.


## 10. Tables: `<table>`

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Berries</defName>
  <label>Which berries?</label>
  <folder>AnyMod_Codex_Drinks</folder>
  <order>50</order>
  <glyph>Fruit</glyph>
  <text>What goes into the press, and what comes out.</text>
  <!-- NEW in this step: -->
  <table>
    <caption>Per 10 berries</caption>       <!-- wiki |+ -->
    <sortable>true</sortable>               <!-- click a header: ▲, ▼, off -->
    <header><li>Berries</li><li>Cider</li><li>Taste</li></header>   <!-- wiki ! !! -->
    <rows>
      <li>                                  <!-- wiki |- -->
        <li><thing>RawBerries</thing><text>Wild berries</text></li>   <!-- item icon + text -->
        <li>5</li>                          <!-- plain text -->
        <li>sweet</li>
      </li>
      <li>
        <li><glyph>Frost</glyph><text>Frozen berries</text></li>      <!-- glyph + text -->
        <li>4</li>
        <li>a bit flat</li>
      </li>
      <li>
        <li><text>Your own berries? Add a row.</text><span>3</span></li>   <!-- span = colspan -->
      </li>
    </rows>
  </table>
</ICE.CodexCardDef>
```

Numbers sort as numbers. Columns size themselves; a wide table wraps its text.


## 11. Spoilers: `<spoiler>`, `<secret>`

```xml
<ICE.CodexCardDef>
  <defName>AnyMod_Codex_Ghost</defName>
  <label>The cellar ghost</label>
  <folder>AnyMod_Codex_Secrets</folder>
  <order>10</order>
  <glyph>Eye</glyph>
  <text>Leave a glass of cider in the cellar overnight. In the morning it is empty.</text>
  <!-- NEW in this step: -->
  <spoiler>true</spoiler>                   <!-- the whole article is an easter egg -->
  <secret>Nobody knows who drinks it. The cook has a guess.</secret>   <!-- one hidden line -->
</ICE.CodexCardDef>
```

In the game: the tree says ★ "Easter egg" instead of the title; the page shows a dark card "An easter egg lives here…" and "Show it
anyway". The choice is remembered; the ★ by the title hides it again. A `<secret>` is a dark bar "Spoiler: click to show".


## 12. Icons: 109 glyphs, or your own

`<glyph>Name</glyph>` works in folders, articles, points and table cells. All names: part C. Your own: `<glyph>UI/AnyMod/MyIcon</glyph>`
A coloured texture of your own (not a white glyph): put "!" before its path, e.g. `<glyph>!UI/Icons/MyIcon</glyph>`, and it is drawn untinted.

(any path with "/") → `Codex/Textures/UI/AnyMod/MyIcon.png`, **pure white on transparent**, 64-128 px square: the Codex tints it.
A big picture in an article: `<image>UI/AnyMod/Cellar</image>` → `Codex/Textures/UI/AnyMod/Cellar.png`, any colours, drawn as is,
never wider than the page.

## 13. Translation

DefInjected, like any def. Folder by def class, keys = `defName.field`, lists by number from 0:

```xml
<!-- Codex/Languages/German (Deutsch)/DefInjected/ICE.CodexCardDef/AnyMod_Codex.xml -->
<LanguageData>
  <AnyMod_Codex_Cider.label>Beerencider</AnyMod_Codex_Cider.label>
  <AnyMod_Codex_Chain.steps.0.arrow>pressen</AnyMod_Codex_Chain.steps.0.arrow>
  <AnyMod_Codex_Facts.points.2.text>Jede Beere tut es.</AnyMod_Codex_Facts.points.2.text>
  <AnyMod_Codex_Year.tabs.1.tip>Jetzt den Kühlraum füllen.</AnyMod_Codex_Year.tabs.1.tip>
  <AnyMod_Codex_Berries.table.header.0>Beeren</AnyMod_Codex_Berries.table.header.0>
  <AnyMod_Codex_Berries.table.rows.0.cells.0.text>Wilde Beeren</AnyMod_Codex_Berries.table.rows.0.cells.0.text>
  <AnyMod_Codex_Ghost.secret>Niemand weiß, wer ihn trinkt.</AnyMod_Codex_Ghost.secret>
</LanguageData>
```

Folders: `ICE.CodexFolderDef/` with `<AnyMod_Codex_Drinks.label>Getränke</AnyMod_Codex_Drinks.label>`. Any game language works the same way: the folder name of that language (`French (Français)`, `Russian (Русский)` …). The Codex's own buttons ship in 9 languages.



---

# Part B. Reference: every field

Every text field (marked **T**) is translatable through DefInjected (`defName.field`, lists by number from 0, nested:
`defName.tabs.1.points.0.text`). Def references (marked **D**) are defNames; a wrong one is reported in the log with your defName.

## ICE.CodexFolderDef

| Field | Type | Default | What it does |
|---|---|---|---|
| `defName` | string | - | unique, prefix it with your mod (`AnyMod_Codex_…`) |
| `label` **T** | string | - | the name in the contents |
| `icon` **D** | ThingDef | none | an item icon in front of the name |
| `glyph` | glyph name / path | `Folder` | a Codex icon instead of `icon` |
| `order` | int | 1000 | position among its siblings (folders and articles together); smaller = higher, ties by name |
| `parent` **D** | CodexFolderDef | none | makes it a subfolder: shown as a caption inside its top folder (any depth, up to 12); none = right under your mod |

The top level (your mod's chapter) is never written: it is made from the mod that owns the article: its name, its icon
(`About/ModIcon.png`), chapters sorted by load order. A folder of another mod can be used as `folder` / `parent`: your chapter then
gets a folder with the same name and icon (articles always stay in the chapter of the mod they come from).

## ICE.CodexCardDef (an article)

| Field | Type | Default | What it does |
|---|---|---|---|
| `defName` | string | - | unique |
| `label` **T** | string | - | the line in the contents and the title |
| `folder` **D** | CodexFolderDef | none | where it sits; none = right under your mod |
| `order` | int | 1000 | position in its folder |
| `icon` **D** | ThingDef | none | small in the contents, big next to the title; this item's icons anywhere in the Codex open this article; turns on the automatic "More" block |
| `glyph` | glyph name / path | none | a Codex icon instead of `icon` (big, next to the title) |
| `text` **T** | string | none | the opening lines, large font. Keep it to two lines |
| `image` | texture path | none | a big picture under the text, any colours, at most the page width |
| `recipe` **D** | RecipeDef | none | drawn as ingredients → station → product, from the def itself |
| `steps` | list of steps | none | an arrow chain (below) |
| `points` | list of points | none | facts, one per line, each with a picture (below) |
| `table` | table | none | a wiki table (below) |
| `tip` **T** | string | none | the yellow note |
| `tipKind` | glyph name | `Tip` | the note's icon: `Tip` (bulb), `Info`, `Attention`, `Wip` (any glyph works) |
| `secret` **T** | string | none | one hidden line: a dark bar "Spoiler: click to show" |
| `tabs` | list of tabs | none | wiki tabs under the body (below) |
| `spoiler` | bool | false | the whole article is an easter egg: masked in the contents, search, links and tooltips until the player chooses to read it |
| `about` **D** | list of ThingDef | none | more items whose icons open this article (the `icon` is always one of them) |
| `seeAlso` **D** | list of CodexCardDef | none | "See also" chips; the other article links back by itself |
| `research` **D** | list of ResearchProjectDef | none | hidden until all are finished (only while the player's "Hide not researched" is on) |
| `requiresMod` | packageId | none | hidden unless that mod is active |

Drawing order of an article: title → `text` → `image` → `recipe` → `steps` → `points` → `table` → `tip` → `secret` → `tabs` →
See also → "More" (folded) → end mark.

Automatic hiding without `research`: an article whose `icon` is a building that needs research, or whose `recipe` is not researched
yet, is hidden the same way.

## Step (`<steps><li>`)

| Field | Type | Default | What it does |
|---|---|---|---|
| `things` | list of items | - | the icons of this step: `<li>DefName</li>` or `<li><thing>DefName</thing><count>5</count></li>` ("×5" on the tile) |
| `join` | `+` or `/` | `+` | between the icons: `+` all of them, `/` one of them |
| `label` **T** | string | none | under the icons |
| `arrow` **T** | string | none | on the arrow to the NEXT step (last step: no arrow) |
| `at` **D** | ThingDef | none | a station drawn under that arrow |

## Point (`<points><li>`)

| Field | Type | What it does |
|---|---|---|
| `glyph` | glyph name / path | the picture; `Bullet` = a plain list dot with rows close together; none and no `thing` = `Info` |
| `thing` **D** | ThingDef | a real item icon instead (clickable) |
| `text` **T** | string | the line |

## Tab (`<tabs><li>`)

| Field | What it does |
|---|---|
| `label` **T** | the tab's name (none = its number) |
| `text` **T**, `image`, `recipe` **D**, `steps`, `points`, `table`, `tip` **T**, `tipKind`, `secret` **T** | exactly as in an article, drawn inside the tab |

The first tab is open by default; the open tab is remembered while the game runs. Tabs wrap to a second row when they do not fit.

## Table (`<table>`)

| Field | Type | What it does |
|---|---|---|
| `caption` **T** | string | the line above the table (wiki `|+`) |
| `sortable` | bool | click a header: ascending ▲, descending ▼, off. Numbers sort as numbers ("8" before "10", "−5" before "3") |
| `header` **T** | list of strings | the header cells (wiki `!` / `!!`) |
| `rows` | list of rows | each row: `<li>` with its cells straight inside (wiki `|-`, `|`, `||`) |

Cell (`<rows><li><li>`): `<li>plain text</li>`, or

| Field | Type | What it does |
|---|---|---|
| `text` **T** | string | the text |
| `thing` **D** | ThingDef | an item icon in front (clickable) |
| `glyph` | glyph name / path | a Codex icon in front |
| `span` | int, default 1 | colspan |

Translation keys of a cell: `defName.table.rows.<row>.cells.<cell>.text` (a plain-text cell is a `text` too). Column widths follow the
content (one cell at most 320 px wide when measuring); a table wider than the page shrinks and its text wraps.

## What the player gets for free

- **The contents tree**: your chapter, folders folded the first time; what the player opens stays open (saved). A folded folder shows
  how many articles it holds.
- **Search**: by article title, and by mod or folder name ("AnyMod" lists your whole chapter); the first 200 matches.
- **Links**: every item icon with an article opens it (blue frame on hover, tooltip "Click: open …"); other icons open the game's
  info card. A back button returns along the path.
- **"More"** (folded, under every article with an `icon`): Made at · Used in · Drying · Grows on · Harvest · Built from · Research,
  read from RecipeDefs / ThingDefs / plants, at most 12 rows per section, every icon clickable. Other mods can add sections (part D).
- **Hide not researched** (on by default, a tick above the tree and in Mod settings → ICE: Codex): hides articles for things the
  colony cannot have yet; the tick shows how many are hidden.
- **Spoilers**: revealed easter eggs are remembered; the ★ next to the title hides one again.

---

# Part C. The icon set (glyphs)

White icons the Codex tints itself. Use them by name in `<glyph>`. These names are **public API**: they are never renamed or removed;
new ones get added. A name that does not exist draws nothing (no error). `Bullet` is drawn by code (a dot).

<!-- glyphs:start (read by tools/glyph_board.py, keep the two-space indent) -->
```
  Arrows      ArrowRight ArrowDown ArrowLong ArrowSolid ArrowReturn Back
  Notes       Info Attention Tip Wip Rare Link End Plus Bullet
  Kinds       Recipe Chain Mechanics Mods Folder Book
  Actions     Search Check Pencil Trash Reset Sliders Toggle Lock Unlock Eye
              Bell Scrape Broom Shovel Pickaxe
  Taste       Heart Star Favourite Untried Shades MoodUp MoodDown
  Drinks      Mug SoftDrink NoAlcohol
  People      Child Birthday Calendar
  Things      Coin Bread Thermometer SaltCrystal Chest Dice Power Puzzle Combat
  Farm        Grain Barn WateringCan Basket Fruit Grass Sheep Sack Scoop Jar Dropper Meal
  Weather     Sun Cloud Rain Frost
  Time        Timer Swap Cycle
  Numbers     Balance Order Percent Growth Money Wallet Tune
  Crafts      Tools Work Chef Art Medicine Music Headphones FirstAid Repair Fuel Market
  World       Forest Mountain Sea Water Desert Cave Stones Ingots Space Planet Rocket Meteor
  Fight       Swords Helmet Target
```
<!-- glyphs:end -->

Your own icon: any glyph containing "/" is a texture path (`<glyph>UI/AnyMod/Barrel</glyph>`): pure white on transparent, 64-128 px.

---

# Part D. C# (optional, most mods never need it)

## Add rows to the "More" block

```csharp
using System;
using System.Collections.Generic;
using Verse;

[StaticConstructorOnStartup]
static class AnyModCodex
{
    static AnyModCodex()
    {
        ICE.CodexAuto.Register(new Func<ThingDef, IEnumerable<ICE.CodexAutoRow>>(Rows));
    }

    static IEnumerable<ICE.CodexAutoRow> Rows(ThingDef t)
    {
        if (t.defName != "AnyMod_BerryCider")
            return null;
        return new List<ICE.CodexAutoRow>
        {
            new ICE.CodexAutoRow
            {
                section = "AnyMod_Codex_AgesIn",                        // a Keyed translation key, or plain text
                groups = { new List<ThingDef> { ThingDefOf.WoodLog } }, // icon groups, an arrow between two groups
                label = "an oak cask, 10 days",
            },
        };
    }
}
```
`CodexAutoRow`: `section` (title; rows with the same title share it), `groups` (list of icon lists), `label` (text after the icons).
Called once per item, when its article is first opened.

## Open the Codex on an item's article

```csharp
bool opened = ICE.MainTabWindow_Codex.OpenFor(thingDef);   // false = no article about it (or no Codex)
```
Good for an "Open in Codex" gizmo or button.

## Rules for any DLL using the API

- Reference `ICECodex.dll` with **Copy Local = false** (never ship it), and run this code only when the Codex is active
  (`ModsConfig.IsActive("kir.ice.codex")`), e.g. put the class in a separate assembly loaded
  from your Codex load folder.
- **No ICECodex type in your own type signatures**: no field of `CodexAutoRow`, no `yield` iterator returning it, no lambda the
  compiler caches in a static field. Return a `List`, pass a named method. Otherwise, when your DLL loads before ICECodex.dll, the
  game cannot read your assembly's types and refuses all of it.

---

# Part E. Rules, style and troubleshooting

## Do / don't

- **Prefix** every defName with your mod (`AnyMod_Codex_…`): one namespace for all mods.
- **Minimum text, maximum pictures**: two lines of `text`, then points, chains, tabs, tables. Players open the Codex for an answer,
  not an essay.
- One article = one question ("How do I make cider?", "Which berries?"). Tabs when the same question has a few sides.
- Put easter eggs behind `<spoiler>`: let the players choose to be surprised.
- Never patch or replace the Codex's own defs; add yours.

## Load order and compatibility

- Your Codex defs load from your own folder; they work in any load order relative to ICE: Codex.
- Nothing goes into save files: add, change or remove articles at any time.

## Guard rails (what the Codex does with a broken article)

One bad article never breaks the Codex. Unknown defNames in lists are dropped; an article that throws while drawing shows "This
article has an error (mod: …)" on its page and the rest keeps working. Limits per article (more is cut, and the log says what):
text fields 3000 characters, 12 steps × 8 things, 40 points, 12 tabs, tables 200 rows × 12 columns, 30 "see also" links.
`<size>` rich-text tags are removed (colour and bold are fine). Every cut is listed in the log with your defName.
A fixed article shows an orange bar on its page: "This article has markup problems … Author of <your mod>: check <defName>";
with dev mode on, the bar lists every problem. Fix them and the bar is gone.

## Troubleshooting

| You see | Why | Fix |
|---|---|---|
| red "Could not find type ICE.CodexCardDef" | your Codex defs load without a Codex | the `IfModActive` load folder (step 2) |
| your mod's other content vanished | a new LoadFolders.xml without `/` | list `/` (and your version folders) |
| "deprecated" error about LoadFolders | a `<default>` block | use only `<v1.7>` |
| an article is missing | `research` not done with "Hide" on; `requiresMod` not active; typo in `folder` | untick "Hide not researched"; check the log |
| a glyph is empty | name typo; own texture not white-on-transparent or wrong path | part C; the path is relative to `Textures/` without `.png` |
| a translation does not apply | key path wrong | `defName.field`, lists from 0: `tabs.1.table.rows.0.cells.2.text` |
| an icon does not open your article | the item is not your article's `icon` / `about` | add it to `<about>` |
| wrong order | `order` equal → by name | set `order` |

Test with dev mode on: XML errors name the defName and field.

---

## Stability promise

Def classes (`ICE.CodexFolderDef`, `ICE.CodexCardDef`), their fields, the glyph names and `CodexAuto.Register` /
`MainTabWindow_Codex.OpenFor` stay. New fields and glyphs may be added; nothing you wrote stops working.
