namespace ForgeUI;

public sealed record GameIcon(string Item, string Summary)
{
	public string Name => IconNames.Join("Game", Item);
}
