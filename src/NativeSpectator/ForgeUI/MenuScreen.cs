using System;
using System.Collections.Generic;
using CellMenu;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class MenuScreen
{
	private sealed class Tip
	{
		internal CM_Item Item;

		internal string Text = "";

		internal MenuItemTooltip? Shown;

		internal bool Tried;
	}

	internal const float FillTop = 530f;

	internal const float FillGap = 24f;

	internal const float BelowWindow = 45f;

	internal const float SectionX = -1180f;

	internal const float SectionTop = 550f;

	internal const float SectionStep = 80f;

	internal const float WindowX = -830f;

	internal const float WindowTop = 550f;

	internal const float WindowGap = 60f;

	internal const float WindowHeight = 880f;

	internal const float RowHeight = 50f;

	internal const float RowGap = 5f;

	internal const float RowInset = 20f;

	internal const float CellPad = 14f;

	internal const float CellGap = 12f;

	internal const string RowName = "ForgeUI.ScreenRow";

	private readonly UITexts _texts;

	private readonly List<MenuScreenWindow> _windows = new List<MenuScreenWindow>();

	private int _sections;

	private float _nextX = -830f;

	private float _gap = 60f;

	private bool _fill;

	private float _fillRoom;

	internal readonly List<GameObject> Created = new List<GameObject>();

	internal readonly HashSet<IntPtr> Mine = new HashSet<IntPtr>();

	internal readonly List<RouteKey> Routes = new List<RouteKey>();

	private readonly List<Tip> _tips = new List<Tip>();

	internal const float TabGap = 16f;

	internal const float TabRowStep = 66f;

	internal const float HeaderTab = 40f;

	private int _tabRows;

	private float _tabX;

	private float _tabRight;

	internal const float ToastHeight = 95f;

	private readonly List<RouteKey> _toastRoutes = new List<RouteKey>();

	private readonly List<(Transform Piece, Vector3 Position, Vector3 Scale)> _rest = new List<(Transform, Vector3, Vector3)>();

	private Vector2 _fitFor;

	private float _scale = 1f;

	private Vector2 _shift;

	internal const float EdgeGap = 30f;

	internal CM_PageSettings Page { get; }

	internal Transform Holder { get; }

	internal GameObject SectionTemplate { get; }

	internal GameObject? RedTemplate { get; }

	internal CM_ScrollWindow WindowTemplate { get; }

	internal CM_SettingsItem RowTemplate { get; }

	private float TabsHeight => (float)_tabRows * 66f;

	public float ToastRoom => 0f;

	private MenuScreenWindow? ToastHost
	{
		get
		{
			MenuScreenWindow menuScreenWindow = null;
			foreach (MenuScreenWindow window in _windows)
			{
				if (menuScreenWindow == null || window.Width > menuScreenWindow.Width)
				{
					menuScreenWindow = window;
				}
			}
			return menuScreenWindow;
		}
	}

	internal GameObject? ToastPiece { get; private set; }

	internal IReadOnlyList<MenuScreenWindow> Windows => _windows;

	internal MenuScreen(CM_PageSettings page, Transform holder, UITexts texts, GameObject section, GameObject? redButton, CM_ScrollWindow window, CM_SettingsItem row)
	{
		Page = page;
		Holder = holder;
		_texts = texts;
		SectionTemplate = section;
		RedTemplate = redButton;
		WindowTemplate = window;
		RowTemplate = row;
	}

	internal string Text(UIText text)
	{
		return (text ?? UIText.Empty).In(_texts);
	}

	internal void AddTip(CM_Item item, string text)
	{
		_tips.Add(new Tip
		{
			Item = item,
			Text = text
		});
	}

	internal void ShowTips()
	{
		foreach (Tip tip in _tips)
		{
			CM_Item item = tip.Item;
			if (item == null || item.WasCollected)
			{
				continue;
			}
			bool isHovering = item.m_isHovering;
			if (tip.Shown == null)
			{
				if (!isHovering || tip.Tried)
				{
					continue;
				}
				tip.Tried = true;
				tip.Shown = MenuItemTooltip.On(item, (Rect box) => new Rect(box.XMin() - box.Width() * 2f, box.YMin() - box.Height() * 4f, box.Width() * 5f, box.Height() * 9f));
				if (tip.Shown == null)
				{
					continue;
				}
			}
			tip.Shown.Show(tip.Text, isHovering);
		}
	}

	public void AddSection(UIText text, bool selected, Action onClick)
	{
		CM_Item cM_Item = Button(SectionTemplate, Text(text), onClick);
		cM_Item.transform.localPosition = new Vector3(-1180f, 550f - 80f * (float)_sections++, 0f);
		Bright(cM_Item, selected);
	}

	public MenuScreenWindow AddWindow(UIText header, float width, float below = 0f, bool fit = false)
	{
		float num = (_fill ? 530f : 550f) - TabsHeight;
		float num2 = (_fill ? _fillRoom : 880f) - below - TabsHeight;
		GameObject gameObject = Copy(WindowTemplate.gameObject, "ForgeUI.ScreenWindow");
		CM_ScrollWindow cM_ScrollWindow = gameObject.GetComponent<CM_ScrollWindow>() ?? throw new InvalidOperationException("the settings window copy has no CM_ScrollWindow");
		Transform transform = ((cM_ScrollWindow.m_contentContainer != null) ? cM_ScrollWindow.m_contentContainer.transform : null);
		if (transform != null)
		{
			for (int num3 = transform.childCount - 1; num3 >= 0; num3--)
			{
				Drop(transform.GetChild(num3).gameObject);
			}
		}
		foreach (CM_TimedButton componentsInChild in gameObject.GetComponentsInChildren<CM_TimedButton>(includeInactive: true))
		{
			Drop(componentsInChild.gameObject);
		}
		cM_ScrollWindow.Setup();
		cM_ScrollWindow.m_posStart = WindowTemplate.m_posStart;
		cM_ScrollWindow.SetSize(new Vector2(width, num2));
		string header2 = Text(header);
		cM_ScrollWindow.SetHeader(header2);
		gameObject.transform.localPosition = new Vector3(_nextX, num, 0f);
		MenuScreenWindow menuScreenWindow = new MenuScreenWindow(this, cM_ScrollWindow, header2, width, num2, fit, _nextX, num - num2 - 45f);
		_nextX += width + _gap;
		_windows.Add(menuScreenWindow);
		return menuScreenWindow;
	}

	public void AddTab(UIText text, bool selected, Action? onClick, bool right = false)
	{
		if (_tabRows == 0)
		{
			_tabRows = 1;
			_tabX = _nextX;
		}
		CM_Item cM_Item = Button(SectionTemplate, (onClick == null) ? MenuText.Tint(Text(text), MenuTone.Dim) : Text(text), onClick ?? ((Action)delegate
		{
		}));
		TextMeshPro componentInChildren = cM_Item.GetComponentInChildren<TextMeshPro>(includeInactive: true);
		if ((object)componentInChildren != null)
		{
			componentInChildren.enableWordWrapping = false;
			componentInChildren.overflowMode = TextOverflowModes.Ellipsis;
		}
		cM_Item.transform.localPosition = Vector3.zero;
		Rect rect = MenuCanvas.BoxIn(Holder, cM_Item.GetComponentInChildren<BoxCollider2D>(), new Rect(0f, -25f, 300f, 50f));
		float num;
		if (right)
		{
			num = _tabRight - rect.width;
			_tabRight = num - 16f;
		}
		else
		{
			if (_tabX > _nextX && _tabX + rect.width > _tabRight)
			{
				NextTabRow();
			}
			num = _tabX;
			_tabX += rect.width + 16f;
		}
		float num2 = 570f - (right ? 0f : ((float)(_tabRows - 1))) * 66f;
		cM_Item.transform.localPosition = new Vector3(num - rect.xMin, num2 - rect.yMax, 0f);
		if (onClick == null && cM_Item.m_collider != null)
		{
			cM_Item.m_collider.enabled = false;
		}
		Bright(cM_Item, selected);
	}

	public void NextTabRow()
	{
		if (_tabRows == 0)
		{
			_tabRows = 1;
			_tabX = _nextX;
		}
		_tabRows++;
		_tabX = _nextX;
	}

	public float RoomAcross(float nextWidth, float minimum)
	{
		Vector2 screenResVec = Page.m_screenResVec2;
		float num = ((Holder.localScale.x != 0f) ? Holder.localScale.x : 1f);
		float num2 = ((nextWidth > 0f) ? (nextWidth + _gap) : 0f);
		if (!(screenResVec.x <= 0f))
		{
			return Math.Max(minimum, screenResVec.x / 2f / num - 30f - _nextX - num2);
		}
		return minimum;
	}

	public void Rebuild()
	{
		MenuScreens.Rebuild();
	}

	public void FillScreen(float minimumWidth)
	{
		Vector2 screenResVec = Page.m_screenResVec2;
		if (!(screenResVec.x <= 0f) && !(screenResVec.y <= 0f))
		{
			float num = ((Holder.localScale.x != 0f) ? Holder.localScale.x : 1f);
			float num2 = screenResVec.x / num - 60f;
			_fill = true;
			_gap = 24f;
			_nextX = (0f - screenResVec.x) / 2f / num + 30f;
			_tabRight = screenResVec.x / 2f / num - 30f;
			_fillRoom = (530f + screenResVec.y / 2f / num - 30f) / Math.Min(1f, num2 / minimumWidth);
		}
	}

	public void Toast(UIText text, NoticeTone tone = NoticeTone.Alert, float seconds = 4f, UIText? action = null, Action? onAction = null)
	{
		MenuScreens.Toast(Text(text), tone, seconds, (action == null) ? null : Text(action), onAction);
	}

	internal void ShowToast(string text, NoticeTone tone, string? action, Action? onAction)
	{
		MenuScreenWindow toastHost = ToastHost;
		GameObject toastPiece;
		if (toastHost != null)
		{
			toastPiece = toastHost.Strip(MenuText.Tint(text, tone switch
			{
				NoticeTone.Alert => MenuTone.Alert,
				NoticeTone.Warn => MenuTone.Warn,
				_ => MenuTone.Bright,
			}), action, onAction, _toastRoutes);
		}
		else
		{
			toastPiece = null;
		}
		ToastPiece = toastPiece;
	}

	internal void Retoast()
	{
		GameObject toastPiece = ToastPiece;
		if ((object)toastPiece != null)
		{
			Release(_toastRoutes, new List<GameObject> { toastPiece });
		}
		ToastPiece = null;
		ToastHost?.Relayout(MenuScreens.ToastShowing ? 95f : 0f);
		MenuScreens.ShowToast(this);
		if (ToastPiece != null)
		{
			Adopt(ToastPiece);
		}
		Refit();
	}

	internal void ToastFollows(MenuScreenWindow window)
	{
		GameObject toastPiece = ToastPiece;
		if ((object)toastPiece != null && !toastPiece.WasCollected && ToastHost == window)
		{
			Put(toastPiece.transform, new Vector3(window.Left, window.Under, 0f));
		}
	}

	internal void Finish()
	{
		ToastHost?.KeepToastRoom(MenuScreens.ToastShowing ? 95f : 0f);
		foreach (MenuScreenWindow window in _windows)
		{
			window.Finish();
		}
		MenuScreens.ShowToast(this);
		_rest.Clear();
		foreach (GameObject item in Created)
		{
			_rest.Add((item.transform, item.transform.localPosition, item.transform.localScale));
		}
		Refit();
	}

	internal void Adopt(GameObject go)
	{
		Transform transform = go.transform;
		_rest.Add((transform, transform.localPosition, transform.localScale));
		MenuScreens.Adopted(go);
	}

	internal void Release(List<RouteKey> routes, List<GameObject> pieces)
	{
		if (routes.Count > 0)
		{
			HashSet<RouteKey> hashSet = new HashSet<RouteKey>(routes);
			foreach (RouteKey route in routes)
			{
				Input.Unroute(route);
			}
			Routes.RemoveAll(hashSet.Contains);
			routes.Clear();
		}
		foreach (GameObject piece in pieces)
		{
			if (piece == null || piece.WasCollected)
			{
				continue;
			}
			IntPtr pointer = piece.Pointer;
			if (Mine.Remove(pointer))
			{
				Created.Remove(piece);
				IntPtr t = piece.transform.Pointer;
				_rest.RemoveAll(((Transform Piece, Vector3 Position, Vector3 Scale) r) => r.Piece != null && !r.Piece.WasCollected && r.Piece.Pointer == t);
			}
			_tips.RemoveAll((Tip tip) => tip.Item == null || tip.Item.WasCollected || tip.Item.gameObject.Pointer == pointer);
			MenuScreens.Forget(piece);
			Drop(piece);
		}
		pieces.Clear();
	}

	internal void Shift(Transform piece, float up)
	{
		int num = RestIndex(piece);
		if (num < 0)
		{
			piece.localPosition += new Vector3(0f, up, 0f);
			return;
		}
		var (item, vector, item2) = _rest[num];
		_rest[num] = (item, vector + new Vector3(0f, up, 0f), item2);
	}

	private void Put(Transform piece, Vector3 position)
	{
		int num = RestIndex(piece);
		if (num < 0)
		{
			piece.localPosition = position;
		}
		else
		{
			_rest[num] = (_rest[num].Piece, position, _rest[num].Scale);
		}
	}

	private int RestIndex(Transform piece)
	{
		IntPtr pointer = piece.Pointer;
		for (int i = 0; i < _rest.Count; i++)
		{
			if (_rest[i].Piece != null && !_rest[i].Piece.WasCollected && _rest[i].Piece.Pointer == pointer)
			{
				return i;
			}
		}
		return -1;
	}

	internal void Refit()
	{
		_fitFor = Vector2.zero;
		Hold();
	}

	internal void Hold()
	{
		if (_rest.Count == 0)
		{
			return;
		}
		Vector2 screenResVec = Page.m_screenResVec2;
		if (screenResVec != _fitFor && screenResVec.x > 0f && screenResVec.y > 0f)
		{
			_fitFor = screenResVec;
			Fit(screenResVec);
		}
		Vector3 vector = PagePan.Offset(Page, _rest[0].Piece);
		foreach (var (transform, vector2, _) in _rest)
		{
			if (!(transform == null) && !transform.WasCollected)
			{
				Vector3 vector3 = new Vector3(vector2.x * _scale + _shift.x - vector.x, vector2.y * _scale + _shift.y - vector.y, vector2.z);
				if (transform.localPosition != vector3)
				{
					transform.localPosition = vector3;
				}
			}
		}
	}

	private void Fit(Vector2 size)
	{
		foreach (var item9 in _rest)
		{
			Transform item = item9.Piece;
			Vector3 item2 = item9.Position;
			Vector3 item3 = item9.Scale;
			item.localPosition = item2;
			item.localScale = item3;
		}
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MinValue;
		foreach (var item10 in _rest)
		{
			foreach (Renderer componentsInChild in item10.Piece.GetComponentsInChildren<Renderer>(includeInactive: false))
			{
				if (!(componentsInChild.GetComponentInParent<CM_SettingsItem>() != null))
				{
					Vector3 vector = Holder.InverseTransformPoint(componentsInChild.bounds.min);
					Vector3 vector2 = Holder.InverseTransformPoint(componentsInChild.bounds.max);
					num = Math.Min(num, Math.Min(vector.x, vector2.x));
					num3 = Math.Max(num3, Math.Max(vector.x, vector2.x));
					num2 = Math.Min(num2, Math.Min(vector.y, vector2.y));
					num4 = Math.Max(num4, Math.Max(vector.y, vector2.y));
				}
			}
		}
		_scale = 1f;
		_shift = Vector2.zero;
		if (num3 <= num || num4 <= num2)
		{
			return;
		}
		float num5 = ((Holder.localScale.x != 0f) ? Holder.localScale.x : 1f);
		float num6 = size.x / 2f / num5;
		float num7 = size.y / 2f / num5;
		float num8 = num7 - 30f;
		CM_MenuBar componentInChildren = Page.GetComponentInChildren<CM_MenuBar>();
		if ((object)componentInChildren != null)
		{
			Vector3 vector3 = PagePan.Offset(Page, _rest[0].Piece);
			foreach (Renderer componentsInChild2 in componentInChildren.GetComponentsInChildren<Renderer>(includeInactive: false))
			{
				if (!(componentsInChild2.GetComponentInParent<CM_ScrollWindow>() != null))
				{
					num8 = Math.Min(num8, Holder.InverseTransformPoint(componentsInChild2.bounds.min).y + vector3.y - 30f);
				}
			}
		}
		(float Scale, float X, float Y) tuple = BoxFit.Fit(new HudBox(num, num2, num3, num4), new HudBox(0f - num6 + 30f, 0f - num7 + 30f, num6 - 30f, num8));
		float item4 = tuple.Scale;
		float item5 = tuple.X;
		float item6 = tuple.Y;
		_scale = item4;
		_shift = new Vector2(item5, item6);
		foreach (var item11 in _rest)
		{
			Transform item7 = item11.Piece;
			Vector3 item8 = item11.Scale;
			item7.localScale = item8 * item4;
		}
	}

	internal GameObject Copy(GameObject template, string name, Transform? parent = null)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template, parent ?? Holder);
		gameObject.name = name;
		NativeUi.StripLocalization(gameObject);
		gameObject.SetActive(value: true);
		if (parent == null)
		{
			Created.Add(gameObject);
			Mine.Add(gameObject.Pointer);
		}
		return gameObject;
	}

	internal CM_Item Button(GameObject template, string text, Action onClick, List<RouteKey>? owner = null)
	{
		CM_Item cM_Item = Copy(template, "ForgeUI.ScreenButton").GetComponent<CM_Item>() ?? throw new InvalidOperationException("the settings button copy has no CM_Item");
		NoTooltip(cM_Item);
		cM_Item.SetText(text);
		Route(cM_Item, onClick, owner);
		return cM_Item;
	}

	internal void Route(CM_Item item, Action onClick, List<RouteKey>? owner = null)
	{
		RouteKey item2 = Input.Route(item, Guard(onClick), null);
		Routes.Add(item2);
		owner?.Add(item2);
	}

	internal static void NoTooltip(CM_Item item)
	{
		TooltipInfo tooltipInfo = item.m_tooltipInfo;
		if (tooltipInfo != null)
		{
			tooltipInfo.UseTooptip = false;
			tooltipInfo.TooltipHeader = "";
			tooltipInfo.TooltipText = "";
			item.m_tooltipInfo = tooltipInfo;
		}
	}

	internal static void Bright(CM_Item item, bool on)
	{
		if (on)
		{
			item.m_textAlphaOut = 1f;
		}
		item.CheckAndSetTextAlpha();
	}

	internal static Action Guard(Action onClick)
	{
		Action onClick2 = onClick;
		return delegate
		{
			MenuScreenWindow window;
			bool flag = MenuScreens.StopAsking(out window);
			int num = window?.Refreshes ?? 0;
			try
			{
				onClick2();
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-menu-screen-click-failed", "Menu screen click failed: " + ex);
			}
			if (flag && (window == null || window.Refreshes == num))
			{
				MenuScreens.Redraw(window);
			}
		};
	}

	internal static void Drop(GameObject go)
	{
		go.SetActive(value: false);
		UnityEngine.Object.Destroy(go);
	}
}
