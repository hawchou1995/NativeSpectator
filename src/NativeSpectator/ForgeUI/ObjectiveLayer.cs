namespace ForgeUI;

public readonly struct ObjectiveLayer
{
	public ObjectiveTier Tier { get; }

	public string Tag { get; }

	public string Main { get; }

	public string Sub { get; }

	public ObjectiveStatus Status { get; }

	public bool Visible { get; }

	internal ObjectiveLayer(ObjectiveTier tier, string tag, string main, string sub, ObjectiveStatus status, bool visible)
	{
		Tier = tier;
		Tag = tag;
		Main = main;
		Sub = sub;
		Status = status;
		Visible = visible;
	}
}
