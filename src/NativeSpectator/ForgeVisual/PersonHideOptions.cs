using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class PersonHideOptions
{
	public bool ThirdPerson { get; set; } = true;

	public bool FirstPerson { get; set; }

	public bool Held { get; set; } = true;

	public Func<Renderer, bool>? Keep { get; set; }

	public bool Look { get; set; }
}
