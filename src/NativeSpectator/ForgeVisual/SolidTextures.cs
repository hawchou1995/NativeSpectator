using UnityEngine;

namespace ForgeVisual;

public static class SolidTextures
{
	private static Texture2D? _black;

	private static Texture2D? _white;

	public static Texture2D Black
	{
		get
		{
			if (!(_black != null) || _black.WasCollected)
			{
				return _black = Make("ForgeCore black", new Color(0f, 0f, 0f, 0f));
			}
			return _black;
		}
	}

	public static Texture2D White
	{
		get
		{
			if (!(_white != null) || _white.WasCollected)
			{
				return _white = Make("ForgeCore white", Color.white);
			}
			return _white;
		}
	}

	private static Texture2D Make(string name, Color colour)
	{
		Texture2D texture2D = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false)
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				texture2D.SetPixel(j, i, colour);
			}
		}
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}
}
