using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeAudio;

internal sealed class CueDefinition
{
	internal string Name = "";

	internal LayerDefinition[] Layers = Array.Empty<LayerDefinition>();

	internal float Gain = 1f;

	internal float GainMin = 1f;

	internal float PitchMin = 1f;

	internal float PitchMax = 1f;

	internal bool Loop;

	internal int Priority = 100;

	internal int MaxVoices = 8;

	internal int MaxPerEmitter = 8;

	internal float MinInterval;

	internal bool Environment = true;

	internal string Bus = "";

	internal float MaxSeconds;

	internal Place SelfPlace;

	internal Place OtherPlace;

	internal SpaceDefinition Space = new SpaceDefinition();

	internal IEnumerable<string> Clips => Layers.SelectMany((LayerDefinition layer) => layer.Clips).Distinct<string>(StringComparer.OrdinalIgnoreCase);

	internal bool IsDirect
	{
		get
		{
			if (Layers.Length == 1 && Layers[0].IsPlain)
			{
				return MaxSeconds == 0f;
			}
			return false;
		}
	}
}
