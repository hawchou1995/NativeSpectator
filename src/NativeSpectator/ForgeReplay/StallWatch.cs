using System.Threading;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class StallWatch
{
	private const int StallSeconds = 10;

	private static volatile string _step = "";

	private static volatile int _beats;

	private static volatile int _frame;

	private static volatile bool _paused;

	private static readonly object Gate = new object();

	private static Thread? _thread;

	internal static void Step(string step, bool paused)
	{
		if (_thread != null)
		{
			_step = step;
			_frame = Frame.Count;
			_paused = paused;
			_beats++;
		}
	}

	internal static void Begin()
	{
		lock (Gate)
		{
			if (_thread == null)
			{
				_thread = new Thread(Watch)
				{
					IsBackground = true,
					Name = "ForgeReplay stall watch"
				};
				Step("opening", paused: false);
				_thread.Start();
			}
		}
	}

	internal static void End()
	{
		lock (Gate)
		{
			_thread = null;
			Monitor.PulseAll(Gate);
		}
	}

	private static void Watch()
	{
		int num = -1;
		int num2 = 0;
		bool flag = false;
		while (true)
		{
			lock (Gate)
			{
				if (_thread != Thread.CurrentThread || Monitor.Wait(Gate, 1000))
				{
					break;
				}
			}
			int beats = _beats;
			if (beats != num)
			{
				if (flag)
				{
					Plugin.Logger.Error("replay-main-thread-stalled", "the main thread moved on after " + num2 + " s.");
				}
				num = beats;
				num2 = 0;
				flag = false;
			}
			else if (!(++num2 < 10 || flag))
			{
				flag = true;
				Plugin.Logger.Error("replay-main-thread-stalled", "the game's main thread has not reached the replay's next step for " + num2 + " s; last step '" + _step + "' at frame " + _frame + (_paused ? ", paused." : ", playing."));
			}
		}
	}
}
