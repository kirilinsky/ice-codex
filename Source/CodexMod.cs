using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ICE;

// ICE: Codex: its own mod. One assembly name, ICECodex.dll: whichever copy loads, the XML of every mod (ICE.CodexCardDef …) works.
public class CodexSettings : ModSettings
{
	public bool codexHideLocked = true;                      // hide articles about what the colony has not researched
	public List<string> codexOpen = new List<string>();      // contents: mods / folders the player opened; the rest is folded
	public List<string> codexRevealed = new List<string>();  // easter-egg articles (spoiler) the player chose to read

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref codexHideLocked, "codexHideLocked", true);
		Scribe_Collections.Look(ref codexOpen, "codexOpen", LookMode.Value);
		Scribe_Collections.Look(ref codexRevealed, "codexRevealed", LookMode.Value);
		if (Scribe.mode == LoadSaveMode.PostLoadInit)
		{
			codexOpen ??= new List<string>();
			codexRevealed ??= new List<string>();
		}
	}
}

public class CodexMod : Mod
{
	public static CodexSettings Settings;

	public CodexMod(ModContentPack content) : base(content)
	{
		Settings = GetSettings<CodexSettings>();
	}

	public override string SettingsCategory() => "ICE: Codex";

	public override void DoSettingsWindowContents(Rect inRect)
	{
		var listing = new Listing_Standard();
		listing.Begin(inRect);
		listing.CheckboxLabeled("ICE_Settings_CodexHideLocked".Translate(), ref Settings.codexHideLocked, "ICE_Settings_CodexHideLockedDesc".Translate());
		listing.End();
	}
}

// One row of the automatic "More" block. section = a translation key (or any text) used as the section title; groups = icon groups
// drawn left to right with an arrow between two groups; label = the text after the icons.
public class CodexAutoRow
{
	public string section;
	public List<List<ThingDef>> groups = new List<List<ThingDef>>();
	public string label;
}

// API for other mods (C#): add rows to the automatic block of any thing's article.
//   CodexAuto.Register(t => t == MyDefOf.Cider ? new[] { new CodexAutoRow { section = "MyMod_Codex_Aged", label = "…" } } : null);
// Called once per thing when its article is first opened; return null or nothing for "no rows".
public static class CodexAuto
{
	internal static readonly List<Func<ThingDef, IEnumerable<CodexAutoRow>>> Providers = new List<Func<ThingDef, IEnumerable<CodexAutoRow>>>();

	public static void Register(Func<ThingDef, IEnumerable<CodexAutoRow>> provider)
	{
		if (provider != null && !Providers.Contains(provider))
			Providers.Add(provider);
	}
}
