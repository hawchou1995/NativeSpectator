using System.Collections.Generic;
using System.Reflection;
using System.Text;
using AK;
using Gear;

namespace ForgeReplay;

public static class ReplayProbe
{
	private static List<(float Time, uint Id, bool Own)>? _lastTrace;

	public static string Held()
	{
		WorldState worldState = Replayer.Track?.State;
		if (worldState == null)
		{
			return "no replay";
		}
		List<string> list = new List<string>();
		for (int i = 0; i < 4; i++)
		{
			if (!worldState.Poses[i].Present)
			{
				list.Add("{\"slot\":" + i + ",\"present\":false}");
				continue;
			}
			int num = -1;
			byte[] array = worldState.PlayerStatus[i];
			if (array != null)
			{
				PayloadReader payloadReader = new PayloadReader(array);
				payloadReader.U();
				payloadReader.U();
				num = (int)payloadReader.U();
			}
			int num2 = Puppeteer.WieldedOf(i);
			string text = Recorded.GearLineOf(Recorded.LoadoutOf(i), num2);
			uint num3 = ((text.Length > 0) ? new GearIDRange(text).GetCompID(eGearComponent.BaseItem) : 0u);
			StandIn standIn = Puppeteer.StandInOf(i);
			string text2 = "";
			int num4 = -1;
			uint num5 = 0u;
			string text3;
			if (standIn != null)
			{
				text3 = (standIn.Visible ? "stand-in" : "stand-in hidden");
				num4 = standIn.HeldSlot;
				text2 = standIn.HeldName;
				num5 = standIn.HeldId;
			}
			else
			{
				text3 = "none";
			}
			bool flag = num < 0 || num2 == num;
			if (!flag)
			{
				bool flag2 = (((uint)(num - 1) <= 2u || num == 10) ? true : false);
				flag = !flag2;
			}
			bool flag3 = flag;
			list.Add("{\"slot\":" + i + ",\"body\":\"" + text3 + "\",\"recordedWield\":" + num + ",\"asked\":" + num2 + ",\"heldSlot\":" + num4 + ",\"slotOk\":" + ((num4 == num2) ? "true" : "false") + ",\"askedMatchesRecording\":" + (flag3 ? "true" : "false") + ",\"expectedItemId\":" + num3 + ",\"heldItemId\":" + num5 + ",\"itemOk\":" + ((num3 == 0 || num3 == num5) ? "true" : "false") + ",\"item\":\"" + text2.Replace("\"", "'") + "\"}");
		}
		return "[" + string.Join(",", list) + "]";
	}

	public static string Watch(int slot)
	{
		return ReplayControl.Watch(slot & 3);
	}

	internal static void BeginPlayback()
	{
		_lastTrace = null;
	}

	internal static void EndPlayback()
	{
		_lastTrace = ReplaySounds.Trace;
		ReplaySounds.Trace = null;
	}

	public static string TraceStart()
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		_lastTrace = null;
		ReplaySounds.Trace = new List<(float, uint, bool)>();
		return "tracing";
	}

	public static string TraceStop()
	{
		List<(float, uint, bool)> list = ReplaySounds.Trace ?? _lastTrace;
		ReplaySounds.Trace = (_lastTrace = null);
		if (list == null)
		{
			return "not tracing";
		}
		Dictionary<uint, string> dictionary = new Dictionary<uint, string>();
		FieldInfo[] fields = typeof(EVENTS).GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (fieldInfo.FieldType == typeof(uint) && fieldInfo.GetValue(null) is uint key)
			{
				dictionary.TryAdd(key, fieldInfo.Name);
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		float num = ((list.Count > 0) ? list[0].Item1 : 0f);
		foreach (var (num2, key2, flag) in list)
		{
			stringBuilder.Append((num2 - num).ToString("0.000")).Append(' ').Append(dictionary.TryGetValue(key2, out var value) ? value : ("#" + key2))
				.Append(' ')
				.Append(flag ? "replay" : "game")
				.Append('\n');
		}
		return stringBuilder.ToString();
	}
}
