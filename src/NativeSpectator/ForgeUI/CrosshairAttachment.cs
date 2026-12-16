using UnityEngine;

namespace ForgeUI;

public sealed class CrosshairAttachment
{
	internal bool HasMark;

	internal Vector3 MarkAt;

	internal bool MarkOk;

	internal float Shown;

	public string Id { get; }

	public bool Visible { get; set; }

	public float Radius { get; set; } = 34f;

	public int Ticks { get; set; } = 4;

	public float TickLength { get; set; } = 8f;

	public bool Ring { get; set; } = true;

	public bool Dot { get; set; }

	public float Tighten { get; set; }

	public bool HideWhileAiming { get; set; }

	public Color Colour { get; set; } = UIKitColors.Text;

	internal CrosshairAttachment(string id)
	{
		Id = id;
	}

	public void Mark(Vector3 world, bool ok)
	{
		HasMark = true;
		MarkAt = world;
		MarkOk = ok;
	}

	public void ClearMark()
	{
		HasMark = false;
	}

	public void Remove()
	{
		CrosshairAttachments.Remove(this);
	}
}
