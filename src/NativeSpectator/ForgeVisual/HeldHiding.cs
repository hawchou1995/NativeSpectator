using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public sealed class HeldHiding : IDisposable
{
	private readonly List<Renderer> _hidden;

	internal HeldHiding(List<Renderer> hidden)
	{
		_hidden = hidden;
	}

	public void Dispose()
	{
		HeldOff.ReleaseAll(_hidden);
	}
}
