namespace ForgeUI;

internal static class WaypointMath
{
	public static bool Viewport(in ClipTransform clip, float x, float y, float z, out float viewportX, out float viewportY, out bool behind)
	{
		behind = false;
		if (clip.ToViewport(x, y, z, out viewportX, out viewportY))
		{
			return true;
		}
		if (!clip.ToViewportBehind(x, y, z, out viewportX, out viewportY))
		{
			return false;
		}
		behind = true;
		return true;
	}

	public static WaypointPlace Place(in ClipTransform clip, float x, float y, float z, float halfWidth, float halfHeight, float inset, float distance, float fadeStart, float fadeEnd, bool edgeArrow, out float hudX, out float hudY, out float angle, out float alpha)
	{
		hudX = (hudY = (angle = 0f));
		alpha = 0f;
		if (halfWidth <= 0f || halfHeight <= 0f || !Viewport(in clip, x, y, z, out var viewportX, out var viewportY, out var behind))
		{
			return WaypointPlace.Hidden;
		}
		alpha = ((distance >= 0f && fadeEnd > 0f) ? GaugeMath.DistanceFade(distance, fadeStart, fadeEnd) : 1f);
		if (alpha <= 0.003f)
		{
			return WaypointPlace.Hidden;
		}
		var (x2, y2) = ScreenMath.ViewportToHud(viewportX, viewportY, halfWidth, halfHeight);
		if (ScreenMath.EdgeMarker(x2, y2, behind, halfWidth, halfHeight, inset, out hudX, out hudY, out angle))
		{
			return WaypointPlace.OnScreen;
		}
		if (!edgeArrow)
		{
			return WaypointPlace.Hidden;
		}
		return WaypointPlace.Edge;
	}
}
