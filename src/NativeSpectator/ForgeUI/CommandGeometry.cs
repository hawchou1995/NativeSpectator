namespace ForgeUI;

internal static class CommandGeometry
{
	public const float IdleRow = 30f;

	public const float IdleGap = 4f;

	public const float TableRow = 38f;

	public const float TableGap = 5f;

	public const float Header = 26f;

	public const float Hint = 28f;

	public const float Pad = 10f;

	public const float Block = 6f;

	public const float BlockGap = 8f;

	public const float NameTail = 16f;

	public const float IdleCell = 52f;

	public const float TableCell = 62f;

	public const float CellInset = 3f;

	public const float Cut = 8f;

	public const float Key = 26f;

	public const float KeyStep = 30f;

	public const float KeyPad = 8f;

	public const float KeyGap = 16f;

	public const float IdleName = 16f;

	public const float TableName = 19f;

	public static float Row(float table)
	{
		return 30f + 8f * table;
	}

	public static float Gap(float table)
	{
		return 4f + 1f * table;
	}

	public static float Cell(float table)
	{
		return 52f + 10f * table;
	}

	public static float NamePx(float table)
	{
		return 16f + 3f * table;
	}

	public static float Codes(int steps)
	{
		if (steps > 0)
		{
			return 8f + (float)steps * 30f - 4f + 16f;
		}
		return 0f;
	}

	public static float Width(float codes, float name, float table)
	{
		return codes + 10f + 6f + 8f + name + 16f + Cell(table);
	}
}
