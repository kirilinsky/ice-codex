using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ICE;

// Window size and contents width from XML: a DefModExtension on the ICE_Codex MainButtonDef.
//   <modExtensions><li Class="ICE.CodexWindowExtension"><windowSize>(1180,760)</windowSize><listWidth>290</listWidth></li></modExtensions>
public class CodexWindowExtension : DefModExtension
{
	public Vector2 windowSize = new Vector2(1180f, 760f);
	public float listWidth = 290f;
}

// Part two of the Codex window:
// - "hide not researched" (setting, default on; a tick in the window too): articles about buildings / recipes the colony has not
//   researched are left out; the tree is rebuilt when the research changes.
// - search also by mod / folder names, at most MaxHits rows.
// - an automatic, folded "More" block under the hand-written article: made at / used in / drying / harvest / research / built from,
//   read from the defs. Hand-written content always comes first.
public partial class MainTabWindow_Codex
{
	private const int MaxHits = 200;
	private const int MaxAutoRows = 12;

	private static int hiddenCount;
	private static int builtStamp = int.MinValue;
	private static bool autoOpen;
	private static readonly Dictionary<ThingDef, List<AutoSection>> autoCache = new Dictionary<ThingDef, List<AutoSection>>();

	private static CodexWindowExtension WindowExt => DefDatabase<MainButtonDef>.GetNamedSilentFail("ICE_Codex")?.GetModExtension<CodexWindowExtension>();

	private static bool InGame => Current.ProgramState == ProgramState.Playing && Find.ResearchManager != null;

	private static bool HideLocked => CodexMod.Settings?.codexHideLocked ?? true;

	// ---- research ----

	private static bool Done(ResearchProjectDef r) => r == null || !InGame || r.IsFinished;

	private static bool Researched(RecipeDef r)
	{
		if (!Done(r.researchPrerequisite))
			return false;
		return r.researchPrerequisites == null || r.researchPrerequisites.All(Done);
	}

	private static bool BuildLocked(ThingDef t) =>
		t != null && t.designationCategory != null && t.researchPrerequisites != null && !t.researchPrerequisites.All(Done);

	private static bool Locked(CodexCardDef c)
	{
		if (!HideLocked || !InGame)
			return false;
		if (c.research != null && !c.research.All(Done))
			return true;
		if (BuildLocked(c.icon))
			return true;
		return c.recipe != null && !Researched(c.recipe);
	}

	private static bool Shown(CodexCardDef c) => c.Visible && !Locked(c);

	// Changes when the setting flips or a project is finished: then the tree and the auto lists are built again.
	private static int ResearchStamp()
	{
		if (!HideLocked || !InGame)
			return -1;
		int n = 0;
		foreach (ResearchProjectDef r in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
			if (r.IsFinished)
				n++;
		return n;
	}

	private static void RebuildIfResearchChanged()
	{
		if (roots != null && ResearchStamp() != builtStamp)
		{
			roots = null;
			autoCache.Clear();
		}
	}

	// The tick under the search field; height used (0 in the main menu, nothing is locked there).
	private float DrawHideLockedToggle(Rect r)
	{
		if (!InGame || CodexMod.Settings == null)
			return 0f;
		bool hide = CodexMod.Settings.codexHideLocked;
		string label = "ICE_Codex_HideLocked".Translate() + (hide && hiddenCount > 0 ? " (" + hiddenCount + ")" : "");
		Widgets.CheckboxLabeled(r, label, ref hide);
		TooltipHandler.TipRegion(r, "ICE_Codex_HiddenTip".Translate(hiddenCount));
		if (hide != CodexMod.Settings.codexHideLocked)
		{
			CodexMod.Settings.codexHideLocked = hide;
			CodexMod.Settings.Write();
			roots = null;
			autoCache.Clear();
			Build();
			if (current != null && !Shown(current))
				current = FirstCard(roots);
		}
		return r.height + 6f;
	}

	// ---- search ----

	private static IEnumerable<(Node, string)> LeavesWithPath(List<Node> list, string path)
	{
		foreach (Node n in list)
		{
			if (n.card != null)
				yield return (n, path);
			else
				foreach ((Node, string) k in LeavesWithPath(n.kids, path + " / " + n.label))
					yield return k;
		}
	}

	// ---- the automatic block ----

	private class AutoRow
	{
		public List<List<ThingDef>> groups = new List<List<ThingDef>>(); // icon groups, an arrow between two groups
		public string label;
	}

	private class AutoSection
	{
		public string titleKey;
		public List<AutoRow> rows = new List<AutoRow>();
		public int more;
	}

	private static List<AutoSection> AutoFor(ThingDef t)
	{
		if (autoCache.TryGetValue(t, out List<AutoSection> list))
			return list;
		list = new List<AutoSection>();
		try
		{
			BuildAuto(t, list);
		}
		catch (Exception e)
		{
			Log.WarningOnce("[ICE] codex auto list for " + t.defName + " failed: " + e.Message, t.shortHash ^ 0x5A17);
		}
		list.RemoveAll(s => s.rows.Count == 0);
		autoCache[t] = list;
		return list;
	}

	private static void Add(List<AutoSection> list, string key, AutoRow row)
	{
		AutoSection s = list.FirstOrDefault(x => x.titleKey == key);
		if (s == null)
			list.Add(s = new AutoSection { titleKey = key });
		if (s.rows.Any(x => x.label == row.label && x.groups.Count == row.groups.Count
			&& x.groups.Zip(row.groups, (a, b) => a.SequenceEqual(b)).All(eq => eq)))
			return;
		if (s.rows.Count >= MaxAutoRows)
			s.more++;
		else
			s.rows.Add(row);
	}

	private static List<ThingDef> Users(RecipeDef r) => r.AllRecipeUsers.Distinct().Take(3).ToList();

	private static void BuildAuto(ThingDef t, List<AutoSection> list)
	{
		bool hide = HideLocked && InGame;
		var research = new List<ResearchProjectDef>();
		foreach (RecipeDef r in DefDatabase<RecipeDef>.AllDefsListForReading)
		{
			if (r.products.NullOrEmpty() && r.ingredients.NullOrEmpty())
				continue;
			bool makes = r.products != null && r.products.Any(p => p.thingDef == t);
			bool uses = !makes && r.ingredients != null && r.ingredients.Any(i => i.filter != null && i.filter.Allows(t));
			if (!makes && !uses)
				continue;
			List<ThingDef> users = Users(r);
			if (users.Count == 0)
				continue;
			if (hide && !Researched(r))
				continue;
			if (makes)
			{
				Add(list, "ICE_Codex_MadeAt", new AutoRow { groups = { users }, label = r.LabelCap });
				if (r.researchPrerequisite != null)
					research.Add(r.researchPrerequisite);
				if (r.researchPrerequisites != null)
					research.AddRange(r.researchPrerequisites);
			}
			else
			{
				ThingDef product = r.products?.FirstOrDefault()?.thingDef;
				var row = new AutoRow { label = r.LabelCap };
				row.groups.Add(users);
				if (product != null)
					row.groups.Add(new List<ThingDef> { product });
				Add(list, "ICE_Codex_UsedIn", row);
			}
		}
		// rows from other mods (API: CodexAuto.Register)
		foreach (Func<ThingDef, IEnumerable<CodexAutoRow>> provider in CodexAuto.Providers)
		{
			IEnumerable<CodexAutoRow> rows;
			try
			{
				rows = provider(t)?.ToList();
			}
			catch (Exception e)
			{
				Log.WarningOnce("[ICE] codex auto provider failed for " + t.defName + ": " + e.Message, provider.GetHashCode() ^ t.shortHash);
				continue;
			}
			if (rows == null)
				continue;
			foreach (CodexAutoRow r in rows)
			{
				if (r == null || r.section.NullOrEmpty())
					continue;
				var row = new AutoRow { label = r.label };
				if (r.groups != null)
					foreach (List<ThingDef> g in r.groups)
						if (g != null && g.Count > 0)
							row.groups.Add(g.Where(x => x != null).ToList());
				Add(list, r.section, row);
			}
		}
		// plants: where it is harvested from / what this plant gives
		foreach (ThingDef p in DefDatabase<ThingDef>.AllDefsListForReading)
			if (p.plant != null && p.plant.harvestedThingDef == t)
				Add(list, "ICE_Codex_GrowsOn", new AutoRow { groups = { new List<ThingDef> { p } }, label = p.LabelCap });
		if (t.plant?.harvestedThingDef != null)
			Add(list, "ICE_Codex_Gives", new AutoRow
			{
				groups = { new List<ThingDef> { t.plant.harvestedThingDef } },
				label = t.plant.harvestedThingDef.LabelCap + " × " + t.plant.harvestYield.ToString("0.#")
			});
		// building: built from, research
		if (t.designationCategory != null)
		{
			if (t.costList != null)
				foreach (ThingDefCountClass c in t.costList)
					if (c?.thingDef != null)
						Add(list, "ICE_Codex_BuiltFrom", new AutoRow { groups = { new List<ThingDef> { c.thingDef } }, label = c.thingDef.LabelCap + " × " + c.count });
			if (t.researchPrerequisites != null)
				research.AddRange(t.researchPrerequisites);
		}
		foreach (ResearchProjectDef r in research.Where(x => x != null).Distinct())
			Add(list, "ICE_Codex_Research", new AutoRow { label = r.LabelCap + (InGame && r.IsFinished ? "  ✓" : "") });
	}

	// Folded by default; the hand-written article stays on top.
	private float DrawAuto(Rect r, float y, CodexCardDef c)
	{
		if (c.icon == null)
			return y;
		List<AutoSection> sections = AutoFor(c.icon);
		if (sections.Count == 0)
			return y;
		y += 6f;
		Text.Font = GameFont.Small;
		Rect head = new Rect(r.x, y, Mathf.Min(r.width, 600f), 30f);
		Widgets.DrawBoxSolid(head, new Color(0f, 0f, 0f, 0.06f));
		Widgets.DrawHighlightIfMouseover(head);
		GUI.color = Line;
		GUI.DrawTexture(new Rect(head.x + 6f, head.y + 6f, 18f, 18f), autoOpen ? TexButton.Collapse : TexButton.Reveal);
		GUI.color = InkSoft;
		Text.Anchor = TextAnchor.MiddleLeft;
		Widgets.Label(new Rect(head.x + 32f, head.y, head.width - 36f, head.height), "ICE_Codex_More".Translate());
		Text.Anchor = TextAnchor.UpperLeft;
		GUI.color = Color.white;
		if (Widgets.ButtonInvisible(head))
		{
			autoOpen = !autoOpen;
			(autoOpen ? SoundDefOf.TabOpen : SoundDefOf.TabClose).PlayOneShotOnCamera();
		}
		y += head.height + 8f;
		if (!autoOpen)
			return y + 14f;
		foreach (AutoSection s in sections)
		{
			GUI.color = InkSoft;
			Widgets.Label(new Rect(r.x + 4f, y, r.width, 24f), s.titleKey.CanTranslate() ? s.titleKey.Translate().ToString() : s.titleKey);
			y += 24f;
			foreach (AutoRow row in s.rows)
			{
				float x = r.x + 12f;
				for (int g = 0; g < row.groups.Count; g++)
				{
					if (g > 0)
					{
						GUI.color = Line;
						Text.Anchor = TextAnchor.MiddleCenter;
						Widgets.Label(new Rect(x, y, 22f, 34f), "→");
						Text.Anchor = TextAnchor.UpperLeft;
						x += 24f;
					}
					foreach (ThingDef t in row.groups[g])
					{
						Rect ic = new Rect(x, y + 1f, 32f, 32f);
						GUI.color = Color.white;
						Widgets.DefIcon(ic, t);
						ThingLink(ic, t, c);
						x += 36f;
					}
				}
				GUI.color = Ink;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new Rect(x + 6f, y, r.xMax - x - 6f, 34f), row.label);
				Text.Anchor = TextAnchor.UpperLeft;
				y += 36f;
			}
			if (s.more > 0)
			{
				GUI.color = InkSoft;
				Widgets.Label(new Rect(r.x + 12f, y, r.width, 22f), "ICE_Codex_MoreRows".Translate(s.more));
				y += 22f;
			}
			y += 8f;
		}
		GUI.color = Color.white;
		return y + 10f;
	}
}
