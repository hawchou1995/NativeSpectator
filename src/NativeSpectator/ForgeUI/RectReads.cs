using UnityEngine;

namespace ForgeUI;

internal static class RectReads
{
	internal static float Width(this Rect r)
	{
		return r.m_Width;
	}

	internal static float Height(this Rect r)
	{
		return r.m_Height;
	}

	internal static float XMin(this Rect r)
	{
		return r.m_XMin;
	}

	internal static float YMin(this Rect r)
	{
		return r.m_YMin;
	}

	internal static float XMax(this Rect r)
	{
		return r.m_XMin + r.m_Width;
	}

	internal static float YMax(this Rect r)
	{
		return r.m_YMin + r.m_Height;
	}

	internal static float CenterX(this Rect r)
	{
		return r.m_XMin + r.m_Width * 0.5f;
	}

	internal static float CenterY(this Rect r)
	{
		return r.m_YMin + r.m_Height * 0.5f;
	}
}
