using TMPro;
using UnityEngine;

namespace ForgeVisual;

public sealed class SignBoard
{
	private readonly Transform _face;

	private readonly float _width;

	private readonly float _height;

	private readonly float _padding;

	private WorldText? _text;

	public WorldBackdrop? Backdrop { get; }

	public WorldText? Text => _text;

	private SignBoard(Transform face, float width, float height, float padding, WorldBackdrop? backdrop)
	{
		_face = face;
		_width = width;
		_height = height;
		_padding = padding;
		Backdrop = backdrop;
	}

	public static SignBoard? TryCreate(Transform face, string backdropName, float width, float height, float padding, Color? backdrop)
	{
		WorldBackdrop worldBackdrop = null;
		if (backdrop.HasValue)
		{
			Color valueOrDefault = backdrop.GetValueOrDefault();
			worldBackdrop = WorldBackdrop.TryCreate(face, backdropName, valueOrDefault);
			if (worldBackdrop == null)
			{
				return null;
			}
			worldBackdrop.Place(new Vector2(padding * 2f, padding * 2f), default(Vector2));
		}
		return new SignBoard(face, width, height, padding, worldBackdrop);
	}

	public WorldText ShowText(string textName, WorldTextStyle style, string content, float? lineWidth = null)
	{
		if (_text == null)
		{
			_text = WorldText.Create(_face, textName, style with
			{
				Alignment = TextAlignmentOptions.Center,
				Pivot = new Vector2(0.5f, 0.5f)
			});
			_text.SetLocalPosition(new Vector3(0f, 0f, -0.02f));
		}
		_text.SetShown(shown: true);
		float num = lineWidth ?? _width;
		Vector2 vector = _text.SetContent(content, num, _height);
		Backdrop?.Place(new Vector2(Mathf.Min(num, vector.x) + _padding * 2f, vector.y + _padding * 2f), default(Vector2));
		return _text;
	}

	public void DestroyText()
	{
		_text?.Destroy();
		_text = null;
	}

	public void Destroy()
	{
		DestroyText();
		Backdrop?.Destroy();
	}
}
