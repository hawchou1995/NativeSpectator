namespace ForgeUI;

public readonly struct ObjectiveLine
{
	public string Header { get; }

	public string Text { get; }

	internal ObjectiveLine(string header, string text)
	{
		Header = header;
		Text = text;
	}
}
