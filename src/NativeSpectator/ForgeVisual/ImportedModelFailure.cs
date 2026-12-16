namespace ForgeVisual;

public readonly record struct ImportedModelFailure(string Code, string Detail)
{
	public override string ToString()
	{
		return Code + ": " + Detail;
	}
}
