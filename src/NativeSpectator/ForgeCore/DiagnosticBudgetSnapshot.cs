namespace ForgeCore;

public readonly record struct DiagnosticBudgetSnapshot(long Frame, long LimitTicks, long MeasuredTicks, long MaximumFrameTicks, long MaximumStepTicks, long Dropped, long OverrunFrames, long BudgetHits)
{
	public bool Incomplete
	{
		get
		{
			if (Dropped == 0L)
			{
				return OverrunFrames != 0;
			}
			return true;
		}
	}
}
