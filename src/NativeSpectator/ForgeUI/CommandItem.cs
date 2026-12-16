using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class CommandItem
{
	public string Name { get; }

	public IReadOnlyList<ArrowDirection> Code { get; }

	public Color Accent { get; }

	public int Uses { get; set; } = -1;

	public int CooldownSeconds { get; private set; }

	public float CooldownProgress { get; private set; }

	public CommandState State => new CommandState(Uses, CooldownSeconds);

	public CommandItem(string name, IReadOnlyList<ArrowDirection> code, Color accent)
	{
		Name = name ?? throw new ArgumentNullException("name");
		Code = code ?? throw new ArgumentNullException("code");
		Accent = accent;
	}

	public void SetCooldown(double remaining, double total)
	{
		if (!(remaining > 0.0))
		{
			CooldownSeconds = 0;
			CooldownProgress = 0f;
		}
		else
		{
			CooldownSeconds = (int)Math.Ceiling(remaining);
			CooldownProgress = ((total > 0.0) ? (1f - CooldownMath.Remaining01((float)remaining, (float)total)) : 0f);
		}
	}
}
