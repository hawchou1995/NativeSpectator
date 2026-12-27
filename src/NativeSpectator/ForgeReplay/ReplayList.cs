using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using CellMenu;
using HawReplayFoundation;
using HawReplayUI;
using SNetwork;
using HawReplaySteamworks;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplayList
{
	private sealed class Reading
	{
		internal string Path = "";

		internal bool Keep;

		internal bool Complete;

		internal ReplayHeader Header;

		internal Task<Analysis> Task;

		internal CancellationTokenSource Cancel;
	}

	private const float MinListWidth = 1100f;

	private const float DetailWidth = 800f;

	private const float UnderDetails = 310f;

	private static readonly int[] SortChoices = new int[4] { 1, 3, 4, 5 };

	private static readonly string[] SortKeys = new string[4] { "list.rundown", "list.start", "list.length", "list.result" };

	private const int StartColumn = 3;

	private const int Unreadable = 4;

	private static bool _rundownOpen;

	private static bool _more;

	private static UIKitMod _ui = null;

	private static MenuBarButton? _screen;

	private const int KeptReads = 3;

	private static readonly Dictionary<string, Analysis?> Summaries = new Dictionary<string, Analysis>();

	private static readonly List<string> Recent = new List<string>();

	private static readonly Dictionary<string, (int Kills, int Downs)> Totals = new Dictionary<string, (int, int)>();

	private static readonly Dictionary<string, ReplayHeader> Wanted = new Dictionary<string, ReplayHeader>();

	private static readonly HashSet<string> RatingOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static int _section;

	private static int _page;

	private static string? _rundown;

	private static int _sort = 3;

	private static bool _descending = true;

	private static string? _chosen;

	private static string? _waitingFor;

	private static bool _reopen;

	private static bool _wasActive;

	private static string _files = "";

	private static float _filesAt;

	private static bool _shown;

	private static bool _spectatorOpen;

	private static (CSteamID Id, string Name, bool Invitation)[] _spectatorFriends = Array.Empty<(CSteamID, string, bool)>();

	private static string _spectatorState = "";

	private static float _spectatorAt;

	private static IReadOnlyCollection<ReplayEntry> _all = (IReadOnlyCollection<ReplayEntry>)(object)Array.Empty<ReplayEntry>();

	private static List<ReplayEntry> _entries = new List<ReplayEntry>();

	private static MenuScreenWindow? _list;

	private static MenuScreenWindow? _details;

	private const float ProblemSeconds = 12f;

	private const float DoneSeconds = 10f;

	private static readonly string[] Sections = new string[4] { "list.all", "list.starred", "list.cleared", "list.notcleared" };

	private static readonly float[] Columns = new float[3] { 38f, 60f, 72f };

	private static readonly int[] NoRight = Array.Empty<int>();

	private static readonly List<PresenceLine> NoPresence = new List<PresenceLine>();

	private static Reading? _reading;

	private static MenuScreen? _built;

	private static float _lastBuilt;

	private const float IdleReleaseSeconds = 60f;

	internal static void Load(UIKitMod ui)
	{
		_ui = ui;
		_screen = ui.AddMenuBarScreen("List", UIText.Key("list.title"), Build);
	}

	internal static void Tick()
	{
		PollSummaries();
		Refresh();
		if (Replayer.Active)
		{
			_wasActive = true;
		}
		else if (_wasActive)
		{
			_wasActive = false;
			_reopen = true;
		}
		if (Replayer.Failure != null)
		{
			_reopen = true;
		}
		bool flag = (_reopen || _waitingFor != null) && GameStateManager.CurrentStateName == eGameStateName.NoLobby;
		if (_reopen && flag && _screen != null && _screen.Open())
		{
			_reopen = false;
		}
		if (_waitingFor != null && flag && !SNet.IsInLobby)
		{
			SNet_Player localPlayer = SNet.LocalPlayer;
			if ((object)localPlayer == null || !localPlayer.IsInSessionHub)
			{
				string? waitingFor = _waitingFor;
				_waitingFor = null;
				Replayer.Start(waitingFor);
			}
		}
	}

	private static string Files()
	{
		StringBuilder stringBuilder = new StringBuilder().AppendLine(ReplayLibrary.ConversionRevision.ToString());
		string[] array = new string[2]
		{
			Plugin.ReplayFolder,
			Path.Combine(Plugin.ReplayFolder, "starred")
		};
		foreach (string path in array)
		{
			if (!Directory.Exists(path))
			{
				continue;
			}
			foreach (string item in Directory.GetFiles(path, "*.frpl").OrderBy<string, string>((string p) => p, StringComparer.Ordinal))
			{
				FileInfo fileInfo = new FileInfo(item);
				stringBuilder.Append(item).Append('|').Append(fileInfo.Length)
					.Append('|')
					.Append(fileInfo.LastWriteTimeUtc.Ticks)
					.Append('\n');
			}
		}
		return stringBuilder.ToString();
	}

	private static void Refresh()
	{
		float unscaledTime = Frame.UnscaledTime;
		if (!_shown || unscaledTime < _filesAt)
		{
			return;
		}
		_filesAt = unscaledTime + 1f;
		if (!Shown())
		{
			return;
		}
		if (unscaledTime >= _spectatorAt)
		{
			_spectatorAt = unscaledTime + 1f;
			RefreshSpectator(_built, rebuild: true);
		}
		if (!_spectatorOpen)
		{
			string text = Files();
			if (!(text == _files))
			{
				_files = text;
				_built?.Rebuild();
			}
		}
	}

	private static bool Shown()
	{
		if (!_shown)
		{
			return false;
		}
		MainMenuGuiLayer mainMenuLayer = GuiManager.MainMenuLayer;
		if (mainMenuLayer != null && mainMenuLayer.m_currentPageEnum == eCM_MenuPage.CMP_SETTINGS)
		{
			CM_PageSettings cM_PageSettings = mainMenuLayer.GetPage(eCM_MenuPage.CMP_SETTINGS)?.TryCast<CM_PageSettings>();
			if ((object)cM_PageSettings != null && !cM_PageSettings.WasCollected && cM_PageSettings.gameObject.activeInHierarchy)
			{
				return true;
			}
		}
		_shown = false;
		return false;
	}

	private static void Build(MenuScreen screen)
	{
		MenuScreen screen2 = screen;
		UIKitColors.Refresh();
		_shown = true;
		_built = screen2;
		_lastBuilt = Frame.UnscaledTime;
		UIText uIText = Replayer.TakeFailure();
		if (uIText != null)
		{
			screen2.Toast(uIText, NoticeTone.Alert, 12f, UIText.Key("list.viewlog"), ViewLog);
		}
		string unusableFolder = Plugin.UnusableFolder;
		if (unusableFolder != null)
		{
			Plugin.UnusableFolder = null;
			screen2.Toast(UIText.Key("list.folderunusable", unusableFolder, Plugin.ReplayFolder), NoticeTone.Warn, 12f, UIText.Key("list.viewlog"), ViewLog);
		}
		RefreshSpectator(screen2, rebuild: false);
		if (_spectatorOpen)
		{
			BuildSpectatorLobby(screen2);
			return;
		}
		List<ReplayEntry> list2 = ReplayLibrary.List(Plugin.ReplayFolder);
		RundownNames.Learn(list2);
		if (RatingStore.Table != null)
		{
			foreach (ReplayEntry item in list2)
			{
				if (item.Header != null && item.Complete && item.Summary != null && !IsReading(item.Path) && !RatingStore.Has(item.Path) && Wanted.TryAdd(item.Path, item.Header))
				{
					RatingOnly.Add(item.Path);
				}
			}
		}
		if (_section == 4 && list2.All((ReplayEntry e) => e.Header != null))
		{
			_section = 0;
		}
		if (_rundown != null && list2.All((ReplayEntry e) => RundownLabel(e) != _rundown))
		{
			_rundown = null;
		}
		_all = list2;
		_entries = Sorted(list2.Where((ReplayEntry e) => Shown(e, _section, _rundown))).ToList();
		_chosen = (_entries.FirstOrDefault((ReplayEntry e) => e.Path == _chosen) ?? _entries.FirstOrDefault())?.Path;
		screen2.FillScreen(1924f);
		int num = _spectatorFriends.Count(((CSteamID Id, string Name, bool Invitation) friend) => friend.Invitation);
		screen2.AddTab(UIText.Plain((num > 0) ? $"观战邀请 ({num})" : "观战大厅"), selected: false, delegate
		{
			_spectatorOpen = true;
			screen2.Rebuild();
		});
		Filters(screen2, list2);
		float width = screen2.RoomAcross(800f, 1100f);
		string text = _ui.Text((_section == 4) ? "list.oldfiles" : Sections[_section]) + ((_rundown == null) ? "" : ("  ·  " + MenuText.Plain(_rundown)));
		_list = screen2.AddWindow(UIText.Plain(text), width, 0f, fit: true);
		_list.Content(delegate(MenuScreenWindow list)
		{
			ListRows(screen2, list);
		});
		_details = null;
		if (_chosen != null)
		{
			_details = screen2.AddWindow(UIText.Plain(""), 800f, 310f, fit: true);
			_details.Content(delegate(MenuScreenWindow details)
			{
				Details(screen2, details);
			});
		}
		_files = Files();
	}

	private static void RefreshSpectator(MenuScreen? screen, bool rebuild)
	{
		_spectatorFriends = SpectatorLobby.Friends().ToArray();
		string text = SpectatorLobby.Open + "|" + SpectatorLobby.Connecting + "|" + SpectatorLobby.RoomStatus + "|" + SpectatorLobby.WatchStatus + "|" + string.Join("|", _spectatorFriends.Where(((CSteamID Id, string Name, bool Invitation) friend) => _spectatorOpen || friend.Invitation));
		if (!(_spectatorState == text))
		{
			_spectatorState = text;
			if (rebuild)
			{
				screen?.Rebuild();
			}
		}
	}

	private static void BuildSpectatorLobby(MenuScreen screen)
	{
		MenuScreen screen2 = screen;
		screen2.FillScreen(1100f);
		screen2.AddTab(UIText.Plain("录像"), selected: false, delegate
		{
			_spectatorOpen = false;
			screen2.Rebuild();
		});
		screen2.AddTab(UIText.Plain(SpectatorLobby.Open ? "关闭观战大厅" : "开启观战大厅"), selected: false, delegate
		{
			SpectatorLobby.Toggle();
			screen2.Rebuild();
		});
		if (SpectatorLobby.Connecting)
		{
			screen2.AddTab(UIText.Plain("退出观战"), selected: false, delegate
			{
				SpectatorLobby.StopWatching("");
				screen2.Rebuild();
			});
		}
		MenuScreenWindow menuScreenWindow = screen2.AddWindow(UIText.Plain("观战邀请"), 1100f, screen2.ToastRoom, fit: true);
		if (SpectatorLobby.RoomStatus.Length > 0)
		{
			menuScreenWindow.AddRow(UIText.Plain(SpectatorLobby.RoomStatus));
		}
		if (SpectatorLobby.WatchStatus.Length > 0)
		{
			menuScreenWindow.AddRow(UIText.Plain(SpectatorLobby.WatchStatus));
		}
		(CSteamID Id, string Name, bool Invitation)[] spectatorFriends = _spectatorFriends;
		if (spectatorFriends.Length == 0)
		{
			menuScreenWindow.AddRow(UIText.Plain(SpectatorLobby.Open ? "没有在线的 Steam 好友。" : "暂无观战邀请。"));
		}
		(CSteamID, string, bool)[] array = spectatorFriends;
		for (int i = 0; i < array.Length; i++)
		{
			(CSteamID Id, string Name, bool Invitation) friend = array[i];
			string text = MenuText.Plain(friend.Name);
			if (friend.Invitation)
			{
				menuScreenWindow.AddRow(UIText.Plain("加入 " + text + " 的观战大厅"), delegate
				{
					SpectatorLobby.Join(friend.Id);
					screen2.Rebuild();
				});
			}
			else if (SpectatorLobby.Open)
			{
				menuScreenWindow.AddRow(UIText.Plain("邀请 " + text + " 观战"), delegate
				{
					SpectatorLobby.Invite(friend.Id);
					screen2.Rebuild();
				});
			}
		}
	}

	private static ReplayEntry? Chosen()
	{
		if (_chosen != null)
		{
			return _entries.FirstOrDefault((ReplayEntry e) => e.Path == _chosen);
		}
		return null;
	}

	private static void ListRows(MenuScreen screen, MenuScreenWindow list)
	{
		MenuScreenWindow list2 = list;
		if (_rundownOpen)
		{
			RundownChoices(screen, list2, _all);
			return;
		}
		if (_entries.Count == 0)
		{
			list2.AddRow(UIText.Plain(Dim(_ui.Text((_all.Count > 0) ? "list.nomatch" : "list.empty"))));
			return;
		}
		SortRow(list2);
		foreach (ReplayEntry entry in _entries)
		{
			ReplayEntry e = entry;
			int row = list2.RowCount;
			list2.AddEntry(Entry(e), delegate
			{
				Pick(list2, row, e);
			}, e.Path == _chosen);
		}
	}

	private static void Pick(MenuScreenWindow list, int row, ReplayEntry e)
	{
		if (!(e.Path == _chosen))
		{
			_chosen = e.Path;
			list.Select(row);
			_details?.Refresh();
		}
	}

	private static void Filters(MenuScreen screen, IReadOnlyCollection<ReplayEntry> all)
	{
		MenuScreen screen2 = screen;
		screen2.AddTab(UIText.Plain(_ui.Text("list.total", Bytes(ReplayLibrary.TotalBytes(Plugin.ReplayFolder)))), selected: false, null, right: true);
		for (int i = 0; i < Sections.Length; i++)
		{
			int section = i;
			screen2.AddTab(UIText.Plain(Counted(_ui.Text(Sections[i]), all.Count((ReplayEntry e) => Shown(e, section, _rundown)))), _section == i, delegate
			{
				_section = section;
				_rundownOpen = false;
				screen2.Rebuild();
			});
		}
		string text2 = ((_rundown == null) ? _ui.Text("list.allrundowns") : (RundownMissing(all, _rundown) ? Warn(MenuText.Plain(_rundown)) : MenuText.Plain(_rundown)));
		screen2.AddTab(UIText.Plain(text2 + (_rundownOpen ? " ^" : " v")), _rundownOpen || _rundown != null, delegate
		{
			_rundownOpen = !_rundownOpen;
			screen2.Rebuild();
		});
		int num = all.Count((ReplayEntry e) => e.Header == null);
		if (num > 0)
		{
			screen2.AddTab(UIText.Plain(Counted(_ui.Text("list.oldfiles"), num)), _section == 4, delegate
			{
				_section = 4;
				_rundown = null;
				_rundownOpen = false;
				screen2.Rebuild();
			});
		}
		static string Counted(string text, int count)
		{
			return text + "  " + count.ToString(CultureInfo.InvariantCulture);
		}
	}

	private static bool RundownMissing(IEnumerable<ReplayEntry> all, string name)
	{
		string name2 = name;
		return all.Where((ReplayEntry e) => e.Header != null && RundownLabel(e) == name2).All((ReplayEntry e) => RundownNames.Refusal(e) != null);
	}

	private static void RundownChoices(MenuScreen screen, MenuScreenWindow list, IReadOnlyCollection<ReplayEntry> all)
	{
		MenuScreenWindow list2 = list;
		IReadOnlyCollection<ReplayEntry> all2 = all;
		MenuScreen screen2 = screen;
		int inSection = ((_section != 4) ? _section : 0);
		list2.Columns(new float[1] { 85f }, 1);
		Option(null, _ui.Text("list.allrundowns"), _rundown == null);
		string unknown = _ui.Text("list.unknownrundown");
		foreach (IGrouping<string, ReplayEntry> item in (from g in all2.Where((ReplayEntry e) => e.Header != null).GroupBy(RundownLabel)
			orderby g.Key == unknown
			select g).ThenBy<IGrouping<string, ReplayEntry>, string>((IGrouping<string, ReplayEntry> g) => g.Key, StringComparer.OrdinalIgnoreCase))
		{
			string key = item.Key;
			bool flag = item.All((ReplayEntry e) => RundownNames.Refusal(e) != null);
			Option(key, (key == unknown) ? Dim(key) : (flag ? Warn(MenuText.Plain(key)) : MenuText.Plain(key)), _rundown == key);
			if (flag)
			{
				list2.Tooltip(UIText.Plain(key), UIText.Plain(RundownNames.Refusal(item.First()) ?? key));
			}
		}
		void Option(string? name, string label, bool selected)
		{
			string name2 = name;
			list2.AddRow(new string[2]
			{
				label,
				all2.Count((ReplayEntry e) => Shown(e, inSection, name2)).ToString(CultureInfo.InvariantCulture)
			}, delegate
			{
				_rundown = name2;
				_section = inSection;
				_rundownOpen = false;
				screen2.Rebuild();
			}, selected);
		}
	}

	private static void SortRow(MenuScreenWindow list)
	{
		MenuScreenWindow list2 = list;
		list2.Columns(Columns);
		UIText[] array = new UIText[SortChoices.Length];
		int current = -1;
		for (int i = 0; i < SortChoices.Length; i++)
		{
			bool flag = SortChoices[i] == _sort;
			if (flag)
			{
				current = i;
			}
			array[i] = (flag ? UIText.Plain(_ui.Text(SortKeys[i]) + (_descending ? " v" : " ^")) : UIText.Key(SortKeys[i]));
		}
		list2.AddHeader(delegate(int column)
		{
			Sort(list2, SortChoices[column]);
		}, current, array);
		int num = Math.Max(0, Plugin.DiskLimitMb.Value);
		list2.Tooltip(UIText.Key("list.title"), (num > 0) ? UIText.Key("list.keeplimit", 20, num) : UIText.Key("list.keep", 20));
	}

	internal static string RundownLabel(ReplayEntry e)
	{
		return RundownNames.Name(e) ?? _ui.Text("list.unknownrundown");
	}

	internal static string Say(string key, params object[] args)
	{
		return _ui.Text(key, args);
	}

	private static string Dim(string text)
	{
		return UIKitColors.Tint(text, UIKitColors.Faded(UIKitColors.MenuText, 0.55f));
	}

	private static string Value(string text)
	{
		return UIKitColors.Tint(text, UIKitColors.MenuText);
	}

	private static string Alert(string text)
	{
		return UIKitColors.Tint(text, UIKitColors.Alert);
	}

	private static string Warn(string text)
	{
		return UIKitColors.Tint(text, UIKitColors.Warn);
	}

	private static bool Shown(ReplayEntry e, int section, string? rundown)
	{
		if (section == 4)
		{
			return e.Header == null;
		}
		bool flag = e.Header != null && (rundown == null || RundownLabel(e) == rundown);
		if (flag)
		{
			flag = section switch
			{
				1 => e.Starred,
				2 => e.Outcome == ForgeReplay.Outcome.Success,
				3 => e.Outcome != ForgeReplay.Outcome.Success,
				_ => true,
			};
		}
		return flag;
	}

	private static IEnumerable<ReplayEntry> Sorted(IEnumerable<ReplayEntry> entries)
	{
		List<ReplayEntry> source = entries.ToList();
		IEnumerable<ReplayEntry> readable = source.Where((ReplayEntry e) => e.Header != null);
		IOrderedEnumerable<ReplayEntry> orderedEnumerable = _sort switch
		{
			1 => by<string>((ReplayEntry e) => RundownLabel(e)),
			4 => by<uint>((ReplayEntry e) => e.DurationMs),
			5 => by<int>((ReplayEntry e) => (int)e.Outcome),
			_ => by<DateTime>((ReplayEntry e) => e.Start),
		};
		IOrderedEnumerable<ReplayEntry> first;
		if (_sort != 3)
		{
			first = orderedEnumerable.ThenByDescending((ReplayEntry e) => e.Start);
		}
		else
		{
			IOrderedEnumerable<ReplayEntry> orderedEnumerable2 = orderedEnumerable;
			first = orderedEnumerable2;
		}
		return first.Concat(from e in source
			where e.Header == null
			orderby e.Start descending
			select e);
		IOrderedEnumerable<ReplayEntry> by<T>(Func<ReplayEntry, T> key) where T : notnull
		{
			if (!_descending)
			{
				return readable.OrderBy(key);
			}
			return readable.OrderByDescending(key);
		}
	}

	private static void Sort(MenuScreenWindow list, int column)
	{
		if (column == _sort)
		{
			_descending = !_descending;
		}
		else
		{
			_sort = column;
			_descending = column == 3;
		}
		_entries = Sorted(_entries).ToList();
		list.Refresh();
	}

	private static List<MenuScreenWindow.MenuLine> Entry(ReplayEntry e)
	{
		string text = (e.Starred ? (Extra(_ui.Text("list.starmark")) + " ") : "");
		List<MenuScreenWindow.MenuLine> list;
		if (e.Header == null)
		{
			list = new List<MenuScreenWindow.MenuLine>();
			list.Add(new MenuScreenWindow.MenuLine(new string[4]
			{
				text + Dim(Path.GetFileNameWithoutExtension(e.Path)),
				"",
				"",
				Alert(_ui.Text(ShortKey(e)))
			}, Columns, NoRight));
			list.Add(new MenuScreenWindow.MenuLine(new string[2]
			{
				"",
				When(e)
			}, Columns, NoRight));
			return list;
		}
		string text2 = ((e.Header.Players.Count <= 1) ? _ui.Text("list.solo") : _ui.Text("list.people", e.Header.Players.Count));
		if (RundownNames.Refusal(e) != null)
		{
			list = new List<MenuScreenWindow.MenuLine>();
			list.Add(new MenuScreenWindow.MenuLine(new string[4]
			{
				text + Dim(LevelName(e)),
				Dim(When(e)),
				Dim(Duration(e)),
				Warn(_ui.Text("list.unavailable"))
			}, Columns, NoRight));
			list.Add(new MenuScreenWindow.MenuLine(new string[2]
			{
				Dim(text2),
				Dim(Counts(e))
			}, Columns, NoRight));
			return list;
		}
		list = new List<MenuScreenWindow.MenuLine>();
		list.Add(new MenuScreenWindow.MenuLine(new string[4]
		{
			text + LevelName(e),
			When(e),
			Duration(e),
			Outcome(e)
		}, Columns, NoRight));
		list.Add(new MenuScreenWindow.MenuLine(new string[2]
		{
			Dim(text2),
			Counts(e)
		}, Columns, NoRight));
		return list;
	}

	private static string Grade(ReplayEntry e, int slot)
	{
		RatingTable table = RatingStore.Table;
		if (table != null)
		{
			MemberRating[] array = RatingStore.OfRecording(e.Path);
			if (array != null)
			{
				MemberRating memberRating = array[slot];
				if ((object)memberRating != null && memberRating.Grade >= 0)
				{
					return Value(table.Grades[memberRating.Grade].Name);
				}
			}
		}
		return Dim("—");
	}

	private static void RatingText(MenuScreenWindow details, ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		if (header == null)
		{
			return;
		}
		RatingTable table = RatingStore.Table;
		if (table == null)
		{
			return;
		}
		MemberRating[] array = RatingStore.OfRecording(e.Path);
		if (array == null)
		{
			return;
		}
		details.Columns(new float[7] { 20f, 30f, 40f, 50f, 60f, 70f, 80f }, 1, 2, 3, 4, 5, 6);
		List<UIText> list = new List<UIText> { UIText.Key("list.rating") };
		string[] dimensions = RatingMetrics.Dimensions;
		foreach (string text in dimensions)
		{
			list.Add(UIText.Key("rating.dim." + text));
		}
		list.Add(UIText.Key("rating.total"));
		details.AddHeader(list.ToArray());
		details.Tooltip(UIText.Key("list.rating"), UIText.Key("rating.legend"));
		for (int j = 0; j < 4; j++)
		{
			MemberRating memberRating = array[j];
			if ((object)memberRating == null)
			{
				continue;
			}
			List<string> list2 = new List<string> { SlotName(header, null, j) };
			DimensionScore[] dimensions2 = memberRating.Dimensions;
			for (int i = 0; i < dimensions2.Length; i++)
			{
				DimensionScore dimensionScore = dimensions2[i];
				double? score = dimensionScore.Score;
				if (score.HasValue)
				{
					double valueOrDefault = score.GetValueOrDefault();
					string text2 = ((int)Math.Round(valueOrDefault * 100.0)).ToString(CultureInfo.InvariantCulture);
					list2.Add(dimensionScore.Estimated ? Warn(_ui.Text("estimate", text2)) : Value(text2));
				}
				else
				{
					list2.Add(Dim("—"));
				}
			}
			string item;
			if (memberRating.Grade >= 0)
			{
				string name = table.Grades[memberRating.Grade].Name;
				double? score = memberRating.Score;
				object obj;
				if (score.HasValue)
				{
					double valueOrDefault2 = score.GetValueOrDefault();
					obj = "  " + ((int)Math.Round(valueOrDefault2 * 100.0)).ToString(CultureInfo.InvariantCulture);
				}
				else
				{
					obj = "";
				}
				item = Value(name + (string?)obj);
			}
			else
			{
				item = Dim(_ui.Text("rating.fewdims"));
			}
			list2.Add(item);
			details.AddRow(list2.ToArray());
		}
	}

	private static string ShortKey(ReplayEntry e)
	{
		if (!e.Converting)
		{
			if (e.ConversionError == null)
			{
				return "short.damaged";
			}
			return "short.conversionfailed";
		}
		return "short.converting";
	}

	private static string When(ReplayEntry e)
	{
		if (!(e.Start == default(DateTime)))
		{
			return Day(e.Start);
		}
		return Dim("—");
	}

	private static string Day(DateTime at)
	{
		string text = at.ToString("HH:mm", CultureInfo.InvariantCulture);
		return (DateTime.Now.Date - at.Date).Days switch
		{
			1 => _ui.Text("list.yesterday", text),
			0 => _ui.Text("list.today", text),
			_ => at.ToString("MM-dd", CultureInfo.InvariantCulture) + " " + text,
		};
	}

	private static string Counts(ReplayEntry e)
	{
		if (e.Summary == null || e.Header == null)
		{
			return Dim("—");
		}
		int num = 0;
		int num2 = 0;
		bool flag = !e.Header.RecorderIsHost && e.Header.Players.Count > 1;
		if (flag)
		{
			if (!Totals.TryGetValue(e.Path, out (int, int) value))
			{
				RatingOnly.Remove(e.Path);
				Wanted.TryAdd(e.Path, e.Header);
				return Dim("—");
			}
			(num, num2) = value;
		}
		else
		{
			PlayerStats[] players = e.Summary.Players;
			foreach (PlayerStats playerStats in players)
			{
				num += playerStats.Kills;
				num2 += playerStats.Downs;
			}
		}
		string text = num.ToString(CultureInfo.InvariantCulture);
		if (flag && num > 0)
		{
			text = Warn(_ui.Text("estimate", text));
		}
		return _ui.Text("list.counts", text, num2.ToString(CultureInfo.InvariantCulture));
	}

	private static string Duration(ReplayEntry e)
	{
		if (e.Header != null)
		{
			return TimelineMath.Clock(e.DurationMs);
		}
		return Dim("—");
	}

	private static string Outcome(ReplayEntry e)
	{
		if (e.Header == null)
		{
			return Dim(_ui.Text("list.unreadable"));
		}
		return e.Outcome switch
		{
			ForgeReplay.Outcome.Success => _ui.Text("list.success"),
			ForgeReplay.Outcome.Failed => Alert(_ui.Text("list.failed")),
			ForgeReplay.Outcome.Left => Dim(_ui.Text("list.left")),
			_ => e.Complete ? Dim(_ui.Text("list.none")) : Warn(_ui.Text("list.unfinished")),
		};
	}

	private static void Details(MenuScreen screen, MenuScreenWindow details)
	{
		MenuScreenWindow details2 = details;
		MenuScreen screen2 = screen;
		ReplayEntry e = Chosen();
		if ((object)e == null)
		{
			return;
		}
		details2.SetHeader(UIText.Plain(LevelName(e) + "  " + ((e.Header == null) ? Alert(_ui.Text(ShortKey(e))) : Outcome(e))));
		string text = Unplayable(e);
		if (e.Header == null)
		{
			details2.AddField(UIText.Key("list.start"), When(e));
			details2.AddField(UIText.Key("list.size"), Size(e.Path));
		}
		else
		{
			if (_page != 0)
			{
				details2.AddRow(UIText.Plain(Extra(_ui.Text("list.back")) + "   " + Dim(_ui.Text((_page == 1) ? "list.estimates" : "list.pagefile"))), delegate
				{
					_page = 0;
					details2.Refresh();
				});
			}
			if (_page == 0)
			{
				RunPage(details2, e);
			}
			else if (_page == 1)
			{
				Estimates(details2, e);
				RatingText(details2, e);
			}
			else
			{
				FilePage(details2, e);
			}
		}
		details2.Buttons(1.25f, 1f, 1f);
		if (e.Header == null)
		{
			details2.AddButton(UIText.Key("list.play"), delegate
			{
			}, main: true, 0, enabled: false, UIText.Plain(text));
			details2.AddButton(UIText.Key("list.folder"), delegate
			{
				Reveal(e.Path);
			}, main: false, 1);
			DeleteButton(screen2, details2, e, 2);
			return;
		}
		bool flag = text == null;
		if (flag && OthersInLobby())
		{
			details2.AddConfirmButton("play:" + e.Path, UIText.Key("list.play"), UIText.Key("list.leaveplay"), UIText.Key("list.cancel"), delegate
			{
				Choose(e);
			}, main: true);
		}
		else
		{
			details2.AddButton(UIText.Key("list.play"), delegate
			{
				Choose(e);
			}, main: true, 0, flag, (text == null) ? null : UIText.Plain(text));
		}
		details2.AddButton(UIText.Key(e.Starred ? "list.unstar" : "list.dostar"), delegate
		{
			Star(screen2, e);
		}, main: false, 1);
		details2.AddButton(UIText.Plain(_ui.Text("list.more") + (_more ? " ^" : " v")), delegate
		{
			_more = !_more;
			details2.Refresh();
		}, main: false, 2);
		if (_more)
		{
			details2.AddButton(UIText.Key("list.estimates"), delegate
			{
				_page = 1;
				details2.Refresh();
			}, main: false, 1);
			details2.AddButton(UIText.Key("list.pagefile"), delegate
			{
				_page = 2;
				details2.Refresh();
			}, main: false, 2);
			details2.AddButton(UIText.Key("list.export"), delegate
			{
				Export(screen2, e);
			}, main: false, 1);
			details2.AddButton(UIText.Key("list.folder"), delegate
			{
				Reveal(e.Path);
			}, main: false, 2);
			DeleteButton(screen2, details2, e, 1);
		}
	}

	private static void DeleteButton(MenuScreen screen, MenuScreenWindow details, ReplayEntry e, int column)
	{
		MenuScreen screen2 = screen;
		ReplayEntry e2 = e;
		details.AddConfirmButton("delete:" + e2.Path, UIText.Key("list.delete"), UIText.Key("list.deleteconfirm"), UIText.Key("list.cancel"), delegate
		{
			Delete(screen2, e2);
		}, main: false, column);
	}

	private static void RunPage(MenuScreenWindow details, ReplayEntry e)
	{
		MenuScreenWindow details2 = details;
		string text = (string.IsNullOrEmpty(e.Header.RecorderName) ? Dim("—") : (PlayerName.Rich(e.Header.RecorderName) + "  " + Dim(_ui.Text(e.Header.RecorderIsHost ? "list.host" : "list.client"))));
		details2.Columns(new float[2] { 34f, 56f });
		details2.AddRow(new string[3]
		{
			When(e),
			Duration(e),
			text
		});
		Players(details2, e);
		RunReport runReport = Summary(e)?.Report;
		if (runReport != null)
		{
			WaveStat waveStat = ((runReport.FiercestWave >= 0) ? runReport.Waves[runReport.FiercestWave] : null);
			Line("sum.fiercest", (waveStat == null) ? Dim("—") : _ui.Text("sum.wavetext", TimelineMath.Clock(waveStat.StartMs), waveStat.Spawned, (int)MathF.Round((float)(waveStat.EndMs - waveStat.StartMs) / 1000f)));
			Line("sum.danger", runReport.Danger(out var timeMs, out var hunters) ? _ui.Text("sum.dangertext", hunters, TimelineMath.Clock(timeMs)) : Dim("—"));
		}
		void Line(string key, string value)
		{
			details2.AddField(UIText.Key(key), value);
		}
	}

	private static void FilePage(MenuScreenWindow details, ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		details.AddField(UIText.Key("list.size"), Size(e.Path));
		details.AddField(UIText.Key("list.build"), header.GameRevision.ToString(CultureInfo.InvariantCulture) + ((header.GameRevision == Version.Revision) ? "" : ("  " + Warn(_ui.Text("list.thisbuild", Version.Revision)))));
		Analysis analysis = Summary(e);
		RecordingHealth recordingHealth = e.Summary?.Health;
		if (recordingHealth != null)
		{
			details.AddParagraph(UIText.Plain(_ui.Text("sum.complete") + ": " + _ui.Text("sum.completetext", recordingHealth.LostSamples, recordingHealth.LostEvents, recordingHealth.HookFailures, recordingHealth.MaxQueue, recordingHealth.Hitches, recordingHealth.Percentile(0.5).ToString("0", CultureInfo.InvariantCulture), recordingHealth.Percentile(0.95).ToString("0", CultureInfo.InvariantCulture), (analysis?.Report?.SkippedEvents).GetValueOrDefault())));
		}
		string text = analysis?.ReportFailure;
		if (text != null)
		{
			details.AddParagraph(UIText.Plain(_ui.Text("sum.reportfailtext", text)));
		}
		Content(details, header);
		Mods(details, header);
	}

	private static void Export(MenuScreen screen, ReplayEntry e)
	{
		Analysis analysis = Summary(e);
		if (analysis == null)
		{
			screen.Toast(UIText.Key(IsReading(e.Path) ? "list.reading" : "export.failed"), NoticeTone.Warn, 10f);
			return;
		}
		try
		{
			string fullPath = Path.GetFullPath(Write(e, analysis));
			Reveal(fullPath);
			screen.Toast(UIText.Key("export.done", fullPath), NoticeTone.Info, 10f);
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Exporting the statistics of " + e.Path + " failed: " + ex);
			screen.Toast(UIText.Key("export.failed"), NoticeTone.Alert, 12f, UIText.Key("list.viewlog"), ViewLog);
		}
	}

	private static string Write(ReplayEntry e, Analysis analysis)
	{
		string text = StatsExport.PathOf(e.Path);
		Store.WriteText(text, StatsExport.Json(analysis, e.Header, e.DurationMs, Highlights.Pick(analysis, Replayer.Boss), e.Summary));
		return text;
	}

	internal static string ExportStats(ReplayEntry e, bool reveal = false)
	{
		PollSummaries();
		Analysis analysis = Summary(e);
		if (analysis == null)
		{
			if (!Summaries.ContainsKey(e.Path))
			{
				return "reading " + Path.GetFileName(e.Path) + ", ask again";
			}
			return "export failed: " + Path.GetFileName(e.Path) + " cannot be read";
		}
		try
		{
			string text = Write(e, analysis);
			if (reveal)
			{
				Reveal(text);
			}
			return "exported " + Path.GetFullPath(text) + " bytes=" + new FileInfo(text).Length;
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Exporting the statistics of " + e.Path + " failed: " + ex.Message);
			return "export failed: " + ex.Message;
		}
	}

	private static void Delete(MenuScreen screen, ReplayEntry entry)
	{
		if (string.Equals(entry.Path, Session.FilePath, StringComparison.OrdinalIgnoreCase))
		{
			screen.Toast(UIText.Key("delete.recording"), NoticeTone.Warn);
			return;
		}
		try
		{
			ReplayLibrary.Delete(entry.Path);
			if (_chosen == entry.Path)
			{
				_chosen = null;
			}
			Forget(entry.Path);
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Deleting " + entry.Path + " failed: " + ex);
			screen.Toast(UIText.Key("delete.failed"), NoticeTone.Alert, 12f, UIText.Key("list.viewlog"), ViewLog);
		}
		screen.Rebuild();
	}

	private static void Reveal(string path)
	{
		string fullPath = Path.GetFullPath(path);
		try
		{
			Process.Start("explorer.exe", "/select,\"" + fullPath + "\"");
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Selecting " + fullPath + " in the file manager failed: " + ex.Message);
			Application.OpenURL(new Uri(Path.GetDirectoryName(fullPath)).AbsoluteUri);
		}
	}

	private static void ViewLog()
	{
		Reveal(Path.Combine(Paths.BepInExRootPath, "LogOutput.log"));
	}

	private static string Size(string path)
	{
		try
		{
			return Bytes(new FileInfo(path).Length);
		}
		catch (Exception)
		{
			return "—";
		}
	}

	private static string Bytes(long bytes)
	{
		if (bytes < 1048576)
		{
			return ((double)bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
		}
		return ((double)bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
	}

	private static void Players(MenuScreenWindow details, ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		Analysis analysis = Summary(e);
		List<int> list = Slots(header, analysis);
		details.Columns(new float[4] { 32f, 51f, 68f, 84f }, 1, 2, 3, 4);
		List<string[]> list2 = new List<string[]>();
		bool guessed = false;
		int num = 0;
		int num2 = 0;
		float num3 = 0f;
		PlayerStats[] array = analysis?.Players ?? e.Summary?.Players;
		foreach (int item in list)
		{
			int slot = item;
			if (array != null && slot < array.Length)
			{
				PlayerStats playerStats = array[slot];
				num += playerStats.Kills;
				num2 += playerStats.Downs;
				num3 += playerStats.BulletDamage + playerStats.MeleeDamage + playerStats.ExplosionDamage;
			}
			PlayerStats s;
			if (analysis == null)
			{
				RunSummary summary = e.Summary;
				if (summary != null && slot < summary.Players.Length && IsReading(e.Path))
				{
					PlayerStats playerStats2 = summary.Players[slot];
					string text = ((header.RecorderIsHost || header.Players.Count == 1) ? playerStats2.Kills.ToString(CultureInfo.InvariantCulture) : Dim("—"));
					string text2 = ((header.RecorderIsHost || slot == header.RecorderSlot) ? Whole(playerStats2.BulletDamage + playerStats2.MeleeDamage + playerStats2.ExplosionDamage) : Dim("—"));
					list2.Add(new string[5]
					{
						SlotName(header, analysis, slot),
						text2,
						text,
						Whole(playerStats2.Downs),
						Grade(e, slot)
					});
				}
				else
				{
					list2.Add(new string[5]
					{
						SlotName(header, analysis, slot),
						Dim("—"),
						Dim("—"),
						Dim("—"),
						Grade(e, slot)
					});
				}
			}
			else
			{
				s = analysis.Players[slot];
				list2.Add(new string[5]
				{
					SlotName(header, analysis, slot),
					Settled(StatRow.Damage),
					Settled(StatRow.Kills),
					Settled(StatRow.Downs),
					Grade(e, slot)
				});
			}
			string Settled(StatRow row)
			{
				StatCell cell = ReplayFeed.Cell(row, s, analysis, slot, 0f);
				guessed |= cell.Quality == StatQuality.Estimate;
				return Cell(cell);
			}
		}
		details.AddHeader(UIText.Plain(_ui.Text("list.team") + (guessed ? "  (i)" : "")), UIText.Key("list.damage"), UIText.Key("stats.kills"), UIText.Key("stats.downs"), UIText.Key("list.rating"));
		if (guessed)
		{
			details.Tooltip(UIText.Key("list.team"), UIText.Plain(EstimateWhy(guessedKills: true, guessedRest: false)));
		}
		foreach (string[] item2 in list2)
		{
			details.AddRow(item2);
		}
		string text3 = ((analysis != null) ? Cell(ReplayFeed.TeamDamage(analysis.Players, analysis, list)) : (header.RecorderIsHost ? Whole(num3) : Dim("—")));
		if (array != null && list.Count > 1)
		{
			details.AddRow(new string[5]
			{
				Dim(_ui.Text("sum.team")),
				text3,
				num.ToString(CultureInfo.InvariantCulture),
				num2.ToString(CultureInfo.InvariantCulture),
				""
			});
		}
		if (analysis == null && IsReading(e.Path))
		{
			details.AddRow(UIText.Plain(Dim(_ui.Text("list.reading"))));
		}
		static string Whole(float value)
		{
			return ((int)MathF.Round(value)).ToString(CultureInfo.InvariantCulture);
		}
	}

	private static List<int> Slots(ReplayHeader header, Analysis? analysis)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < 4; i++)
		{
			if (ReplayFeed.EverHeld(i, header.Players, analysis?.Presence ?? NoPresence))
			{
				list.Add(i);
			}
		}
		return list;
	}

	private static string SlotName(ReplayHeader header, Analysis? analysis, int slot)
	{
		return UIKitColors.Tint(MenuText.Plain(PlayerName.Plain(ReplayFeed.Holder(slot, uint.MaxValue, header.Players, analysis?.Presence ?? NoPresence, _ui.Text("player.slot", slot + 1)).Name)), ReplayScreen.SlotColour(slot));
	}

	private static void Estimates(MenuScreenWindow details, ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		Analysis analysis = Summary(e);
		if (analysis == null)
		{
			details.AddRow(UIText.Plain(Dim(_ui.Text(IsReading(e.Path) ? "list.reading" : "list.unreadable"))));
			return;
		}
		List<int> list = Slots(header, analysis);
		if (list.Count == 0)
		{
			return;
		}
		bool flag = false;
		float fullHealth = ReplayScreen.FullHealth();
		List<string[]> list2 = new List<string[]>();
		StatRow[] inferredRows = ReplayFeed.InferredRows;
		foreach (StatRow row in inferredRows)
		{
			string[] array = new string[list.Count + 1];
			array[0] = _ui.Text(ReplayFeed.Key(row));
			for (int j = 0; j < list.Count; j++)
			{
				StatCell cell = ReplayFeed.Cell(row, analysis.Players[list[j]], analysis, list[j], fullHealth);
				flag |= cell.Quality == StatQuality.Estimate;
				array[j + 1] = Cell(cell);
			}
			list2.Add(array);
		}
		float[] array2 = new float[list.Count];
		int[] array3 = new int[list.Count];
		for (int k = 0; k < list.Count; k++)
		{
			array2[k] = 32f + 68f * (float)k / (float)list.Count;
			array3[k] = k + 1;
		}
		details.Columns(array2, array3);
		UIText[] array4 = new UIText[list.Count + 1];
		array4[0] = UIText.Plain(flag ? "(i)" : " ");
		for (int l = 0; l < list.Count; l++)
		{
			array4[l + 1] = UIText.Plain(SlotName(header, analysis, list[l]));
		}
		details.AddHeader(array4);
		if (flag)
		{
			details.Tooltip(UIText.Key("list.estimates"), UIText.Plain(EstimateWhy(guessedKills: false, guessedRest: true)));
		}
		foreach (string[] item in list2)
		{
			details.AddRow(item);
		}
	}

	internal static string EstimateWhy(bool guessedKills, bool guessedRest)
	{
		if (!(guessedKills && guessedRest))
		{
			if (!guessedKills)
			{
				if (!guessedRest)
				{
					return "";
				}
				return _ui.Text("estimate.nearby");
			}
			return _ui.Text("estimate.client");
		}
		return _ui.Text("estimate.client") + "\n" + _ui.Text("estimate.nearby");
	}

	private static string Cell(StatCell cell)
	{
		return cell.Quality switch
		{
			StatQuality.Estimate => Warn(_ui.Text("estimate", cell.Text)),
			StatQuality.Empty => Dim(cell.Text),
			_ => Value(cell.Text),
		};
	}

	private static Analysis? Summary(ReplayEntry e)
	{
		if (Summaries.TryGetValue(e.Path, out Analysis value))
		{
			Touch(e.Path);
			return value;
		}
		if (_reading?.Path != e.Path)
		{
			StartRead(e.Path, e.Header, keep: true, e.Complete);
		}
		return null;
	}

	private static bool IsReading(string path)
	{
		return _reading?.Path == path;
	}

	private static void StartRead(string path, ReplayHeader header, bool keep, bool complete = true)
	{
		Stop();
		try
		{
			CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
			_reading = new Reading
			{
				Path = path,
				Keep = keep,
				Complete = complete,
				Header = header,
				Cancel = cancellationTokenSource,
				Task = Replayer.Analyse(path, header, cancellationTokenSource.Token)
			};
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("The recording " + Path.GetFileName(path) + " could not be read for its details: " + ex.Message);
			Summaries[path] = null;
		}
	}

	private static void Stop()
	{
		if (_reading != null)
		{
			_reading.Cancel.Cancel();
			_reading = null;
		}
	}

	private static void Touch(string path)
	{
		Recent.Remove(path);
		Recent.Add(path);
		while (Recent.Count > 3)
		{
			Summaries.Remove(Recent[0]);
			Recent.RemoveAt(0);
		}
	}

	private static void Forget(string path)
	{
		if (_reading?.Path == path)
		{
			Stop();
		}
		Summaries.Remove(path);
		Recent.Remove(path);
		Totals.Remove(path);
		Wanted.Remove(path);
		RatingOnly.Remove(path);
	}

	private static void Moved(string from, string to)
	{
		if (_reading?.Path == from)
		{
			Stop();
		}
		if (Summaries.Remove(from, out Analysis value))
		{
			Summaries[to] = value;
			Recent.Remove(from);
			Recent.Add(to);
		}
		if (Totals.Remove(from, out (int, int) value2))
		{
			Totals[to] = value2;
		}
		Wanted.Remove(from);
		RatingOnly.Remove(from);
	}

	private static void Release()
	{
		Stop();
		Summaries.Clear();
		Recent.Clear();
		Wanted.Clear();
		RatingOnly.Clear();
	}

	private static void PollSummaries()
	{
		if ((_reading != null || Summaries.Count > 0 || Wanted.Count > 0) && (!CanStart() || Frame.UnscaledTime - _lastBuilt > 60f))
		{
			Release();
		}
		if (_reading == null)
		{
			if (Wanted.Count > 0 && !Replayer.Starting)
			{
				var (text2, header) = Wanted.First();
				Wanted.Remove(text2);
				StartRead(text2, header, keep: false);
			}
			else if (Wanted.Count == 0)
			{
				RatingStore.Flush();
			}
			return;
		}
		Reading reading = _reading;
		if (!reading.Task.IsCompleted)
		{
			return;
		}
		_reading = null;
		if (reading.Task.IsCanceled)
		{
			return;
		}
		if (reading.Task.IsFaulted)
		{
			Plugin.Logger.Error("The recording " + Path.GetFileName(reading.Path) + " could not be read for its details: " + reading.Task.Exception?.GetBaseException().Message);
			Summaries[reading.Path] = null;
			RatingStore.Skip(reading.Path);
			ReadIn(reading.Path, rows: false);
			return;
		}
		Analysis result = reading.Task.Result;
		int num = 0;
		int num2 = 0;
		PlayerStats[] players = result.Players;
		foreach (PlayerStats playerStats in players)
		{
			num += playerStats.Kills;
			num2 += playerStats.Downs;
		}
		Totals[reading.Path] = (num, num2);
		if (reading.Complete)
		{
			RatingStore.Record(reading.Path, reading.Header, result);
		}
		if (reading.Keep)
		{
			Summaries[reading.Path] = result;
			Touch(reading.Path);
		}
		if (reading.Keep || !RatingOnly.Remove(reading.Path))
		{
			ReadIn(reading.Path, rows: true);
		}
	}

	private static void ReadIn(string path, bool rows)
	{
		string path2 = path;
		MenuScreenWindow list = _list;
		if (list != null && list.Shown)
		{
			if (rows && _entries.Any(delegate(ReplayEntry e)
			{
				if (e.Path == path2)
				{
					ReplayHeader header = e.Header;
					if (header != null && !header.RecorderIsHost)
					{
						return header.Players.Count > 1;
					}
				}
				return false;
			}))
			{
				list.Refresh();
			}
			if (path2 == _chosen)
			{
				_details?.Refresh();
			}
		}
	}

	internal static string LevelName(ReplayEntry e)
	{
		string text = MenuText.Plain(RundownLabel(e));
		string text2 = RundownNames.Code(e);
		return text + ((text2 != null) ? (" · " + text2) : "");
	}

	internal static void Show(int section, string rundown, string file, int page)
	{
		string file2 = file;
		_section = section;
		_rundown = ((rundown.Length > 0) ? rundown : null);
		_page = page;
		if (file2.Length > 0)
		{
			_chosen = ReplayLibrary.List(Plugin.ReplayFolder).FirstOrDefault((ReplayEntry e) => Path.GetFileName(e.Path) == file2)?.Path ?? _chosen;
		}
		_built?.Rebuild();
	}

	private static void Star(MenuScreen screen, ReplayEntry entry)
	{
		try
		{
			string text = ReplayShelf.Star(entry, !entry.Starred, Plugin.ReplayFolder, Session.FilePath);
			if (text != null)
			{
				_chosen = text;
				Moved(entry.Path, text);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Starring " + entry.Path + " failed: " + ex);
			screen.Toast(UIText.Key("star.failed"), NoticeTone.Alert, 12f, UIText.Key("list.viewlog"), ViewLog);
		}
		screen.Rebuild();
	}

	private static string? Unplayable(ReplayEntry e)
	{
		if (e.Header == null)
		{
			if (e.Converting)
			{
				return _ui.Text("short.converting");
			}
			string conversionError = e.ConversionError;
			if (conversionError != null)
			{
				return _ui.Text("refuse.conversionfailed", conversionError);
			}
			return _ui.Text("refuse.damaged");
		}
		string text = RundownNames.Refusal(e);
		if (text != null)
		{
			return text;
		}
		if (!CanStart())
		{
			return _ui.Text(Replayer.Starting ? "list.starting" : "list.inlevel");
		}
		return null;
	}

	private static bool CanStart()
	{
		bool flag = !Replayer.Active && !Replayer.Starting;
		if (flag)
		{
			eGameStateName currentStateName = GameStateManager.CurrentStateName;
			bool flag2 = (uint)((int)currentStateName - 4) <= (uint)eGameStateName.Startup;
			flag = flag2;
		}
		return flag;
	}

	private static bool OthersInLobby()
	{
		if (SNet.IsInLobby && SNet.LobbyPlayers != null)
		{
			return SNet.LobbyPlayers.Count > 1;
		}
		return false;
	}

	private static void Choose(ReplayEntry entry)
	{
		if (CanStart())
		{
			Play(entry.Path);
		}
	}

	internal static bool Open()
	{
		if (_screen != null)
		{
			return _screen.Open();
		}
		return false;
	}

	internal static void Play(string path)
	{
		ReplayEntry replayEntry = ReplayLibrary.Find(Plugin.ReplayFolder, path);
		if (replayEntry?.Header == null || RundownNames.Refusal(replayEntry) != null)
		{
			Replayer.Start(path);
			return;
		}
		if (!SNet.IsInLobby)
		{
			SNet_Player localPlayer = SNet.LocalPlayer;
			if ((object)localPlayer == null || !localPlayer.IsInSessionHub)
			{
				Replayer.Start(path);
				return;
			}
		}
		_waitingFor = path;
		try
		{
			SNet.SessionHub.LeaveHub();
		}
		catch (Exception ex)
		{
			_waitingFor = null;
			Plugin.Logger.Error("Leaving the lobby for a replay failed: " + ex.Message);
		}
	}

	private static void Mods(MenuScreenWindow details, ReplayHeader header)
	{
		ModDifference modDifference = ModDifference.Of(header.Plugins, Session.PluginsHere());
		HashSet<string> hashSet = new HashSet<string>(modDifference.OnlyRecorded, StringComparer.Ordinal);
		Dictionary<string, string> dictionary = modDifference.OtherVersion.ToDictionary<(string, string, string), string, string>(((string Guid, string Recorded, string Here) v) => v.Guid, ((string Guid, string Recorded, string Here) v) => v.Here, StringComparer.Ordinal);
		Dictionary<string, string> dictionary2 = Session.PluginsHere().ToDictionary<PluginEntry, string, string>((PluginEntry p) => p.Guid, (PluginEntry p) => p.Version, StringComparer.Ordinal);
		details.Columns(new float[2] { 52f, 70f });
		details.AddHeader(UIText.Key("list.mods", header.Plugins.Count), UIText.Key("list.modversion"), UIText.Key("list.modnote"));
		foreach (PluginEntry item in header.Plugins.OrderBy<PluginEntry, string>((PluginEntry p) => ModName(p.Guid), StringComparer.OrdinalIgnoreCase))
		{
			string text = MenuText.Plain(ModName(item.Guid));
			string value;
			if (hashSet.Contains(item.Guid))
			{
				details.AddRow(new string[3]
				{
					Alert(text),
					Alert(item.Version),
					Alert(_ui.Text("mod.nothere"))
				});
			}
			else if (dictionary.TryGetValue(item.Guid, out value))
			{
				details.AddRow(new string[3]
				{
					Warn(text),
					Warn(item.Version),
					Warn(_ui.Text("mod.otherversion", value))
				});
			}
			else
			{
				details.AddRow(new string[3] { text, item.Version, "" });
			}
		}
		foreach (string item2 in modDifference.OnlyHere)
		{
			string text2 = MenuText.Plain(ModName(item2));
			details.AddRow(new string[3]
			{
				Extra(text2),
				Extra(dictionary2.TryGetValue(item2, out var value2) ? value2 : "—"),
				Extra(_ui.Text("mod.onlyhere"))
			});
		}
	}

	private static void Content(MenuScreenWindow details, ReplayHeader header)
	{
		if (header.Content.Count == 0)
		{
			return;
		}
		ContentDifference contentDifference = ContentDifference.Of(header.Content, Session.ContentHere());
		if (!contentDifference.Any)
		{
			details.AddField(UIText.Key("list.content"), _ui.Text("content.same"));
			return;
		}
		if (contentDifference.Missing.Count > 0)
		{
			details.AddField(UIText.Key("list.content"), Alert(_ui.Text("content.missing", string.Join("、", contentDifference.Missing))));
		}
		if (contentDifference.Changed.Count > 0)
		{
			details.AddField(UIText.Key("list.content"), Warn(_ui.Text("content.changed", string.Join("、", contentDifference.Changed))));
		}
	}

	private static string Extra(string text)
	{
		return UIKitColors.Tint(text, UIKitColors.MenuOver);
	}

	private static string ModName(string guid)
	{
		if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(guid, out var value) || string.IsNullOrEmpty(value.Metadata.Name))
		{
			return guid;
		}
		return value.Metadata.Name;
	}
}
