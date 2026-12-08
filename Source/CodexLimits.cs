using System.Collections.Generic;
using System.Text.RegularExpressions;
using Verse;

namespace ICE;

// Guard rails for articles from any mod.
// Run once per article after cross-references (CodexCardDef.ResolveReferences): null entries (wrong defNames) are dropped, sizes
// that would cost something every frame are capped. Every cut is reported through ConfigErrors with the article's defName.
// The drawing code also catches exceptions per article (MainTabWindow_Codex.DrawCardArea / Build), so one broken article shows
// a "this article has an error" line and the rest of the Codex keeps working.
public static class CodexLimits
{
	// Shown on the article's page (MainTabWindow_Codex.DrawProblems): a warning for everyone, the list itself in dev mode.
	public const int Text = 3000;        // characters in one text field
	public const int Steps = 12;
	public const int ThingsPerStep = 8;
	public const int Points = 40;
	public const int Tabs = 12;
	public const int Rows = 200;
	public const int Columns = 12;
	public const int Links = 30;

	public static void Clean(CodexCardDef c, List<string> problems)
	{
		c.text = Cut(c.text, "text", problems);
		c.tip = Cut(c.tip, "tip", problems);
		c.secret = Cut(c.secret, "secret", problems);
		c.steps = CleanSteps(c.steps, "steps", problems);
		c.points = CleanPoints(c.points, "points", problems);
		c.table = CleanTable(c.table, "table", problems);
		c.seeAlso = Nulls(c.seeAlso, Links, "seeAlso", problems);
		c.about = Nulls(c.about, 200, "about", problems);
		c.research = Nulls(c.research, 20, "research", problems);
		if (c.tabs != null)
		{
			c.tabs = Nulls(c.tabs, Tabs, "tabs", problems);
			for (int i = 0; i < c.tabs.Count; i++)
			{
				CodexTab t = c.tabs[i];
				string at = "tabs." + i + ".";
				t.label = Cut(t.label, at + "label", problems, 60);
				t.text = Cut(t.text, at + "text", problems);
				t.tip = Cut(t.tip, at + "tip", problems);
				t.secret = Cut(t.secret, at + "secret", problems);
				t.steps = CleanSteps(t.steps, at + "steps", problems);
				t.points = CleanPoints(t.points, at + "points", problems);
				t.table = CleanTable(t.table, at + "table", problems);
			}
		}
	}

	// Unity rich text <size=…> could blow one line up to fill the window: dropped (colour / bold stay allowed).
	private static readonly Regex SizeTag = new Regex(@"</?size(=[^>]*)?>", RegexOptions.IgnoreCase);

	private static string Cut(string s, string field, List<string> problems, int max = Text)
	{
		if (s == null)
			return null;
		if (s.IndexOf("size", System.StringComparison.OrdinalIgnoreCase) >= 0 && SizeTag.IsMatch(s))
		{
			problems.Add(field + ": <size> tags removed");
			s = SizeTag.Replace(s, "");
		}
		if (s.Length <= max)
			return s;
		problems.Add(field + ": longer than " + max + " characters, cut");
		return s.Substring(0, max);
	}

	private static List<T> Nulls<T>(List<T> list, int max, string field, List<string> problems) where T : class
	{
		if (list == null)
			return null;
		int before = list.Count;
		list.RemoveAll(x => x == null);
		if (list.Count < before)
			problems.Add(field + ": " + (before - list.Count) + " empty or unknown entries dropped");
		if (list.Count > max)
		{
			problems.Add(field + ": more than " + max + ", the rest dropped");
			list.RemoveRange(max, list.Count - max);
		}
		return list;
	}

	private static List<CodexStep> CleanSteps(List<CodexStep> steps, string field, List<string> problems)
	{
		steps = Nulls(steps, Steps, field, problems);
		if (steps == null)
			return null;
		for (int i = 0; i < steps.Count; i++)
		{
			CodexStep s = steps[i];
			s.things ??= new List<CodexItem>();
			int before = s.things.Count;
			s.things.RemoveAll(x => x == null || x.thing == null);
			if (s.things.Count < before)
				problems.Add(field + "." + i + ".things: " + (before - s.things.Count) + " unknown things dropped");
			if (s.things.Count > ThingsPerStep)
			{
				problems.Add(field + "." + i + ".things: more than " + ThingsPerStep + ", the rest dropped");
				s.things.RemoveRange(ThingsPerStep, s.things.Count - ThingsPerStep);
			}
			foreach (CodexItem it in s.things)
				it.count = it.count < 0 ? 0 : it.count > 99999 ? 99999 : it.count;
			s.label = Cut(s.label, field + "." + i + ".label", problems, 200);
			s.arrow = Cut(s.arrow, field + "." + i + ".arrow", problems, 100);
		}
		return steps;
	}

	private static List<CodexPoint> CleanPoints(List<CodexPoint> points, string field, List<string> problems)
	{
		points = Nulls(points, Points, field, problems);
		if (points == null)
			return null;
		for (int i = 0; i < points.Count; i++)
			points[i].text = Cut(points[i].text, field + "." + i + ".text", problems, 1000);
		return points;
	}

	private static CodexTable CleanTable(CodexTable t, string field, List<string> problems)
	{
		if (t == null)
			return null;
		t.rows = Nulls(t.rows, Rows, field + ".rows", problems) ?? new List<CodexRow>();
		if (t.header != null)
		{
			t.header.RemoveAll(x => x == null);
			if (t.header.Count > Columns)
			{
				problems.Add(field + ".header: more than " + Columns + " columns, the rest dropped");
				t.header.RemoveRange(Columns, t.header.Count - Columns);
			}
		}
		t.caption = Cut(t.caption, field + ".caption", problems, 200);
		foreach (CodexRow row in t.rows)
		{
			row.cells ??= new List<CodexCell>();
			row.cells.RemoveAll(x => x == null);
			int cols = 0, keep = 0;
			foreach (CodexCell cell in row.cells)
			{
				cell.span = cell.span < 1 ? 1 : cell.span > Columns ? Columns : cell.span;
				cell.text = Cut(cell.text, field + ".cell", problems, 500);
				if (cols + cell.span > Columns)
					break;
				cols += cell.span;
				keep++;
			}
			if (keep < row.cells.Count)
			{
				problems.Add(field + ": a row wider than " + Columns + " columns, cut");
				row.cells.RemoveRange(keep, row.cells.Count - keep);
			}
		}
		t.rows.RemoveAll(r => r.cells.Count == 0);
		return t.rows.Count == 0 ? null : t;
	}
}
