using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeCore;

public static class Images
{
	public const double FrameBudgetMs = 4.0;

	private static readonly Queue<ImageJob> Jobs = new Queue<ImageJob>();

	private static readonly Stopwatch Watch = new Stopwatch();

	private static bool _pumping;

	public static ImageJob Queue(byte[] image, Action<Texture2D?, string> done, bool linear = false, bool mipChain = false, int maxSide = 8192, bool normalMap = false, bool compress = false)
	{
		return Enqueue(new ImageJob(image, done, linear, mipChain, maxSide, normalMap, compress));
	}

	public static ImageJob QueueRaw(byte[] data, int offset, int width, int height, TextureFormat format, bool mipChain, bool linear, Action<Texture2D?, string> done)
	{
		return Enqueue(new ImageJob(data, done, linear, mipChain, 0, normalMap: false, compress: false)
		{
			Raw = true,
			Offset = offset,
			Width = width,
			Height = height,
			Format = format
		});
	}

	public static ImageJob QueueStep(Action step, Action<string> done)
	{
		Action<string> done2 = done;
		return Enqueue(new ImageJob(Array.Empty<byte>(), delegate(Texture2D? _, string failure)
		{
			done2(failure);
		}, linear: false, mipChain: false, 0, normalMap: false, compress: false)
		{
			Step = step
		});
	}

	private static ImageJob Enqueue(ImageJob job)
	{
		ImageJob job2 = job;
		if (!job2.Raw && job2.Step == null)
		{
			job2.Pixels = Task.Run(() => Pixels(job2));
		}
		Jobs.Enqueue(job2);
		if (!_pumping)
		{
			_pumping = true;
			Frame.OnUpdate("HawChow.NativeSpectator.Core", Pump);
		}
		return job2;
	}

	private static void Pump()
	{
		if (Jobs.Count == 0)
		{
			return;
		}
		Watch.Restart();
		do
		{
			ImageJob imageJob = Jobs.Peek();
			if (imageJob.Cancelled)
			{
				Jobs.Dequeue();
				if (imageJob.Texture != null)
				{
					UnityEngine.Object.Destroy(imageJob.Texture);
				}
				continue;
			}
			if (imageJob.Raw)
			{
				Jobs.Dequeue();
				imageJob.Texture = Upload(imageJob, out string failure);
				imageJob.Finish(failure);
				continue;
			}
			if (imageJob.Step != null)
			{
				Jobs.Dequeue();
				string failure2 = "";
				try
				{
					imageJob.Step();
				}
				catch (Exception ex)
				{
					failure2 = ex.ToString();
				}
				imageJob.Finish(failure2);
				continue;
			}
			if (!(imageJob.Texture == null))
			{
				goto IL_0185;
			}
			if (imageJob.Pixels.IsCompleted)
			{
				string failure3 = "";
				byte[] result = imageJob.Pixels.Result;
				imageJob.Texture = ((result != null) ? Upload(result, imageJob.PixelWidth, imageJob.PixelHeight, imageJob.Linear || imageJob.NormalMap, imageJob.MipChain, imageJob.Compress) : Read(imageJob.Image, out failure3, imageJob.Linear, readable: false, imageJob.MipChain, imageJob.MaxSide, 0, 0, imageJob.NormalMap, imageJob.Compress));
				if (imageJob.Texture == null)
				{
					Jobs.Dequeue();
					imageJob.Finish(failure3);
				}
				else if (!imageJob.Compress)
				{
					goto IL_0185;
				}
				continue;
			}
			break;
			IL_0185:
			Jobs.Dequeue();
			Finish(imageJob.Texture, readable: false, imageJob.NormalMap, imageJob.Compress);
			imageJob.Finish("");
		}
		while (Jobs.Count > 0 && Watch.Elapsed.TotalMilliseconds < 4.0);
	}

	internal static Texture2D? Decode(byte[] image, out string failure, bool linear = false, bool readable = false, bool mipChain = false, int maxSide = 8192, int width = 0, int height = 0, bool normalMap = false, bool compress = false)
	{
		Texture2D texture2D = Read(image, out failure, linear, readable, mipChain, maxSide, width, height, normalMap, compress);
		if (texture2D != null)
		{
			Finish(texture2D, readable, normalMap, compress);
		}
		return texture2D;
	}

	private static Texture2D? Read(byte[] image, out string failure, bool linear, bool readable, bool mipChain, int maxSide, int width, int height, bool normalMap, bool compress)
	{
		failure = "";
		if (!Png.TrySize(image, out var width2, out var height2) && !Png.TryJpegSize(image, out width2, out height2))
		{
			failure = "the file is not a PNG or JPEG";
			return null;
		}
		if (width2 > maxSide || height2 > maxSide)
		{
			failure = "the picture is larger than " + maxSide + " pixels on a side";
			return null;
		}
		if (width != 0 && (width2 != width || height2 != height))
		{
			failure = "the picture is not " + width + " x " + height;
			return null;
		}
		bool flag = readable || normalMap || compress;
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain && !normalMap, linear || normalMap);
		Il2CppStructArray<byte> il2CppStructArray = new Il2CppStructArray<byte>(image);
		try
		{
			if (!texture2D.LoadImage(il2CppStructArray, !flag))
			{
				failure = "the game could not decode the picture";
				UnityEngine.Object.Destroy(texture2D);
				return null;
			}
		}
		catch (Exception ex)
		{
			failure = "the game could not decode the picture: " + ex;
			UnityEngine.Object.Destroy(texture2D);
			return null;
		}
		finally
		{
			GC.KeepAlive(il2CppStructArray);
		}
		if (!normalMap)
		{
			return texture2D;
		}
		Il2CppStructArray<Color32> pixels = texture2D.GetPixels32();
		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 color = pixels[i];
			pixels[i] = new Color32(byte.MaxValue, color.g, byte.MaxValue, color.r);
		}
		Texture2D texture2D2 = new Texture2D(texture2D.width, texture2D.height, TextureFormat.RGBA32, mipChain, linear: true);
		texture2D2.SetPixels32(pixels);
		texture2D2.Apply(mipChain, makeNoLongerReadable: false);
		UnityEngine.Object.Destroy(texture2D);
		return texture2D2;
	}

	private static Texture2D? Upload(ImageJob job, out string failure)
	{
		return UploadRaw(job.Image, job.Offset, job.Width, job.Height, job.Format, job.MipChain, job.Linear, out failure);
	}

	internal unsafe static Texture2D? UploadRaw(byte[] data, int offset, int width, int height, TextureFormat format, bool mipChain, bool linear, out string failure)
	{
		failure = "";
		if ((uint)offset > (uint)data.Length)
		{
			failure = "the offset " + offset + " is outside the " + data.Length + " bytes of data";
			return null;
		}
		Texture2D texture2D = new Texture2D(width, height, format, mipChain, linear);
		try
		{
			fixed (byte* ptr = data)
			{
				texture2D.LoadRawTextureData((IntPtr)(ptr + offset), data.Length - offset);
			}
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return texture2D;
		}
		catch (Exception ex)
		{
			failure = "the game refused the texture data: " + ex.Message;
			UnityEngine.Object.Destroy(texture2D);
			return null;
		}
	}

	private static void Finish(Texture2D texture, bool readable, bool normalMap, bool compress)
	{
		if (compress && texture.width % 4 == 0 && texture.height % 4 == 0)
		{
			texture.Compress(highQuality: true);
		}
		if ((normalMap || compress) && !readable && texture.isReadable)
		{
			texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		}
	}

	private static byte[]? Pixels(ImageJob job)
	{
		try
		{
			if (!Png.TryDecode(job.Image, job.MaxSide, out int width, out int height, out byte[] rgba))
			{
				return null;
			}
			if (job.NormalMap)
			{
				for (int i = 0; i < rgba.Length; i += 4)
				{
					ref byte reference = ref rgba[i];
					ref byte reference2 = ref rgba[i + 2];
					ref byte reference3 = ref rgba[i + 3];
					byte b = rgba[i];
					reference = byte.MaxValue;
					reference2 = byte.MaxValue;
					reference3 = b;
				}
			}
			long num = 0L;
			int num2 = width;
			int num3 = height;
			while (true)
			{
				num += (long)num2 * (long)num3 * 4;
				if (!job.MipChain || (num2 == 1 && num3 == 1))
				{
					break;
				}
				num2 = Math.Max(1, num2 / 2);
				num3 = Math.Max(1, num3 / 2);
			}
			byte[] array = new byte[num];
			int j = 0;
			int num4 = width * 4;
			for (; j < height; j++)
			{
				Buffer.BlockCopy(rgba, (height - 1 - j) * num4, array, j * num4, num4);
			}
			int num5 = width;
			int num6 = height;
			int num7 = 0;
			while (job.MipChain && (num5 > 1 || num6 > 1))
			{
				int num8 = Math.Max(1, num5 / 2);
				int num9 = Math.Max(1, num6 / 2);
				int num10 = num7 + num5 * num6 * 4;
				for (int k = 0; k < num9; k++)
				{
					for (int l = 0; l < num8; l++)
					{
						int num11 = Math.Min(l * 2, num5 - 1);
						int num12 = Math.Min(l * 2 + 1, num5 - 1);
						int num13 = Math.Min(k * 2, num6 - 1);
						int num14 = Math.Min(k * 2 + 1, num6 - 1);
						for (int m = 0; m < 4; m++)
						{
							array[num10 + (k * num8 + l) * 4 + m] = (byte)((array[num7 + (num13 * num5 + num11) * 4 + m] + array[num7 + (num13 * num5 + num12) * 4 + m] + array[num7 + (num14 * num5 + num11) * 4 + m] + array[num7 + (num14 * num5 + num12) * 4 + m] + 2) / 4);
						}
					}
				}
				num6 = num9;
				num5 = num8;
				num7 = num10;
			}
			job.PixelWidth = width;
			job.PixelHeight = height;
			return array;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private unsafe static Texture2D Upload(byte[] pixels, int width, int height, bool linear, bool mipChain, bool keepReadable)
	{
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain, linear);
		fixed (byte* ptr = pixels)
		{
			texture2D.LoadRawTextureData((IntPtr)ptr, pixels.Length);
		}
		texture2D.Apply(updateMipmaps: false, !keepReadable);
		return texture2D;
	}
}
