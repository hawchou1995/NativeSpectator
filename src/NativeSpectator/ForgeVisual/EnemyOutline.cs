using System;

namespace ForgeVisual;

public sealed class EnemyOutline
{
	private EnemyOutlineStyle _style;

	public string Id { get; }

	public bool Active
	{
		get
		{
			return OutlineDraw.IsOn(this);
		}
		set
		{
			OutlineDraw.SetActive(this, value);
		}
	}

	public EnemyOutlineStyle Style
	{
		get
		{
			return _style;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			string text = value.Problem();
			if (text != null)
			{
				Plugin.Logger.ErrorOnce("visual-enemy-outline-style-refused", Id + ": enemy outline style refused: " + text + ".");
				return;
			}
			_style = value;
			OutlineDraw.StyleChanged(this);
		}
	}

	internal EnemyOutline(string id, EnemyOutlineStyle style)
	{
		Id = id;
		_style = style;
	}

	public void Remove()
	{
		OutlineDraw.SetActive(this, on: false);
		Outlines.Forget(this);
	}
}
