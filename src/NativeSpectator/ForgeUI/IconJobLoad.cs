using UnityEngine;

namespace ForgeUI;

internal static class IconJobLoad
{
	internal static void Begin(GearIconRendering.IconRenderJob job)
	{
		int length = job.datas.Length;
		IconRenderJobResult[] array = new IconRenderJobResult[length];
		for (int i = 0; i < length; i++)
		{
			array[i] = new IconRenderJobResult
			{
				gearID = job.gearToRender
			};
		}
		job.results = array;
		job.asyncLoadingStarted = true;
	}

	internal static void Complete(GearIconRendering.IconRenderJob job, GameObject model)
	{
		job.loadedGearGO = model;
		job.asyncLoadingDone = true;
	}
}
