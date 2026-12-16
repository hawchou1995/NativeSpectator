namespace ForgeUI;

public static class MenuText
{
	public static string Tint(string text, MenuTone tone)
	{
		return "<color=#" + Hex(tone) + ">" + text + "</color>";
	}

	public static string Hex(MenuTone tone)
	{
		return tone switch
		{
			MenuTone.Dim => "FFFFFF80",
			MenuTone.Alert => "EB4538",
			MenuTone.Warn => "FAC740",
			MenuTone.Mark => "FF8F2B",
			_ => "FFFFFF",
		};
	}

	public static string Plain(string? text)
	{
		return RichText.Plain(text);
	}
}
