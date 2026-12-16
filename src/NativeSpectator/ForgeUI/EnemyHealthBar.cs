using System;

namespace ForgeUI;

public sealed class EnemyHealthBar
{
	private EnemyHealthBarStyle _style;

	public string Id { get; }

	public bool Active
	{
		get
		{
			return EnemyHealthBars.IsOn(this);
		}
		set
		{
			EnemyHealthBars.SetActive(this, value);
		}
	}

	public EnemyHealthBarStyle Style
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
				Plugin.Error("ui-enemy-health-bar-style-refused", Id + ": enemy health bar style refused: " + text + ".");
			}
			else
			{
				_style = value;
			}
		}
	}

	internal EnemyHealthBar(string id, EnemyHealthBarStyle style)
	{
		Id = id;
		_style = style;
	}

	public void Remove()
	{
		EnemyHealthBars.Remove(this);
	}
}
