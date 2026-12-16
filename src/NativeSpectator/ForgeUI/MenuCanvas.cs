using System;
using System.Collections.Generic;
using ForgeCore;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class MenuCanvas
{
	private struct SpriteLast
	{
		internal Sprite? Sprite;

		internal float X;

		internal float Y;

		internal float W;

		internal float H;

		internal float Cut;

		internal float Degrees;

		internal Color Colour;

		internal int Order;

		internal bool Sliced;
	}

	private struct TextLast
	{
		internal string? Text;

		internal float X;

		internal float Y;

		internal float Size;

		internal float Width;

		internal float Height;

		internal float Shown;

		internal float Fit;

		internal Color Colour;

		internal int Order;

		internal HudAlign Align;

		internal bool Wrap;

		internal bool Rich;

		internal bool Wide;
	}

	private readonly GameObject _root;

	private readonly Material? _material;

	private readonly int _layer;

	private readonly int _sortingLayer;

	private readonly int _order;

	private readonly TextMeshPro? _textSource;

	private readonly Vector3 _textScale;

	private readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();

	private readonly List<SpriteLast> _spriteLast = new List<SpriteLast>();

	private readonly List<TextMeshPro> _texts = new List<TextMeshPro>();

	private readonly List<int> _textMeshes = new List<int>();

	private readonly List<TextLast> _textLast = new List<TextLast>();

	private int _usedSprites;

	private int _usedTexts;

	private int _next;

	private readonly List<Renderer> _veiled = new List<Renderer>();

	private readonly List<TextMeshPro> _silenced = new List<TextMeshPro>();

	private bool _shown = true;

	private bool _grown;

	private const int WideScript = 86;

	private const int MaxWidths = 256;

	private readonly Dictionary<(string Text, float Size), float> _widths = new Dictionary<(string, float), float>();

	internal GameObject Root => _root;

	internal bool Alive
	{
		get
		{
			if (_root != null)
			{
				return !_root.WasCollected;
			}
			return false;
		}
	}

	internal MenuCanvas(Transform parent, string name, SpriteRenderer spriteLike, TextMeshPro? textLike, int order)
	{
		_layer = spriteLike.gameObject.layer;
		_material = spriteLike.sharedMaterial;
		_sortingLayer = spriteLike.sortingLayerID;
		_order = order;
		_root = new GameObject(name)
		{
			layer = _layer
		};
		_root.transform.SetParent(parent, worldPositionStays: false);
		_root.transform.localPosition = Vector3.zero;
		_root.transform.localScale = Vector3.one;
		_root.transform.localRotation = Quaternion.identity;
		_textSource = textLike;
		if (textLike != null)
		{
			Vector3 lossyScale = textLike.transform.lossyScale;
			Vector3 lossyScale2 = _root.transform.lossyScale;
			_textScale = new Vector3(lossyScale.x / Math.Max(1E-05f, lossyScale2.x), lossyScale.y / Math.Max(1E-05f, lossyScale2.y), 1f);
		}
	}

	internal void VeilOriginals()
	{
		if (!Alive)
		{
			return;
		}
		Transform parent = _root.transform.parent;
		if (parent == null)
		{
			return;
		}
		foreach (Renderer componentsInChild in parent.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (!(componentsInChild == null) && !componentsInChild.WasCollected && !componentsInChild.transform.IsChildOf(_root.transform) && !componentsInChild.forceRenderingOff)
			{
				componentsInChild.forceRenderingOff = true;
				_veiled.Add(componentsInChild);
			}
		}
	}

	internal void SilenceOriginalTexts()
	{
		if (!Alive)
		{
			return;
		}
		Transform parent = _root.transform.parent;
		if (parent == null)
		{
			return;
		}
		foreach (TextMeshPro componentsInChild in parent.GetComponentsInChildren<TextMeshPro>(includeInactive: true))
		{
			if (!(componentsInChild == null) && !componentsInChild.WasCollected && !componentsInChild.transform.IsChildOf(_root.transform))
			{
				NativeUi.SetText(componentsInChild, "");
				if (componentsInChild.enabled)
				{
					componentsInChild.enabled = false;
					_silenced.Add(componentsInChild);
				}
			}
		}
	}

	internal static Rect BoxIn(Transform space, BoxCollider2D? collider, Rect fallback)
	{
		if (collider == null || collider.WasCollected)
		{
			return fallback;
		}
		Transform transform = collider.transform;
		Vector2 offset = collider.offset;
		Vector2 size = collider.size;
		Vector3 vector = space.InverseTransformPoint(transform.TransformPoint(new Vector3(offset.x - size.x / 2f, offset.y - size.y / 2f, 0f)));
		Vector3 vector2 = space.InverseTransformPoint(transform.TransformPoint(new Vector3(offset.x + size.x / 2f, offset.y + size.y / 2f, 0f)));
		return UnityEngine.Rect.MinMaxRect(Math.Min(vector.x, vector2.x), Math.Min(vector.y, vector2.y), Math.Max(vector.x, vector2.x), Math.Max(vector.y, vector2.y));
	}

	internal static Rect Inset(Rect box, float by)
	{
		return UnityEngine.Rect.MinMaxRect(box.XMin() + by, box.YMin() + by, Math.Max(box.XMin() + by, box.XMax() - by), Math.Max(box.YMin() + by, box.YMax() - by));
	}

	internal void Show(bool shown)
	{
		if (!Alive || shown == _shown)
		{
			return;
		}
		_shown = shown;
		foreach (SpriteRenderer sprite in _sprites)
		{
			if (sprite != null && !sprite.WasCollected)
			{
				sprite.forceRenderingOff = !shown;
			}
		}
		foreach (TextMeshPro text in _texts)
		{
			HideText(text, !shown);
		}
	}

	private static void HideText(TextMeshPro text, bool off)
	{
		if (text == null || text.WasCollected)
		{
			return;
		}
		foreach (Renderer componentsInChild in text.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (componentsInChild.forceRenderingOff != off)
			{
				componentsInChild.forceRenderingOff = off;
			}
		}
	}

	internal bool TakeGrown()
	{
		bool grown = _grown;
		_grown = false;
		return grown;
	}

	internal static int TopOrder(Component item)
	{
		int num = 0;
		foreach (SpriteRenderer componentsInChild in item.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
		{
			num = Math.Max(num, componentsInChild.sortingOrder);
		}
		foreach (MeshRenderer componentsInChild2 in item.GetComponentsInChildren<MeshRenderer>(includeInactive: true))
		{
			num = Math.Max(num, componentsInChild2.sortingOrder);
		}
		return num;
	}

	internal void Begin()
	{
		_usedSprites = (_usedTexts = 0);
		_next = 0;
	}

	internal void Plate(Rect box, float cut, Color colour)
	{
		if (cut <= 0f)
		{
			Put(UIKitSprites.Pixel, box.CenterX(), box.CenterY(), box.Width(), box.Height(), 0f, 0f, colour);
		}
		else
		{
			Put(UIKitSprites.Chamfer, box.CenterX(), box.CenterY(), box.Width(), box.Height(), Math.Min(cut, Math.Min(box.Width(), box.Height()) / 2f), 0f, colour);
		}
	}

	internal void Frame(Rect box, float cut, Color colour)
	{
		Put(UIKitSprites.ChamferLine, box.CenterX(), box.CenterY(), box.Width(), box.Height(), Math.Max(1f, Math.Min(cut, Math.Min(box.Width(), box.Height()) / 2f)), 0f, colour);
	}

	internal void Rect(Rect box, Color colour, float degrees = 0f)
	{
		Put(UIKitSprites.Pixel, box.CenterX(), box.CenterY(), box.Width(), box.Height(), 0f, degrees, colour);
	}

	internal void Picture(Sprite sprite, Rect box, Color colour)
	{
		Vector3 size = sprite.bounds.size;
		if (!(size.x <= 0f) && !(size.y <= 0f))
		{
			Put(sprite, box.CenterX(), box.CenterY(), box.Width() / size.x, box.Height() / size.y, 0f, 0f, colour);
		}
	}

	internal void Icon(Sprite sprite, Rect box, Color colour)
	{
		Vector3 size = sprite.bounds.size;
		var (num, num2) = IconFit.Fit(box.Width(), box.Height(), size.x, size.y);
		if (!(num <= 0f) && !(num2 <= 0f))
		{
			Put(sprite, box.CenterX(), box.CenterY(), num / size.x, num2 / size.y, 0f, 0f, colour);
		}
	}

	internal float Text(string text, float x, float y, float size, Color colour, HudAlign align = HudAlign.Left, float fit = 0f, bool rich = false, bool shrink = true)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		int index;
		TextMeshPro textMeshPro = TakeText(out index);
		if (textMeshPro == null)
		{
			return 0f;
		}
		TextLast textLast = _textLast[index];
		int num = _order + _next++;
		float num2 = (shrink ? 0.6f : 1f);
		if (textLast.Text == text && !textLast.Wrap && textLast.X == x && textLast.Y == y && textLast.Size == size && textLast.Colour == colour && textLast.Align == align && textLast.Fit == fit && textLast.Rich == rich && textLast.Order == num && textLast.Height == num2)
		{
			return textLast.Shown;
		}
		Vector3 textScale = _textScale;
		string text2 = (rich ? text : (RichText.ScriptSized(text, 86) ?? text));
		textMeshPro.richText = rich || (object)text2 != text;
		textMeshPro.enableWordWrapping = false;
		textMeshPro.enableAutoSizing = false;
		textMeshPro.fontSize = size / Math.Max(1E-05f, textScale.y);
		NativeUi.SetText(textMeshPro, text2);
		float num3 = textMeshPro.GetPreferredValues(text2, float.PositiveInfinity, float.PositiveInfinity).x * textScale.x;
		float num4 = num3;
		textMeshPro.overflowMode = TextOverflowModes.Overflow;
		float num5 = Math.Max(num3, 1f) + size;
		if (fit > 0f && num3 > fit)
		{
			float num6 = Math.Max(num2, fit / num3);
			textMeshPro.fontSize = size * num6 / Math.Max(1E-05f, textScale.y);
			num4 = Math.Min(fit, num3 * num6);
			num5 = fit;
			if (num3 * num6 > fit)
			{
				textMeshPro.overflowMode = TextOverflowModes.Ellipsis;
			}
		}
		RectTransform rectTransform = textMeshPro.rectTransform;
		rectTransform.pivot = new Vector2(align switch
		{
			HudAlign.Centre => 0.5f,
			HudAlign.Left => 0f,
			_ => 1f,
		}, 0.5f);
		textMeshPro.alignment = align switch
		{
			HudAlign.Centre => TextAlignmentOptions.Midline,
			HudAlign.Left => TextAlignmentOptions.MidlineLeft,
			_ => TextAlignmentOptions.MidlineRight,
		};
		rectTransform.sizeDelta = new Vector2(num5 / Math.Max(1E-05f, textScale.x), size * 1.6f / Math.Max(1E-05f, textScale.y));
		textMeshPro.transform.localPosition = new Vector3(x, y, 0f);
		textMeshPro.color = colour;
		Settle(index, textMeshPro, num);
		_textLast[index] = new TextLast
		{
			Text = text,
			X = x,
			Y = y,
			Size = size,
			Colour = colour,
			Align = align,
			Fit = fit,
			Rich = rich,
			Order = num,
			Shown = num4,
			Height = num2,
			Wide = ((object)text2 != text)
		};
		return num4;
	}

	internal float Quantity(string value, string unit, float x, float y, float size, Color valueColour, Color unitColour, float fit = 0f)
	{
		string text = ((unit.Length == 0) ? value : (RichText.Plain(value) + "<size=45%><space=0.25em><color=#" + MenuLook.Hex(unitColour) + ">" + RichText.Plain(unit) + "</color></size>"));
		return Text(text, x, y, size, valueColour, HudAlign.Left, fit, unit.Length > 0);
	}

	internal float TextWidth(string text, float size)
	{
		if (string.IsNullOrEmpty(text) || _textSource == null)
		{
			return 0f;
		}
		if (_widths.TryGetValue((text, size), out var value))
		{
			return value;
		}
		TextMeshPro textMeshPro = ((_texts.Count > 0) ? _texts[0] : null);
		if (textMeshPro == null)
		{
			textMeshPro = TakeText(out var _);
			_usedTexts--;
			if (textMeshPro == null)
			{
				return 0f;
			}
			_textLast[0] = default(TextLast);
		}
		float fontSize = textMeshPro.fontSize;
		string text2 = RichText.ScriptSized(text, 86);
		textMeshPro.richText = text2 != null;
		textMeshPro.fontSize = size / Math.Max(1E-05f, _textScale.y);
		float num = textMeshPro.GetPreferredValues(text2 ?? text, float.PositiveInfinity, float.PositiveInfinity).x * _textScale.x;
		textMeshPro.fontSize = fontSize;
		textMeshPro.richText = _textLast[0].Rich || _textLast[0].Wide;
		if (_widths.Count >= 256)
		{
			_widths.Clear();
		}
		return _widths[(text, size)] = num;
	}

	internal void Paragraph(string text, Rect box, float size, Color colour, bool rich = false)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		int index;
		TextMeshPro textMeshPro = TakeText(out index);
		if (!(textMeshPro == null))
		{
			TextLast textLast = _textLast[index];
			int num = _order + _next++;
			if (!(textLast.Text == text) || !textLast.Wrap || textLast.X != box.XMin() || textLast.Y != box.YMax() || textLast.Width != box.Width() || textLast.Height != box.Height() || textLast.Size != size || !(textLast.Colour == colour) || textLast.Rich != rich || textLast.Order != num)
			{
				Vector3 textScale = _textScale;
				textMeshPro.richText = rich;
				textMeshPro.enableWordWrapping = true;
				textMeshPro.overflowMode = TextOverflowModes.Ellipsis;
				float num3 = (textMeshPro.fontSizeMax = size / Math.Max(1E-05f, textScale.y));
				textMeshPro.fontSizeMin = num3 * 0.6f;
				textMeshPro.enableAutoSizing = true;
				RectTransform rectTransform = textMeshPro.rectTransform;
				rectTransform.pivot = new Vector2(0f, 1f);
				rectTransform.sizeDelta = new Vector2(box.Width() / Math.Max(1E-05f, textScale.x), box.Height() / Math.Max(1E-05f, textScale.y));
				textMeshPro.alignment = TextAlignmentOptions.TopLeft;
				NativeUi.SetText(textMeshPro, text);
				rectTransform.localPosition = new Vector3(box.XMin(), box.YMax(), 0f);
				textMeshPro.color = colour;
				Settle(index, textMeshPro, num);
				_textLast[index] = new TextLast
				{
					Text = text,
					X = box.XMin(),
					Y = box.YMax(),
					Width = box.Width(),
					Height = box.Height(),
					Size = size,
					Colour = colour,
					Rich = rich,
					Order = num,
					Wrap = true
				};
			}
		}
	}

	internal void End()
	{
		for (int i = _usedSprites; i < _sprites.Count; i++)
		{
			Hide(_sprites[i]);
		}
		for (int j = _usedTexts; j < _texts.Count; j++)
		{
			Hide(_texts[j]);
		}
	}

	internal void Clear()
	{
		Begin();
		End();
	}

	internal void Destroy()
	{
		foreach (Renderer item in _veiled)
		{
			if (item != null && !item.WasCollected)
			{
				item.forceRenderingOff = false;
			}
		}
		foreach (TextMeshPro item2 in _silenced)
		{
			if (item2 != null && !item2.WasCollected)
			{
				item2.enabled = true;
			}
		}
		_veiled.Clear();
		_silenced.Clear();
		if (Alive)
		{
			_root.SetActive(value: false);
			UnityEngine.Object.Destroy(_root);
		}
	}

	private static void Hide(Component piece)
	{
		if (piece != null && !piece.WasCollected && piece.gameObject.activeSelf)
		{
			piece.gameObject.SetActive(value: false);
		}
	}

	private void Put(Sprite sprite, float x, float y, float w, float h, float cut, float degrees, Color colour)
	{
		if (!Alive)
		{
			return;
		}
		int num = _usedSprites++;
		if (num == _sprites.Count)
		{
			GameObject gameObject = new GameObject("Piece");
			gameObject.layer = _layer;
			gameObject.transform.SetParent(_root.transform, worldPositionStays: false);
			SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
			if (_material != null)
			{
				spriteRenderer.sharedMaterial = _material;
			}
			spriteRenderer.sortingLayerID = _sortingLayer;
			if (!_shown)
			{
				spriteRenderer.forceRenderingOff = true;
			}
			_sprites.Add(spriteRenderer);
			_spriteLast.Add(default(SpriteLast));
			_grown = true;
		}
		SpriteRenderer spriteRenderer2 = _sprites[num];
		if (!spriteRenderer2.gameObject.activeSelf)
		{
			spriteRenderer2.gameObject.SetActive(value: true);
		}
		int num2 = _order + _next++;
		bool flag = cut > 0f;
		SpriteLast spriteLast = _spriteLast[num];
		if (!NativeObjects.Same(spriteLast.Sprite, sprite) || spriteLast.X != x || spriteLast.Y != y || spriteLast.W != w || spriteLast.H != h || spriteLast.Cut != cut || spriteLast.Degrees != degrees || !(spriteLast.Colour == colour) || spriteLast.Order != num2 || spriteLast.Sliced != flag)
		{
			if (!NativeObjects.Same(spriteRenderer2.sprite, sprite))
			{
				spriteRenderer2.sprite = sprite;
			}
			Transform transform = spriteRenderer2.transform;
			transform.localPosition = new Vector3(x, y, 0f);
			transform.localRotation = ((degrees == 0f) ? Quaternion.identity : Quaternion.Euler(0f, 0f, degrees));
			if (flag)
			{
				spriteRenderer2.drawMode = SpriteDrawMode.Sliced;
				transform.localScale = new Vector3(cut, cut, 1f);
				spriteRenderer2.size = new Vector2(w / cut, h / cut);
			}
			else
			{
				spriteRenderer2.drawMode = SpriteDrawMode.Simple;
				transform.localScale = new Vector3(w, h, 1f);
			}
			spriteRenderer2.color = colour;
			spriteRenderer2.sortingOrder = num2;
			_spriteLast[num] = new SpriteLast
			{
				Sprite = sprite,
				X = x,
				Y = y,
				W = w,
				H = h,
				Cut = cut,
				Degrees = degrees,
				Colour = colour,
				Order = num2,
				Sliced = flag
			};
		}
	}

	private TextMeshPro? TakeText(out int index)
	{
		index = _usedTexts;
		if (_textSource == null || _textSource.WasCollected || !Alive)
		{
			index = -1;
			return null;
		}
		_usedTexts++;
		if (index == _texts.Count)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(_textSource.gameObject);
			if (!gameObject.activeSelf)
			{
				gameObject.SetActive(value: true);
			}
			gameObject.transform.SetParent(_root.transform, worldPositionStays: false);
			gameObject.name = "Text";
			NativeUi.StripLocalization(gameObject);
			foreach (Renderer componentsInChild in gameObject.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (componentsInChild.forceRenderingOff)
				{
					componentsInChild.forceRenderingOff = false;
				}
			}
			TextMeshPro textMeshPro = gameObject.GetComponent<TextMeshPro>() ?? throw new InvalidOperationException("the menu text copy has no TextMeshPro");
			Hud.StripExtraLayers(gameObject, textMeshPro);
			textMeshPro.enableAutoSizing = false;
			textMeshPro.enabled = true;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = _textScale;
			MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
			if (component != null)
			{
				component.enabled = true;
			}
			if (!_shown)
			{
				HideText(textMeshPro, off: true);
			}
			_texts.Add(textMeshPro);
			_textMeshes.Add(0);
			_textLast.Add(default(TextLast));
			_grown = true;
		}
		TextMeshPro textMeshPro2 = _texts[index];
		if (!textMeshPro2.gameObject.activeSelf)
		{
			textMeshPro2.gameObject.SetActive(value: true);
		}
		return textMeshPro2;
	}

	private void Settle(int index, TextMeshPro label, int order)
	{
		label.ForceMeshUpdate(ignoreActiveState: true);
		label.sortingLayerID = _sortingLayer;
		label.sortingOrder = order;
		int childCount = label.transform.childCount;
		if (childCount > _textMeshes[index])
		{
			_textMeshes[index] = childCount;
			_grown = true;
			if (!_shown)
			{
				HideText(label, off: true);
			}
		}
	}
}
