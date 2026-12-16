using System;
using System.Threading.Tasks;
using UnityEngine;

namespace ForgeCore;

public sealed class ImageJob
{
	internal readonly byte[] Image;

	internal readonly bool Linear;

	internal readonly bool MipChain;

	internal readonly bool NormalMap;

	internal readonly bool Compress;

	internal readonly int MaxSide;

	internal Texture2D? Texture;

	internal bool Raw;

	internal Action? Step;

	internal int Offset;

	internal int Width;

	internal int Height;

	internal TextureFormat Format;

	internal Task<byte[]?>? Pixels;

	internal int PixelWidth;

	internal int PixelHeight;

	private readonly Action<Texture2D?, string> _done;

	public bool Cancelled { get; private set; }

	public bool Done { get; private set; }

	internal ImageJob(byte[] image, Action<Texture2D?, string> done, bool linear, bool mipChain, int maxSide, bool normalMap, bool compress)
	{
		Image = image;
		_done = done;
		Linear = linear;
		MipChain = mipChain;
		MaxSide = maxSide;
		NormalMap = normalMap;
		Compress = compress;
	}

	public void Cancel()
	{
		if (!Done)
		{
			Cancelled = true;
		}
	}

	internal void Finish(string failure)
	{
		Done = true;
		Texture2D texture = Texture;
		Texture = null;
		_done(texture, failure);
	}
}
