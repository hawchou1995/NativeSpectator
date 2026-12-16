namespace ForgeUI;

public readonly struct HintPart
{
	public UIText Text { get; }

	public bool IsKey { get; }

	public bool Wide { get; }

	private HintPart(UIText text, bool key, bool wide)
	{
		Text = text;
		IsKey = key;
		Wide = wide;
	}

	public static HintPart Word(UIText text)
	{
		return new HintPart(text ?? UIText.Empty, key: false, wide: false);
	}

	public static HintPart Key(string name, bool wide = false)
	{
		return new HintPart(name ?? "", key: true, wide);
	}
}
