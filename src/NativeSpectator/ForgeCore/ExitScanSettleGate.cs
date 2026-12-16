using System;
using System.Collections.Generic;
using ChainedPuzzles;
using Il2CppInterop.Runtime.InteropTypes;
using LevelGeneration;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public sealed class ExitScanSettleGate
{
	private sealed class Scanner
	{
		internal ExitScanScannerProbe Probe { get; }

		internal bool StopSubmitted { get; set; }

		internal Scanner(ExitScanScannerProbe probe)
		{
			Probe = probe;
		}
	}

	private sealed class Scan
	{
		internal long Identity { get; }

		internal Func<bool> IsActive { get; }

		internal Func<bool> IsSolved { get; }

		internal Action Deactivate { get; }

		internal List<string> Sources { get; } = new List<string>();

		internal List<Scanner> Scanners { get; } = new List<Scanner>();

		internal bool DeactivateSubmitted { get; set; }

		internal Scan(ExitScanProbe probe)
		{
			Identity = probe.Identity;
			IsActive = probe.IsActive;
			IsSolved = probe.IsSolved;
			Deactivate = probe.Deactivate;
			Sources.Add(probe.Source);
			foreach (ExitScanScannerProbe item in probe.Scanners ?? throw new ArgumentNullException("Scanners"))
			{
				Scanners.Add(new Scanner(item));
			}
		}
	}

	public const int MaximumWaitFrames = 120;

	private readonly long _worldEpoch;

	private readonly int _startedFrame;

	private readonly int _maximumFrames;

	private readonly Scan[] _scans;

	private readonly Action? _prepareNativeReturn;

	private int? _preparedFrame;

	private int _lastActiveFrame = -1;

	private string _lastActiveScans = "none";

	public int Count => _scans.Length;

	public static ExitScanSettleGate Begin(Action<string, ChainedPuzzleInstance>? observe = null, Action? prepared = null)
	{
		LG_Floor currentFloor = Builder.CurrentFloor;
		if (currentFloor == null || currentFloor.WasCollected)
		{
			throw new ExitScanSettleException("exit-scan.world-unavailable", "no current floor");
		}
		List<ExitScanProbe> probes = new List<ExitScanProbe>();
		Add(probes, "ElevatorShaftLanding.Current.m_puzzle", ElevatorShaftLanding.Current?.m_puzzle, observe);
		foreach (LG_LevelExitGeo componentsInChild in currentFloor.GetComponentsInChildren<LG_LevelExitGeo>(includeInactive: true))
		{
			if (componentsInChild != null && !componentsInChild.WasCollected)
			{
				Add(probes, "LG_LevelExitGeo.m_puzzle", componentsInChild.m_puzzle, observe);
			}
		}
		return new ExitScanSettleGate(currentFloor.Pointer.ToInt64(), Time.frameCount, 120, probes, prepared);
	}

	public bool ReadyToQuit()
	{
		if (!SNet.IsMaster)
		{
			throw new ExitScanSettleException("exit-scan.not-host", "only the host can stop scans");
		}
		LG_Floor currentFloor = Builder.CurrentFloor;
		return Tick((currentFloor == null || currentFloor.WasCollected) ? (-1) : currentFloor.Pointer.ToInt64(), Time.frameCount);
	}

	private static void Add(List<ExitScanProbe> probes, string source, ChainedPuzzleInstance? puzzle, Action<string, ChainedPuzzleInstance>? observe)
	{
		ChainedPuzzleInstance puzzle2 = puzzle;
		string source2 = source;
		if (puzzle2 == null || puzzle2.WasCollected || puzzle2.Pointer == IntPtr.Zero)
		{
			return;
		}
		List<ExitScanScannerProbe> scanners = new List<ExitScanScannerProbe>();
		foreach (iChainedPuzzleCore item in puzzle2.m_chainedPuzzleCores ?? throw new ExitScanSettleException("exit-scan.cores-unavailable", source2 + " has no core list"))
		{
			AddScanners(scanners, source2, item, 0);
		}
		probes.Add(new ExitScanProbe(source2, puzzle2.Pointer.ToInt64(), () => Read(puzzle2, source2, solved: false), () => Read(puzzle2, source2, solved: true), delegate
		{
			puzzle2.AttemptInteract(eChainedPuzzleInteraction.Deactivate);
		}, scanners));
		observe?.Invoke(source2, puzzle2);
	}

	private static void AddScanners(List<ExitScanScannerProbe> scanners, string source, Il2CppObjectBase? value, int depth)
	{
		string source2 = source;
		if (depth > 4)
		{
			throw new ExitScanSettleException("exit-scan.core-depth", source2 + " nests cluster cores too deeply");
		}
		if (value == null || value.WasCollected)
		{
			throw new ExitScanSettleException("exit-scan.core-unavailable", source2 + " has a missing core");
		}
		CP_Bioscan_Core cP_Bioscan_Core = value.TryCast<CP_Bioscan_Core>();
		if (cP_Bioscan_Core != null)
		{
			string name = "core@0x" + cP_Bioscan_Core.Pointer.ToInt64().ToString("X");
			CP_PlayerScanner scanner = cP_Bioscan_Core.m_playerScanner?.TryCast<CP_PlayerScanner>() ?? throw new ExitScanSettleException("exit-scan.scanner-unavailable", source2 + "/" + name + " has no player scanner");
			CP_Bioscan_Sync sync = cP_Bioscan_Core.m_sync?.TryCast<CP_Bioscan_Sync>() ?? throw new ExitScanSettleException("exit-scan.scanner-unavailable", source2 + "/" + name + " has no bioscan sync");
			scanners.Add(new ExitScanScannerProbe(name, () => ReadScanner(scanner, sync, source2 + "/" + name), delegate
			{
				GameFloor.ResetScanner(scanner, restart: false);
			}));
			return;
		}
		CP_Cluster_Core cP_Cluster_Core = value.TryCast<CP_Cluster_Core>();
		if (cP_Cluster_Core != null)
		{
			foreach (iChainedPuzzleCore item in cP_Cluster_Core.m_childCores ?? throw new ExitScanSettleException("exit-scan.cores-unavailable", source2 + " has a cluster core with no children"))
			{
				AddScanners(scanners, source2, item, depth + 1);
			}
			return;
		}
		throw new ExitScanSettleException("exit-scan.core-unsupported", source2 + " has a core whose scanner cannot be stopped or read: 0x" + value.Pointer.ToInt64().ToString("X"));
	}

	private static ExitScanScannerState ReadScanner(CP_PlayerScanner scanner, CP_Bioscan_Sync sync, string name)
	{
		if (scanner.WasCollected || scanner.Pointer == IntPtr.Zero || sync.WasCollected || sync.Pointer == IntPtr.Zero)
		{
			throw new InvalidOperationException(name + " was collected before its scanner stopped");
		}
		return new ExitScanScannerState(scanner.m_scanActive, scanner.m_scanRoutine != null, scanner.m_checkPlayerIsCloseRoutine != null, scanner.m_lastPlayerCount, sync.GetCurrentState().status.ToString());
	}

	private static bool Read(ChainedPuzzleInstance puzzle, string source, bool solved)
	{
		if (puzzle.WasCollected || puzzle.Pointer == IntPtr.Zero)
		{
			throw new InvalidOperationException(source + " was collected before it became inactive");
		}
		if (!solved)
		{
			return puzzle.IsActive;
		}
		return puzzle.IsSolved;
	}

	internal ExitScanSettleGate(long worldEpoch, int startedFrame, int maximumFrames, IEnumerable<ExitScanProbe> probes, Action? prepareNativeReturn)
	{
		if (worldEpoch < 0)
		{
			throw new ExitScanSettleException("exit-scan.world-unavailable", "the current world epoch is unavailable");
		}
		if (startedFrame < 0)
		{
			throw new ExitScanSettleException("exit-scan.frame-unavailable", "the current Unity frame is unavailable");
		}
		if (maximumFrames < 1)
		{
			throw new ArgumentOutOfRangeException("maximumFrames");
		}
		_worldEpoch = worldEpoch;
		_startedFrame = startedFrame;
		_maximumFrames = maximumFrames;
		_prepareNativeReturn = prepareNativeReturn;
		Dictionary<long, Scan> dictionary = new Dictionary<long, Scan>();
		foreach (ExitScanProbe probe in probes ?? throw new ArgumentNullException("probes"))
		{
			if (probe.Identity == 0L)
			{
				throw new ExitScanSettleException("exit-scan.identity-unavailable", probe.Source + " has no live native identity");
			}
			if (dictionary.TryGetValue(probe.Identity, out var value))
			{
				if (!value.Sources.Exists((string source) => string.Equals(source, probe.Source, StringComparison.Ordinal)))
				{
					value.Sources.Add(probe.Source);
				}
			}
			else
			{
				dictionary.Add(probe.Identity, new Scan(probe));
			}
		}
		_scans = new Scan[dictionary.Count];
		dictionary.Values.CopyTo(_scans, 0);
	}

	internal bool Tick(long worldEpoch, int frame)
	{
		if (worldEpoch != _worldEpoch)
		{
			throw new ExitScanSettleException("exit-scan.world-changed", "refusing to settle world " + _worldEpoch + " from world " + worldEpoch);
		}
		if (frame < _startedFrame)
		{
			throw new ExitScanSettleException("exit-scan.frame-regressed", "the Unity frame moved from " + _startedFrame + " to " + frame);
		}
		int? preparedFrame = _preparedFrame;
		if (preparedFrame.HasValue)
		{
			int valueOrDefault = preparedFrame.GetValueOrDefault();
			return frame > valueOrDefault;
		}
		bool flag = false;
		List<string> list = new List<string>();
		Scan[] scans = _scans;
		foreach (Scan scan in scans)
		{
			bool flag2 = Read(scan, scan.IsActive);
			if (flag2)
			{
				flag = true;
				list.Add(Name(scan));
				if (!Read(scan, scan.IsSolved) && !scan.DeactivateSubmitted)
				{
					scan.DeactivateSubmitted = true;
					try
					{
						scan.Deactivate();
					}
					catch (Exception inner)
					{
						throw new ExitScanSettleException("exit-scan.deactivation-failed", Name(scan) + " rejected the vanilla Deactivate interaction", inner);
					}
				}
			}
			if (flag2 && !scan.DeactivateSubmitted)
			{
				continue;
			}
			foreach (Scanner scanner in scan.Scanners)
			{
				ExitScanScannerState exitScanScannerState = Read(scan, scanner);
				string text = Name(scan) + "/" + scanner.Probe.Name;
				if (exitScanScannerState.Running && !scanner.StopSubmitted)
				{
					scanner.StopSubmitted = true;
					try
					{
						scanner.Probe.Stop();
					}
					catch (Exception inner2)
					{
						throw new ExitScanSettleException("exit-scan.scanner-stop-failed", text + " rejected the vanilla StopScan (" + exitScanScannerState?.ToString() + ")", inner2);
					}
					flag = true;
					list.Add(text + " stop submitted (" + exitScanScannerState?.ToString() + ")");
				}
				else if (!exitScanScannerState.Settled)
				{
					flag = true;
					list.Add(text + (scanner.StopSubmitted ? " still running after StopScan (" : " (") + exitScanScannerState?.ToString() + ")");
				}
			}
		}
		if (flag)
		{
			_lastActiveFrame = Math.Max(_lastActiveFrame, frame);
			_lastActiveScans = string.Join(", ", list);
		}
		else if (frame > _lastActiveFrame)
		{
			try
			{
				_prepareNativeReturn?.Invoke();
			}
			catch (Exception ex)
			{
				throw new ExitScanSettleException("exit-scan.return-preparation-failed", "native return preparation failed before floor teardown: " + ex.GetType().Name + ": " + ex.Message, ex);
			}
			_preparedFrame = frame;
			return false;
		}
		if (frame - _startedFrame >= _maximumFrames)
		{
			throw new ExitScanSettleException("exit-scan.deactivation-timeout", "still active after " + _maximumFrames + " frames: " + _lastActiveScans);
		}
		return false;
	}

	private static bool Read(Scan scan, Func<bool> read)
	{
		try
		{
			return read();
		}
		catch (Exception inner)
		{
			throw new ExitScanSettleException("exit-scan.read-failed", Name(scan) + " could not be read", inner);
		}
	}

	private static ExitScanScannerState Read(Scan scan, Scanner scanner)
	{
		try
		{
			return scanner.Probe.Read();
		}
		catch (Exception inner)
		{
			throw new ExitScanSettleException("exit-scan.read-failed", Name(scan) + "/" + scanner.Probe.Name + " could not be read", inner);
		}
	}

	private static string Name(Scan scan)
	{
		return string.Join("+", scan.Sources) + "@0x" + scan.Identity.ToString("X");
	}
}
