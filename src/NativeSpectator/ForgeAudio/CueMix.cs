using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ForgeAudio;

internal static class CueMix
{
	internal const double MaxMixSeconds = 60.0;

	internal const float CapFadeRatio = 0.12f;

	internal const float CapFadeMin = 0.04f;

	internal const float CapFadeMax = 0.15f;

	internal static MixProfile[] Profiles(CueDefinition cue)
	{
		SortedSet<float> sortedSet = new SortedSet<float> { 0f };
		LayerDefinition[] layers = cue.Layers;
		foreach (LayerDefinition layerDefinition in layers)
		{
			if (layerDefinition.DistanceMin > 0f)
			{
				sortedSet.Add(layerDefinition.DistanceMin);
			}
			if (float.IsFinite(layerDefinition.DistanceMax))
			{
				sortedSet.Add(layerDefinition.DistanceMax);
			}
		}
		float[] array = sortedSet.ToArray();
		List<MixProfile> list = new List<MixProfile>();
		for (int j = 0; j < array.Length; j++)
		{
			int num = 0;
			for (int k = 0; k < cue.Layers.Length; k++)
			{
				if (cue.Layers[k].DistanceMin <= array[j] && array[j] < cue.Layers[k].DistanceMax)
				{
					num |= 1 << k;
				}
			}
			float max = ((j + 1 < array.Length) ? array[j + 1] : float.PositiveInfinity);
			if (list.Count > 0)
			{
				if (list[list.Count - 1].Mask == num)
				{
					list[list.Count - 1] = list[list.Count - 1]with
					{
						Max = max
					};
					continue;
				}
			}
			list.Add(new MixProfile(array[j], max, num));
		}
		return list.ToArray();
	}

	internal static int ProfileAt(MixProfile[] profiles, float distance)
	{
		for (int i = 0; i < profiles.Length; i++)
		{
			if (distance < profiles[i].Max)
			{
				return i;
			}
		}
		return profiles.Length - 1;
	}

	internal static int Variants(CueDefinition cue)
	{
		return cue.Layers.Max((LayerDefinition layer) => layer.Clips.Length);
	}

	internal static float LayerPitch(CueDefinition cue, LayerDefinition layer, int variant, int layerIndex)
	{
		if (layer.PitchMin != layer.PitchMax)
		{
			return layer.PitchMin + (layer.PitchMax - layer.PitchMin) * Unit(cue.Name, variant, layerIndex);
		}
		return layer.PitchMin;
	}

	private static float Unit(string name, int variant, int layer)
	{
		uint num = 2166136261u;
		foreach (char c in name)
		{
			num = (num ^ c) * 16777619;
		}
		num = (num ^ (uint)variant) * 16777619;
		num = (num ^ (uint)layer) * 16777619;
		num ^= num >> 15;
		num *= 2246822519u;
		num ^= num >> 13;
		return (float)(num & 0xFFFFFFu) / 16777216f;
	}

	internal static MixedAudio? Render(CueDefinition cue, MixProfile profile, int variant, Func<string, DecodedAudio> source)
	{
		Func<string, DecodedAudio> source2 = source;
		if (profile.Silent)
		{
			return null;
		}
		int sampleRate = source2(cue.Layers[0].Clips[0]).SampleRate;
		int num = ((!cue.Clips.Any((string file) => source2(file).Channels > 1)) ? 1 : 2);
		List<(int, float[])> list = new List<(int, float[])>();
		long num2 = 0L;
		long num3 = ((cue.MaxSeconds > 0f) ? ((long)Math.Round(cue.MaxSeconds * (float)sampleRate)) : ((long)(60.0 * (double)sampleRate) + 1));
		bool flag = false;
		for (int i = 0; i < cue.Layers.Length; i++)
		{
			if ((profile.Mask & (1 << i)) != 0)
			{
				LayerDefinition layerDefinition = cue.Layers[i];
				int num4 = (int)Math.Round((double)(layerDefinition.OffsetMs * (float)sampleRate) / 1000.0);
				long fullLength;
				float[] item = RenderLayer(cue, layerDefinition, i, variant, source2(layerDefinition.Clips[variant % layerDefinition.Clips.Length]), sampleRate, num, Math.Max(0L, num3 - num4), out fullLength);
				list.Add((num4, item));
				num2 = Math.Max(num2, num4 + fullLength);
				flag = flag || num4 + fullLength > num3;
			}
		}
		if (cue.MaxSeconds > 0f)
		{
			num2 = Math.Min(num2, num3);
		}
		if (num2 <= 0 || (double)num2 > 60.0 * (double)sampleRate)
		{
			throw new InvalidDataException("the mix is empty or longer than " + 60.0 + " seconds.");
		}
		float[] array = new float[num2 * num];
		foreach (var item4 in list)
		{
			int item2 = item4.Item1;
			float[] item3 = item4.Item2;
			int num5 = (int)Math.Min(item3.Length, (num2 - item2) * num);
			for (int j = 0; j < num5; j++)
			{
				array[item2 * num + j] += item3[j];
			}
		}
		if (cue.MaxSeconds > 0f && flag)
		{
			int num6 = (int)Math.Min(num2 / 2, Math.Round(Math.Clamp(cue.MaxSeconds * 0.12f, 0.04f, 0.15f) * (float)sampleRate));
			for (int k = 0; k < num6; k++)
			{
				float num7 = (float)(num6 - 1 - k) / (float)Math.Max(1, num6 - 1);
				for (int l = 0; l < num; l++)
				{
					array[(num2 - num6 + k) * num + l] *= num7;
				}
			}
		}
		for (int m = 0; m < array.Length; m++)
		{
			array[m] = Math.Clamp(array[m], -1f, 1f);
		}
		return new MixedAudio(array, num, sampleRate);
	}

	private static float[] RenderLayer(CueDefinition cue, LayerDefinition layer, int index, int variant, DecodedAudio clip, int rate, int channels, long room, out long fullLength)
	{
		int frames = clip.Frames;
		int num = Math.Min(frames, (int)Math.Round(layer.RangeStart * (float)clip.SampleRate));
		int num2 = ((layer.RangeEnd < 0f) ? frames : Math.Min(frames, (int)Math.Round(layer.RangeEnd * (float)clip.SampleRate)));
		if (num >= num2)
		{
			throw new InvalidDataException("layer range is outside the clip (" + ((double)frames / (double)clip.SampleRate).ToString("F3", CultureInfo.InvariantCulture) + " s long).");
		}
		double num3 = (double)clip.SampleRate / (double)rate * (double)LayerPitch(cue, layer, variant, index);
		long num4 = (fullLength = (long)Math.Floor((double)(num2 - num - 1) / num3) + 1);
		int num5 = (int)Math.Min(num4, room);
		float[] array = new float[num5 * channels];
		for (int i = 0; i < num5; i++)
		{
			double num6 = (double)num + (double)i * num3;
			int num7 = (int)num6;
			float num8 = (float)(num6 - (double)num7);
			int num9 = Math.Min(num7 + 1, num2 - 1);
			for (int j = 0; j < channels; j++)
			{
				int num10 = ((clip.Channels != 1) ? j : 0);
				float num11 = clip.Samples[num7 * clip.Channels + num10];
				float num12 = clip.Samples[num9 * clip.Channels + num10];
				array[i * channels + j] = num11 + (num12 - num11) * num8;
			}
		}
		if (layer.LowpassHz > 0f)
		{
			float num13 = (float)Math.Exp(Math.PI * -2.0 * (double)layer.LowpassHz / (double)rate);
			for (int k = 0; k < channels; k++)
			{
				float num14 = 0f;
				float num15 = 0f;
				for (int l = 0; l < num5; l++)
				{
					num14 = array[l * channels + k] * (1f - num13) + num14 * num13;
					num15 = (array[l * channels + k] = num14 * (1f - num13) + num15 * num13);
				}
			}
		}
		int num16 = (int)Math.Min(num4, (long)Math.Round((double)(layer.FadeInMs * (float)rate) / 1000.0));
		int num17 = (int)Math.Min(num4, (long)Math.Round((double)(layer.FadeOutMs * (float)rate) / 1000.0));
		for (int m = 0; m < num5; m++)
		{
			float num18 = layer.Gain;
			if (m < num16)
			{
				num18 *= (float)m / (float)Math.Max(1, num16);
			}
			long num19 = num4 - 1 - m;
			if (num19 < num17)
			{
				num18 *= (float)num19 / (float)Math.Max(1, num17);
			}
			if (num18 != 1f)
			{
				for (int n = 0; n < channels; n++)
				{
					array[m * channels + n] *= num18;
				}
			}
		}
		return array;
	}

	internal static bool Fits(long used, MixedAudio mix, long limit)
	{
		return used + 2L * (long)mix.Samples.Length * 4 <= limit;
	}

	internal static float Loudness(CueDefinition cue, float busGain, float distance)
	{
		return cue.Gain * busGain * cue.Space.Attenuation(distance);
	}
}
