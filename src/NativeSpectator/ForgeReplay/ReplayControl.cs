using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ForgeReplay;

public static class ReplayControl
{
	public static string List()
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (ReplayEntry item in ReplayLibrary.List(Plugin.ReplayFolder))
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append('\n');
			}
			stringBuilder.Append(Path.GetFileName(item.Path)).Append(item.Starred ? " starred" : "").Append(" rundown='")
				.Append(ReplayList.RundownLabel(item))
				.Append("' level=")
				.Append(RundownNames.Code(item))
				.Append(" missing='")
				.Append((item.Header == null) ? "" : RundownNames.Refusal(item))
				.Append("'")
				.Append((item.Header != null) ? " playable" : ((item.ConversionError != null) ? " unplayable=conversion" : " unplayable=damaged"))
				.Append(" build=")
				.Append(item.Header?.GameRevision)
				.Append('/')
				.Append(Version.Revision)
				.Append(item.Complete ? " complete" : " cut-off")
				.Append(" duration=")
				.Append(item.DurationMs)
				.Append("ms outcome=")
				.Append(item.Outcome);
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "no recordings in " + Plugin.ReplayFolder;
	}

	public static RecordingInfo[] Recordings()
	{
		return (from e in ReplayLibrary.List(Plugin.ReplayFolder)
			where e.Header != null
			select e).Select(ReplayEvents.Info).ToArray();
	}

	public static string OpenList()
	{
		if (!ReplayList.Open())
		{
			return "the list cannot open now (game state " + GameStateManager.CurrentStateName.ToString() + ")";
		}
		return "list open";
	}

	public static string ListView(int section = 0, string rundown = "", string file = "", int page = 0)
	{
		ReplayList.Show(section, rundown, file, page);
		return "list section " + section + " rundown '" + rundown + "' page " + page;
	}

	public static string Play(string file = "latest")
	{
		string replayFolder = Plugin.ReplayFolder;
		ReplayEntry replayEntry = ((file == "latest") ? ReplayLibrary.List(replayFolder).FirstOrDefault((ReplayEntry e) => e.Header != null) : ((Path.GetFileName(file) == file) ? (ReplayLibrary.Find(replayFolder, Path.Combine(replayFolder, file)) ?? ReplayLibrary.Find(replayFolder, Path.Combine(replayFolder, "starred", file))) : null));
		if (replayEntry?.Header == null)
		{
			object obj = replayEntry?.Refusal;
			if (obj == null)
			{
				if ((object)replayEntry == null || !replayEntry.Converting)
				{
					return "no playable recording matches " + file;
				}
				obj = file + " is still converting, try again shortly";
			}
			return (string)obj;
		}
		ReplayList.Play(replayEntry.Path);
		return "playing " + Path.GetFileName(replayEntry.Path);
	}

	public static string State()
	{
		PlaybackClock clock = Replayer.Clock;
		if (!Replayer.Active || clock == null)
		{
			if (!(Replayer.Pending != null) && !Replayer.Starting)
			{
				return "idle";
			}
			return "loading";
		}
		return (Replayer.Preparing ? "preparing" : (clock.AtEnd ? "at end" : (clock.Playing ? "playing" : "paused"))) + " " + clock.PositionMs + "/" + clock.DurationMs + " ms speed " + clock.Speed + " view " + ReplayCamera.Mode.ToString() + " follow " + Replayer.Follow;
	}

	public static string Jump(int ms)
	{
		if (!Replayer.Active || ms < 0)
		{
			return "no replay";
		}
		Replayer.Jump((uint)ms);
		return State();
	}

	public static string LookAt(float x, float y, float z, float yaw = 0f, float back = 3.5f, float up = 1.5f)
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		ReplayCamera.PlaceFree(new Vector3(x, y, z) - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * back + Vector3.up * up, yaw, Mathf.Atan2(up, back) * 57.29578f);
		return State();
	}

	public static string Watch(int slot)
	{
		ReplayCamera.Select(slot);
		return State();
	}

	public static string Inspect(string what = "bodies")
	{
		switch (what)
		{
		case "hands":
			return Carried.Inspect();
		case "doors":
		case "boxes":
			return EventPresenter.Setter?.Inspect(what) ?? "no setter";
		case "tracked":
			return ShownPlayback.InspectTracked();
		case "pickups":
			return EventPresenter.Setter?.InspectPickups() ?? "no setter";
		default:
			return Puppeteer.Inspect();
		}
	}

	public static string Pause()
	{
		Replayer.Clock?.Pause();
		return State();
	}

	public static string Resume()
	{
		Replayer.Clock?.Play();
		return State();
	}

	public static string View(string mode)
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		if (!Enum.TryParse<ViewMode>(mode, ignoreCase: true, out var result))
		{
			return "no view " + mode + "; one of " + string.Join(", ", Enum.GetNames(typeof(ViewMode)));
		}
		ReplayCamera.SetMode(result);
		return State();
	}

	public static string Auto(string mode = "state")
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		bool flag = ((mode == "on" || mode == "off") ? true : false);
		if (flag && ReplayScreen.Auto != (mode == "on"))
		{
			ReplayScreen.ToggleAuto();
		}
		return "auto " + (ReplayScreen.Auto ? "on" : "off") + " view " + ReplayCamera.Mode.ToString() + " follow " + Replayer.Follow + ((ReplayCamera.Enemy >= 0) ? (" enemy " + ReplayCamera.Enemy) : "");
	}

	public static string Screen(string what)
	{
		return ReplayScreen.Show(what);
	}

	public static string HighlightList(int number = 0)
	{
		return ReplayScreen.OpenHighlights(number) + ((number > 0) ? (" | " + State()) : "");
	}

	public static string Assist(string what = "brightness", string value = "state")
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		bool flag = value == "on";
		string text = what.ToLowerInvariant();
		if (!(text == "fog"))
		{
			if (!(text == "brightness"))
			{
				return "no assist " + what + "; one of fog, brightness";
			}
			if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > 0f)
			{
				ReplayAssist.BrightAt(result);
			}
			else if (flag)
			{
				ReplayAssist.BrightAt(0.2f);
			}
			else if (value == "off")
			{
				ReplayAssist.Bright = false;
			}
		}
		else if (flag || value == "off")
		{
			ReplayAssist.Fog = flag;
		}
		return ReplayAssist.State();
	}

	public static string DamageNumbers(string mode = "state")
	{
		if ((mode == "on" || mode == "off") ? true : false)
		{
			ReplayScreen.NumbersOn = mode == "on";
		}
		return ReplayScreen.NumbersState();
	}

	public static string Film(string action = "state")
	{
		return ReplayCamera.Film(action);
	}

	public static string ExportStats(string file = "latest", bool reveal = false)
	{
		string file2 = file;
		ReplayEntry replayEntry = ReplayLibrary.List(Plugin.ReplayFolder).FirstOrDefault((ReplayEntry e) => e.Header != null && (file2 == "latest" || Path.GetFileName(e.Path) == file2));
		if (!(replayEntry == null))
		{
			return ReplayList.ExportStats(replayEntry, reveal);
		}
		return "no readable recording matches " + file2;
	}

	public static string Disk(int limitMb = -1)
	{
		if (limitMb >= 0)
		{
			Plugin.DiskLimitMb.Value = limitMb;
		}
		List<ReplayEntry> list = ReplayLibrary.List(Plugin.ReplayFolder);
		return "disk used=" + ReplayLibrary.TotalBytes(Plugin.ReplayFolder) + " bytes limit=" + Plugin.DiskLimitMb.Value + " MB keep=" + 20 + " listed=" + list.Count + " starred=" + list.Count((ReplayEntry e) => e.Starred);
	}

	public static string Prune()
	{
		return "pruned " + ReplayLibrary.Prune(Plugin.ReplayFolder, (long)Math.Max(0, Plugin.DiskLimitMb.Value) * 1048576L) + " | " + Disk();
	}

	public static string Exit()
	{
		if (!Replayer.Active)
		{
			return "no replay";
		}
		Replayer.Exit();
		return "leaving the replay";
	}
}
