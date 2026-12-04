using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ICE;

// Tabs and spoilers, like in a wiki. spoiler = hidden text (easter eggs), so the player gets a warning first
//
//   <tabs>                                      <!-- under the card's own body, one tab shown at a time -->
//     <li>
//       <label>Summer</label>
//       <text>…</text>                          <!-- a tab takes text, image, steps, points, recipe, tip, tipKind, secret -->
//     </li>
//     <li><label>Winter</label><points>…</points></li>
//   </tabs>
//   <spoiler>true</spoiler>                     <!-- the whole card is an easter egg: "Easter egg" in the contents, the card asks first -->
//   <secret>The bear is not a bear.</secret>    <!-- one hidden line: a dark box, click to read (in a card or in a tab) -->
//
// translation: <defName>.tabs.0.label / .tabs.0.text / .tabs.0.points.1.text ..., <defName>.secret
public class CodexTab
{
	[MustTranslate] public string label;
	[MustTranslate] public string text;
	public string image;
	public List<CodexStep> steps;
	public List<CodexPoint> points;
	public RecipeDef recipe;
	[MustTranslate] public string tip;
	public string tipKind = "Tip";
	[MustTranslate] public string secret;
	public CodexTable table;

	[Unsaved] private Texture2D tex;
	[Unsaved] private bool texTried;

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
}

public partial class MainTabWindow_Codex
{
	private static readonly Color SecretBox = new Color(0.27f, 0.21f, 0.15f);
	private static readonly Dictionary<CodexCardDef, int> tabOf = new Dictionary<CodexCardDef, int>(); // open tab per card, this session only
	private static readonly HashSet<string> secretsShown = new HashSet<string>();                       // revealed secret lines, this session only

	private static HashSet<string> revealed;

	private static HashSet<string> Revealed
	{
		get
		{
			CodexSettings s = CodexMod.Settings;
			s.codexRevealed ??= new List<string>();
			revealed ??= new HashSet<string>(s.codexRevealed);
			return revealed;
		}
	}

	// easter egg the player hasn't opened yet
	private static bool Hidden(CodexCardDef c) => c != null && c.spoiler && !Revealed.Contains(c.defName);

	private static string CardLabel(CodexCardDef c) => Hidden(c) ? "ICE_Codex_Spoiler".Translate().ToString() : c.LabelCap.ToString();

	private static string NodeLabel(Node n) => n.card != null ? CardLabel(n.card) : n.label;

	private static void SetRevealed(CodexCardDef c, bool on)
	{
		if (on ? !Revealed.Add(c.defName) : !Revealed.Remove(c.defName))
			return;
		CodexSettings s = CodexMod.Settings;
		s.codexRevealed = new List<string>(Revealed);
		s.Write();
	}

	// broken article: orange bar on its page, list of problems in dev mode.
	private float DrawProblems(Rect r, float y, CodexCardDef c)
	{
		Text.Font = GameFont.Small;
		string head = "ICE_Codex_ArticleProblems".Translate(c.modContentPack?.Name ?? "?", c.defName);
		string list = Prefs.DevMode ? "\n" + string.Join("\n", c.Problems.Select(p => "• " + p)) : "";
		string all = head + list;
		float gw = Glyph("Attention") != null ? 40f : 0f;
		float h = Text.CalcHeight(all, r.width - 24f - gw) + 16f;
		Rect box = new Rect(r.x, y, r.width, h);
		Widgets.DrawBoxSolid(box, new Color(0.95f, 0.62f, 0.25f, 0.35f));
		GUI.color = new Color(0.75f, 0.35f, 0.05f);
		Widgets.DrawBox(box);
		if (gw > 0f)
			DrawGlyph(new Rect(box.x + 8f, box.y + 8f, 28f, 28f), "Attention", new Color(0.75f, 0.35f, 0.05f));
		GUI.color = Ink;
		Widgets.Label(new Rect(box.x + 12f + gw, box.y + 8f, box.width - 24f - gw, h - 16f), all);
		GUI.color = Color.white;
		return y + h + 18f;
	}

	// warning instead of the body: short text and one button
	private float DrawSpoilerGate(Rect r, float y, CodexCardDef c)
	{
		Text.Font = GameFont.Medium;
		string warn = "ICE_Codex_SpoilerWarn".Translate();
		float w = Mathf.Min(r.width, 620f);
		float gw = Glyph("Rare") != null ? 64f : 0f;
		float th = Text.CalcHeight(warn, w - 40f - gw);
		float h = th + 40f + 52f;
		Rect box = new Rect(r.x + (r.width - w) / 2f, y, w, h);
		Widgets.DrawBoxSolid(new Rect(box.x + 3f, box.y + 3f, box.width, box.height), new Color(0f, 0f, 0f, 0.15f));
		Widgets.DrawBoxSolid(box, SecretBox);
		if (gw > 0f)
			DrawGlyph(new Rect(box.x + 18f, box.y + 20f, 48f, 48f), "Rare", Note);
		GUI.color = Paper;
		Widgets.Label(new Rect(box.x + 20f + gw, box.y + 20f, w - 40f - gw, th), warn);
		GUI.color = Color.white;
		Text.Font = GameFont.Small;
		Rect button = new Rect(box.x + 20f + gw, box.y + 20f + th + 12f, 200f, 36f);
		if (Widgets.ButtonText(button, "ICE_Codex_Reveal".Translate()))
		{
			SetRevealed(c, true);
			SoundDefOf.Tick_High.PlayOneShotOnCamera();
		}
		return y + h + 30f;
	}

	// next to the title of a revealed easter egg, click to hide it again
	private void DrawSpoilerBadge(Rect rect, CodexCardDef c)
	{
		DrawGlyph(rect.ContractedBy(4f), "Rare", Mouse.IsOver(rect) ? LinkColor : InkSoft);
		TooltipHandler.TipRegion(rect, "ICE_Codex_SpoilerHide".Translate());
		if (Widgets.ButtonInvisible(rect))
		{
			SetRevealed(c, false);
			SoundDefOf.Tick_Low.PlayOneShotOnCamera();
		}
	}

	// one hidden line: dark box "Spoiler - click to show", then the text on a light tile
	private float DrawSecret(Rect r, float y, string secret, string key)
	{
		Text.Font = GameFont.Small;
		float w = Mathf.Min(r.width, 600f);
		if (!secretsShown.Contains(key))
		{
			Rect box = new Rect(r.x, y, w, 44f);
			Widgets.DrawBoxSolid(box, SecretBox);
			float gx = box.x + 12f;
			if (Glyph("Eye") != null)
			{
				DrawGlyph(new Rect(gx, box.y + 8f, 28f, 28f), "Eye", Note);
				gx += 38f;
			}
			GUI.color = Paper;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new Rect(gx, box.y, box.xMax - gx - 10f, box.height), "ICE_Codex_Secret".Translate());
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			Widgets.DrawHighlightIfMouseover(box);
			if (Widgets.ButtonInvisible(box))
			{
				secretsShown.Add(key);
				SoundDefOf.Tick_High.PlayOneShotOnCamera();
			}
			return y + box.height + 26f;
		}
		float th = Text.CalcHeight(secret, w - 24f);
		Rect tile = new Rect(r.x, y, w, th + 20f);
		Widgets.DrawBoxSolid(tile, Tile);
		GUI.color = SecretBox;
		Widgets.DrawBox(tile);
		GUI.color = Ink;
		Widgets.Label(new Rect(tile.x + 12f, tile.y + 10f, w - 24f, th), secret);
		GUI.color = Color.white;
		return y + tile.height + 26f;
	}

	// tab strip, then the body of the open tab. wraps if labels don't fit
	private float DrawTabs(Rect r, float y, CodexCardDef c)
	{
		List<CodexTab> tabs = c.tabs;
		tabOf.TryGetValue(c, out int sel);
		if (sel < 0 || sel >= tabs.Count)
			sel = 0;
		Text.Font = GameFont.Small;
		const float th = 36f;
		float x = r.x;
		for (int i = 0; i < tabs.Count; i++)
		{
			string label = tabs[i].label.NullOrEmpty() ? (i + 1).ToString() : tabs[i].label.CapitalizeFirst();
			float w = Text.CalcSize(label).x + 32f;
			if (x + w > r.xMax && x > r.x)
			{
				x = r.x;
				y += th + 4f;
			}
			Rect tab = new Rect(x, y, w, th);
			bool on = i == sel;
			Widgets.DrawBoxSolid(tab, on ? Tile : PaperEdge);
			GUI.color = on ? Line : PaperEdge;
			Widgets.DrawBox(tab);
			GUI.color = on ? Ink : InkSoft;
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(tab, label);
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			if (!on)
			{
				Widgets.DrawHighlightIfMouseover(tab);
				if (Widgets.ButtonInvisible(tab))
				{
					tabOf[c] = i;
					SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
				}
			}
			x += w + 4f;
		}
		y += th;
		Widgets.DrawBoxSolid(new Rect(r.x, y, r.width, 2f), Line);
		y += 20f;
		CodexTab t = tabs[sel];
		y = DrawBody(r, y, t.text, t.Image, t.recipe, t.steps, t.points, t.tip, t.tipKind, t.secret, c.defName + ".tabs." + sel, c, t.table);
		Widgets.DrawBoxSolid(new Rect(r.x, y - 10f, r.width, 1f), PaperEdge);
		return y + 16f;
	}
}
