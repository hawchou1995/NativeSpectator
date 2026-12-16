using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ForgeCore;

public sealed class DiagnosticCpuBudget
{
	private readonly object gate = new object();

	private readonly Func<long> clock;

	private readonly int thread = Environment.CurrentManagedThreadId;

	private readonly long limit;

	private Func<long>? nativeFrame;

	private long frame = long.MinValue;

	private long spent;

	private long checkpoint;

	private long sequence;

	private long current;

	private long total;

	private long maximumFrame;

	private long maximumStep;

	private long dropped;

	private long overruns;

	private long hits;

	private bool overrun;

	private bool hit;

	private string currentOwner = "";

	private string stepOwner = "";

	private readonly Stack<string> ownerStack = new Stack<string>();

	private readonly Dictionary<string, long> owners = new Dictionary<string, long>();

	private static readonly ConcurrentDictionary<(string File, string Member), string> OwnerLabels = new ConcurrentDictionary<(string, string), string>();

	public static DiagnosticCpuBudget Shared { get; } = new DiagnosticCpuBudget(Stopwatch.GetTimestamp, Math.Max(1L, Stopwatch.Frequency / 500));

	public bool CanContinue
	{
		get
		{
			lock (gate)
			{
				RefreshFrame();
				if (Used() >= limit)
				{
					Hit();
					return false;
				}
				return Environment.CurrentManagedThreadId == thread;
			}
		}
	}

	public bool HasCooperativeTime
	{
		get
		{
			lock (gate)
			{
				RefreshFrame();
				return Environment.CurrentManagedThreadId == thread && Used() < limit - limit * 3 / 8;
			}
		}
	}

	public string MaximumStepOwner
	{
		get
		{
			lock (gate)
			{
				return stepOwner;
			}
		}
	}

	public DiagnosticBudgetSnapshot Snapshot
	{
		get
		{
			lock (gate)
			{
				return new DiagnosticBudgetSnapshot(frame, limit, total, maximumFrame, maximumStep, dropped, overruns, hits);
			}
		}
	}

	public DiagnosticCpuBudget(Func<long> clock, long limitTicks)
	{
		this.clock = clock ?? throw new ArgumentNullException("clock");
		if (limitTicks <= 0)
		{
			throw new ArgumentOutOfRangeException("limitTicks");
		}
		limit = limitTicks;
	}

	public void SetFrameSource(Func<long> readFrame)
	{
		nativeFrame = readFrame;
	}

	private void RefreshFrame()
	{
		if (nativeFrame != null && Environment.CurrentManagedThreadId == thread && current == 0L)
		{
			BeginFrame(nativeFrame());
		}
	}

	public void BeginFrame(long nativeFrame)
	{
		if (Environment.CurrentManagedThreadId != thread)
		{
			return;
		}
		lock (gate)
		{
			if (nativeFrame > frame && current == 0L)
			{
				frame = nativeFrame;
				spent = 0L;
				overrun = (hit = false);
			}
		}
	}

	private long Used()
	{
		return spent + ((current == 0L) ? 0 : Math.Max(0L, clock() - checkpoint));
	}

	public bool TryReserve(out DiagnosticReservation reservation, [CallerFilePath] string file = "", [CallerMemberName] string member = "")
	{
		return TryReserveFor(Owner(file, member), out reservation);
	}

	public bool TryReserveFor(string owner, out DiagnosticReservation reservation)
	{
		lock (gate)
		{
			RefreshFrame();
			if (Environment.CurrentManagedThreadId != thread || Used() >= limit)
			{
				Hit();
				dropped++;
				reservation = default(DiagnosticReservation);
				return false;
			}
			reservation = Reserve(owner);
			return true;
		}
	}

	public DiagnosticReservation MeasureRequired([CallerFilePath] string file = "", [CallerMemberName] string member = "")
	{
		lock (gate)
		{
			RefreshFrame();
			if (Environment.CurrentManagedThreadId != thread)
			{
				dropped++;
				return default(DiagnosticReservation);
			}
			if (Used() >= limit)
			{
				Hit();
			}
			return Reserve(Owner(file, member));
		}
	}

	private static string Owner(string file, string member)
	{
		return OwnerLabels.GetOrAdd((file, member), ((string File, string Member) key) => ((key.File.Length == 0) ? "unknown" : Path.GetFileNameWithoutExtension(key.File)) + "." + key.Member);
	}

	private DiagnosticReservation Reserve(string owner)
	{
		long started = clock();
		if (current == 0L)
		{
			checkpoint = started;
		}
		long parent = current;
		current = ++sequence;
		currentOwner = owner;
		ownerStack.Push(owner);
		return new DiagnosticReservation(this, current, parent, started);
	}

	public string TopOwners(int count)
	{
		lock (gate)
		{
			return string.Join(",", from pair in owners.OrderByDescending<KeyValuePair<string, long>, long>((KeyValuePair<string, long> pair) => pair.Value).Take(count)
				select pair.Key + "=" + ((double)pair.Value * 1000.0 / (double)Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture));
		}
	}

	public void Charge(long ticks)
	{
		if (ticks < 0)
		{
			throw new ArgumentOutOfRangeException("ticks");
		}
		lock (gate)
		{
			if (current == 0L)
			{
				Account(ticks, "DiagnosticCpuBudget.Charge");
				if (ticks > maximumStep)
				{
					maximumStep = ticks;
					stepOwner = "DiagnosticCpuBudget.Charge";
				}
			}
		}
	}

	private void Account(long ticks, string owner)
	{
		owners.TryGetValue(owner, out var value);
		owners[owner] = value + ticks;
		spent += ticks;
		total += ticks;
		maximumFrame = Math.Max(maximumFrame, spent);
		if (spent >= limit)
		{
			Hit();
		}
		if (spent > limit && !overrun)
		{
			overrun = true;
			overruns++;
		}
	}

	private void Hit()
	{
		if (!hit)
		{
			hit = true;
			hits++;
		}
	}

	internal void Charge(long id, long started, long parent, bool release)
	{
		lock (gate)
		{
			if (current != id || id == 0L)
			{
				return;
			}
			long num = clock();
			Account(Math.Max(0L, num - checkpoint), currentOwner);
			checkpoint = num;
			long num2 = Math.Max(0L, num - started);
			if (num2 > maximumStep)
			{
				maximumStep = num2;
				stepOwner = currentOwner;
			}
			if (release)
			{
				current = parent;
				if (ownerStack.Count != 0)
				{
					ownerStack.Pop();
				}
				currentOwner = ((ownerStack.Count == 0) ? "" : ownerStack.Peek());
			}
		}
	}
}
