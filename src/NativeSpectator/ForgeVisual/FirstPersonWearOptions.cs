using System;
using System.Collections.Generic;

namespace ForgeVisual;

public sealed class FirstPersonWearOptions
{
	public IReadOnlyList<WearBone> Bones { get; set; } = Array.Empty<WearBone>();

	public BodyParts Hide { get; set; } = BodyParts.Head | BodyParts.Torso | BodyParts.Legs;

	public IReadOnlyCollection<string>? FollowParent { get; set; }

	public bool Descendants { get; set; }

	public IReadOnlyCollection<int>? LeaveOut { get; set; }

	public string? Label { get; set; }
}
