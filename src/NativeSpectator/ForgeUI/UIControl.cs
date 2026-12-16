namespace ForgeUI;

public abstract class UIControl
{
	public string Label { get; }

	internal virtual bool Drags => false;

	private protected UIControl(string label)
	{
		Label = label ?? "";
	}

	internal abstract bool Press(float fraction);

	internal abstract bool Move(int steps);
}
