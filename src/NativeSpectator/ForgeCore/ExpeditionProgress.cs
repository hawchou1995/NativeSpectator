namespace ForgeCore;

public readonly record struct ExpeditionProgress(int Main, int Secondary, int Third, int AllClear, int NoBooster)
{
	public bool Cleared => Main > 0;
}
