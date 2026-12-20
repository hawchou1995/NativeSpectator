using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public static class Shaders
{
	private static readonly int Src = Shader.PropertyToID("_Src");

	private static readonly int Dst = Shader.PropertyToID("_Dst");

	private static readonly int Additive = Shader.PropertyToID("_Additive");

	private static bool _tried;

	private static Shader? _particle;

	private static Shader? _marker;

	private static Shader? _outline;

	private static Shader? _procedural;

	private static Shader? _toonForward;

	private static Shader? _toonDeferred;

	private static Shader? _toonOverlay;

	private static Shader? _litCutout;

	private static Material? _markerMaterial;

	private static Mesh? _quad;

	private static readonly Dictionary<string, Shader> Game = new Dictionary<string, Shader>(StringComparer.Ordinal);

	internal static Shader? Particle
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _particle;
		}
	}

	internal static Shader? Outline
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _outline;
		}
	}

	internal static Shader? Procedural
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _procedural;
		}
	}

	internal static Shader? ToonForward
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _toonForward;
		}
	}

	internal static Shader? ToonDeferred
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _toonDeferred;
		}
	}

	internal static Shader? ToonOverlay
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _toonOverlay;
		}
	}

	internal static Shader? LitCutout
	{
		get
		{
			if (!Load())
			{
				return null;
			}
			return _litCutout;
		}
	}

	public static Shader? Find(string name)
	{
		if (Game.TryGetValue(name, out Shader value) && value != null)
		{
			return value;
		}
		Shader shader = Shader.Find(name);
		if (shader != null)
		{
			Game[name] = shader;
		}
		else
		{
			Game.Remove(name);
		}
		return shader;
	}

	internal static Material? Marker()
	{
		if (_markerMaterial != null && !_markerMaterial.WasCollected)
		{
			return _markerMaterial;
		}
		if (!Load())
		{
			return null;
		}
		Material obj = new Material(_marker)
		{
			name = "ForgeVisual marker",
			hideFlags = HideFlags.HideAndDontSave
		};
		_markerMaterial = obj;
		return obj;
	}

	internal static Material? Make(Texture texture, FxBlend blend, string name)
	{
		Shader particle = Particle;
		if (particle == null)
		{
			return null;
		}
		Material obj = new Material(particle)
		{
			name = name,
			mainTexture = texture,
			hideFlags = HideFlags.HideAndDontSave
		};
		Apply(obj, blend);
		return obj;
	}

	internal static void Apply(Material material, FxBlend blend)
	{
		bool flag = blend == FxBlend.Additive;
		material.SetFloat(Src, flag ? 1f : 5f);
		material.SetFloat(Dst, flag ? 1f : 10f);
		material.SetFloat(Additive, flag ? 1f : 0f);
	}

	internal static Material? SpriteMaterial(SpriteSheet sheet, FxBlend blend)
	{
		return sheet.Material(blend);
	}

	internal static Mesh Quad()
	{
		if (!(_quad != null) || _quad.WasCollected)
		{
			return _quad = Cell(1, 1, 0, "ForgeVisual quad");
		}
		return _quad;
	}

	internal static Mesh Cell(int columns, int rows, int index, string name)
	{
		float num = (float)(index % columns) / (float)columns;
		float x = num + 1f / (float)columns;
		float num2 = 1f - (float)(index / columns) / (float)rows;
		float y = num2 - 1f / (float)rows;
		Mesh mesh = new Mesh
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		mesh.vertices = new Il2CppStructArray<Vector3>(new Vector3[4]
		{
			new Vector3(-0.5f, -0.5f, 0f),
			new Vector3(0.5f, -0.5f, 0f),
			new Vector3(-0.5f, 0.5f, 0f),
			new Vector3(0.5f, 0.5f, 0f)
		});
		mesh.uv = new Il2CppStructArray<Vector2>(new Vector2[4]
		{
			new Vector2(num, y),
			new Vector2(x, y),
			new Vector2(num, num2),
			new Vector2(x, num2)
		});
		Color32 color = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		mesh.colors32 = new Il2CppStructArray<Color32>(new Color32[4] { color, color, color, color });
		mesh.triangles = new Il2CppStructArray<int>(new int[6] { 0, 2, 1, 2, 3, 1 });
		mesh.RecalculateBounds();
		return mesh;
	}

	internal static Texture2D SoftDot()
	{
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			name = VisualNames.Join("Forge", "soft-dot"),
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = (float)j / 63f * 2f - 1f;
				float num2 = (float)i / 63f * 2f - 1f;
				float num3 = Mathf.Clamp01(1f - Mathf.Sqrt(num * num + num2 * num2));
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, num3 * num3));
			}
		}
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	internal static Texture2D SoftLine()
	{
		Texture2D texture2D = new Texture2D(4, 64, TextureFormat.RGBA32, mipChain: false)
		{
			name = VisualNames.Join("Forge", "soft-line"),
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		for (int i = 0; i < 64; i++)
		{
			float num = Mathf.Clamp01(1f - Math.Abs((float)i / 63f * 2f - 1f));
			num = num * num * (3f - 2f * num);
			for (int j = 0; j < 4; j++)
			{
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, num));
			}
		}
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static bool Load()
	{
		if (Alive(_particle) && Alive(_marker) && Alive(_outline) && Alive(_procedural) && Alive(_toonForward) && Alive(_toonDeferred) && Alive(_toonOverlay) && Alive(_litCutout))
		{
			return true;
		}
		if (_tried)
		{
			if ((object)_particle != null)
			{
				Plugin.Logger.ErrorOnce("visual-forgevisual-shaders-lost", "ForgeVisual's shaders loaded but one of them has been unloaded since; its sprites, particles, ground marks, beams, outlines, toon and cut-out surfaces are no longer drawn.");
			}
			return false;
		}
		_tried = true;
		try
		{
			AssetBundle bundle = Assets.LoadBytes("HawChow.NativeSpectator.Core", "forgevisual-shaders", ShaderBundle.Read());
			if (bundle == null)
			{
				return false;
			}
			_particle = Get("Assets/ForgeVisualParticle.shader");
			_marker = Get("Assets/ForgeVisualMarker.shader");
			_outline = Get("Assets/ForgeVisualOutline.shader");
			_procedural = Get("Assets/ForgeVisualProcedural.shader");
			_toonForward = Get("Assets/ForgeVisualToonForward.shader");
			_toonDeferred = Get("Assets/ForgeVisualToonDeferred.shader");
			_toonOverlay = Get("Assets/ForgeVisualToonOverlay.shader");
			_litCutout = Get("Assets/ForgeVisualLitCutout.shader");
			Shader[] array = new Shader[8] { _particle, _marker, _outline, _procedural, _toonForward, _toonDeferred, _toonOverlay, _litCutout };
			if (Array.Exists(array, (Shader shader) => shader == null))
			{
				Forget();
				return false;
			}
			if (Array.Exists(array, (Shader shader) => !shader.isSupported))
			{
				Plugin.Logger.Error("visual-forgevisuals-shaders-are-not-supported", "ForgeVisual's shaders are not supported on this device; its sprites, particles, ground marks, beams, outlines, toon and cut-out surfaces are not drawn.");
				Forget();
				return false;
			}
			Plugin.Notice("visual-forgevisual-shaders-loaded source " + "003c36a5550377ce715b68021669ccd7883f77a6b8df4669318902442158a814".Substring(0, 12));
			return true;
			Shader? Get(string asset)
			{
				return Assets.Get<Shader>("HawChow.NativeSpectator.Core", bundle, asset);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("visual-forgevisuals-shaders-could-not-be-loaded", "ForgeVisual's shaders could not be loaded; its sprites, particles, ground marks, beams, outlines, toon and cut-out surfaces are not drawn: " + ex);
			Forget();
			return false;
		}
	}

	private static bool Alive(Shader? shader)
	{
		if (shader != null)
		{
			return !shader.WasCollected;
		}
		return false;
	}

	private static void Forget()
	{
		_particle = (_marker = (_outline = (_procedural = (_toonForward = (_toonDeferred = (_toonOverlay = (_litCutout = null)))))));
	}
}
