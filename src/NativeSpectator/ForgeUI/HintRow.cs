using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class HintRow
{
	private sealed class Piece
	{
		internal TextMeshPro Text;

		internal SpriteRenderer[] Frame;
	}

	private const float WordPx = 14f;

	private const float KeyPx = 14f;

	private const float KeyPadX = 6f;

	private const float KeyPadY = 3f;

	private const float KeyHeight = 18f;

	private const float Gap = 6f;

	private const float WideGap = 14f;

	private readonly HudElement _hud;

	private readonly List<Piece> _pieces = new List<Piece>();

	private HintPart[] _parts = Array.Empty<HintPart>();

	public bool HasParts => _parts.Length != 0;

	public HintRow(HudElement hud)
	{
		_hud = hud ?? throw new ArgumentNullException("hud");
	}

	public void Set(params HintPart[] parts)
	{
		_parts = ((parts == null) ? Array.Empty<HintPart>() : ((HintPart[])parts.Clone()));
	}

	public float Place(float right, float centre)
	{
		float num = right;
		float num2 = 0f;
		int num3 = 0;
		for (int num4 = _parts.Length - 1; num4 >= 0; num4--)
		{
			HintPart hintPart = _parts[num4];
			string text = _hud.Show(hintPart.Text);
			if (text.Length != 0)
			{
				Piece piece = PieceAt(num3++);
				float num5;
				if (hintPart.IsKey)
				{
					num5 = HudDraw.Line(_hud, piece.Text, text, 14f, num - 6f, centre, UIKitColors.Bright, centred: false) + 12f;
					Bounds textBounds = piece.Text.textBounds;
					float y = piece.Text.transform.localScale.y;
					float height = Math.Max(18f, textBounds.size.y * y + 6f);
					HudDraw.Frame(piece.Frame, num, centre + textBounds.center.y * y, num5, height, UIKitColors.Line);
				}
				else
				{
					SpriteRenderer[] frame = piece.Frame;
					for (int i = 0; i < frame.Length; i++)
					{
						HudDraw.SetActive(frame[i], active: false);
					}
					num5 = HudDraw.Line(_hud, piece.Text, text, 14f, num, centre, UIKitColors.Text, centred: false);
				}
				float num6 = num5 + (hintPart.Wide ? 14f : 6f);
				num -= num6;
				num2 += num6;
			}
		}
		for (int j = num3; j < _pieces.Count; j++)
		{
			Hide(_pieces[j]);
		}
		if (num3 != 0)
		{
			return num2 - LastGap();
		}
		return 0f;
	}

	public void Hide()
	{
		foreach (Piece piece in _pieces)
		{
			Hide(piece);
		}
	}

	private float LastGap()
	{
		for (int i = 0; i < _parts.Length; i++)
		{
			if (_hud.Show(_parts[i].Text).Length > 0)
			{
				if (!_parts[i].Wide)
				{
					return 6f;
				}
				return 14f;
			}
		}
		return 0f;
	}

	private Piece PieceAt(int index)
	{
		while (_pieces.Count <= index)
		{
			Piece piece = new Piece
			{
				Text = _hud.AddText(),
				Frame = new SpriteRenderer[4]
			};
			piece.Text.gameObject.name = "HintText";
			for (int i = 0; i < 4; i++)
			{
				piece.Frame[i] = _hud.AddSprite(UIKitSprites.Pixel);
				piece.Frame[i].gameObject.name = "HintKeyFrame";
			}
			_pieces.Add(piece);
		}
		return _pieces[index];
	}

	private static void Hide(Piece piece)
	{
		HudDraw.SetActive(piece.Text, active: false);
		SpriteRenderer[] frame = piece.Frame;
		for (int i = 0; i < frame.Length; i++)
		{
			HudDraw.SetActive(frame[i], active: false);
		}
	}
}
