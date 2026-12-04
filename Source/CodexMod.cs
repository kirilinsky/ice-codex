using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ICE;

// ICE: Codex (kir.ice.codex). standalone mod, but ICE: Core also ships a copy and loads it only when this one is not active.
// same assembly name (ICECodex.dll) in both, so the XML of other mods works with either copy
public class CodexSettings : ModSettings
{
	public bool codexHideLocked = true;                      // hide articles the colony hasn't researched yet
	public List<string> codexOpen = new List<string>();      // mods / folders the player opened, everything else stays folded
	public List<string> codexRevealed = new List<string>();  // spoiler articles the player already revealed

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

// one row of the auto "More" block. section = translation key (or plain text) for the section title, groups = icon groups
// drawn left to right with an arrow between them, label = text after the icons.
public class CodexAutoRow
{
	public string section;
	public List<List<ThingDef>> groups = new List<List<ThingDef>>();
	public string label;
}

// C# API for other mods: add rows to the auto block of any thing's article
//   CodexAuto.Register(t => t == MyDefOf.Cider ? new[] { new CodexAutoRow { section = "MyMod_Codex_Aged", label = "…" } } : null);
// called once per thing, when its article is opened the first time. return null or empty for no rows
public static class CodexAuto
{
	internal static readonly List<Func<ThingDef, IEnumerable<CodexAutoRow>>> Providers = new List<Func<ThingDef, IEnumerable<CodexAutoRow>>>();

	public static void Register(Func<ThingDef, IEnumerable<CodexAutoRow>> provider)
	{
		if (provider != null && !Providers.Contains(provider))
			Providers.Add(provider);
	}
}
