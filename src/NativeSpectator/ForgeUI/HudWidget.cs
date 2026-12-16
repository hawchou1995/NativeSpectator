namespace ForgeUI;

public abstract class HudWidget
{
	internal HudElement Element { get; set; }

	public string Id => Element.Id;

	public bool Visible
	{
		get
		{
			return Element.Visible;
		}
		set
		{
			Element.Visible = value;
		}
	}

	public HudElement HudElement => Element;

	public UIKitFont Font
	{
		get
		{
			return Element.Font;
		}
		set
		{
			Element.Font = value;
		}
	}

	internal virtual UIKitFont DefaultFont => UIKitFont.Game;

	internal HudWidget()
	{
	}

	public void Reveal()
	{
		Element.Reveal();
	}

	public void Remove()
	{
		Element.Remove();
	}

	private protected string Show(UIText? text)
	{
		return Element.Show(text);
	}

	internal abstract void Build(HudElement hud);

	internal virtual void Prepare(HudElement hud, float now)
	{
	}

	internal abstract void Tick(HudElement hud, float now, float dt);
}
