using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;
using UnityEngine.UI;

namespace ForgeUI;

internal static class CrosshairAttachments
{
	private sealed class Pieces
	{
		internal GameObject Root;

		internal Image Ring;

		internal Image Dot;

		internal Image Mark;

		internal readonly Image[] Ticks = new Image[16];

		internal Color Colour = new Color(0f, 0f, 0f, -1f);

		internal bool? RootOn;

		internal Vector3? RootAt;

		internal bool RingOn;

		internal bool DotOn;

		internal bool MarkOn;

		internal int TickMask;
	}

	private const int MaxTicks = 16;

	private static readonly Registry<CrosshairAttachment> Registered = new Registry<CrosshairAttachment>();

	private static readonly Dictionary<CrosshairAttachment, Pieces> Built = new Dictionary<CrosshairAttachment, Pieces>();

	private static IntPtr _builtFor;

	private static Sprite? _ring;

	private static Sprite? _dot;

	private static Sprite? _markRing;

	internal static bool Add(CrosshairAttachment attachment)
	{
		string text = Registered.Add(attachment.Id, attachment);
		if (text == null)
		{
			return true;
		}
		Plugin.Error("ui-crosshair-attachment-not-added", "Crosshair attachment not added: " + text + ".");
		return false;
	}

	internal static void Remove(CrosshairAttachment attachment)
	{
		if (Registered.Remove(attachment.Id, attachment) && Built.Remove(attachment, out Pieces value) && value.Root != null && !value.Root.WasCollected)
		{
			UnityEngine.Object.Destroy(value.Root);
		}
	}

	internal static void LateUpdate()
	{
		IReadOnlyList<CrosshairAttachment> ordered = Registered.Ordered;
		if (ordered.Count == 0)
		{
			return;
		}
		try
		{
			CircleCrosshair circleCrosshair = GuiManager.CrosshairLayer?.m_circleCrosshair;
			if (circleCrosshair == null || circleCrosshair.WasCollected || circleCrosshair.m_crosshairImage == null)
			{
				return;
			}
			Transform parent = circleCrosshair.transform.parent;
			if (parent == null)
			{
				return;
			}
			if (_builtFor != parent.Pointer)
			{
				foreach (Pieces value2 in Built.Values)
				{
					if (value2.Root != null && !value2.Root.WasCollected)
					{
						UnityEngine.Object.Destroy(value2.Root);
					}
				}
				Built.Clear();
				_builtFor = parent.Pointer;
			}
			RectTransform rectTransform = parent.TryCast<RectTransform>();
			Vector2 size = ((rectTransform != null) ? rectTransform.rect.size : new Vector2(1920f, 1080f));
			float unit = ((size.y > 1f) ? (size.y / 1080f) : 1f);
			float unscaledDeltaTime = Frame.UnscaledDeltaTime;
			for (int i = 0; i < ordered.Count; i++)
			{
				CrosshairAttachment crosshairAttachment = ordered[i];
				if (!Built.TryGetValue(crosshairAttachment, out Pieces value) || value.Root == null || value.Root.WasCollected)
				{
					value = (Built[crosshairAttachment] = Build(crosshairAttachment, circleCrosshair.m_crosshairImage, parent));
				}
				Place(crosshairAttachment, value, circleCrosshair.transform.localPosition, size, unit, unscaledDeltaTime);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-crosshair-attachments-failed-update", "Crosshair attachments failed to update: " + ex);
		}
	}

	private static Pieces Build(CrosshairAttachment a, Image template, Transform parent)
	{
		if ((object)_ring == null)
		{
			_ring = NativeUi.Build("ForgeUI.CrosshairRing", 128, 128, 100f, (int x, int y) => RingAlpha(x, y, 128, 0.94f, 0.03f));
		}
		if ((object)_dot == null)
		{
			_dot = NativeUi.Build("ForgeUI.CrosshairDot", 16, 16, 100f, (int x, int y) => RingAlpha(x, y, 16, 0.5f, 1f));
		}
		if ((object)_markRing == null)
		{
			_markRing = NativeUi.Build("ForgeUI.CrosshairMark", 64, 64, 100f, (int x, int y) => MarkAlpha(x, y));
		}
		GameObject gameObject = new GameObject("ForgeUI.Crosshair." + a.Id)
		{
			layer = template.gameObject.layer
		};
		gameObject.AddComponent<RectTransform>();
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		GameHud.Own(gameObject);
		Pieces pieces = new Pieces
		{
			Root = gameObject
		};
		pieces.Ring = Copy(template, gameObject.transform, _ring, "Ring");
		pieces.Dot = Copy(template, gameObject.transform, _dot, "Dot");
		pieces.Mark = Copy(template, gameObject.transform, _markRing, "Mark");
		for (int i = 0; i < 16; i++)
		{
			pieces.Ticks[i] = Copy(template, gameObject.transform, UIKitSprites.Pixel, "Tick" + i);
		}
		return pieces;
	}

	private static Image Copy(Image template, Transform parent, Sprite sprite, string name)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template.gameObject, parent, worldPositionStays: false);
		gameObject.name = name;
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
		}
		foreach (MonoBehaviour component2 in gameObject.GetComponents<MonoBehaviour>())
		{
			if (component2.TryCast<Graphic>() == null)
			{
				UnityEngine.Object.DestroyImmediate(component2);
			}
		}
		Image component = gameObject.GetComponent<Image>();
		component.sprite = sprite;
		component.enabled = true;
		component.material = null;
		component.type = Image.Type.Simple;
		component.raycastTarget = false;
		component.rectTransform.anchoredPosition = Vector2.zero;
		component.rectTransform.localRotation = Quaternion.identity;
		component.rectTransform.localScale = Vector3.one;
		gameObject.SetActive(value: false);
		return component;
	}

	private static void Place(CrosshairAttachment a, Pieces p, Vector3 centre, Vector2 size, float unit, float dt)
	{
		bool flag = a.Visible && !HudFocus.Away;
		if (p.RootOn != flag)
		{
			if (p.Root.activeSelf != flag)
			{
				p.Root.SetActive(flag);
			}
			p.RootOn = flag;
		}
		if (!flag)
		{
			return;
		}
		if (p.RootAt != centre)
		{
			if (p.Root.transform.localPosition != centre)
			{
				p.Root.transform.localPosition = centre;
			}
			p.RootAt = centre;
		}
		a.Shown = Ease.Damp(a.Shown, Ease.Clamp01(a.Tighten), 6.6666665f, dt);
		float num = a.Radius * (1f - 0.5f * a.Shown) * unit;
		if (p.Colour != a.Colour)
		{
			p.Colour = a.Colour;
			Image ring = p.Ring;
			Color color = (p.Dot.color = a.Colour);
			ring.color = color;
			Image[] ticks = p.Ticks;
			for (int i = 0; i < ticks.Length; i++)
			{
				ticks[i].color = a.Colour;
			}
		}
		bool flag2 = CrosshairRules.Drawn(visible: true, a.HideWhileAiming, UIKit.Inventory.Aiming);
		Show(p.Ring, ref p.RingOn, flag2 && a.Ring);
		if (flag2 && a.Ring)
		{
			Size(p.Ring, Vector2.zero, num * 2f, num * 2f, 0f);
		}
		Show(p.Dot, ref p.DotOn, flag2 && a.Dot);
		if (flag2 && a.Dot)
		{
			Size(p.Dot, Vector2.zero, 4f * unit, 4f * unit, 0f);
		}
		int num2 = (flag2 ? Math.Clamp(a.Ticks, 0, 16) : 0);
		if (num2 != 0 || p.TickMask != 0)
		{
			for (int j = 0; j < 16; j++)
			{
				bool flag3 = j < num2;
				bool flag4 = ((p.TickMask >> j) & 1) != 0;
				if (flag3 != flag4)
				{
					p.Ticks[j].gameObject.SetActive(flag3);
					p.TickMask ^= 1 << j;
				}
				if (flag3)
				{
					float num3 = 90f - (float)j * 360f / (float)num2;
					float f = num3 * ((float)Math.PI / 180f);
					float num4 = num + a.TickLength * unit / 2f + 2f * unit;
					Size(p.Ticks[j], new Vector2(Mathf.Cos(f) * num4, Mathf.Sin(f) * num4), a.TickLength * unit, 2f * unit, num3);
				}
			}
		}
		Vector2 at = Vector2.zero;
		bool flag5 = CrosshairRules.Graphics(visible: true, a.HideWhileAiming, UIKit.Inventory.Aiming, ring: false, dot: false, 0, a.HasMark) > 0 && Project(a.MarkAt, size, out at);
		Show(p.Mark, ref p.MarkOn, flag5);
		if (flag5)
		{
			Color color2 = (a.MarkOk ? UIKitColors.Accent : UIKitColors.Dim);
			if (p.Mark.color != color2)
			{
				p.Mark.color = color2;
			}
			Size(p.Mark, at - new Vector2(centre.x, centre.y), 22f * unit, 22f * unit, 0f);
		}
	}

	private static bool Project(Vector3 world, Vector2 size, out Vector2 at)
	{
		at = default(Vector2);
		Camera camera = HudScreen.WorldCamera();
		if (camera == null)
		{
			return false;
		}
		Vector3 vector = camera.WorldToViewportPoint(world);
		if (vector.z <= 0f)
		{
			return false;
		}
		at = new Vector2((vector.x - 0.5f) * size.x, (vector.y - 0.5f) * size.y);
		return true;
	}

	private static void Show(Image image, ref bool shown, bool on)
	{
		if (shown != on)
		{
			image.gameObject.SetActive(on);
			shown = on;
		}
	}

	private static void Size(Image image, Vector2 at, float width, float height, float degrees)
	{
		RectTransform rectTransform = image.rectTransform;
		Vector2 vector = new Vector2(width, height);
		if (rectTransform.sizeDelta != vector)
		{
			rectTransform.sizeDelta = vector;
		}
		if (rectTransform.anchoredPosition != at)
		{
			rectTransform.anchoredPosition = at;
		}
		Quaternion quaternion = Quaternion.Euler(0f, 0f, degrees);
		if (rectTransform.localRotation != quaternion)
		{
			rectTransform.localRotation = quaternion;
		}
	}

	private static float RingAlpha(int x, int y, int n, float radius, float width)
	{
		float num = ((float)x + 0.5f) / (float)n * 2f - 1f;
		float num2 = ((float)y + 0.5f) / (float)n * 2f - 1f;
		float num3 = MathF.Sqrt(num * num + num2 * num2);
		float num4 = 2f / (float)n;
		return Ease.Clamp01((width / 2f - MathF.Abs(num3 - radius + width / 2f)) / num4 + 0.5f);
	}

	private static float MarkAlpha(int x, int y)
	{
		float num = MathF.Abs(((float)x + 0.5f) / 32f - 1f);
		float num2 = MathF.Abs(((float)y + 0.5f) / 32f - 1f);
		float num3 = num + num2;
		float result = Ease.Clamp01((0.06f - MathF.Abs(num3 - 0.85f)) / (1f / 32f) + 0.5f);
		if (!(MathF.Max(num, num2) > 0.72f))
		{
			return result;
		}
		return 0f;
	}
}
