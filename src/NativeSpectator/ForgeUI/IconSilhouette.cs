using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class IconSilhouette
{
	private sealed record Look(bool White, bool Trim, string Name)
	{
		internal readonly Dictionary<IntPtr, (Sprite Source, Sprite? Made)> Made = new Dictionary<IntPtr, (Sprite, Sprite)>();

		[CompilerGenerated]
		private bool PrintMembers(StringBuilder builder)
		{
			RuntimeHelpers.EnsureSufficientExecutionStack();
			builder.Append("White = ");
			builder.Append(White.ToString());
			builder.Append(", Trim = ");
			builder.Append(Trim.ToString());
			builder.Append(", Name = ");
			builder.Append((object?)Name);
			return true;
		}
	}

	private static readonly Look Hud = new Look(White: true, Trim: true, "bright");

	private static readonly Look Menu = new Look(White: false, Trim: true, "menu");

	private const float HudFloor = 0.6f;

	internal static Sprite? Of(Sprite source)
	{
		return Get(source, Hud);
	}

	internal static Sprite? Trimmed(Sprite source)
	{
		return Get(source, Menu);
	}

	private static Sprite? Get(Sprite source, Look look)
	{
		if (look.Made.TryGetValue(source.Pointer, out (Sprite, Sprite) value))
		{
			if (value.Item1 != null && value.Item1.Pointer == source.Pointer)
			{
				return value.Item2;
			}
			Free(value.Item2);
		}
		Sweep(look);
		Sprite sprite;
		try
		{
			sprite = Build(source, look);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-icon-could-not-be-copied", "Icon '" + source.name + "' could not be copied (" + look.Name + ") and is not drawn: " + ex);
			sprite = null;
		}
		look.Made[source.Pointer] = (source, sprite);
		return sprite;
	}

	internal static void Sweep()
	{
		Sweep(Hud);
		Sweep(Menu);
	}

	private static void Sweep(Look look)
	{
		List<IntPtr> list = null;
		foreach (KeyValuePair<IntPtr, (Sprite, Sprite)> item2 in look.Made)
		{
			item2.Deconstruct(out var key, out var value);
			IntPtr item = key;
			if (value.Item1 == null)
			{
				(list ?? (list = new List<IntPtr>())).Add(item);
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (IntPtr item3 in list)
		{
			Free(look.Made[item3].Made);
			look.Made.Remove(item3);
		}
	}

	private static void Free(Sprite? copy)
	{
		if (!(copy == null))
		{
			UnityEngine.Object.Destroy(copy.texture);
			UnityEngine.Object.Destroy(copy);
		}
	}

	private static int Light(Color32 p)
	{
		return Math.Max((int)p.r, (int)Math.Max(p.g, p.b));
	}

	private static Sprite Build(Sprite source, Look look)
	{
		Rect textureRect = source.textureRect;
		int num = (int)textureRect.x;
		int num2 = (int)textureRect.y;
		int num3 = Math.Max(1, (int)textureRect.Width());
		int num4 = Math.Max(1, (int)textureRect.Height());
		Texture2D texture = source.texture;
		RenderTexture temporary = RenderTexture.GetTemporary(num3, num4, 0, RenderTextureFormat.ARGB32, look.White ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		Texture2D texture2D;
		try
		{
			float num5 = texture.width;
			float num6 = texture.height;
			Graphics.Blit(texture, temporary, new Vector2((float)num3 / num5, (float)num4 / num6), new Vector2((float)num / num5, (float)num2 / num6));
			RenderTexture.active = temporary;
			texture2D = new Texture2D(num3, num4, TextureFormat.RGBA32, mipChain: false)
			{
				name = "ForgeUI " + look.Name + " " + source.name,
				hideFlags = HideFlags.HideAndDontSave
			};
			texture2D.ReadPixels(new Rect(0f, 0f, num3, num4), 0, 0, recalculateMipMaps: false);
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
		}
		Color32[] array = Il2CppArrays.ToManaged(texture2D.GetPixels32());
		int num7 = 1;
		int num8 = num3;
		int num9 = num4;
		int num10 = -1;
		int num11 = -1;
		for (int i = 0; i < array.Length; i++)
		{
			Color32 p = array[i];
			if (p.a > 8)
			{
				num7 = Math.Max(num7, Light(p));
				int val = i % num3;
				int val2 = i / num3;
				num8 = Math.Min(num8, val);
				num10 = Math.Max(num10, val);
				num9 = Math.Min(num9, val2);
				num11 = Math.Max(num11, val2);
			}
		}
		if (look.White)
		{
			for (int j = 0; j < array.Length; j++)
			{
				Color32 p2 = array[j];
				byte b = (byte)Math.Round(255f * (0.6f + 0.39999998f * Math.Clamp((float)Light(p2) / (float)num7, 0f, 1f)));
				array[j] = new Color32(b, b, b, p2.a);
			}
			Il2CppArrays.Upload(texture2D, array);
		}
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		Rect rect = ((look.Trim && num10 >= num8) ? new Rect(num8, num9, num10 - num8 + 1, num11 - num9 + 1) : new Rect(0f, 0f, num3, num4));
		Sprite sprite = Sprite.Create(texture2D, rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
		sprite.name = texture2D.name;
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}
}
