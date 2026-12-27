using System;
using System.Collections.Generic;
using HawReplayAudio;
using HawReplayFoundation;
using LevelGeneration;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class Terminals
{
	private const float Reach = 3f;

	private const int Kept = 64;

	private static LG_ComputerTerminal[]? _all;

	private static readonly Dictionary<ulong, LG_ComputerTerminal?> ByKey = new Dictionary<ulong, LG_ComputerTerminal>();

	private static readonly Dictionary<ulong, List<string>> Built = new Dictionary<ulong, List<string>>();

	private static readonly Dictionary<ulong, (int Lines, string Typed)> Shown = new Dictionary<ulong, (int, string)>();

	private static readonly Dictionary<ulong, ulong> StateShown = new Dictionary<ulong, ulong>();

	private static readonly HashSet<ulong> Dirty = new HashSet<ulong>();

	private static readonly List<string> Lines = new List<string>();

	private static readonly List<uint> Caught = new List<uint>();

	private static readonly HashSet<ulong> Missing = new HashSet<ulong>();

	private static readonly List<ulong> Set = new List<ulong>();

	private const string NoTerminal = "a recorded terminal has no terminal of the replay level at its recorded place";

	internal static void Reset()
	{
		_all = null;
		ByKey.Clear();
		Built.Clear();
		Shown.Clear();
		StateShown.Clear();
		Dirty.Clear();
		Missing.Clear();
		Set.Clear();
		Lines.Clear();
		Caught.Clear();
	}

	internal static void Present(Record r, bool sound)
	{
		Analysis report = Replayer.Report;
		if (report == null)
		{
			return;
		}
		PayloadReader payloadReader = new PayloadReader(r.Payload);
		ulong num = payloadReader.U();
		LG_ComputerTerminal lG_ComputerTerminal = Find(report, num);
		if (lG_ComputerTerminal == null)
		{
			return;
		}
		switch (r.EventType)
		{
		case 74:
		{
			ulong state = payloadReader.U();
			ulong user = payloadReader.U();
			SetState(num, lG_ComputerTerminal, state, user, sound);
			return;
		}
		case 73:
			if (sound && !Dirty.Contains(num))
			{
				TerminalPrint terminalPrint = ReplayExtras.Printed(r.Payload);
				if (Shown.TryGetValue(num, out (int, string) value) && value.Item2.Length > 0)
				{
					WorldStates.TerminalTyping(lG_ComputerTerminal, "", sound: false);
				}
				int type = terminalPrint.Type;
				bool flag = (uint)(type - 253) <= 1u;
				int num2 = (flag ? terminalPrint.Text.IndexOf('\t') : (-1));
				if (num2 >= 0)
				{
					WorldStates.TerminalPrint(lG_ComputerTerminal, terminalPrint.Text.Substring(0, num2), terminalPrint.Text.Substring(num2 + 1), terminalPrint.Type == 254);
				}
				else
				{
					WorldStates.TerminalPrint(lG_ComputerTerminal, (terminalPrint.Type == 255) ? null : new TerminalLineType?((TerminalLineType)terminalPrint.Type), terminalPrint.Text, terminalPrint.WaitS);
				}
				Shown[num] = (report.TerminalScreenAt(num, r.TimeMs, 0, null, out string typed2), typed2);
				return;
			}
			break;
		case 75:
			if (sound && !Dirty.Contains(num))
			{
				string typed;
				int item = report.TerminalScreenAt(num, r.TimeMs, 0, null, out typed);
				WorldStates.TerminalTyping(lG_ComputerTerminal, typed, sound: true);
				Shown[num] = (item, typed);
				return;
			}
			break;
		}
		Dirty.Add(num);
	}

	internal static void Frame(uint nowMs)
	{
		Analysis report = Replayer.Report;
		if (Dirty.Count == 0 || report == null)
		{
			return;
		}
		Set.Clear();
		foreach (ulong item in Dirty)
		{
			try
			{
				if (Screen(report, item, nowMs))
				{
					Set.Add(item);
				}
			}
			catch (Exception ex)
			{
				Skipped.Note("a recorded terminal screen could not be shown", ex.Message);
				Set.Add(item);
			}
		}
		foreach (ulong item2 in Set)
		{
			Dirty.Remove(item2);
		}
		Set.Clear();
	}

	internal static void Jumped(WorldState state)
	{
		Analysis report = Replayer.Report;
		if (report == null)
		{
			return;
		}
		foreach (ulong key in report.TerminalPlaces.Keys)
		{
			LG_ComputerTerminal lG_ComputerTerminal = Find(report, key);
			if (!(lG_ComputerTerminal == null))
			{
				ulong num = 0uL;
				ulong user = 0uL;
				if (state.Extras.TryGetValue((Kind: (ushort)74, Key: key), out byte[] value))
				{
					PayloadReader payloadReader = new PayloadReader(value);
					payloadReader.U();
					num = payloadReader.U();
					user = payloadReader.U();
				}
				if (StateShown.ContainsKey(key) || num != 0L)
				{
					SetState(key, lG_ComputerTerminal, num, user, sound: false);
				}
				if (Shown.ContainsKey(key) || report.TerminalScreenAt(key, uint.MaxValue, 0, null, out string _) > 0)
				{
					Dirty.Add(key);
				}
			}
		}
	}

	private static void SetState(ulong key, LG_ComputerTerminal terminal, ulong state, ulong user, bool sound)
	{
		ulong num = state | (user << 8);
		if (StateShown.TryGetValue(key, out var value) && value == num)
		{
			return;
		}
		PlayerAgent user2 = null;
		if (!sound)
		{
			GameVoices.Catch(Caught);
		}
		try
		{
			if (WorldStates.TerminalState(terminal, (TERM_State)state, user2))
			{
				StateShown[key] = num;
			}
		}
		catch (Exception ex)
		{
			Skipped.Note("a recorded terminal state could not be shown", ex.Message);
		}
		finally
		{
			if (!sound)
			{
				GameVoices.Catch(null);
				foreach (uint item in Caught)
				{
					AudioKit.StopGameEvent(item);
				}
				Caught.Clear();
			}
		}
	}

	private static bool Screen(Analysis analysis, ulong key, uint nowMs)
	{
		LG_ComputerTerminal lG_ComputerTerminal = Find(analysis, key);
		if (lG_ComputerTerminal == null)
		{
			return false;
		}
		string typed;
		int num = analysis.TerminalScreenAt(key, nowMs, 0, null, out typed);
		string typed2;
		if (Shown.TryGetValue(key, out (int, string) value))
		{
			(int, string) tuple = value;
			int num2 = num;
			typed2 = typed;
			if (tuple.Item1 == num2 && tuple.Item2 == typed2)
			{
				return true;
			}
		}
		Lines.Clear();
		if (Built.TryGetValue(key, out List<string> value2))
		{
			Lines.AddRange(value2);
		}
		analysis.TerminalScreenAt(key, nowMs, 64, Lines, out typed2);
		WorldStates.TerminalScreen(lG_ComputerTerminal, Lines, typed);
		Shown[key] = (num, typed);
		return true;
	}

	private static LG_ComputerTerminal? Find(Analysis analysis, ulong key)
	{
		if (ByKey.TryGetValue(key, out LG_ComputerTerminal value) && value != null && !value.WasCollected)
		{
			return value;
		}
		ByKey.Remove(key);
		LG_ComputerTerminal lG_ComputerTerminal = null;
		if (analysis.TerminalPlaces.TryGetValue(key, out (float, float, float) value2))
		{
			Vector3 b = new Vector3(value2.Item1, value2.Item2, value2.Item3);
			float num = 3f;
			LG_ComputerTerminal[]? obj = _all ?? (_all = LevelFind.All<LG_ComputerTerminal>());
			if (obj.Length == 0)
			{
				_all = null;
			}
			LG_ComputerTerminal[] array = obj;
			foreach (LG_ComputerTerminal lG_ComputerTerminal2 in array)
			{
				if (!(lG_ComputerTerminal2 == null))
				{
					float num2 = Vector3.Distance(lG_ComputerTerminal2.transform.position, b);
					if (num2 <= num)
					{
						lG_ComputerTerminal = lG_ComputerTerminal2;
						num = num2;
					}
				}
			}
		}
		if (lG_ComputerTerminal == null)
		{
			if (Missing.Add(key))
			{
				Skipped.Note("a recorded terminal has no terminal of the replay level at its recorded place", Example(key, value2));
			}
			return null;
		}
		ByKey[key] = lG_ComputerTerminal;
		if (Missing.Remove(key))
		{
			Skipped.Resolve("a recorded terminal has no terminal of the replay level at its recorded place", Example(key, value2));
		}
		List<string> list = new List<string>();
		WorldStates.TerminalLines(lG_ComputerTerminal, list);
		Built[key] = list;
		return lG_ComputerTerminal;
	}

	private static string Example(ulong key, (float X, float Y, float Z) place)
	{
		return "key " + key + " near " + place.X.ToString("0.0") + ", " + place.Y.ToString("0.0") + ", " + place.Z.ToString("0.0");
	}
}
