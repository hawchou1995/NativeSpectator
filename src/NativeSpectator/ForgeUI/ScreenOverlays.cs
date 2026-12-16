using System;
using System.IO;
using ForgeCore;
using ForgeVisual;
using UnityEngine;

namespace ForgeUI;

internal static class ScreenOverlays
{
	internal sealed class Picture
	{
		internal Color32[] Pixels = Array.Empty<Color32>();

		internal int Width;

		internal int Height;
	}

	internal static Texture2D Texture(string name, int width, int height, Func<int, int, float> alpha)
	{
		return NativeUi.BuildTexture(name, Math.Max(2, width), Math.Max(2, height), alpha);
	}

	internal static Picture? LoadPicture(string path, int shrink = 1)
	{
		if (!File.Exists(path))
		{
			Plugin.Error("ui-picture-missing", "Picture " + path + " is missing.");
			return null;
		}
		try
		{
			string failure;
			Texture2D? obj = Images.Decode(File.ReadAllBytes(path), out failure, linear: false, readable: true) ?? throw new InvalidDataException(failure);
			obj.name = "ForgeUI.Decode." + Path.GetFileName(path);
			obj.hideFlags = HideFlags.HideAndDontSave;
			shrink = Math.Max(1, shrink);
			int width = obj.width;
			int height = obj.height;
			int num = Math.Max(1, width / shrink);
			int num2 = Math.Max(1, height / shrink);
			Color32[] array = Il2CppArrays.ToManaged(obj.GetPixels32());
			UnityEngine.Object.Destroy(obj);
			Color32[] array2 = new Color32[num * num2];
			for (int i = 0; i < num2; i++)
			{
				for (int j = 0; j < num; j++)
				{
					int num3 = 0;
					int num4 = 0;
					int num5 = 0;
					int num6 = 0;
					int num7 = 0;
					for (int k = 0; k < shrink; k++)
					{
						for (int l = 0; l < shrink; l++)
						{
							int num8 = j * shrink + l;
							int num9 = i * shrink + k;
							if (num8 < width && num9 < height)
							{
								Color32 color = array[num9 * width + num8];
								num3 += color.r;
								num4 += color.g;
								num5 += color.b;
								num6 += color.a;
								num7++;
							}
						}
					}
					num7 = Math.Max(1, num7);
					array2[i * num + j] = new Color32((byte)(num3 / num7), (byte)(num4 / num7), (byte)(num5 / num7), (byte)(num6 / num7));
				}
			}
			return new Picture
			{
				Pixels = array2,
				Width = num,
				Height = num2
			};
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picture-could-not-be-loaded", "Picture " + path + " could not be loaded: " + ex);
			return null;
		}
	}

	internal static Texture2D MaskedPicture(string name, Picture picture, Func<float, float, float> mask)
	{
		int width = picture.Width;
		int height = picture.Height;
		Color32[] array = new Color32[width * height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				Color32 color = picture.Pixels[i * width + j];
				color.a = (byte)((float)(int)color.a * Ease.Clamp01(mask(((float)j + 0.5f) / (float)width, ((float)i + 0.5f) / (float)height)));
				array[i * width + j] = color;
			}
		}
		Texture2D obj = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		Il2CppArrays.Upload(obj, array);
		obj.wrapMode = TextureWrapMode.Clamp;
		obj.filterMode = FilterMode.Bilinear;
		obj.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return obj;
	}

	internal static Material Material(Texture texture, int queue)
	{
		Material material = ScreenLayer.Material(Shaders.Find("Sprites/Default") ?? throw new InvalidOperationException("the game has no Sprites/Default shader"), new Color(1f, 1f, 1f, 0f), queue);
		material.mainTexture = texture;
		return material;
	}

	internal static void Strip(Transform t, float u0, float v0, float u1, float v1, float px)
	{
		Vector3 vector = ScreenLayer.At(u0, v0);
		Vector3 vector2 = ScreenLayer.At(u1, v1);
		Vector3 vector3 = vector2 - vector;
		t.localPosition = (vector + vector2) * 0.5f + new Vector3(0f, 0f, 1f);
		t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector3.y, vector3.x) * 57.29578f);
		t.localScale = new Vector3(vector3.magnitude + px / (float)ScreenLayer.Height, px / (float)ScreenLayer.Height, 1f);
	}

	internal static void SetColour(Material material, Color colour, ref Color shown)
	{
		if (!(shown == colour))
		{
			shown = colour;
			material.color = colour;
		}
	}

	internal static void Active(GameObject? go, bool on)
	{
		if (go != null && go.activeSelf != on)
		{
			go.SetActive(on);
		}
	}

	internal static void Destroy(UnityEngine.Object? o)
	{
		if (o != null && !o.WasCollected)
		{
			UnityEngine.Object.Destroy(o);
		}
	}
}
