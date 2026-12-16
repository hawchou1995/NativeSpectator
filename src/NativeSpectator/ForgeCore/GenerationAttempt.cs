using System;

namespace ForgeCore;

public static class GenerationAttempt
{
	private static Func<GenerationAttemptTiming>? _clock;

	private static Action<int, string, string, int>? _boundary;

	public static GenerationAttemptTiming Timing => _clock?.Invoke() ?? default(GenerationAttemptTiming);

	public static void Bind(Func<GenerationAttemptTiming>? clock, Action<int, string, string, int>? boundary)
	{
		_clock = clock;
		_boundary = boundary;
	}

	public static void MarkBoundary(int generation, string phase, string origin, int calls = 1)
	{
		_boundary?.Invoke(generation, phase, origin, calls);
	}
}
