using System;
using System.Collections.Generic;
using System.IO;
using ForgeCore;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ForgeUI;

internal static class UIKitFonts
{
	internal sealed class Set
	{
		internal TMP_FontAsset Regular;

		internal TMP_FontAsset Bold;
	}

	private const int Sampling = 48;

	private const int Atlas = 1024;

	internal const int Padding = 5;

	internal const int WorldPadding = 10;

	private const string GlowRegular = "GlowSansSC-Condensed-Medium-common.ttf";

	private const string GlowBold = "GlowSansSC-Condensed-Bold-common.ttf";

	private static readonly string[] Bundled = new string[15]
	{
		"Rajdhani-Medium.ttf", "Rajdhani-SemiBold.ttf", "ForgeUISymbols-Medium.ttf", "ForgeUISymbols-SemiBold.ttf", "GlowSansSC-Condensed-Medium-common.ttf", "GlowSansSC-Condensed-Bold-common.ttf", "Barlow-Light.ttf", "Barlow-Medium.ttf", "NotoSerifRegular.ttf", "NotoSerifSemiBold.ttf",
		"NotoSerifSCRegularcommon.ttf", "NotoSerifSCSemiBoldcommon.ttf", "SairaSemiCondensed-Medium.ttf", "SairaSemiCondensed-SemiBold.ttf", "SairaStencilOne-Regular.ttf"
	};

	private static readonly System.Collections.Generic.Dictionary<(IntPtr Font, IntPtr Material, int Padding, UIKitFont Face), (TMP_FontAsset Game, Material Material, Set? Set)> ByGameFont = new System.Collections.Generic.Dictionary<(IntPtr, IntPtr, int, UIKitFont), (TMP_FontAsset, Material, Set)>();

	private static readonly System.Collections.Generic.Dictionary<string, Font> Files = new System.Collections.Generic.Dictionary<string, Font>(StringComparer.Ordinal);

	private static bool _loaded;

	private static bool _missing;

	private static (string Latin, string LatinBold, string Chinese, string ChineseBold) FilesOf(UIKitFont face)
	{
		return face switch
		{
			UIKitFont.Barlow => (Latin: "Barlow-Light.ttf", LatinBold: "Barlow-Medium.ttf", Chinese: "GlowSansSC-Condensed-Medium-common.ttf", ChineseBold: "GlowSansSC-Condensed-Bold-common.ttf"),
			UIKitFont.Serif => (Latin: "NotoSerifRegular.ttf", LatinBold: "NotoSerifSemiBold.ttf", Chinese: "NotoSerifSCRegularcommon.ttf", ChineseBold: "NotoSerifSCSemiBoldcommon.ttf"),
			UIKitFont.Condensed => (Latin: "SairaSemiCondensed-Medium.ttf", LatinBold: "SairaSemiCondensed-SemiBold.ttf", Chinese: "GlowSansSC-Condensed-Medium-common.ttf", ChineseBold: "GlowSansSC-Condensed-Bold-common.ttf"),
			UIKitFont.Stencil => (Latin: "SairaStencilOne-Regular.ttf", LatinBold: "SairaStencilOne-Regular.ttf", Chinese: "GlowSansSC-Condensed-Bold-common.ttf", ChineseBold: "GlowSansSC-Condensed-Bold-common.ttf"),
			_ => (Latin: "Rajdhani-Medium.ttf", LatinBold: "Rajdhani-SemiBold.ttf", Chinese: "GlowSansSC-Condensed-Medium-common.ttf", ChineseBold: "GlowSansSC-Condensed-Bold-common.ttf"),
		};
	}

	internal static Set? For(TMP_FontAsset game, Material material, int padding = 5, UIKitFont face = UIKitFont.Tech)
	{
		if (face == UIKitFont.Game)
		{
			return null;
		}
		(IntPtr, IntPtr, int, UIKitFont) key = (game.Pointer, material.Pointer, padding, face);
		if (ByGameFont.TryGetValue(key, out (TMP_FontAsset, Material, Set) value) && value.Item1 != null && value.Item2 != null && (value.Item3 == null || (value.Item3.Regular != null && value.Item3.Bold != null)))
		{
			return value.Item3;
		}
		Set set = null;
		try
		{
			if (Load())
			{
				(string, string, string, string) tuple = FilesOf(face);
				string text = face.ToString();
				TMP_FontAsset fallback = Make(Get(tuple.Item3), material, game, text + ".Chinese", padding);
				TMP_FontAsset fallback2 = Make(Get(tuple.Item4), material, game, text + ".ChineseBold", padding);
				TMP_FontAsset fallback3 = Make(Get("ForgeUISymbols-Medium.ttf"), material, fallback, text + ".Symbols", padding);
				TMP_FontAsset fallback4 = Make(Get("ForgeUISymbols-SemiBold.ttf"), material, fallback2, text + ".SymbolsBold", padding);
				set = new Set
				{
					Regular = Make(Get(tuple.Item1), material, fallback3, text + ".Latin", padding),
					Bold = Make(Get(tuple.Item2), material, fallback4, text + ".LatinBold", padding)
				};
			}
		}
		catch (Exception ex)
		{
			set = null;
			Plugin.Error("ui-kit-fonts-could-not-be-made", "Kit face " + face.ToString() + " could not be made; the game's font is used for it: " + ex);
		}
		ByGameFont[key] = (game, material, set);
		return set;
	}

	private static bool Load()
	{
		if (_loaded)
		{
			return !_missing;
		}
		_loaded = true;
		string text = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".", "fonts", "ForgeUI-fonts.bundle");
		if (!File.Exists(text))
		{
			_missing = true;
			Plugin.Error("ui-no-text-that-asks-kits-font", "No " + text + "; text that asks for the kit's font uses the game's font.");
			return false;
		}
		AssetBundle bundle = Assets.Load("HawChow.NativeSpectator.Core", text) ?? throw new InvalidOperationException("the font bundle cannot be opened");
		string[] bundled = Bundled;
		foreach (string text2 in bundled)
		{
			Font font = Assets.Get<Font>("HawChow.NativeSpectator.Core", bundle, "Assets/Fonts/" + text2);
			if (!(font == null))
			{
				font.hideFlags = HideFlags.HideAndDontSave;
				Files[text2] = font;
			}
		}
		return true;
	}

	private static Font Get(string file)
	{
		if (!Files.TryGetValue(file, out Font value))
		{
			throw new InvalidOperationException("the font bundle has no " + file);
		}
		return value;
	}

	private static TMP_FontAsset Make(Font font, Material material, TMP_FontAsset fallback, string name, int padding)
	{
		TMP_FontAsset obj = TMP_FontAsset.CreateFontAsset(font, 48, padding, GlyphRenderMode.SDFAA, 1024, 1024) ?? throw new InvalidOperationException("TextMesh Pro could not make a font asset of " + font.name);
		obj.name = "ForgeUI." + name + ((padding == 5) ? "" : ("." + padding));
		obj.hideFlags = HideFlags.HideAndDontSave;
		Texture2D atlasTexture = obj.atlasTexture;
		Material material2 = new Material(material)
		{
			name = "ForgeUI." + name + ".Material",
			hideFlags = HideFlags.HideAndDontSave
		};
		material2.SetTexture("_MainTex", atlasTexture);
		material2.SetFloat("_TextureWidth", atlasTexture.width);
		material2.SetFloat("_TextureHeight", atlasTexture.height);
		material2.SetFloat("_GradientScale", padding + 1);
		Material material3 = obj.material;
		obj.material = material2;
		if (material3 != null && !material3.WasCollected)
		{
			UnityEngine.Object.Destroy(material3);
		}
		Il2CppSystem.Collections.Generic.List<TMP_FontAsset> list = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
		list.Add(fallback);
		obj.fallbackFontAssetTable = list;
		return obj;
	}
}
