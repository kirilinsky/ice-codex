using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ICE;

// ICE Codex: a small wiki inside the game — "between a tutorial, an encyclopedia,
// notes and grandma's recipe cards", for players who do not know the recipes, chains, rare things, integrations and mechanics.
// Minimum text, maximum pictures, nothing crammed. The TABLE OF CONTENTS is the base: always on the left, a tree that folds —
// mod (automatic: whose def the article is) → folders of any depth → articles. On the right ONE article (a "card"). Articles link
// to each other: "see also" chips, and every item icon opens the article about that item (or the game's info card).
// Everything is XML, no C# (any mod):
//
//   <ICE.CodexFolderDef>
//     <defName>MyMod_Codex_Drinks</defName>
//     <label>Drinks</label>
//     <icon>MyMod_Whisky</icon>                 <!-- optional, a ThingDef -->
//     <order>10</order>
//     <parent>MyMod_Codex_Other</parent>         <!-- optional: a subfolder; none = right under the mod -->
//   </ICE.CodexFolderDef>
//
//   <ICE.CodexCardDef>
//     <defName>MyMod_Codex_Whisky</defName>
//     <label>Whisky</label>                      <!-- the line in the contents + the title -->
//     <folder>MyMod_Codex_Drinks</folder>        <!-- optional: none = right under the mod -->
//     <order>10</order>
//     <icon>MyMod_Whisky</icon>                  <!-- ThingDef: small in the contents, big on the card -->
//     <image>UI/Codex/MyMod_Whisky</image>       <!-- optional big picture (texture path) -->
//     <text>Oats become whisky. Slow, but worth it.</text>
//     <steps>                                    <!-- big icons joined by arrows -->
//       <li>
//         <things><li>RawOats</li><li><thing>WoodLog</thing><count>5</count></li></things>
//         <join>+</join>                         <!-- "+" all of them (default) or "/" one of them -->
//         <label>oats</label>                    <!-- under the icons -->
//         <arrow>6 days</arrow>                  <!-- on the arrow to the NEXT step -->
//         <at>MyMod_WashTank</at>                <!-- station drawn under that arrow -->
//       </li>
//       <li><things><li>MyMod_Whisky</li></things></li>
//     </steps>
//     <points>                                   <!-- short facts, one per line, each with a picture -->
//       <li><glyph>Info</glyph><text>Bees sleep at night.</text></li>
//       <li><thing>MyMod_Cask</thing><text>An oak cask gives the colour.</text></li>
//       <li><glyph>UI/Icons/MyMod_Sweet</glyph><text>Sweet.</text></li>   <!-- a glyph with "/" = any white texture path -->
//       <li><glyph>Bullet</glyph><text>Sweetness: dry … sweet</text></li>   <!-- Bullet = a plain list item: a dot, rows close -->
//     </points>
//     <recipe>MyMod_MakeWhisky</recipe>          <!-- or: ingredients → station → product drawn from the recipe itself -->
//     <tip>Older cask, better whisky.</tip>      <!-- the yellow note -->
//     <tipKind>Attention</tipKind>               <!-- its glyph: Tip (default, a bulb), Info, Attention, Wip -->
//     <glyph>Recipe</glyph>                      <!-- instead of <icon>: a Codex glyph — Recipe, Chain, Mechanics, Mods, Rare, Info,
//                                                     Attention, Tip, Link, Wip, Folder, Search, Trash, Check, Pencil, Heart, Star,
//                                                     Lock, Unlock, Eye, Bell, Book, Coin, Mug, Bread, Thermometer, Reset, Bullet
//                                                     (folders take <glyph> too) -->
//     <about><li>MyMod_Whisky</li></about>       <!-- things this article explains: their icons anywhere in the Codex link here
//                                                     (the <icon> thing is always one of them) -->
//     <seeAlso><li>MyMod_Codex_Cask</li></seeAlso>   <!-- links work BOTH ways: the cask article shows this one too ("what links
//                                                     here"), so a mod links to another mod's article without that mod knowing -->
//     <requiresMod>some.package.id</requiresMod> <!-- optional: hidden without that mod -->
//   </ICE.CodexCardDef>
//
// Translation: DefInjected, like any def — <defName>.label / .text / .tip / .steps.0.label / .steps.0.arrow.
public class CodexFolderDef : Def
{
	public ThingDef icon;
	public string glyph;   // no item icon: a Codex glyph by name — Folder (default), Recipe, Chain, Mechanics, Mods, Rare, Info, Attention, Tip, Link, Wip
	public int order = 1000;
	public CodexFolderDef parent;
}

public class CodexCardDef : Def
{
	public CodexFolderDef folder;
	public int order = 1000;
	public ThingDef icon;
	public string glyph;          // no item icon: a Codex glyph by name (see CodexFolderDef.glyph)
	public string tipKind = "Tip"; // the glyph of the note: Tip (bulb), Info, Attention, Wip
	public string image;
	[MustTranslate] public string text;
	public List<CodexStep> steps;
	public List<CodexPoint> points;
	public RecipeDef recipe;
	[MustTranslate] public string tip;
	public List<ThingDef> about;
	public List<CodexCardDef> seeAlso;
	public string requiresMod;
	public List<ResearchProjectDef> research; // optional: hidden until these are done (setting "hide not researched")
	public CodexTable table;      // a wiki table (CodexTable.cs)
	public List<CodexTab> tabs;   // wiki tabs under the body: each tab = its own text / image / steps / points / recipe / tip
	public bool spoiler;          // an easter egg: masked in the contents, the card asks before showing (CodexExtras.cs)
	[MustTranslate] public string secret; // a hidden line: a dark box, click to read

	[Unsaved] private Texture2D tex;
	[Unsaved] private bool texTried;

	public bool Visible => requiresMod.NullOrEmpty() || ModsConfig.IsActive(requiresMod);

	public Texture2D Image
	{
		get
		{
			if (!texTried)
			{
				texTried = true;
				tex = image.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(image, reportFailure: false);
			}
			return tex;
		}
	}

	// Guard rails: after cross-references, drop
	// null entries (a wrong defName), cap sizes that would cost every frame. Problems are listed by ConfigErrors (log, dev mode).
	[Unsaved] private List<string> problems;

	public List<string> Problems => problems;

	public override void ResolveReferences()
	{
		base.ResolveReferences();
		problems = new List<string>();
		CodexLimits.Clean(this, problems);
	}

	public override IEnumerable<string> ConfigErrors()
	{
		foreach (string e in base.ConfigErrors())
			yield return e;
		if (problems != null)
			foreach (string p in problems)
				yield return p;
		int depth = 0;
		for (CodexFolderDef f = folder; f != null; f = f.parent)
		{
			if (++depth > 12)
			{
				yield return "folder " + folder.defName + ": parents go in a circle (or deeper than 12)";
				break;
			}
		}
	}
}

public class CodexStep
{
	public List<CodexItem> things = new List<CodexItem>();
	public string join = "+";
	[MustTranslate] public string label;
	[MustTranslate] public string arrow;
	public ThingDef at;
}

// One short fact with its picture: a Codex glyph or an item icon.
public class CodexPoint
{
	public string glyph;
	public ThingDef thing;
	[MustTranslate] public string text;
}

// <li>DefName</li> or <li><thing>DefName</thing><count>5</count></li>
public class CodexItem
{
	public ThingDef thing;
	public int count;

	public void LoadDataFromXmlCustom(XmlNode xmlRoot)
	{
		if (xmlRoot.ChildNodes.Count == 1 && xmlRoot.FirstChild.NodeType == XmlNodeType.Text)
		{
			DirectXmlCrossRefLoader.RegisterObjectWantsCrossRef(this, "thing", xmlRoot.FirstChild.Value.Trim());
			return;
		}
		foreach (XmlNode n in xmlRoot.ChildNodes)
		{
			if (n.NodeType != XmlNodeType.Element)
				continue;
			if (n.Name == "thing")
				DirectXmlCrossRefLoader.RegisterObjectWantsCrossRef(this, "thing", n.InnerText.Trim());
			else if (n.Name == "count")
				count = ParseHelper.FromString<int>(n.InnerText.Trim());
		}
	}
}

[StaticConstructorOnStartup] // Texture2D fields, made lazily on the main thread
public partial class MainTabWindow_Codex : MainTabWindow
{
	private static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
	private static readonly Color PaperEdge = new Color(0.78f, 0.72f, 0.60f);
	private static readonly Color Ink = new Color(0.20f, 0.15f, 0.10f);
	private static readonly Color InkSoft = new Color(0.20f, 0.15f, 0.10f, 0.7f);
	private static readonly Color Line = new Color(0.35f, 0.27f, 0.18f);
	private static readonly Color Tile = new Color(1f, 0.98f, 0.92f);
	private static readonly Color Note = new Color(0.98f, 0.90f, 0.55f);
	private static readonly Color LinkColor = new Color(0.16f, 0.36f, 0.62f);

	private static Texture2D CollapseAllTex; // four arrows pointing in

	private static float TreeW => WindowExt?.listWidth ?? 290f;
	private const float RowH = 30f;
	private const float Indent = 18f;
	private const float BigIcon = 96f;
	private const float StepIcon = 72f;
	private const float ArrowW = 150f;
	private const float Pad = 28f;

	// ---- the tree ----
	private class Node
	{
		public string key;            // fold key: "mod:<packageId>" / "folder:<defName>"
		public string label;
		public Texture2D tex;
		public ThingDef icon;
		public string glyph;
		public int order;
		public CodexCardDef card;     // a leaf
		public List<Node> kids = new List<Node>();
		public int leafCount = -1;    // cached: articles inside (folded label)
	}

	private static List<Node> roots;
	private static Dictionary<ThingDef, CodexCardDef> aboutThing;
	private static Dictionary<CodexCardDef, List<CodexCardDef>> links; // seeAlso + the cards that name this one in theirs
	private static Texture2D tri;

	// The Codex glyph set: white shapes, tinted here. Textures/UI/Codex/ICE_Codex_<name>.
	private static readonly Dictionary<string, Texture2D> glyphs = new Dictionary<string, Texture2D>();

	private static Texture2D Glyph(string name)
	{
		if (name.NullOrEmpty())
			return null;
		// Unity drops textures on a reload / language change; a destroyed one reads as null, so fetch it again.
		if (!glyphs.TryGetValue(name, out Texture2D t) || t == null)
		{
			// A name with "/" is a texture path.
			// "!" in front = a coloured texture drawn as it is, not tinted
			string path = name.TrimStart('!');
			t = ContentFinder<Texture2D>.Get(path.Contains("/") ? path : "UI/Codex/ICE_Codex_" + path, reportFailure: false);
			glyphs[name] = t;
		}
		return t;
	}

	private static void DrawGlyph(Rect r, string name, Color color)
	{
		Texture2D t = Glyph(name);
		if (t == null)
			return;
		GUI.color = name[0] == '!' ? Color.white : color;
		GUI.DrawTexture(r, t);
		GUI.color = Color.white;
	}

	private static CodexCardDef current;
	private static readonly List<CodexCardDef> history = new List<CodexCardDef>();
	private string search = "";
	private Vector2 treeScroll, cardScroll;
	private float treeHeight = 100f, cardHeight = 100f;

	// Folders the player opened.
	private static HashSet<string> Opened
	{
		get
		{
			CodexSettings s = CodexMod.Settings;
			s.codexOpen ??= new List<string>();
			opened ??= new HashSet<string>(s.codexOpen);
			return opened;
		}
	}

	private static HashSet<string> opened;

	private static bool Folded(string key) => !Opened.Contains(key);

	public override Vector2 RequestedTabSize
	{
		get
		{
			Vector2 size = WindowExt?.windowSize ?? new Vector2(1180f, 760f);
			return new Vector2(Mathf.Min(size.x, UI.screenWidth - 40f), Mathf.Min(size.y, UI.screenHeight - 80f));
		}
	}

	public MainTabWindow_Codex()
	{
		doCloseX = true;
	}

	// Centred on the screen, not anchored above the bottom bar like other main tabs.
	protected override void SetInitialSizeAndPosition()
	{
		base.SetInitialSizeAndPosition();
		windowRect.x = (UI.screenWidth - windowRect.width) / 2f;
		windowRect.y = (UI.screenHeight - windowRect.height) / 2f;
	}

	public override void PreOpen()
	{
		base.PreOpen();
		RebuildIfResearchChanged();
		Build();
		if (current == null || !current.Visible)
			current = FirstCard(roots);
	}

	public override void PreClose()
	{
		base.PreClose();
		CodexSettings s = CodexMod.Settings;
		if (s != null && opened != null && !opened.SetEquals(s.codexOpen ?? new List<string>()))
		{
			s.codexOpen = opened.ToList();
			s.Write();
		}
	}

	public static void ResetDefCaches()
	{
		roots = null;
		aboutThing = null;
		links = null;
		autoCache.Clear();
		glyphs.Clear();
		current = null;
		revealedFor = null;
		history.Clear();
	}

	// mod → folders → cards (drawn as a flat source list, see DrawMod), every level sorted by order then label; empty folders dropped.
	private static void Build()
	{
		if (roots != null)
			return;
		roots = new List<Node>();
		hiddenCount = 0;
		builtStamp = ResearchStamp();
		aboutThing = new Dictionary<ThingDef, CodexCardDef>();
		var mods = new Dictionary<string, Node>();
		var folders = new Dictionary<(string, CodexFolderDef), Node>();
		foreach (CodexCardDef c in DefDatabase<CodexCardDef>.AllDefsListForReading)
		{
			try
			{
				if (!c.Visible)
					continue;
				if (Locked(c))
				{
					hiddenCount++;
					continue;
				}
			}
			catch (Exception e)
			{
				Log.ErrorOnce("[ICE] codex article " + c.defName + " skipped: " + e.Message, c.shortHash ^ 0xC0DE2);
				continue;
			}
			ModContentPack pack = c.modContentPack;
			string id = pack?.PackageIdPlayerFacing ?? "?";
			if (!mods.TryGetValue(id, out Node mod))
			{
				mod = new Node { key = "mod:" + id, label = pack?.Name ?? id, tex = pack?.ModMetaData?.Icon, order = pack?.loadOrder ?? 0 };
				mods[id] = mod;
				roots.Add(mod);
			}
			Node at = FolderNode(mod, id, c.folder, folders, 0);
			at.kids.Add(new Node { label = c.LabelCap, icon = c.icon, glyph = c.glyph, order = c.order, card = c });
			if (c.icon != null && !aboutThing.ContainsKey(c.icon))
				aboutThing[c.icon] = c;
			if (c.about != null)
				foreach (ThingDef t in c.about)
					if (t != null && !aboutThing.ContainsKey(t))
						aboutThing[t] = c;
		}
		Sort(roots, top: true);
		links = new Dictionary<CodexCardDef, List<CodexCardDef>>();
		void Link(CodexCardDef from, CodexCardDef to)
		{
			if (from == null || to == null || from == to || !Shown(from) || !Shown(to))
				return;
			if (!links.TryGetValue(from, out List<CodexCardDef> l))
				links[from] = l = new List<CodexCardDef>();
			if (!l.Contains(to))
				l.Add(to);
		}
		foreach (CodexCardDef c in DefDatabase<CodexCardDef>.AllDefsListForReading)
			if (c.seeAlso != null)
				foreach (CodexCardDef t in c.seeAlso)
					Link(c, t);
		// the way back, after every card's own links (so its own order comes first)
		foreach (CodexCardDef c in DefDatabase<CodexCardDef>.AllDefsListForReading)
			if (c.seeAlso != null)
				foreach (CodexCardDef t in c.seeAlso)
					Link(t, c);
	}

	private static Node FolderNode(Node mod, string id, CodexFolderDef f, Dictionary<(string, CodexFolderDef), Node> folders, int depth)
	{
		if (f == null || depth > 12)
			return mod;
		if (folders.TryGetValue((id, f), out Node n))
			return n;
		Node parent = FolderNode(mod, id, f.parent == f ? null : f.parent, folders, depth + 1);
		n = new Node { key = "folder:" + f.defName, label = f.LabelCap, icon = f.icon, glyph = f.glyph ?? "Folder", order = f.order };
		folders[(id, f)] = n;
		parent.kids.Add(n);
		return n;
	}

	private static void Sort(List<Node> list, bool top = false)
	{
		// folders and cards of one level together, by order; the mods by load order
		list.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.Compare(a.label, b.label, StringComparison.CurrentCulture));
		foreach (Node n in list)
			Sort(n.kids);
	}

	private static CodexCardDef FirstCard(List<Node> list)
	{
		foreach (Node n in list)
		{
			CodexCardDef c = n.card ?? FirstCard(n.kids);
			if (c != null)
				return c;
		}
		return null;
	}

	private static void Open(CodexCardDef card, bool remember = true)
	{
		if (card == null || card == current)
			return;
		if (remember && current != null)
		{
			history.Add(current);
			if (history.Count > 40)
				history.RemoveAt(0);
		}
		current = card;
		SoundDefOf.PageChange.PlayOneShotOnCamera();
	}

	// Opens the Codex on the article about a thing (for "Open in Codex" links from elsewhere); false = no such article.
	public static bool OpenFor(ThingDef thing)
	{
		Build();
		if (thing == null || !aboutThing.TryGetValue(thing, out CodexCardDef card))
			return false;
		MainButtonDef button = DefDatabase<MainButtonDef>.GetNamedSilentFail("ICE_Codex");
		if (button == null)
			return false;
		current = card;
		if (Find.MainTabsRoot.OpenTab != button)
			Find.MainTabsRoot.SetCurrentTab(button);
		return true;
	}

	public override void DoWindowContents(Rect inRect)
	{
		try
		{
			Build();
			Rect tree = new Rect(inRect.x, inRect.y, TreeW, inRect.height);
			Rect card = new Rect(tree.xMax + 14f, inRect.y, inRect.width - TreeW - 14f, inRect.height);
			DrawTree(tree);
			DrawCardArea(card);
		}
		catch (Exception e)
		{
			Log.ErrorOnce("[ICE] codex window failed: " + e, 0xC0DE1);
		}
		finally
		{
			GUI.color = Color.white;
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.UpperLeft;
		}
	}

	// ---- left: search + the folding tree ----
	private void DrawTree(Rect rect)
	{
		Text.Font = GameFont.Small;
		Rect field = new Rect(rect.x, rect.y, rect.width - 64f, 28f);
		// fold every folder at once
		Rect fold = new Rect(rect.xMax - 26f, rect.y + 2f, 24f, 24f);
		TooltipHandler.TipRegion(fold, "ICE_Codex_CollapseAll".Translate());
		if (Widgets.ButtonImage(fold, CollapseAllTex ??= ContentFinder<Texture2D>.Get("UI/Buttons/ICE_Codex_CollapseAll", reportFailure: false) ?? TexButton.Collapse))
		{
			Opened.Clear();
			revealedFor = current;
			SoundDefOf.TabClose.PlayOneShotOnCamera();
		}
		search = Widgets.TextField(field, search ?? "");
		if (search.Length == 0)
		{
			GUI.color = new Color(1f, 1f, 1f, 0.35f);
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(field.x + 6f, field.y, field.width, field.height), "ICE_Codex_Search".Translate());
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
		}
		else if (Widgets.ButtonImage(new Rect(field.xMax + 6f, field.y + 2f, 24f, 24f), TexButton.CloseXSmall))
		{
			search = "";
		}
		float top = DrawHideLockedToggle(new Rect(rect.x, rect.y + 34f, rect.width, 26f));
		Rect outer = new Rect(rect.x, rect.y + 34f + top, rect.width, rect.height - 34f - top);
		Rect view = new Rect(0f, 0f, outer.width - 16f, treeHeight);
		Widgets.BeginScrollView(outer, ref treeScroll, view);
		float y = 0f;
		try
		{
			if (roots.Count == 0)
			{
				GUI.color = new Color(1f, 1f, 1f, 0.5f);
				Widgets.Label(new Rect(0f, 0f, view.width, 60f), "ICE_Codex_Empty".Translate());
			}
			else if (!search.NullOrEmpty())
			{
				// matches the article's name, or its mod / folder names, first 200 only
				int found = 0;
				foreach ((Node n, string path) in LeavesWithPath(roots, ""))
				{
					if (NodeLabel(n).IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0
						&& path.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0)
						continue;
					if (found >= MaxHits)
					{
						GUI.color = new Color(1f, 1f, 1f, 0.5f);
						Widgets.Label(new Rect(0f, y, view.width, 26f), "ICE_Codex_TooMany".Translate(MaxHits));
						GUI.color = Color.white;
						y += 26f;
						break;
					}
					DrawRow(n, view.width, ref y, 0);
					found++;
				}
				if (found == 0)
				{
					GUI.color = new Color(1f, 1f, 1f, 0.5f);
					Widgets.Label(new Rect(0f, 0f, view.width, 60f), "ICE_Codex_NoResults".Translate());
				}
			}
			else
			{
				Reveal();
				foreach (Node n in roots)
					DrawMod(n, view.width, ref y);
			}
		}
		finally
		{
			GUI.color = Color.white;
			Widgets.EndScrollView();
		}
		treeHeight = Mathf.Max(y, 10f);
	}

	private static IEnumerable<Node> Leaves(List<Node> list)
	{
		foreach (Node n in list)
		{
			if (n.card != null)
				yield return n;
			else
				foreach (Node k in Leaves(n.kids))
					yield return k;
		}
	}

	// The sidebar is a source list, never a deep tree:
	//   mod = a section header · folder = a row · its articles one step in. That is all the indent there ever is.
	//   Subfolders of any depth do not fold: they are small captions inside the open folder.
	//   One folder open at a time per mod (opening one closes its neighbours); a folder with a single article is that article's row.
	//   With one mod only its header is dropped. The folder of the article on the page opens by itself (links, Back, search).
	private void DrawMod(Node mod, float width, ref float y)
	{
		bool header = roots.Count > 1;
		if (header)
		{
			DrawRow(mod, width, ref y, 0, header: true);
			if (Folded(mod.key))
				return;
		}
		foreach (Node k in mod.kids)
		{
			Node only = k.card != null ? k : OnlyLeaf(k);
			if (only != null)
			{
				DrawRow(only, width, ref y, 0);
				continue;
			}
			DrawRow(k, width, ref y, 0, siblings: mod.kids);
			if (!Folded(k.key))
				DrawFlat(k.kids, width, ref y);
		}
		if (header)
			y += 6f;
	}

	private void DrawFlat(List<Node> list, float width, ref float y)
	{
		foreach (Node n in list)
		{
			if (n.card != null)
			{
				DrawRow(n, width, ref y, 1);
				continue;
			}
			float x = Indent + 26f;
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.LowerLeft;
			GUI.color = new Color(0.95f, 0.9f, 0.75f, 0.6f);
			Widgets.Label(new Rect(x, y, width - x, 24f), NodeLabel(n).Truncate(width - x));
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = GameFont.Small;
			y += 26f;
			DrawFlat(n.kids, width, ref y);
		}
	}

	private static Node OnlyLeaf(Node folder)
	{
		if (folder.leafCount < 0)
			folder.leafCount = Leaves(folder.kids).Count();
		return folder.leafCount == 1 ? Leaves(folder.kids).First() : null;
	}

	private static CodexCardDef revealedFor;

	private static void Reveal()
	{
		if (current == revealedFor)
			return;
		revealedFor = current;
		if (current == null)
			return;
		foreach (Node mod in roots)
		{
			foreach (Node k in mod.kids)
			{
				if (k.card == current)
				{
					Opened.Add(mod.key);
					return;
				}
				if (k.card != null || !Leaves(k.kids).Any(l => l.card == current))
					continue;
				Opened.Add(mod.key);
				foreach (Node s in mod.kids)
					if (s.card == null)
						Opened.Remove(s.key);
				Opened.Add(k.key);
				return;
			}
		}
	}

	private void DrawRow(Node n, float width, ref float y, int depth, bool header = false, List<Node> siblings = null)
	{
		bool top = header;
		float h = top ? RowH + 4f : RowH;
		Rect row = new Rect(0f, y, width, h);
		y += h;
		if (n.card != null && n.card == current)
			Widgets.DrawHighlightSelected(row);
		else if (top)
			Widgets.DrawLightHighlight(row);
		Widgets.DrawHighlightIfMouseover(row);
		float x = depth * Indent + 4f;
		if (n.card == null)
		{
			bool isFolded = Folded(n.key);
			GUI.DrawTexture(new Rect(x, row.y + (h - 18f) / 2f, 18f, 18f), isFolded ? TexButton.Reveal : TexButton.Collapse);
		}
		x += 22f;
		Rect ic = new Rect(x, row.y + (h - 24f) / 2f, 24f, 24f);
		bool drawn = true;
		bool masked = n.card != null && Hidden(n.card);
		if (masked && Glyph("Rare") != null)
			DrawGlyph(ic.ContractedBy(2f), "Rare", new Color(0.85f, 0.8f, 0.68f));
		else if (n.tex != null)
			GUI.DrawTexture(ic, n.tex);
		else if (n.icon != null)
			Widgets.DefIcon(ic, n.icon);
		else if (Glyph(n.glyph) != null)
			DrawGlyph(ic.ContractedBy(2f), n.glyph, new Color(0.85f, 0.8f, 0.68f));
		else
			drawn = false;
		if (drawn)
			x += 30f;
		Text.Font = GameFont.Small;
		Text.Anchor = TextAnchor.MiddleLeft;
		GUI.color = n.card != null ? Color.white : new Color(0.95f, 0.9f, 0.75f);
		string label = NodeLabel(n);
		float labelW = width - x;
		if (n.card == null && Folded(n.key))
		{
			// how many articles inside: a quiet number at the right edge
			if (n.leafCount < 0)
				n.leafCount = Leaves(n.kids).Count();
			labelW -= 34f;
			Color was = GUI.color;
			GUI.color = new Color(1f, 1f, 1f, 0.4f);
			Text.Anchor = TextAnchor.MiddleRight;
			Widgets.Label(new Rect(width - 40f, row.y, 34f, h), n.leafCount.ToString());
			Text.Anchor = TextAnchor.MiddleLeft;
			GUI.color = was;
		}
		Widgets.Label(new Rect(x, row.y, labelW, h), label.Truncate(labelW));
		GUI.color = Color.white;
		Text.Anchor = TextAnchor.UpperLeft;
		if (Widgets.ButtonInvisible(row))
		{
			if (n.card != null)
			{
				Open(n.card);
				cardScroll = Vector2.zero;
			}
			else
			{
				if (!Opened.Remove(n.key))
				{
					Opened.Add(n.key);
					if (siblings != null)
						foreach (Node s in siblings)
							if (s != n && s.card == null)
								Opened.Remove(s.key);
				}
				(Folded(n.key) ? SoundDefOf.TabClose : SoundDefOf.TabOpen).PlayOneShotOnCamera();
			}
		}
	}

	// ---- right: one article on paper ----
	private void DrawCardArea(Rect rect)
	{
		Widgets.DrawBoxSolid(rect, PaperEdge);
		Rect paper = rect.ContractedBy(3f);
		Widgets.DrawBoxSolid(paper, Paper);
		if (current == null)
		{
			GUI.color = InkSoft;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(paper, "ICE_Codex_Empty".Translate());
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			return;
		}
		if (history.Count > 0)
		{
			Rect back = new Rect(paper.xMax - 44f - 26f, paper.y + 12f, 44f, 44f);
			DrawGlyph(back.ContractedBy(4f), "Back", Mouse.IsOver(back) ? LinkColor : Ink);
			TooltipHandler.TipRegion(back, "ICE_Codex_Back".Translate());
			if (Widgets.ButtonInvisible(back))
			{
				CodexCardDef prev = history[history.Count - 1];
				history.RemoveAt(history.Count - 1);
				Open(prev, remember: false);
				cardScroll = Vector2.zero;
			}
		}
		Rect outer = paper.ContractedBy(4f);
		Rect view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(cardHeight, outer.height - 1f));
		Widgets.BeginScrollView(outer, ref cardScroll, view, showScrollbars: cardHeight > outer.height);
		try
		{
			cardHeight = DrawCard(new Rect(Pad, Pad - 6f, view.width - Pad * 2f, 99999f), current) + Pad;
		}
		catch (Exception e)
		{
			// one broken article: say so on its page, the rest of the Codex keeps working
			Log.ErrorOnce("[ICE] codex article " + current.defName + " (" + current.modContentPack?.Name + ") failed to draw: " + e, current.shortHash ^ 0xC0DE3);
			GUI.color = InkSoft;
			Text.Font = GameFont.Small;
			Widgets.Label(new Rect(Pad, Pad, view.width - Pad * 2f, 60f), "ICE_Codex_Broken".Translate(current.modContentPack?.Name ?? "?"));
			cardHeight = 100f;
		}
		finally
		{
			GUI.color = Color.white;
			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.UpperLeft;
			Widgets.EndScrollView();
		}
	}

	// Returns the bottom y.
	private float DrawCard(Rect r, CodexCardDef c)
	{
		float y = r.y;
		// title: big icon + name (an unrevealed easter egg: the Rare glyph + "Easter egg")
		bool hidden = Hidden(c);
		ThingDef icon = hidden ? null : c.icon;
		string glyph = hidden ? "Rare" : c.glyph;
		bool hasGlyph = icon == null && Glyph(glyph) != null;
		float titleH = icon != null ? BigIcon : hasGlyph ? 72f : 44f;
		float tx = r.x;
		if (icon != null)
		{
			Rect ic = new Rect(r.x, y, BigIcon, BigIcon);
			Widgets.DefIcon(ic, icon);
			ThingLink(ic, icon, c);
			tx += BigIcon + 20f;
		}
		else if (hasGlyph)
		{
			DrawGlyph(new Rect(r.x, y, 72f, 72f), glyph, Ink);
			tx += 72f + 18f;
		}
		Text.Font = GameFont.Medium;
		Text.Anchor = TextAnchor.MiddleLeft;
		GUI.color = Ink;
		Widgets.Label(new Rect(tx, y, r.xMax - tx - 130f, titleH), CardLabel(c));
		Text.Anchor = TextAnchor.UpperLeft;
		if (c.spoiler && !hidden)
			DrawSpoilerBadge(new Rect(r.xMax - 130f, y + (titleH - 40f) / 2f, 40f, 40f), c);
		y += titleH + 10f;
		Widgets.DrawBoxSolid(new Rect(r.x, y, r.width, 2f), PaperEdge);
		y += 22f;

		if (!c.Problems.NullOrEmpty())
			y = DrawProblems(r, y, c);
		if (hidden)
			return DrawSpoilerGate(r, y, c);
		y = DrawBody(r, y, c.text, c.Image, c.recipe, c.steps, c.points, c.tip, c.tipKind, c.secret, c.defName, c, c.table);
		if (!c.tabs.NullOrEmpty())
			y = DrawTabs(r, y, c);
		if (links.TryGetValue(c, out List<CodexCardDef> linked))
			y = DrawLinks(r, y, linked);
		y = DrawAuto(r, y, c);
		if (Glyph("End") != null)
		{
			y += 10f;
			DrawGlyph(new Rect(r.x + (r.width - 56f) / 2f, y, 56f, 56f), "End", new Color(Ink.r, Ink.g, Ink.b, 0.45f));
			y += 56f;
		}
		return y;
	}

	// The body of a card or of one tab, top to bottom: text, picture, recipe, steps, points, note, hidden line.
	private float DrawBody(Rect r, float y, string text, Texture2D image, RecipeDef recipe, List<CodexStep> steps, List<CodexPoint> points,
		string tip, string tipKind, string secret, string secretKey, CodexCardDef c, CodexTable table = null)
	{
		if (!text.NullOrEmpty())
		{
			Text.Font = GameFont.Medium;
			GUI.color = Ink;
			float h = Text.CalcHeight(text, r.width);
			Widgets.Label(new Rect(r.x, y, r.width, h), text);
			y += h + 26f;
		}
		if (image != null)
		{
			float w = Mathf.Min(r.width, image.width);
			float h = w * image.height / Mathf.Max(1, image.width);
			GUI.color = Color.white;
			GUI.DrawTexture(new Rect(r.x + (r.width - w) / 2f, y, w, h), image);
			y += h + 26f;
		}
		if (recipe != null)
			y = DrawSteps(r, y, RecipeSteps(recipe), c) + 26f;
		if (!steps.NullOrEmpty())
			y = DrawSteps(r, y, steps, c) + 26f;
		if (!points.NullOrEmpty())
		{
			foreach (CodexPoint pt in points)
			{
				Text.Font = GameFont.Medium;
				if (pt.thing == null && pt.glyph == "Bullet")
				{
					// A list item: a dot instead of a picture, rows close together.
					float bw = r.width - 34f;
					float bh = Text.CalcHeight(pt.text ?? "", bw);
					GUI.color = Line;
					Text.Anchor = TextAnchor.UpperCenter;
					Widgets.Label(new Rect(r.x + 4f, y, 22f, bh), "•");
					GUI.color = Ink;
					Text.Anchor = TextAnchor.UpperLeft;
					Widgets.Label(new Rect(r.x + 34f, y, bw, bh), pt.text);
					GUI.color = Color.white;
					y += bh + 4f;
					continue;
				}
				float tw = r.width - 64f;
				float h = Mathf.Max(48f, Text.CalcHeight(pt.text ?? "", tw));
				Rect ic = new Rect(r.x + 2f, y + (h - 44f) / 2f, 44f, 44f);
				if (pt.thing != null)
				{
					Widgets.DefIcon(ic, pt.thing);
					ThingLink(ic, pt.thing, c);
				}
				else
				{
					DrawGlyph(ic.ContractedBy(5f), pt.glyph.NullOrEmpty() ? "Info" : pt.glyph, Line);
				}
				GUI.color = Ink;
				Text.Font = GameFont.Medium;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new Rect(r.x + 64f, y, tw, h), pt.text);
				Text.Anchor = TextAnchor.UpperLeft;
				GUI.color = Color.white;
				y += h + 14f;
			}
			y += 12f;
		}
		if (table != null && !table.rows.NullOrEmpty())
			y = DrawTable(r, y, table, secretKey, c);
		if (!tip.NullOrEmpty())
		{
			Text.Font = GameFont.Small;
			float w = Mathf.Min(r.width, 600f);
			float gw = Glyph(tipKind) != null ? 52f : 0f;
			float h = Mathf.Max(Text.CalcHeight(tip, w - 28f - gw) + 24f, gw > 0f ? 60f : 0f);
			Rect note = new Rect(r.x, y, w, h);
			Widgets.DrawBoxSolid(new Rect(note.x + 3f, note.y + 3f, note.width, note.height), new Color(0f, 0f, 0f, 0.12f));
			Widgets.DrawBoxSolid(note, Note);
			if (gw > 0f)
				DrawGlyph(new Rect(note.x + 12f, note.y + (h - 36f) / 2f, 36f, 36f), tipKind, Ink);
			GUI.color = Ink;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(note.x + 14f + gw, note.y + 6f, note.width - 28f - gw, note.height - 12f), tip);
			Text.Anchor = TextAnchor.UpperLeft;
			y += h + 30f;
		}
		if (!secret.NullOrEmpty())
			y = DrawSecret(r, y, secret, secretKey);
		return y;
	}

	// "See also" chips.
	private float DrawLinks(Rect r, float y, List<CodexCardDef> linked)
	{
		{
			if (linked.Count > 0)
			{
				Text.Font = GameFont.Small;
				GUI.color = InkSoft;
				DrawGlyph(new Rect(r.x, y + 1f, 22f, 22f), "Link", InkSoft);
				GUI.color = InkSoft;
				Widgets.Label(new Rect(r.x + (Glyph("Link") != null ? 28f : 0f), y, r.width, 24f), "ICE_Codex_SeeAlso".Translate());
				y += 30f;
				float x = r.x;
				foreach (CodexCardDef s in linked)
				{
					ThingDef sIcon = Hidden(s) ? null : s.icon;
					float w = Text.CalcSize(CardLabel(s)).x + (sIcon != null ? 34f : 0f) + 24f;
					if (x + w > r.xMax && x > r.x)
					{
						x = r.x;
						y += 40f;
					}
					Rect chip = new Rect(x, y, w, 34f);
					Widgets.DrawBoxSolid(chip, Tile);
					GUI.color = PaperEdge;
					Widgets.DrawBox(chip);
					float cx = chip.x + 10f;
					GUI.color = Color.white;
					if (sIcon != null)
					{
						Widgets.DefIcon(new Rect(cx, chip.y + 4f, 26f, 26f), sIcon);
						cx += 32f;
					}
					GUI.color = LinkColor;
					Text.Anchor = TextAnchor.MiddleLeft;
					Widgets.Label(new Rect(cx, chip.y, chip.xMax - cx, chip.height), CardLabel(s));
					Text.Anchor = TextAnchor.UpperLeft;
					GUI.color = Color.white;
					Widgets.DrawHighlightIfMouseover(chip);
					if (Widgets.ButtonInvisible(chip))
					{
						Open(s);
						cardScroll = Vector2.zero;
					}
					x += w + 10f;
				}
				y += 40f;
			}
		}
		return y;
	}

	// An item icon: click = the article about it (not this one), else the game's info card. Tooltip = its name.
	private void ThingLink(Rect rect, ThingDef thing, CodexCardDef from)
	{
		if (thing == null)
			return;
		aboutThing.TryGetValue(thing, out CodexCardDef target);
		bool link = target != null && target != from;
		TooltipHandler.TipRegion(rect, link ? thing.LabelCap + "\n" + "ICE_Codex_OpenArticle".Translate(CardLabel(target)) : thing.LabelCap.ToString());
		if (Mouse.IsOver(rect))
		{
			GUI.color = link ? LinkColor : new Color(0f, 0f, 0f, 0.35f);
			Widgets.DrawBox(rect.ExpandedBy(3f), link ? 2 : 1);
			GUI.color = Color.white;
		}
		if (Widgets.ButtonInvisible(rect))
		{
			if (link)
			{
				Open(target);
				cardScroll = Vector2.zero;
			}
			else
			{
				Find.WindowStack.Add(new Dialog_InfoCard(thing));
			}
		}
	}

	// ingredients (+ joined) → station → products, read from the recipe so the numbers never go stale
	private static List<CodexStep> RecipeSteps(RecipeDef recipe)
	{
		var first = new CodexStep();
		foreach (IngredientCount ing in recipe.ingredients)
		{
			ThingDef d = ing.IsFixedIngredient ? ing.FixedIngredient : ing.filter?.AllowedThingDefs.FirstOrDefault();
			if (d != null)
				first.things.Add(new CodexItem { thing = d, count = ing.CountRequiredOfFor(d, recipe) });
		}
		first.at = recipe.AllRecipeUsers.FirstOrDefault();
		var last = new CodexStep();
		if (recipe.products != null)
			foreach (ThingDefCountClass p in recipe.products)
				last.things.Add(new CodexItem { thing = p.thingDef, count = p.count > 1 ? p.count : 0 });
		return new List<CodexStep> { first, last };
	}

	private static float StepWidth(CodexStep s)
	{
		int n = Mathf.Max(1, s.things.Count);
		return Mathf.Max(n * StepIcon + (n - 1) * 30f + 28f, 130f);
	}

	private const float StepH = StepIcon + 28f + 44f; // tile + label

	// A row of big tiles joined by arrows; wraps to the next row when the paper ends.
	private float DrawSteps(Rect r, float y, List<CodexStep> steps, CodexCardDef card)
	{
		float x = r.x;
		for (int i = 0; i < steps.Count; i++)
		{
			CodexStep s = steps[i];
			float w = StepWidth(s);
			if (x + w > r.xMax && x > r.x)
			{
				x = r.x;
				y += StepH + 18f;
			}
			Rect tile = new Rect(x, y, w, StepIcon + 28f);
			Widgets.DrawBoxSolid(new Rect(tile.x + 3f, tile.y + 3f, tile.width, tile.height), new Color(0f, 0f, 0f, 0.10f));
			Widgets.DrawBoxSolid(tile, Tile);
			GUI.color = PaperEdge;
			Widgets.DrawBox(tile);
			GUI.color = Color.white;
			int n = s.things.Count;
			float iw = n * StepIcon + (n - 1) * 30f;
			float ix = tile.x + (tile.width - iw) / 2f;
			for (int k = 0; k < n; k++)
			{
				CodexItem it = s.things[k];
				Rect ic = new Rect(ix, tile.y + 14f, StepIcon, StepIcon);
				if (it.thing != null)
				{
					Widgets.DefIcon(ic, it.thing);
					ThingLink(ic, it.thing, card);
				}
				if (it.count > 0)
				{
					Text.Font = GameFont.Small;
					string num = "×" + it.count;
					Vector2 sz = Text.CalcSize(num);
					Rect badge = new Rect(ic.xMax - sz.x - 4f, ic.yMax - 18f, sz.x + 8f, 20f);
					Widgets.DrawBoxSolid(badge, Line);
					GUI.color = Tile;
					Text.Anchor = TextAnchor.MiddleCenter;
					Widgets.Label(badge, num);
					Text.Anchor = TextAnchor.UpperLeft;
					GUI.color = Color.white;
				}
				ix += StepIcon;
				if (k < n - 1)
				{
					if ((s.join ?? "+") == "+" && Glyph("Plus") != null)
					{
						DrawGlyph(new Rect(ix + 5f, ic.center.y - 10f, 20f, 20f), "Plus", Ink);
					}
					else
					{
						Text.Font = GameFont.Medium;
						GUI.color = Ink;
						Text.Anchor = TextAnchor.MiddleCenter;
						Widgets.Label(new Rect(ix, ic.y, 30f, ic.height), s.join ?? "+");
						Text.Anchor = TextAnchor.UpperLeft;
						GUI.color = Color.white;
					}
					ix += 30f;
				}
			}
			if (!s.label.NullOrEmpty())
			{
				Text.Font = GameFont.Small;
				GUI.color = Ink;
				Text.Anchor = TextAnchor.UpperCenter;
				Widgets.Label(new Rect(tile.x - 10f, tile.yMax + 6f, tile.width + 20f, 40f), s.label);
				Text.Anchor = TextAnchor.UpperLeft;
				GUI.color = Color.white;
			}
			x += w;
			if (i < steps.Count - 1)
			{
				// room for the arrow: at least ArrowW, wider for a long caption
				float aw = ArrowW;
				if (!s.arrow.NullOrEmpty())
				{
					Text.Font = GameFont.Small;
					aw = Mathf.Max(aw, Text.CalcSize(s.arrow).x + 36f);
				}
				if (x + aw + StepWidth(steps[i + 1]) > r.xMax)
				{
					// the next tile starts a new row: a short arrow at the end of this one
					// filled set first (Art/Pending/CodexIcons/arrows.png: ArrowSolid, ArrowLong, ArrowReturn), then the outline one
					string wrap = Glyph("ArrowReturn") != null ? "ArrowReturn" : "ArrowDown";
					if (Glyph(wrap) != null)
						DrawGlyph(new Rect(x + 26f, tile.center.y - 24f, 48f, 48f), wrap, Line);
					else
						ArrowRight(x + 8f, Mathf.Min(x + 44f, r.xMax), tile.center.y);
					x = r.x;
					y += StepH + 18f;
					continue;
				}
				Rect ar = new Rect(x, y, aw, tile.height);
				string arrow = Glyph("ArrowLong") != null ? "ArrowLong" : "ArrowRight";
				if (Glyph(arrow) != null)
					DrawGlyph(arrow == "ArrowLong" ? new Rect(ar.center.x - 38f, ar.center.y - 38f, 76f, 76f) : new Rect(ar.center.x - 26f, ar.center.y - 26f, 52f, 52f), arrow, Line);
				else
					ArrowRight(ar.x + 10f, ar.xMax - 10f, ar.center.y);
				if (!s.arrow.NullOrEmpty())
				{
					Text.Font = GameFont.Small;
					GUI.color = Ink;
					Text.Anchor = TextAnchor.LowerCenter;
					Widgets.Label(new Rect(ar.x + 8f, ar.y, ar.width - 16f, ar.height / 2f - 22f), s.arrow);
					Text.Anchor = TextAnchor.UpperLeft;
					GUI.color = Color.white;
				}
				if (s.at != null)
				{
					Rect st = new Rect(ar.center.x - 18f, ar.center.y + 22f, 36f, 36f);
					Widgets.DefIcon(st, s.at);
					ThingLink(st, s.at, card);
				}
				x += aw;
			}
		}
		return y + StepH;
	}

	private static void ArrowRight(float x0, float x1, float cy)
	{
		cy = Mathf.Round(cy);
		Widgets.DrawBoxSolid(new Rect(Mathf.Round(x0), cy - 1.5f, Mathf.Round(x1 - x0) - 10f, 3f), Line);
		GUI.color = Line;
		GUI.DrawTexture(new Rect(Mathf.Round(x1) - 12f, cy - 8f, 12f, 16f), Tri);
		GUI.color = Color.white;
	}

	// A smooth right-pointing triangle (the arrow head), made once.
	private static Texture2D Tri
	{
		get
		{
			if (tri != null)
				return tri;
			const int W = 24, H = 32;
			tri = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
			var px = new Color[W * H];
			for (int y = 0; y < H; y++)
			{
				for (int x = 0; x < W; x++)
				{
					// inside when |y − mid| ≤ (1 − x / W) × mid; soft edge one pixel wide
					float mid = (H - 1) / 2f;
					float d = (1f - (x + 0.5f) / W) * mid - Mathf.Abs(y - mid);
					px[y * W + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(d + 0.5f));
				}
			}
			tri.SetPixels(px);
			tri.Apply();
			return tri;
		}
	}
}
