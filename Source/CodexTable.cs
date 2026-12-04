using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ICE;

// Wiki style tables in XML. {| ... |} maps to:
//
//   <table>
//     <caption>Honey by flower</caption>           <!-- |+ -->
//     <sortable>true</sortable>                    <!-- class="sortable": click a header to sort -->
//     <header><li>Honey</li><li>Flower</li><li>Days</li></header>   <!-- ! … !! … -->
//     <rows>                                       <!-- |- -->
//       <li><li>Wildflower</li><li>any</li><li>8</li></li>          <!-- | … || … -->
//       <li>
//         <li><thing>RawApple</thing><text>Orchard</text></li>      <!-- a cell with an item icon (clickable) -->
//         <li><glyph>Sun</glyph><text>summer</text></li>            <!-- or a glyph -->
//         <li><text>6</text><span>1</span></li>                     <!-- span = colspan -->
//       </li>
//     </rows>
//   </table>
//
// table goes in a card or a tab, after points. translation: <defName>.table.caption, .table.header.0,
// .table.rows.0.cells.1.text (in a tab: .tabs.0.table....)
public class CodexTable
{
	[MustTranslate] public string caption;
	public bool sortable;
	[MustTranslate] public List<string> header;
	public List<CodexRow> rows;
}

// <li><li>cell</li><li>cell</li></li> - cells directly inside the row
public class CodexRow
{
	public List<CodexCell> cells = new List<CodexCell>();

	public void LoadDataFromXmlCustom(XmlNode xmlRoot)
	{
		XmlNode list = xmlRoot;
		if (xmlRoot.ChildNodes.Count == 1 && xmlRoot.FirstChild.Name == "cells")
			list = xmlRoot.FirstChild;
		foreach (XmlNode n in list.ChildNodes)
			if (n.NodeType == XmlNodeType.Element && n.Name == "li")
				cells.Add(DirectXmlToObject.ObjectFromXml<CodexCell>(n, doPostLoad: true));
	}
}

// <li>text</li> or <li><thing>Def</thing><glyph>Name</glyph><text>…</text><span>2</span></li>
public class CodexCell
{
	public ThingDef thing;
	public string glyph;
	[MustTranslate] public string text;
	public int span = 1;

	public void LoadDataFromXmlCustom(XmlNode xmlRoot)
	{
		if (xmlRoot.ChildNodes.Count == 1 && xmlRoot.FirstChild.NodeType == XmlNodeType.Text)
		{
			text = xmlRoot.FirstChild.Value.Trim();
			return;
		}
		foreach (XmlNode n in xmlRoot.ChildNodes)
		{
			if (n.NodeType != XmlNodeType.Element)
				continue;
			switch (n.Name)
			{
				case "thing": DirectXmlCrossRefLoader.RegisterObjectWantsCrossRef(this, "thing", n.InnerText.Trim()); break;
				case "glyph": glyph = n.InnerText.Trim(); break;
				case "text": text = n.InnerText.Trim(); break;
				case "span": span = Math.Max(1, ParseHelper.FromString<int>(n.InnerText.Trim())); break;
			}
		}
	}
}

public partial class MainTabWindow_Codex
{
	private static readonly Dictionary<string, int> sortOf = new Dictionary<string, int>(); // table key -> sorted column (+1, negative = descending)

	private const float CellPad = 10f;
	private const float CellIcon = 30f;

	private static float CellWidth(CodexCell cell)
	{
		float w = Text.CalcSize(cell?.text ?? "").x + CellPad * 2f;
		if (cell != null && (cell.thing != null || Glyph(cell.glyph) != null))
			w += CellIcon + 6f;
		return w;
	}

	private float DrawTable(Rect r, float y, CodexTable t, string key, CodexCardDef c)
	{
		Text.Font = GameFont.Small;
		int cols = Mathf.Max(t.header?.Count ?? 0, t.rows.Max(row => row.cells.Sum(x => x.span)));
		if (cols == 0)
			return y;
		// column widths: what the content needs, shrunk to fit the page if too wide (text wraps then)
		float[] want = new float[cols];
		for (int i = 0; i < cols; i++)
			want[i] = 50f;
		if (t.header != null)
			for (int i = 0; i < t.header.Count; i++)
				want[i] = Mathf.Max(want[i], Text.CalcSize(t.header[i] ?? "").x + CellPad * 2f + 18f);
		foreach (CodexRow row in t.rows)
		{
			int col = 0;
			foreach (CodexCell cell in row.cells)
			{
				if (cell.span == 1 && col < cols)
					want[col] = Mathf.Max(want[col], Mathf.Min(CellWidth(cell), 320f));
				col += cell.span;
			}
		}
		float total = want.Sum();
		float scale = total > r.width ? r.width / total : 1f;
		float[] w = want.Select(x => x * scale).ToArray();
		float tableW = w.Sum();

		if (!t.caption.NullOrEmpty())
		{
			GUI.color = InkSoft;
			Widgets.Label(new Rect(r.x, y, r.width, 24f), t.caption);
			y += 26f;
		}
		float top = y;

		// header
		if (!t.header.NullOrEmpty())
		{
			sortOf.TryGetValue(key, out int sort);
			float hh = 0f;
			for (int i = 0; i < t.header.Count; i++)
				hh = Mathf.Max(hh, Text.CalcHeight(t.header[i] ?? "", w[i] - CellPad * 2f - (t.sortable ? 14f : 0f)));
			hh += 14f;
			Widgets.DrawBoxSolid(new Rect(r.x, y, tableW, hh), Line);
			float x = r.x;
			for (int i = 0; i < t.header.Count; i++)
			{
				Rect hr = new Rect(x, y, w[i], hh);
				GUI.color = Paper;
				Text.Anchor = TextAnchor.MiddleCenter;
				Widgets.Label(new Rect(hr.x + CellPad, hr.y, hr.width - CellPad * 2f, hr.height), t.header[i]);
				Text.Anchor = TextAnchor.UpperLeft;
				if (t.sortable)
				{
					if (Math.Abs(sort) == i + 1)
					{
						Text.Anchor = TextAnchor.MiddleRight;
						Widgets.Label(new Rect(hr.x, hr.y, hr.width - 4f, hr.height), sort > 0 ? "▲" : "▼");
						Text.Anchor = TextAnchor.UpperLeft;
					}
					Widgets.DrawHighlightIfMouseover(hr);
					if (Widgets.ButtonInvisible(hr))
					{
						sortOf[key] = sort == i + 1 ? -(i + 1) : sort == -(i + 1) ? 0 : i + 1;
						SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
					}
				}
				GUI.color = Color.white;
				x += w[i];
			}
			y += hh;
		}

		// rows (sorted on a copy, numbers compared as numbers)
		IEnumerable<CodexRow> rows = t.rows;
		if (t.sortable && sortOf.TryGetValue(key, out int by) && by != 0)
		{
			int col = Math.Abs(by) - 1;
			rows = by > 0 ? rows.OrderBy(rw => SortKey(rw, col), SortCompare.Instance) : rows.OrderByDescending(rw => SortKey(rw, col), SortCompare.Instance);
		}
		int n = 0;
		foreach (CodexRow row in rows)
		{
			float rh = 0f;
			int col = 0;
			foreach (CodexCell cell in row.cells)
			{
				float cw = SpanWidth(w, col, cell.span);
				float tw = cw - CellPad * 2f - (cell.thing != null || Glyph(cell.glyph) != null ? CellIcon + 6f : 0f);
				rh = Mathf.Max(rh, Text.CalcHeight(cell.text ?? "", Mathf.Max(20f, tw)));
				col += cell.span;
			}
			rh = Mathf.Max(rh, CellIcon) + 12f;
			Widgets.DrawBoxSolid(new Rect(r.x, y, tableW, rh), n++ % 2 == 0 ? Tile : Paper);
			float x = r.x;
			col = 0;
			foreach (CodexCell cell in row.cells)
			{
				float cw = SpanWidth(w, col, cell.span);
				float cx = x + CellPad;
				Rect ic = new Rect(cx, y + (rh - CellIcon) / 2f, CellIcon, CellIcon);
				if (cell.thing != null)
				{
					Widgets.DefIcon(ic, cell.thing);
					ThingLink(ic, cell.thing, c);
					cx += CellIcon + 6f;
				}
				else if (Glyph(cell.glyph) != null)
				{
					DrawGlyph(ic.ContractedBy(3f), cell.glyph, Line);
					cx += CellIcon + 6f;
				}
				GUI.color = Ink;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new Rect(cx, y, x + cw - CellPad - cx, rh), cell.text);
				Text.Anchor = TextAnchor.UpperLeft;
				GUI.color = Color.white;
				x += cw;
				col += cell.span;
			}
			y += rh;
		}

		// grid: outer frame + column lines (only header spans count, rows with colspan can cross them, good enough)
		GUI.color = PaperEdge;
		Widgets.DrawBox(new Rect(r.x, top, tableW, y - top));
		GUI.color = Color.white;
		return y + 26f;
	}

	private static float SpanWidth(float[] w, int col, int span)
	{
		float s = 0f;
		for (int i = col; i < col + span && i < w.Length; i++)
			s += w[i];
		return s;
	}

	private static string SortKey(CodexRow row, int col)
	{
		int at = 0;
		foreach (CodexCell cell in row.cells)
		{
			if (at == col)
				return cell.text ?? cell.thing?.label ?? "";
			at += cell.span;
			if (at > col)
				return "";
		}
		return "";
	}

	// so "8" < "10". text is compared by the player's language
	private class SortCompare : IComparer<string>
	{
		public static readonly SortCompare Instance = new SortCompare();

		public int Compare(string a, string b)
		{
			bool na = TryNum(a, out float fa), nb = TryNum(b, out float fb);
			if (na && nb)
				return fa.CompareTo(fb);
			if (na != nb)
				return na ? -1 : 1;
			return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
		}

		private static bool TryNum(string s, out float f)
		{
			f = 0f;
			if (s.NullOrEmpty())
				return false;
			string d = new string(s.TakeWhile(ch => char.IsDigit(ch) || ch == '.' || ch == ',' || ch == '-' || ch == '+' || ch == '−').ToArray())
				.Replace(',', '.').Replace('−', '-');
			return d.Length > 0 && float.TryParse(d, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
		}
	}
}
