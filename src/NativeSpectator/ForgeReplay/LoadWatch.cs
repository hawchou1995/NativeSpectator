namespace ForgeReplay;

internal sealed class LoadWatch
{
	internal const double SlowMs = 60000.0;

	private bool _loading;

	private bool _limitWritten;

	private double _buildingAtMs = -1.0;

	internal bool Loading => _loading;

	internal void Start()
	{
		_loading = true;
		_limitWritten = false;
		_buildingAtMs = -1.0;
	}

	internal void BuildStarted(double nowMs)
	{
		if (_loading)
		{
			_buildingAtMs = nowMs;
		}
	}

	internal LoadReport? Tick(double nowMs)
	{
		if (!_loading || _limitWritten || nowMs < 60000.0)
		{
			return null;
		}
		_limitWritten = true;
		return new LoadReport(LoadReportKind.StillLoading, nowMs, _buildingAtMs);
	}

	internal LoadReport? Entered(double nowMs)
	{
		if (!_loading)
		{
			return null;
		}
		_loading = false;
		if (!(nowMs >= 60000.0))
		{
			return null;
		}
		return new LoadReport(LoadReportKind.EnteredSlow, nowMs, _buildingAtMs);
	}

	internal LoadReport? Failed(double nowMs)
	{
		if (!_loading)
		{
			return null;
		}
		_loading = false;
		return new LoadReport(LoadReportKind.Failed, nowMs, _buildingAtMs);
	}
}
