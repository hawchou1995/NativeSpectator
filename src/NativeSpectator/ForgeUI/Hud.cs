using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppSystem.Collections.Generic;
using Player;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class Hud
{
	private sealed class Anchor
	{
		internal Renderer Renderer;

		internal Bounds Bounds;

		internal bool Visible;
	}

	internal const float Gap = 12f;

	private const float Rescan = 0.5f;

	private const float RendererRescan = 2f;

	private static readonly Registry<HudElement> Registered = new Registry<HudElement>();

	private static readonly HudLayout Layout = new HudLayout();

	private static PUI_Inventory? _list;

	private static TextMeshPro? _text;

	private static Material? _material;

	private static int _layer;

	private static int _sortingLayer;

	private static int _order;

	private static Vector3 _textScale;

	private static bool _healthDrawn;

	private static readonly System.Collections.Generic.List<Anchor> Anchors = new System.Collections.Generic.List<Anchor>();

	private static Matrix4x4 _matrix;

	private static float _nextScan;

	private static float _nextRendererScan;

	private static HudBox? _weaponList;

	private static HudBox? _vitals;

	private static float _barCentre;

	private static float _barWidth;

	private static float _lastTick;

	private static HudScene _scene;

	internal static int PiecesAdded;

	private static readonly UIKitFonts.Set?[] _faces = new UIKitFonts.Set[16];

	private static readonly bool[] _facesAsked = new bool[16];

	internal static string? AloneMod;

	private static readonly System.Collections.Generic.List<Renderer> VitalRenderers = new System.Collections.Generic.List<Renderer>();

	private static IntPtr _vitalsFor;

	private static float _nextVitalScan;

	internal static PUI_Inventory? List => _list;

	internal static float FontSize
	{
		get
		{
			if (!(_text != null))
			{
				return 0f;
			}
			return _text.fontSize;
		}
	}

	internal static TMP_FontAsset? GameFace { get; private set; }

	internal static Material? GameMaterial { get; private set; }

	internal static UIKitFonts.Set? KitFaces => Faces(UIKitFont.Tech);

	internal static int ScreenVersion => HudScreen.Version;

	internal static System.Collections.Generic.IReadOnlyList<HudElement> Elements => Registered.Ordered;

	internal static HudScene Scene => _scene;

	internal static Matrix4x4 ListSpace
	{
		get
		{
			if (!(_list != null))
			{
				return _matrix;
			}
			return _list.transform.worldToLocalMatrix;
		}
	}

	internal static UIKitFonts.Set? Faces(UIKitFont face, bool wide = false)
	{
		if ((int)face <= 0 || (int)face >= 8)
		{
			return null;
		}
		int num = (int)face + (wide ? 8 : 0);
		if (_facesAsked[num])
		{
			return _faces[num];
		}
		if (GameFace == null || GameMaterial == null)
		{
			return null;
		}
		_facesAsked[num] = true;
		return _faces[num] = UIKitFonts.For(GameFace, GameMaterial, wide ? 10 : 5, face);
	}

	internal static HudElement? Add(HudElement element)
	{
		string text = Registered.Add(element.Id, element);
		if (text == null)
		{
			element.IsRegistered = true;
			Layout.Add(element.Entry);
			return element;
		}
		Plugin.Error("ui-hud-element-not-added", "HUD element not added: " + text + ".");
		return null;
	}

	internal static T? Add<T>(string id, T widget, HudSlot slot) where T : HudWidget
	{
		HudElement hudElement = Add(new HudElement(id, widget, slot));
		if (hudElement == null)
		{
			return null;
		}
		widget.Element = hudElement;
		hudElement.Font = widget.DefaultFont;
		return widget;
	}

	internal static void Remove(HudElement element)
	{
		if (Registered.Remove(element.Id, element))
		{
			element.IsRegistered = false;
			Layout.Remove(element.Entry);
			element.Discard();
			HudDraw.Forget();
		}
	}

	internal static void SetSlot(HudElement element, HudSlot slot)
	{
		int priority = element.Entry.Slot.Priority;
		element.Entry.Slot = slot;
		if (slot.Priority != priority)
		{
			Layout.Reorder();
		}
	}

	internal static void Update()
	{
		System.Collections.Generic.IReadOnlyList<HudElement> ordered = Registered.Ordered;
		if (ordered.Count == 0)
		{
			return;
		}
		float gameTime = Frame.GameTime;
		try
		{
			if (HudFocus.Away)
			{
				HideAll(ordered);
				return;
			}
			PlayerGuiLayer playerLayer = GuiManager.PlayerLayer;
			PUI_Inventory pUI_Inventory = playerLayer?.Inventory;
			if (NativeObjects.Gone(pUI_Inventory))
			{
				HideAll(ordered);
				return;
			}
			if ((_list == null || _list.WasCollected || _list.Pointer != pUI_Inventory.Pointer) && !Capture(pUI_Inventory, gameTime))
			{
				HideAll(ordered);
				return;
			}
			PUI_LocalPlayerStatus pUI_LocalPlayerStatus = playerLayer.m_playerStatus;
			if (NativeObjects.Gone(pUI_LocalPlayerStatus))
			{
				pUI_LocalPlayerStatus = null;
			}
			bool flag = false;
			for (int i = 0; i < ordered.Count; i++)
			{
				HudElement hudElement = ordered[i];
				if (hudElement.IsRegistered)
				{
					if (!hudElement.BuiltFor(pUI_Inventory))
					{
						Build(hudElement, pUI_Inventory);
					}
					if (hudElement.IsRegistered)
					{
						hudElement.Prepare(gameTime);
						flag |= hudElement.Visible && !hudElement.Faulted && (object)hudElement.RootObject != null;
					}
				}
			}
			if (!flag)
			{
				HideAll(ordered);
				return;
			}
			float dt = Math.Clamp(gameTime - _lastTick, 0f, 0.1f);
			_lastTick = gameTime;
			if (!HudScreen.Measure(pUI_Inventory))
			{
				HideAll(ordered);
				return;
			}
			bool flag2 = pUI_LocalPlayerStatus != null && HealthDrawn(pUI_LocalPlayerStatus);
			if (flag2 != _healthDrawn)
			{
				_healthDrawn = flag2;
				_nextScan = 0f;
			}
			if (gameTime >= _nextScan)
			{
				_nextScan = gameTime + 0.5f;
				GameHudPart hidden = GameHud.Hidden;
				if ((hidden & GameHudPart.WeaponList) == 0)
				{
					_weaponList = HudBoxes.Settle(_weaponList, Locate(pUI_Inventory, gameTime));
				}
				if ((hidden & GameHudPart.Vitals) == 0)
				{
					_vitals = HudBoxes.Settle(_vitals, (pUI_LocalPlayerStatus != null) ? MeasureVitals(pUI_LocalPlayerStatus, gameTime) : null);
				}
			}
			HudScene scene = default(HudScene);
			scene.Screen = new HudBox(HudScreen.CentreX - HudScreen.HalfWidth, HudScreen.CentreY - HudScreen.HalfHeight, HudScreen.CentreX + HudScreen.HalfWidth, HudScreen.CentreY + HudScreen.HalfHeight);
			scene.Margin = Plugin.HudSafeMargin;
			scene.OffsetX = Plugin.HudOffsetX;
			scene.OffsetY = Plugin.HudOffsetY;
			scene.WeaponList = _weaponList;
			scene.Vitals = _vitals;
			scene.BarCentre = _barCentre;
			scene.WeaponListFree = (GameHud.Hidden & GameHudPart.WeaponList) != 0;
			scene.VitalsFree = (GameHud.Hidden & GameHudPart.Vitals) != 0;
			_scene = scene;
			for (int j = 0; j < ordered.Count; j++)
			{
				HudElement hudElement2 = ordered[j];
				bool flag3 = hudElement2.IsRegistered && hudElement2.Visible && !hudElement2.Faulted && (object)hudElement2.RootObject != null && (AloneMod == null || hudElement2.Mod == AloneMod || HudPointer.Draws(hudElement2));
				hudElement2.Entry.Visible = flag3;
				if (flag3)
				{
					hudElement2.MeasureDrawn(gameTime);
				}
			}
			Layout.Run(in _scene);
			for (int k = 0; k < ordered.Count; k++)
			{
				HudElement hudElement3 = ordered[k];
				if (!hudElement3.IsRegistered)
				{
					continue;
				}
				LayoutEntry entry = hudElement3.Entry;
				GameObject rootObject = hudElement3.RootObject;
				bool flag4 = (object)rootObject != null;
				if (flag4)
				{
					LayoutState state = entry.State;
					bool flag5 = ((state == LayoutState.Placed || state == LayoutState.Free) ? true : false);
					flag4 = flag5;
				}
				bool flag6 = flag4;
				if ((object)rootObject != null && hudElement3.WrittenActive != flag6)
				{
					if (rootObject.activeSelf != flag6)
					{
						rootObject.SetActive(flag6);
					}
					hudElement3.WrittenActive = flag6;
				}
				if (!flag6)
				{
					continue;
				}
				hudElement3.HalfWidth = HudScreen.HalfWidth;
				hudElement3.HalfHeight = HudScreen.HalfHeight;
				hudElement3.BarWidth = _barWidth;
				Vector3 vector = new Vector3(entry.RootX, entry.RootY, 0f);
				if (hudElement3.WrittenPosition != vector)
				{
					if (rootObject.transform.localPosition != vector)
					{
						rootObject.transform.localPosition = vector;
					}
					hudElement3.WrittenPosition = vector;
				}
				hudElement3.Tick(gameTime, dt);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-hud-elements-failed-update", "HUD elements failed to update: " + ex);
		}
	}

	internal static string N(float n)
	{
		return HudBox.N(n);
	}

	private static bool HealthDrawn(PUI_LocalPlayerStatus status)
	{
		if (!Drawn(status.m_health1))
		{
			return Drawn(status.m_health2);
		}
		return true;
	}

	private static bool Drawn(SpriteRenderer? sprite)
	{
		if (!NativeObjects.Gone(sprite) && sprite.enabled)
		{
			return sprite.gameObject.activeInHierarchy;
		}
		return false;
	}

	private static HudBox? MeasureVitals(PUI_LocalPlayerStatus status, float now)
	{
		float left = float.MaxValue;
		float bottom = float.MaxValue;
		float right = float.MinValue;
		float top = float.MinValue;
		bool flag = false;
		for (int i = 0; i < 2; i++)
		{
			SpriteRenderer spriteRenderer = ((i == 0) ? status.m_health1 : status.m_health2);
			if (Drawn(spriteRenderer))
			{
				flag |= HudScreen.Project(spriteRenderer.bounds, ref left, ref bottom, ref right, ref top);
			}
		}
		if (!flag || right <= left)
		{
			return null;
		}
		_barCentre = (left + right) / 2f;
		_barWidth = right - left;
		if (_vitalsFor != status.Pointer || now >= _nextVitalScan)
		{
			_vitalsFor = status.Pointer;
			_nextVitalScan = now + 2f;
			VitalRenderers.Clear();
			foreach (Renderer componentsInChild in status.GetComponentsInChildren<Renderer>(includeInactive: false))
			{
				VitalRenderers.Add(componentsInChild);
			}
		}
		foreach (Renderer vitalRenderer in VitalRenderers)
		{
			if (!NativeObjects.Gone(vitalRenderer) && vitalRenderer.enabled && vitalRenderer.gameObject.activeInHierarchy)
			{
				float left2 = float.MaxValue;
				float bottom2 = float.MaxValue;
				float right2 = float.MinValue;
				float top2 = float.MinValue;
				if (HudScreen.Project(vitalRenderer.bounds, ref left2, ref bottom2, ref right2, ref top2))
				{
					left = Math.Min(left, left2);
					right = Math.Max(right, right2);
					bottom = Math.Min(bottom, bottom2);
					top = Math.Max(top, top2);
				}
			}
		}
		return new HudBox(left, bottom, right, top);
	}

	internal static void Extend(Bounds bounds, Matrix4x4 m, ref float left, ref float bottom, ref float right, ref float top)
	{
		Vector3 min = bounds.min;
		Vector3 max = bounds.max;
		if (!(max.x - min.x <= 1E-06f) || !(max.y - min.y <= 1E-06f))
		{
			for (int i = 0; i < 8; i++)
			{
				float num = (((i & 1) == 0) ? min.x : max.x);
				float num2 = (((i & 2) == 0) ? min.y : max.y);
				float num3 = (((i & 4) == 0) ? min.z : max.z);
				float val = m.m00 * num + m.m01 * num2 + m.m02 * num3 + m.m03;
				float val2 = m.m10 * num + m.m11 * num2 + m.m12 * num3 + m.m13;
				left = Math.Min(left, val);
				right = Math.Max(right, val);
				bottom = Math.Min(bottom, val2);
				top = Math.Max(top, val2);
			}
		}
	}

	private static void HideAll(System.Collections.Generic.IReadOnlyList<HudElement> elements)
	{
		for (int i = 0; i < elements.Count; i++)
		{
			GameObject rootObject = elements[i].RootObject;
			if ((object)rootObject != null && rootObject.activeSelf)
			{
				rootObject.SetActive(value: false);
			}
			elements[i].WrittenActive = false;
		}
	}

	private static bool Capture(PUI_Inventory list, float now)
	{
		TextMeshPro textMeshPro = null;
		SpriteRenderer spriteRenderer = null;
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem>.Enumerator enumerator = list.m_inventorySlots.GetEnumerator();
		while (enumerator.MoveNext())
		{
			PUI_InventoryItem value = enumerator.Current.Value;
			if (!(value == null))
			{
				if (textMeshPro == null && value.m_slim_archetypeName != null)
				{
					textMeshPro = value.m_slim_archetypeName;
				}
				if ((object)spriteRenderer == null)
				{
					spriteRenderer = value.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
				}
			}
		}
		if (textMeshPro == null || spriteRenderer == null)
		{
			return false;
		}
		foreach (HudElement item in Registered.Ordered)
		{
			item.Discard();
		}
		HudDraw.Forget();
		HudScreen.Reset();
		_list = list;
		_text = textMeshPro;
		GameFace = textMeshPro.font;
		GameMaterial = textMeshPro.fontSharedMaterial;
		Array.Clear(_faces, 0, _faces.Length);
		Array.Clear(_facesAsked, 0, _facesAsked.Length);
		_layer = textMeshPro.gameObject.layer;
		MeshRenderer component = textMeshPro.GetComponent<MeshRenderer>();
		_sortingLayer = ((component != null) ? component.sortingLayerID : spriteRenderer.sortingLayerID);
		_order = ((component != null) ? component.sortingOrder : spriteRenderer.sortingOrder);
		_material = spriteRenderer.sharedMaterial;
		IntPtr pointer = list.transform.Pointer;
		Vector3 vector = new Vector3(1f, 1f, 1f);
		Transform transform = textMeshPro.transform;
		while (transform != null && transform.Pointer != pointer)
		{
			vector = Vector3.Scale(vector, GameHud.HomeScale(transform));
			transform = transform.parent;
		}
		_textScale = vector;
		Anchors.Clear();
		_nextScan = (_nextRendererScan = 0f);
		_weaponList = (_vitals = null);
		_vitalsFor = IntPtr.Zero;
		_healthDrawn = false;
		return true;
	}

	private static void Build(HudElement element, PUI_Inventory list)
	{
		element.Discard();
		HudDraw.Forget();
		GameObject gameObject = new GameObject("ForgeUI.Hud." + element.Id)
		{
			layer = _layer
		};
		gameObject.transform.SetParent(list.transform, worldPositionStays: false);
		GameHud.Own(gameObject);
		gameObject.SetActive(value: false);
		element.Attach(gameObject, list);
		try
		{
			element.BuildCallback(element);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-hud-element-failed-build-stays-off", "HUD element '" + element.Id + "' failed to build and stays off on this HUD: " + ex);
			element.Fail(list);
		}
	}

	internal static TextMeshPro Text(Transform parent)
	{
		TextMeshPro? obj = _text ?? throw new InvalidOperationException("the HUD has no text to copy");
		PiecesAdded++;
		GameObject gameObject = UnityEngine.Object.Instantiate(obj.gameObject, parent);
		gameObject.name = "Text";
		NativeUi.StripLocalization(gameObject);
		TextMeshPro textMeshPro = gameObject.GetComponent<TextMeshPro>() ?? throw new InvalidOperationException("the HUD text copy has no TextMeshPro");
		StripExtraLayers(gameObject, textMeshPro);
		textMeshPro.richText = true;
		textMeshPro.enableAutoSizing = false;
		textMeshPro.enableWordWrapping = false;
		textMeshPro.overflowMode = TextOverflowModes.Overflow;
		textMeshPro.SetText("");
		textMeshPro.enabled = true;
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		if (component != null)
		{
			component.enabled = true;
		}
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(value: true);
		}
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localScale = _textScale;
		textMeshPro.rectTransform.pivot = new Vector2(0f, 0.5f);
		textMeshPro.rectTransform.sizeDelta = new Vector2(600f / _textScale.x, 40f / _textScale.y);
		textMeshPro.alignment = TextAlignmentOptions.MidlineLeft;
		return textMeshPro;
	}

	internal static void StripExtraLayers(GameObject copy, TextMeshPro keep)
	{
		for (int num = copy.transform.childCount - 1; num >= 0; num--)
		{
			GameObject gameObject = copy.transform.GetChild(num).gameObject;
			gameObject.SetActive(value: false);
			UnityEngine.Object.DestroyImmediate(gameObject);
		}
		foreach (Behaviour component in copy.GetComponents<Behaviour>())
		{
			if (!(component == null) && !(component.Pointer == keep.Pointer))
			{
				component.enabled = false;
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
	}

	internal static SpriteRenderer Sprite(Transform parent, Sprite sprite, int order)
	{
		PiecesAdded++;
		GameObject gameObject = new GameObject("Sprite");
		gameObject.layer = _layer;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
		spriteRenderer.sprite = sprite;
		if (_material != null)
		{
			spriteRenderer.sharedMaterial = _material;
		}
		spriteRenderer.sortingLayerID = _sortingLayer;
		spriteRenderer.sortingOrder = _order + order;
		return spriteRenderer;
	}

	internal static bool HasGlyph(char c)
	{
		TMP_FontAsset tMP_FontAsset = ((_text != null) ? _text.font : null);
		if (tMP_FontAsset != null)
		{
			return tMP_FontAsset.HasCharacter(c, searchFallbacks: true);
		}
		return false;
	}

	private static HudBox? Locate(PUI_Inventory list, float now)
	{
		if (now >= _nextRendererScan)
		{
			_nextRendererScan = now + 2f;
			int num = 0;
			Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem>.Enumerator enumerator = list.m_inventorySlots.GetEnumerator();
			while (enumerator.MoveNext())
			{
				Il2CppSystem.Collections.Generic.KeyValuePair<InventorySlot, PUI_InventoryItem> current = enumerator.Current;
				if (NativeObjects.Gone(current.Value))
				{
					continue;
				}
				foreach (Renderer componentsInChild in current.Value.GetComponentsInChildren<Renderer>(includeInactive: true))
				{
					if (num == Anchors.Count)
					{
						Anchors.Add(new Anchor
						{
							Renderer = componentsInChild
						});
					}
					else if (Anchors[num].Renderer.Pointer != componentsInChild.Pointer)
					{
						Anchors[num] = new Anchor
						{
							Renderer = componentsInChild
						};
					}
					num++;
				}
			}
			if (num != Anchors.Count)
			{
				Anchors.RemoveRange(num, Anchors.Count - num);
			}
		}
		_matrix = list.transform.worldToLocalMatrix;
		float left = float.MaxValue;
		float bottom = float.MaxValue;
		float right = float.MinValue;
		float top = float.MinValue;
		foreach (Anchor anchor in Anchors)
		{
			Renderer renderer = anchor.Renderer;
			anchor.Visible = !NativeObjects.Gone(renderer) && renderer.enabled && renderer.gameObject.activeInHierarchy;
			if (anchor.Visible)
			{
				anchor.Bounds = renderer.bounds;
				Extend(anchor.Bounds, _matrix, ref left, ref bottom, ref right, ref top);
			}
		}
		if (!(right > left))
		{
			return null;
		}
		return new HudBox(left, bottom, right, top);
	}
}
