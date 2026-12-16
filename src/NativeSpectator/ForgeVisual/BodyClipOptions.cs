using System.Collections.Generic;

namespace ForgeVisual;

public sealed class BodyClipOptions
{
	public bool PauseIk { get; set; } = true;

	public bool FirstPersonHead { get; set; }

	public IReadOnlyList<string>? FirstPersonSkip { get; set; }

	public string? Label { get; set; }
}
