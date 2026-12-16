using System;

namespace ForgeCore;

public struct DiagnosticReservation : IDisposable
{
	private DiagnosticCpuBudget? budget;

	private readonly long id;

	private readonly long parent;

	private readonly long started;

	public bool CanContinue => budget?.CanContinue ?? false;

	internal DiagnosticReservation(DiagnosticCpuBudget budget, long id, long parent, long started)
	{
		this.budget = budget;
		this.id = id;
		this.parent = parent;
		this.started = started;
	}

	public void Charge()
	{
		budget?.Charge(id, started, parent, release: false);
	}

	public void Dispose()
	{
		budget?.Charge(id, started, parent, release: true);
		budget = null;
	}
}
