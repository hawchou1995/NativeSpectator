using UnityEngine;

namespace ForgeCore;

public static class NavMarkers
{
	public static bool Available
	{
		get
		{
			NavMarkerLayer navMarkerLayer = GuiManager.NavMarkerLayer;
			if (navMarkerLayer != null)
			{
				return !navMarkerLayer.WasCollected;
			}
			return false;
		}
	}

	public static NavMarkerLayer? Layer
	{
		get
		{
			NavMarkerLayer navMarkerLayer = GuiManager.NavMarkerLayer;
			if (navMarkerLayer == null || navMarkerLayer.WasCollected)
			{
				return null;
			}
			return navMarkerLayer;
		}
	}

	public static NavMarker? Place(NavMarkerOption options, GameObject tracking, string title, float destroyDelay = 0f)
	{
		NavMarker navMarker = Layer?.PlaceCustomMarker(options, tracking, title, destroyDelay);
		if (!(navMarker == null) && !navMarker.WasCollected)
		{
			return navMarker;
		}
		return null;
	}

	public static void Remove(NavMarker marker)
	{
		if (!marker.WasCollected)
		{
			Layer?.RemoveMarker(marker);
		}
	}
}
