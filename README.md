# ICE: Codex

![ICE: Codex](About/Preview.png)

A picture guide inside RimWorld: the **Codex** button in the bottom bar opens a small illustrated wiki. Contents on the left (mods,
folders, articles, all of it folds), one article on the right: big pictures, a few words, arrows, icons. Click any item picture to
jump to its article.

Under every article a folded **More** list shows where the item is made and what it goes into, read from the game itself. Things your
colony has not researched stay hidden until you do (setting).

- RimWorld **1.7**, no requirements, works with any mod list
- packageId `kir.ice.codex`
- Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3850494293

## For mod authors

Give your mod a manual. Add your own chapter in plain XML: articles, arrow chains, recipes, tabs, tables, spoilers, 100+ built-in
icons. **No C#, no dependency.**

**1. Load your Codex folder only when the Codex is there** (`LoadFolders.xml`):

```xml
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="kir.ice.codex">Codex</li>
  </v1.7>
</loadFolders>
```

No Codex → the folder is not read → no errors. Keep `/` in the list: once `LoadFolders.xml` exists, the game reads only the folders
it names.

**2. Write an article** (`Codex/Defs/MyMod_Codex.xml`):

```xml
<Defs>
  <ICE.CodexFolderDef>
    <defName>MyMod_Codex_Drinks</defName>
    <label>Drinks</label>
  </ICE.CodexFolderDef>

  <ICE.CodexCardDef>
    <defName>MyMod_Codex_Cider</defName>
    <label>Berry cider</label>
    <folder>MyMod_Codex_Drinks</folder>
    <icon>MyMod_BerryCider</icon>   <!-- your ThingDef -->
    <text>Pressed berries, a little fizz. Colonists love it after a long day.</text>
  </ICE.CodexCardDef>
</Defs>
```

That's it: the article appears under your mod's chapter, with your mod icon. The **More** block (made at, research…) fills itself
from your defs. Translate it like any def (`DefInjected/ICE.CodexCardDef/…`). Nothing goes into save files.

**Next steps:**

- [`About/Guide.md`](About/Guide.md) — the full guide: tutorial, every field, the icon set, the optional C# API, troubleshooting.
- [`About/Example/AnyMod`](About/Example/AnyMod) — a complete working example mod, one article per feature, comments on every line.
  Fastest start: copy it into your `Mods` folder, look at it in game, then take its `Codex/` folder into your mod.

## Building from source

`Source/ICECodex.csproj` builds `Assemblies/ICECodex.dll`. It references the game's `Assembly-CSharp.dll`; the default `RimWorldDir`
is the Steam path on macOS, change it for your system.

## Feedback

Issues and suggestions are welcome, especially about the XML format: what is awkward, what is missing.
