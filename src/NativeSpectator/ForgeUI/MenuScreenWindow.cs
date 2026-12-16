using System;
using System.Collections.Generic;
using CellMenu;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class MenuScreenWindow
{
	public readonly record struct MenuLine(System.Collections.Generic.IReadOnlyList<string> Cells, System.Collections.Generic.IReadOnlyList<float> Stops, System.Collections.Generic.IReadOnlyList<int> RightAligned);

	private static readonly Color SelectedFill = new Color(0.95f, 0.72f, 0.28f, 0.32f);

	private static readonly Color SelectedLine = new Color(1f, 0.82f, 0.42f, 1f);

	private const float OutlineWidth = 2f;

	private readonly MenuScreen _screen;

	private readonly CM_ScrollWindow _window;

	private string _header;

	private readonly float _width;

	private readonly float _height;

	private readonly float _x;

	private readonly float _baseUnder;

	private readonly bool _fit;

	private float _under;

	private float _shift;

	private float _shown;

	private float _toastRoom;

	private readonly Il2CppSystem.Collections.Generic.List<iScrollWindowContent> _rows = new Il2CppSystem.Collections.Generic.List<iScrollWindowContent>();

	private readonly System.Collections.Generic.List<float> _rowHeights = new System.Collections.Generic.List<float>();

	private readonly System.Collections.Generic.List<CM_SettingsItem> _items = new System.Collections.Generic.List<CM_SettingsItem>();

	private readonly System.Collections.Generic.List<Transform> _buttons = new System.Collections.Generic.List<Transform>();

	private readonly System.Collections.Generic.List<System.Collections.Generic.List<GameObject>?> _marks = new System.Collections.Generic.List<System.Collections.Generic.List<GameObject>>();

	private readonly System.Collections.Generic.List<System.Collections.Generic.List<TextMeshPro>> _strong = new System.Collections.Generic.List<System.Collections.Generic.List<TextMeshPro>>();

	private int _selected = -1;

	private readonly System.Collections.Generic.List<RouteKey> _routes = new System.Collections.Generic.List<RouteKey>();

	private Action<MenuScreenWindow>? _fill;

	private CM_SettingsItem? _lastRow;

	private float[] _stops = Array.Empty<float>();

	private int[] _right = Array.Empty<int>();

	private const float LineStep = 36f;

	private const float FramePad = 100f;

	private float[]? _widths;

	private int _flexible;

	private const float StripActionShare = 16f;

	private const float StripCloseShare = 5f;

	private float[] _weights = new float[1] { 1f };

	private float[] _cursor;

	private const float ButtonGap = 30f;

	private const float MainScale = 1.25f;

	private const float DisabledAlpha = 0.3f;

	public bool Shown
	{
		get
		{
			if (MenuScreens.Current == _screen && _window != null)
			{
				return !_window.WasCollected;
			}
			return false;
		}
	}

	internal int Refreshes { get; private set; }

	internal bool Refillable => _fill != null;

	public int RowCount => _items.Count;

	internal float Width => _width;

	internal float Left => _x;

	internal float Under => _under;

	internal float Scrolled => _window.m_posOffset;

	internal string Header => _header;

	internal MenuScreenWindow(MenuScreen screen, CM_ScrollWindow window, string header, float width, float height, bool fit, float x, float under)
	{
		_header = header;
		_under = under;
		_baseUnder = under;
		_cursor = new float[1] { under };
		_screen = screen;
		_window = window;
		_width = width;
		_height = height;
		_shown = height;
		_fit = fit;
		_x = x;
	}

	public void Content(Action<MenuScreenWindow> fill)
	{
		_fill = fill;
		fill(this);
	}

	public void Refresh()
	{
		if (!Shown)
		{
			return;
		}
		if (_fill == null)
		{
			Plugin.Error("ui-menu-window-refresh-without-content", "Menu screen window '" + _header + "' was refreshed but was not filled through Content; the whole screen is built again instead.");
			MenuScreens.Rebuild();
			return;
		}
		float scrolled = Scrolled;
		Empty();
		try
		{
			_fill(this);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-window-refresh-failed", "Menu screen window '" + _header + "' could not be filled again; it shows what was added before the failure: " + ex);
		}
		Finish();
		foreach (Transform button in _buttons)
		{
			_screen.Adopt(button.gameObject);
		}
		_screen.ToastFollows(this);
		_screen.Refit();
		ScrollTo(scrolled);
		Refreshes++;
	}

	private void Empty()
	{
		System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>(_items.Count + _buttons.Count);
		foreach (CM_SettingsItem item in _items)
		{
			if (item != null)
			{
				list.Add(item.gameObject);
			}
		}
		foreach (Transform button in _buttons)
		{
			if (button != null)
			{
				list.Add(button.gameObject);
			}
		}
		_screen.Release(_routes, list);
		_rows.Clear();
		_rowHeights.Clear();
		_items.Clear();
		_buttons.Clear();
		_marks.Clear();
		_strong.Clear();
		_selected = -1;
		_lastRow = null;
		_stops = Array.Empty<float>();
		_widths = null;
		_right = Array.Empty<int>();
		_weights = new float[1] { 1f };
		_cursor = new float[1] { _baseUnder };
		_under = _baseUnder;
		_shift = 0f;
	}

	public void Select(int row)
	{
		for (int i = 0; i < _marks.Count; i++)
		{
			if (i != row)
			{
				Mark(i, on: false);
			}
		}
		if (row >= 0 && row < _items.Count)
		{
			Mark(row, on: true);
		}
		_selected = ((row >= 0 && row < _items.Count) ? row : (-1));
	}

	private void Mark(int row, bool on)
	{
		System.Collections.Generic.List<GameObject> list = _marks[row];
		if (on == (list != null))
		{
			return;
		}
		if (on)
		{
			_marks[row] = MarkPieces(_items[row]);
		}
		else
		{
			foreach (GameObject item in list)
			{
				if (item != null && !item.WasCollected)
				{
					MenuScreen.Drop(item);
				}
			}
			_marks[row] = null;
		}
		TextMeshPro title = _items[row].m_title;
		FontStyles fontStyles = ((title != null) ? (title.fontStyle & FontStyles.Bold) : FontStyles.Normal);
		foreach (TextMeshPro item2 in _strong[row])
		{
			if (item2 != null && !item2.WasCollected)
			{
				item2.fontStyle = (on ? (item2.fontStyle | FontStyles.Bold) : ((item2.fontStyle & ~FontStyles.Bold) | fontStyles));
			}
		}
	}

	public void SetHeader(UIText header)
	{
		_header = _screen.Text(header);
		_window.SetHeader(_header);
	}

	public void AddEntry(System.Collections.Generic.IReadOnlyList<MenuLine> lines, Action? onClick = null, bool selected = false)
	{
		CM_SettingsItem row = Row(onClick, selected, 50f + (float)Math.Max(0, lines.Count - 1) * 36f);
		for (int i = 0; i < lines.Count; i++)
		{
			Cells(row, lines[i].Cells, lines[i].Stops, lines[i].RightAligned, i == 0, i, lines.Count);
		}
	}

	public void AddRow(UIText text, Action? onClick = null, bool selected = false)
	{
		Row(onClick, selected).SetText(_screen.Text(text));
	}

	public void Columns(float[] stops, params int[] rightAligned)
	{
		_stops = stops ?? Array.Empty<float>();
		_widths = null;
		_right = rightAligned ?? Array.Empty<int>();
	}

	public void ColumnWidths(float[] widths, int flexible, params int[] rightAligned)
	{
		_widths = widths ?? Array.Empty<float>();
		_flexible = flexible;
		_stops = Array.Empty<float>();
		_right = rightAligned ?? Array.Empty<int>();
	}

	private System.Collections.Generic.IReadOnlyList<float> StopsFor(CM_SettingsItem row)
	{
		if (_widths == null)
		{
			return _stops;
		}
		float item = Span(row).Width;
		float num = 0f;
		for (int i = 0; i < _widths.Length; i++)
		{
			if (i != _flexible)
			{
				num += _widths[i];
			}
		}
		float[] array = new float[Math.Max(0, _widths.Length - 1)];
		float num2 = 0f;
		for (int j = 0; j < array.Length; j++)
		{
			num2 += ((j == _flexible) ? Math.Max(0f, item - num) : _widths[j]);
			array[j] = Math.Min(100f, num2 / item * 100f);
		}
		return array;
	}

	public void AddHeader(params UIText[] cells)
	{
		AddHeader(null, -1, cells);
	}

	public void AddHeader(Action<int>? onClick, int current, params UIText[] cells)
	{
		Action<int> onClick2 = onClick;
		string[] array = new string[cells.Length];
		for (int i = 0; i < cells.Length; i++)
		{
			array[i] = MenuText.Tint(_screen.Text(cells[i]), (i != current) ? MenuTone.Dim : MenuTone.Bright);
		}
		CM_SettingsItem made = null;
		System.Collections.Generic.IReadOnlyList<float> stops = _stops;
		made = Row((onClick2 == null) ? null : ((Action)delegate
		{
			if (made != null && Column(made, stops, out var column))
			{
				onClick2(column);
			}
		}), selected: false);
		stops = StopsFor(made);
		Cells(made, array, stops, _right);
	}

	public void Tooltip(UIText title, UIText text)
	{
		CM_SettingsItem lastRow = _lastRow;
		if (lastRow == null)
		{
			return;
		}
		TooltipInfo tooltipInfo = lastRow.m_tooltipInfo;
		if (tooltipInfo != null)
		{
			tooltipInfo.UseTooptip = true;
			tooltipInfo.TooltipHeader = _screen.Text(title);
			tooltipInfo.TooltipText = _screen.Text(text);
			lastRow.m_tooltipInfo = tooltipInfo;
			if (lastRow.m_collider != null)
			{
				lastRow.m_collider.enabled = true;
			}
		}
	}

	private bool Column(CM_SettingsItem row, System.Collections.Generic.IReadOnlyList<float> stops, out int column)
	{
		column = 0;
		Camera camera = null;
		foreach (Camera allCamera in Camera.allCameras)
		{
			if ((allCamera.cullingMask & (1 << row.gameObject.layer)) != 0)
			{
				camera = allCamera;
				break;
			}
		}
		if (camera == null)
		{
			return false;
		}
		Vector3 mousePosition = UnityEngine.Input.mousePosition;
		float z = camera.WorldToScreenPoint(row.transform.position).z;
		float x = row.transform.InverseTransformPoint(camera.ScreenToWorldPoint(new Vector3(mousePosition.x, mousePosition.y, z))).x;
		(float Left, float Width) tuple = Span(row);
		float item = tuple.Left;
		float item2 = tuple.Width;
		float num = (x - item) / item2 * 100f;
		while (column < stops.Count && num >= stops[column])
		{
			column++;
		}
		return true;
	}

	public void AddRow(System.Collections.Generic.IReadOnlyList<string> cells, Action? onClick = null, bool selected = false)
	{
		CM_SettingsItem row = Row(onClick, selected);
		Cells(row, cells, StopsFor(row), _right, strong: true);
	}

	public void AddField(UIText label, string value, float at = 38f)
	{
		System.Collections.Generic.List<TextMeshPro> list = Cells(Row(null, selected: false), new string[2]
		{
			MenuText.Tint(_screen.Text(label), MenuTone.Dim),
			value
		}, new float[1] { at }, Array.Empty<int>());
		if (list.Count >= 2)
		{
			TextMeshPro textMeshPro = list[0];
			TextMeshPro cell = list[1];
			TextMeshPro textMeshPro2 = textMeshPro;
			float num = textMeshPro2.GetPreferredValues(textMeshPro2.text).x - textMeshPro2.rectTransform.sizeDelta.x;
			if (!(num <= 0f))
			{
				num += textMeshPro2.GetPreferredValues("m").x;
				Grow(textMeshPro2, num);
				Grow(cell, 0f - num);
			}
		}
	}

	private static void Grow(TextMeshPro cell, float by)
	{
		RectTransform rectTransform = cell.rectTransform;
		float num = ((cell.transform.localScale.x != 0f) ? cell.transform.localScale.x : 1f);
		rectTransform.sizeDelta = new Vector2(Math.Max(0f, rectTransform.sizeDelta.x + by), rectTransform.sizeDelta.y);
		Vector3 localPosition = cell.transform.localPosition;
		cell.transform.localPosition = new Vector3(localPosition.x + Math.Abs(by) * num / 2f, localPosition.y, localPosition.z);
	}

	public void AddParagraph(UIText text, Func<string, string>? tint = null)
	{
		Func<string, string> tint2 = tint;
		string text2 = _screen.Text(text);
		if (tint2 == null)
		{
			tint2 = (string s) => s;
		}
		CM_SettingsItem row = Row(null, selected: false);
		System.Collections.Generic.List<TextMeshPro> list = Cells(row, new string[1] { tint2(text2) }, Array.Empty<float>(), Array.Empty<int>());
		TextMeshPro cell = ((list.Count > 0) ? list[0] : null);
		if (cell == null)
		{
			return;
		}
		float room = cell.rectTransform.sizeDelta.x;
		if (!Fits(text2))
		{
			System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
			TextWrap.Lines(text2, (string s) => cell.GetPreferredValues(tint2(s)).x, room, int.MaxValue, list2);
			cell.text = tint2(list2[0]);
			for (int i = 1; i < list2.Count; i++)
			{
				Cells(Row(null, selected: false), new string[1] { tint2(list2[i]) }, Array.Empty<float>(), Array.Empty<int>());
			}
		}
		bool Fits(string s)
		{
			return cell.GetPreferredValues(tint2(s)).x <= room;
		}
	}

	private (float Left, float Width) Span(CM_SettingsItem row)
	{
		(float, float) result = (14f, _width - 20f - 28f);
		SpriteRenderer background = row.m_background;
		if (background == null || background.sprite == null)
		{
			return result;
		}
		Vector3 localScale = background.transform.localScale;
		Vector2 vector = ((background.drawMode == SpriteDrawMode.Simple) ? ((Vector2)background.sprite.bounds.size) : background.size);
		Vector2 vector2 = new Vector2(vector.x * Mathf.Abs(localScale.x), vector.y * Mathf.Abs(localScale.y));
		if (vector2.x <= 0f)
		{
			return result;
		}
		Sprite sprite = background.sprite;
		Vector2 vector3 = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
		Vector3 vector4 = background.transform.localPosition + background.transform.localRotation * new Vector3((0.5f - vector3.x) * vector2.x, (0.5f - vector3.y) * vector2.y, 0f);
		Transform parent = background.transform.parent;
		float x = row.transform.InverseTransformPoint(parent.TransformPoint(vector4 - background.transform.localRotation * new Vector3(vector2.x / 2f, 0f, 0f))).x;
		float x2 = row.transform.InverseTransformPoint(parent.TransformPoint(vector4 + background.transform.localRotation * new Vector3(vector2.x / 2f, 0f, 0f))).x;
		float num = Math.Min(x, x2);
		float num2 = Math.Max(x, x2);
		(float, float)? tuple = ClipAcross(row);
		if (tuple.HasValue)
		{
			(float, float) valueOrDefault = tuple.GetValueOrDefault();
			num = Math.Max(num, valueOrDefault.Item1);
			num2 = Math.Min(num2, valueOrDefault.Item2);
		}
		num += 14f;
		float num3 = num2 - num - 14f;
		if (!(num3 > 0f))
		{
			return result;
		}
		return (Left: num, Width: num3);
	}

	private (float Left, float Right)? ClipAcross(CM_SettingsItem row)
	{
		RectTransform clipRect = _window.m_clipRect;
		if (clipRect == null)
		{
			return null;
		}
		Rect rect = clipRect.rect;
		if (rect.width <= 0f)
		{
			return null;
		}
		float x = row.transform.InverseTransformPoint(clipRect.TransformPoint(new Vector3(rect.xMin, rect.center.y, 0f))).x;
		float x2 = row.transform.InverseTransformPoint(clipRect.TransformPoint(new Vector3(rect.xMax, rect.center.y, 0f))).x;
		return (Math.Min(x, x2), Math.Max(x, x2));
	}

	internal GameObject Strip(string text, string? action, Action? onAction, System.Collections.Generic.List<RouteKey> routes)
	{
		Action onAction2 = onAction;
		CM_SettingsItem row = BareRow(null);
		row.transform.localPosition = new Vector3(_x, _under, 0f);
		bool flag = !string.IsNullOrEmpty(action);
		float num = 95f;
		float[] stops = ((!flag) ? new float[1] { num } : new float[2]
		{
			num - 16f,
			num
		});
		string[] cells = ((!flag) ? new string[2]
		{
			text,
			MenuText.Tint("X", MenuTone.Bright)
		} : new string[3]
		{
			text,
			MenuText.Tint(action, MenuTone.Mark),
			MenuText.Tint("X", MenuTone.Bright)
		});
		Cells(row, cells, stops, Array.Empty<int>());
		_screen.Route(row, delegate
		{
			if (Column(row, stops, out var column))
			{
				if (column == cells.Length - 1)
				{
					MenuScreens.CloseToast();
				}
				else if (column == 1)
				{
					onAction2?.Invoke();
				}
			}
		}, routes);
		return row.gameObject;
	}

	private CM_SettingsItem BareRow(Transform? parent, float height = 50f)
	{
		CM_SettingsItem cM_SettingsItem = _screen.Copy(_screen.RowTemplate.gameObject, "ForgeUI.ScreenRow", parent).GetComponent<CM_SettingsItem>() ?? throw new InvalidOperationException("the settings row copy has no CM_SettingsItem");
		if (cM_SettingsItem.m_inputAlign != null)
		{
			for (int num = cM_SettingsItem.m_inputAlign.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.Destroy(cM_SettingsItem.m_inputAlign.GetChild(num).gameObject);
			}
		}
		MenuScreen.NoTooltip(cM_SettingsItem);
		cM_SettingsItem.SetSize(new Vector2(_width - 20f, height));
		Widen(cM_SettingsItem.m_background, _width - 20f);
		if (height > 50f)
		{
			Deepen(cM_SettingsItem, height);
		}
		return cM_SettingsItem;
	}

	private static void Deepen(CM_SettingsItem row, float want)
	{
		SpriteRenderer background = row.m_background;
		if (background == null || background.sprite == null)
		{
			return;
		}
		Vector3 localScale = background.transform.localScale;
		bool flag = background.drawMode == SpriteDrawMode.Simple;
		float num = (flag ? background.sprite.bounds.size.y : background.size.y) * Mathf.Abs(localScale.y);
		if (!(num <= 0f) && !(want <= num))
		{
			if (flag)
			{
				background.transform.localScale = new Vector3(localScale.x, localScale.y * want / num, localScale.z);
			}
			else
			{
				background.size = new Vector2(background.size.x, background.size.y * want / num);
			}
			float num2 = background.sprite.pivot.y / background.sprite.rect.height;
			background.transform.localPosition -= background.transform.localRotation * new Vector3(0f, (1f - num2) * (want - num), 0f);
			BoxCollider2D boxCollider2D = row.m_collider?.TryCast<BoxCollider2D>();
			if ((object)boxCollider2D != null && boxCollider2D.size.y < want)
			{
				float num3 = want - boxCollider2D.size.y;
				boxCollider2D.size = new Vector2(boxCollider2D.size.x, want);
				boxCollider2D.offset = new Vector2(boxCollider2D.offset.x, boxCollider2D.offset.y - num3 / 2f);
			}
		}
	}

	private static void Widen(SpriteRenderer? box, float want)
	{
		if (box == null || box.sprite == null)
		{
			return;
		}
		Vector3 localScale = box.transform.localScale;
		bool flag = box.drawMode == SpriteDrawMode.Simple;
		float num = (flag ? box.sprite.bounds.size.x : box.size.x) * Mathf.Abs(localScale.x);
		if (!(num <= 0f) && !(want <= num))
		{
			if (flag)
			{
				box.transform.localScale = new Vector3(localScale.x * want / num, localScale.y, localScale.z);
			}
			else
			{
				box.size = new Vector2(box.size.x * want / num, box.size.y);
			}
			float num2 = box.sprite.pivot.x / box.sprite.rect.width;
			box.transform.localPosition += box.transform.localRotation * new Vector3((0.5f - num2) * (num - want), 0f, 0f);
		}
	}

	private CM_SettingsItem Row(Action? onClick, bool selected, float height = 50f)
	{
		CM_SettingsItem cM_SettingsItem = BareRow(_window.transform, height);
		if (onClick == null)
		{
			if (cM_SettingsItem.m_collider != null)
			{
				cM_SettingsItem.m_collider.enabled = false;
			}
		}
		else
		{
			_screen.Route(cM_SettingsItem, onClick, _routes);
		}
		_rows.Add(new iScrollWindowContent(cM_SettingsItem.Pointer));
		_items.Add(cM_SettingsItem);
		_rowHeights.Add(height);
		_strong.Add(new System.Collections.Generic.List<TextMeshPro>());
		_marks.Add(selected ? MarkPieces(cM_SettingsItem) : null);
		if (selected)
		{
			_selected = _items.Count - 1;
		}
		_lastRow = cM_SettingsItem;
		return cM_SettingsItem;
	}

	private static System.Collections.Generic.List<GameObject> MarkPieces(CM_SettingsItem row)
	{
		System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>(5);
		SpriteRenderer background = row.m_background;
		if (background == null || background.sprite == null)
		{
			return list;
		}
		bool num = background.drawMode == SpriteDrawMode.Simple;
		Vector3 localScale = background.transform.localScale;
		Vector2 vector = (num ? ((Vector2)background.sprite.bounds.size) : background.size);
		Vector2 size = new Vector2(vector.x * Mathf.Abs(localScale.x), vector.y * Mathf.Abs(localScale.y));
		if (size.x <= 0f || size.y <= 0f)
		{
			return list;
		}
		float num2 = 2f / size.x;
		float num3 = 2f / size.y;
		list.Add(Piece(background, SelectedFill, size, 0f, 0f, 1f, 1f));
		list.Add(Piece(background, SelectedLine, size, 0f, 0.5f - num3 / 2f, 1f, num3));
		list.Add(Piece(background, SelectedLine, size, 0f, num3 / 2f - 0.5f, 1f, num3));
		list.Add(Piece(background, SelectedLine, size, num2 * 2f - 0.5f, 0f, num2 * 4f, 1f));
		list.Add(Piece(background, SelectedLine, size, 0.5f - num2 / 2f, 0f, num2, 1f));
		return list;
	}

	private static GameObject Piece(SpriteRenderer box, Color colour, Vector2 size, float dx, float dy, float width, float height)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(box.gameObject, box.transform.parent);
		gameObject.name = "ForgeUI.Selected";
		foreach (Collider2D componentsInChild in gameObject.GetComponentsInChildren<Collider2D>(includeInactive: true))
		{
			componentsInChild.enabled = false;
		}
		SpriteRenderer component = gameObject.GetComponent<SpriteRenderer>();
		component.color = colour;
		component.sortingOrder = box.sortingOrder + 1;
		Vector3 localScale = box.transform.localScale;
		if (component.drawMode == SpriteDrawMode.Simple)
		{
			gameObject.transform.localScale = new Vector3(localScale.x * width, localScale.y * height, localScale.z);
		}
		else
		{
			component.size = new Vector2(box.size.x * width, box.size.y * height);
		}
		Sprite sprite = box.sprite;
		Vector2 vector = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
		Vector2 vector2 = new Vector2((0.5f - vector.x) * size.x, (0.5f - vector.y) * size.y);
		Vector2 vector3 = new Vector2(vector2.x * (1f - width) + dx * size.x, vector2.y * (1f - height) + dy * size.y);
		gameObject.transform.localPosition = box.transform.localPosition + box.transform.localRotation * vector3;
		return gameObject;
	}

	private static (float Bottom, float Top)? Band(CM_SettingsItem row)
	{
		SpriteRenderer background = row.m_background;
		if (background == null || background.sprite == null)
		{
			return null;
		}
		Vector3 localScale = background.transform.localScale;
		Vector2 vector = ((background.drawMode == SpriteDrawMode.Simple) ? ((Vector2)background.sprite.bounds.size) : background.size);
		Vector2 vector2 = new Vector2(vector.x * Mathf.Abs(localScale.x), vector.y * Mathf.Abs(localScale.y));
		if (vector2.y <= 0f)
		{
			return null;
		}
		Sprite sprite = background.sprite;
		Vector2 vector3 = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
		Vector3 vector4 = background.transform.localPosition + background.transform.localRotation * new Vector3((0.5f - vector3.x) * vector2.x, (0.5f - vector3.y) * vector2.y, 0f);
		Transform parent = background.transform.parent;
		float y = row.transform.InverseTransformPoint(parent.TransformPoint(vector4 - background.transform.localRotation * new Vector3(0f, vector2.y / 2f, 0f))).y;
		float y2 = row.transform.InverseTransformPoint(parent.TransformPoint(vector4 + background.transform.localRotation * new Vector3(0f, vector2.y / 2f, 0f))).y;
		return (Math.Min(y, y2), Math.Max(y, y2));
	}

	private System.Collections.Generic.List<TextMeshPro> Cells(CM_SettingsItem row, System.Collections.Generic.IReadOnlyList<string> cells, System.Collections.Generic.IReadOnlyList<float> stops, System.Collections.Generic.IReadOnlyList<int> right, bool strong = false, int line = 0, int lines = 1)
	{
		System.Collections.Generic.List<TextMeshPro> list = new System.Collections.Generic.List<TextMeshPro>();
		int num = (((object)row == _lastRow) ? (_items.Count - 1) : (-1));
		if (num < 0)
		{
			strong = false;
		}
		bool flag = strong && _marks[num] != null;
		TextMeshPro title = row.m_title;
		row.SetText("");
		if (title == null)
		{
			return list;
		}
		(float Left, float Width) tuple = Span(row);
		float item = tuple.Left;
		float item2 = tuple.Width;
		(float, float)? tuple2 = Band(row);
		for (int i = 0; i < cells.Count; i++)
		{
			if (string.IsNullOrEmpty(cells[i]))
			{
				continue;
			}
			int j;
			for (j = i; j + 1 < cells.Count && string.IsNullOrEmpty(cells[j + 1]); j++)
			{
			}
			float num2 = ((i == 0) ? 0f : ((i - 1 < stops.Count) ? stops[i - 1] : 100f));
			float num3 = ((j < stops.Count) ? stops[j] : 100f);
			if (num3 <= num2)
			{
				continue;
			}
			TextMeshPro component = UnityEngine.Object.Instantiate(title.gameObject, title.transform.parent).GetComponent<TextMeshPro>();
			if (!(component == null))
			{
				component.gameObject.name = "ForgeUI.Cell";
				component.transform.SetParent(row.transform, worldPositionStays: true);
				float num4 = ((component.transform.localScale.x != 0f) ? component.transform.localScale.x : 1f);
				float num5 = (num3 - num2) / 100f * item2 - ((j < cells.Count - 1) ? 12f : 0f);
				RectTransform rectTransform = component.rectTransform;
				Vector3 localPosition = component.transform.localPosition;
				float num6;
				if (tuple2.HasValue)
				{
					(float, float) valueOrDefault = tuple2.GetValueOrDefault();
					num6 = valueOrDefault.Item2 - (valueOrDefault.Item2 - valueOrDefault.Item1) * ((float)line + 0.5f) / (float)Math.Max(1, lines);
				}
				else
				{
					num6 = localPosition.y - (float)line * 36f + (0.5f - rectTransform.pivot.y) * rectTransform.sizeDelta.y * component.transform.localScale.y;
				}
				float y = num6;
				rectTransform.pivot = new Vector2(0.5f, 0.5f);
				rectTransform.sizeDelta = new Vector2(num5 / num4, rectTransform.sizeDelta.y);
				component.transform.localPosition = new Vector3(item + num2 / 100f * item2 + num5 / 2f, y, localPosition.z);
				component.enableWordWrapping = false;
				component.overflowMode = TextOverflowModes.Ellipsis;
				component.alignment = (Contains(right, i) ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
				if (flag)
				{
					component.fontStyle |= FontStyles.Bold;
				}
				if (strong)
				{
					_strong[num].Add(component);
				}
				component.text = cells[i];
				list.Add(component);
			}
		}
		return list;
	}

	private static bool Contains(System.Collections.Generic.IReadOnlyList<int> list, int value)
	{
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] == value)
			{
				return true;
			}
		}
		return false;
	}

	public void Buttons(params float[] weights)
	{
		_weights = ((weights.Length != 0) ? weights : new float[1] { 1f });
		_cursor = new float[_weights.Length];
		Array.Fill(_cursor, _under);
	}

	private Rect Place(CM_Item item, int column, bool main)
	{
		column = Math.Clamp(column, 0, _weights.Length - 1);
		float num = 0f;
		float[] weights = _weights;
		foreach (float num2 in weights)
		{
			num += num2;
		}
		float num3 = (_width - 30f * (float)(_weights.Length - 1)) / num;
		float num4 = _x;
		for (int j = 0; j < column; j++)
		{
			num4 += _weights[j] * num3 + 30f;
		}
		float num5 = _weights[column] * num3;
		Transform holder = _screen.Holder;
		item.transform.localPosition = Vector3.zero;
		Rect rect = MenuCanvas.BoxIn(holder, item.GetComponentInChildren<BoxCollider2D>(), new Rect(0f, -25f, 300f, 50f));
		float num6 = Math.Min(main ? 1.25f : 1f, (rect.width > 0f) ? (num5 / rect.width) : 1f);
		item.transform.localScale *= num6;
		Rect rect2 = MenuCanvas.BoxIn(holder, item.GetComponentInChildren<BoxCollider2D>(), new Rect(0f, -25f * num6, 300f * num6, 50f * num6));
		float num7 = _cursor[column];
		item.transform.localPosition = new Vector3(num4 - rect2.xMin, num7 - rect2.yMax, 0f);
		_buttons.Add(item.transform);
		_cursor[column] = num7 - rect2.height - 30f;
		return Rect.MinMaxRect(num4, num7 - rect2.height, num4 + rect2.width, num7);
	}

	public void AddButton(UIText text, Action onClick, bool main = false, int column = 0, bool enabled = true, UIText? why = null)
	{
		GameObject template = ((main && enabled && _screen.RedTemplate != null) ? _screen.RedTemplate : _screen.SectionTemplate);
		CM_Item cM_Item = _screen.Button(template, enabled ? _screen.Text(text) : MenuText.Tint(_screen.Text(text), MenuTone.Dim), enabled ? onClick : ((Action)delegate
		{
		}), _routes);
		Place(cM_Item, column, main);
		MenuScreen.Bright(cM_Item, main && enabled);
		if (enabled)
		{
			return;
		}
		foreach (SpriteRenderer componentsInChild in cM_Item.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
		{
			Color color = componentsInChild.color;
			componentsInChild.color = new Color(color.r, color.g, color.b, color.a * 0.3f);
		}
		if (why != null)
		{
			_screen.AddTip(cM_Item, _screen.Text(why));
		}
		else if (cM_Item.m_collider != null)
		{
			cM_Item.m_collider.enabled = false;
		}
	}

	public void AddConfirmButton(string id, UIText text, UIText confirm, UIText cancel, Action onConfirm, bool main = false, int column = 0)
	{
		string id2 = id;
		if (!MenuScreens.Asking(id2, this))
		{
			AddButton(text, delegate
			{
				MenuScreens.Ask(id2, this);
			}, main, column);
			return;
		}
		CM_Item item = _screen.Button(_screen.RedTemplate ?? _screen.SectionTemplate, _screen.Text(confirm), onConfirm, _routes);
		Place(item, column, main);
		MenuScreen.Bright(item, on: true);
		Place(_screen.Button(_screen.SectionTemplate, _screen.Text(cancel), delegate
		{
		}, _routes), column, main: false);
	}

	internal void Finish()
	{
		foreach (TextMeshPro componentsInChild in _window.GetComponentsInChildren<TextMeshPro>(includeInactive: true))
		{
			componentsInChild.ForceMeshUpdate(ignoreActiveState: true);
		}
		Layout();
		_window.SetContentItems(_rows, 5f);
		NativeUi.ClipFallbackGlyphs(_window.m_uiClipFeeder);
		foreach (CM_SettingsItem item in _items)
		{
			item.OnHoverUpdateFromContent = null;
		}
		_window.SetVisible(visible: true);
	}

	private void Layout()
	{
		float num = _height - _toastRoom;
		float num2 = num;
		if (_fit)
		{
			float num3 = 100f;
			foreach (float rowHeight in _rowHeights)
			{
				num3 += rowHeight + 5f;
			}
			num2 = Math.Min(num3, num);
		}
		float num4 = _height - num2;
		if (num4 != _shift)
		{
			foreach (Transform button in _buttons)
			{
				if (button != null && !button.WasCollected)
				{
					_screen.Shift(button, num4 - _shift);
				}
			}
			_shift = num4;
		}
		_under = _baseUnder + num4;
		if (num2 != _shown)
		{
			_window.SetSize(new Vector2(_width, num2));
			_shown = num2;
		}
	}

	internal void KeepToastRoom(float room)
	{
		_toastRoom = room;
	}

	internal void Relayout(float room)
	{
		if (room != _toastRoom)
		{
			float scrolled = Scrolled;
			_toastRoom = room;
			Layout();
			ScrollTo(scrolled);
		}
	}

	internal void ScrollTo(float offset)
	{
		float num = offset - _window.m_posOffset;
		if (num != 0f)
		{
			_window.ScrollDelta(num);
		}
		CM_ScrollBar scrollBar = _window.m_scrollBar;
		if (!(scrollBar == null) && !scrollBar.WasCollected)
		{
			float num2 = _window.m_contentContainerHeight - _window.m_windowHeight;
			scrollBar.SetHandlePosition((num2 > 0f) ? Mathf.Clamp01(_window.m_posOffset / num2) : 0f, _window.m_windowHeight);
		}
	}
}
