using CellMenu;
using UnityEngine;

namespace ForgeUI;

internal static class PagePan
{
	internal static Vector3 Offset(CM_PageBase? page, Transform piece)
	{
		RectTransform rectTransform = page?.m_movingContentHolder;
		Transform parent = piece.parent;
		if (page == null || rectTransform == null || parent == null || rectTransform.parent == null || !piece.IsChildOf(rectTransform))
		{
			return Vector3.zero;
		}
		Vector2 localHolderOffset = page.m_localHolderOffset;
		Vector3 vector = rectTransform.parent.TransformVector(new Vector3(localHolderOffset.x, localHolderOffset.y, 0f));
		Vector3 vector2 = parent.InverseTransformVector(vector);
		return new Vector3(vector2.x, vector2.y, 0f);
	}
}
