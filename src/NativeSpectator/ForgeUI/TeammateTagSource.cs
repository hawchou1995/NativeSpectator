using System;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

public sealed class TeammateTagSource
{
	private readonly Func<SNet_Player, TeammateTag> _read;

	public TeammateTagPlace Place { get; }

	public string Id { get; }

	public bool Enabled { get; set; } = true;

	public Color Colour { get; set; } = UIKitColors.Faded(UIKitColors.Cyan, 0.85f);

	internal TeammateTagSource(string id, Func<SNet_Player, TeammateTag> read, TeammateTagPlace place)
	{
		Id = id;
		_read = read;
		Place = place;
	}

	public void Remove()
	{
		TeammateTags.Remove(this);
	}

	internal bool Read(SNet_Player player, out TeammateTag tag)
	{
		tag = default(TeammateTag);
		if (!Enabled)
		{
			return false;
		}
		try
		{
			tag = _read(player);
		}
		catch (Exception ex)
		{
			Enabled = false;
			Plugin.Error("ui-teammate-tag-failed-turned-off", "Teammate tag '" + Id + "' failed and is turned off: " + ex);
			return false;
		}
		return !tag.IsEmpty;
	}
}
