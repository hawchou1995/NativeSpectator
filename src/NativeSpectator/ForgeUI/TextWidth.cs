namespace ForgeUI;

internal static class TextWidth
{
	public static float Estimate(string text, float px)
	{
		float num = 0f;
		foreach (char c in text)
		{
			num += ((c < '⺀') ? 0.6f : 1f);
		}
		return num * px;
	}
}
