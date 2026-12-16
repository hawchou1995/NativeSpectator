using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ImageTextures : IDisposable
{
	private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

	private readonly Dictionary<string, string> _failures = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly bool _surface;

	private readonly bool _keep;

	private readonly Dictionary<string, ImageJob> _queued = new Dictionary<string, ImageJob>(StringComparer.Ordinal);

	public ImageTextures(bool surface = false, bool keep = false)
	{
		_surface = surface;
		_keep = keep;
	}

	public bool TryGet(string key, byte[] png, int width, int height, out Texture2D? texture, out string code, out Exception? error, bool linear = false, bool normalMap = false)
	{
		code = "";
		error = null;
		string text = (normalMap ? (key + "|normal") : (linear ? (key + "|linear") : key));
		if (_failures.TryGetValue(text, out string value))
		{
			texture = null;
			code = value;
			return false;
		}
		if (_textures.TryGetValue(text, out texture))
		{
			return true;
		}
		string failure;
		if (Dds.IsDds(png))
		{
			Dds dds = Packed(png, width, height, linear, normalMap, out failure);
			texture = ((dds != null) ? Images.UploadRaw(png, 148, width, height, Format(dds), mipChain: true, !dds.Srgb, out failure) : null);
		}
		else
		{
			texture = Images.Decode(png, out failure, linear, _surface, _surface, Math.Max(width, height), width, height, normalMap);
		}
		texture = Adopt(text, texture, failure, width, height, out code, out error);
		return texture != null;
	}

	public bool Prepare(string key, byte[] png, int width, int height, bool linear = false, bool normalMap = false)
	{
		string slot = (normalMap ? (key + "|normal") : (linear ? (key + "|linear") : key));
		if (_textures.ContainsKey(slot) || _failures.ContainsKey(slot))
		{
			return true;
		}
		if (_queued.ContainsKey(slot))
		{
			return false;
		}
		if (!Dds.IsDds(png))
		{
			_queued[slot] = Images.Queue(png, Done, linear, _surface, Math.Max(width, height), normalMap);
		}
		else
		{
			string failure2;
			Dds dds = Packed(png, width, height, linear, normalMap, out failure2);
			if (dds == null)
			{
				Adopt(slot, null, failure2, width, height, out string _, out Exception _);
				return true;
			}
			_queued[slot] = Images.QueueRaw(png, 148, width, height, Format(dds), mipChain: true, !dds.Srgb, Done);
		}
		return false;
		void Done(Texture2D? texture, string failure)
		{
			_queued.Remove(slot);
			Adopt(slot, texture, failure, width, height, out string _, out Exception _);
		}
	}

	private static Dds? Packed(byte[] file, int width, int height, bool linear, bool normalMap, out string failure)
	{
		Dds dds = Dds.TryRead(file, linear || normalMap, normalMap, out failure);
		if (dds != null && (dds.Width != width || dds.Height != height))
		{
			failure = "the DDS is " + dds.Width + " x " + dds.Height + ", not " + width + " x " + height;
			return null;
		}
		return dds;
	}

	private static TextureFormat Format(Dds dds)
	{
		if (!dds.Alpha)
		{
			return TextureFormat.DXT1;
		}
		return TextureFormat.DXT5;
	}

	private Texture2D? Adopt(string slot, Texture2D? texture, string failure, int width, int height, out string code, out Exception? error)
	{
		code = "";
		error = null;
		if (texture == null || texture.width != width || texture.height != height)
		{
			if (texture != null)
			{
				UnityEngine.Object.Destroy(texture);
			}
			_failures[slot] = (code = "image-decode-failed");
			if (failure.Length != 0)
			{
				error = new InvalidOperationException(failure);
			}
			return null;
		}
		texture.name = "Forge image " + slot;
		texture.filterMode = ((!_surface) ? FilterMode.Bilinear : FilterMode.Trilinear);
		texture.wrapMode = ((!_surface) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
		if (_surface && texture.isReadable)
		{
			texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		}
		if (_keep)
		{
			Assets.Keep(texture);
		}
		_textures.Add(slot, texture);
		return texture;
	}

	public static Texture2D? Decode(byte[] image, out string failure, bool linear = false, bool normalMap = false, bool mipChain = false, bool compress = false, int maxSide = 8192)
	{
		return Images.Decode(image, out failure, linear, readable: false, mipChain, maxSide, 0, 0, normalMap, compress);
	}

	public void Dispose()
	{
		foreach (ImageJob value in _queued.Values)
		{
			value.Cancel();
		}
		_queued.Clear();
		foreach (Texture2D value2 in _textures.Values)
		{
			if (value2 != null)
			{
				UnityEngine.Object.Destroy(value2);
			}
		}
		_textures.Clear();
		_failures.Clear();
	}
}
