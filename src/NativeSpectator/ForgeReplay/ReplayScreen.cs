using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using ForgeCore;
using ForgeUI;
using GameData;
using LevelGeneration;
using Localization;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplayScreen
{
	private readonly record struct CardBlock(string Name, string Count, float Share = -1f);

	private enum Tab
	{
		Events,
		Highlights,
		Chat,
		Stats
	}

	private sealed class Shown<T> where T : IEquatable<T>
	{
		private T _value;

		private int _version = -1;

		private string _text = "";

		internal string Of(T value, Func<T, string> make)
		{
			if (_version != UITexts.Version || !_value.Equals(value))
			{
				_value = value;
				_version = UITexts.Version;
				_text = make(value);
			}
			return _text;
		}
	}

	private readonly record struct Pop(UnityEngine.Vector3 At, string Text, Color Colour, float Born);

	private readonly record struct ListRow(uint TimeMs, Color Colour, string Text, int Index)
	{
		internal string Clock { get; } = TimelineMath.Clock(TimeMs);

		[CompilerGenerated]
		private bool PrintMembers(StringBuilder builder)
		{
			builder.Append("TimeMs = ");
			builder.Append(TimeMs.ToString());
			builder.Append(", Colour = ");
			builder.Append(Colour.ToString());
			builder.Append(", Text = ");
			builder.Append((object?)Text);
			builder.Append(", Index = ");
			builder.Append(Index.ToString());
			return true;
		}
	}

	private enum StatsPage
	{
		Team,
		Rating,
		Weapons,
		Enemies,
		Resources,
		Level
	}

	private sealed class PageRow
	{
		internal string Label = "";

		internal StatCell[] Cells = Array.Empty<StatCell>();
	}

	private readonly record struct RatingBox(float Width, float Height, bool Wide, float Radius, float CardWidth);

	internal static readonly Color White = new Color(1f, 1f, 1f, 1f);

	internal static readonly Color Black = new Color(0f, 0f, 0f, 1f);

	private static readonly Color?[] NameColours = new Color?[4];

	private static UIKitMod _ui = null;

	private static HudElement? _hud;

	private static HudCanvas? _canvas;

	private static HudTimeline? _bar;

	private static GameHudHide? _hide;

	private static bool _onHudBefore;

	private static HintRow? _hints;

	private static bool _menuEsc;

	private static bool _wasCovered;

	private static float _closeFrom = -1f;

	private static bool _overPanel;

	private static bool _on;

	private static bool _auto = true;

	private static bool _showLog;

	private static bool _showEvents;

	private static bool _showStats;

	private static bool _showHighlights;

	private static bool _outlines = true;

	private static bool _board;

	private static bool _showMenu;

	private static bool _pinKeys;

	private static bool _overMore;

	private static bool _overKeys;

	private static bool _hidden;

	private static List<Highlight> _highlights = new List<Highlight>();

	private static readonly List<string> HighlightTexts = new List<string>();

	private static List<IdleSpan> _idle = new List<IdleSpan>();

	private static float _paceFrom;

	private static int _scroll;

	private static readonly bool[] NoAimTold = new bool[4];

	private static int _skippedTold;

	private static long _skippedNext;

	private static uint _lastSwitchMs;

	private static Analysis? _marked;

	private static string _title = "";

	private static string _subtitle = "";

	private static readonly string[] Names = new string[4];

	private static readonly string[] Loadouts = new string[4];

	private static readonly bool[] InRecording = new bool[4];

	private static readonly bool[] EverHeld = new bool[4];

	private static ReplayHeader? _header;

	private static int _presenceSeen = -1;

	private static List<KillLine> _kills = new List<KillLine>();

	private static readonly List<(string Killer, string Weapon, string Enemy)> KillTexts = new List<(string, string, string)>();

	private static StatCell[,] _stats = new StatCell[0, 0];

	private static readonly string[] TopWeapon = new string[4] { "", "", "", "" };

	private static readonly string[] TopEnemy = new string[4] { "", "", "", "" };

	private static readonly List<string> HowTexts = new List<string>();

	private static readonly string[] RowTitles = new string[ReplayFeed.Rows.Length];

	private static string _topWeaponTitle = "";

	private static string _topEnemyTitle = "";

	private static float _fullHealth = -1f;

	private static bool _hearingFailed;

	private static readonly Dictionary<ulong, Hearing?> Hearings = new Dictionary<ulong, Hearing?>();

	private static readonly byte[]?[] CardStatus = new byte[4][];

	private static readonly int[] CardHealth = new int[4] { -1, -1, -1, -1 };

	private static readonly int[] CardMove = new int[4];

	private static readonly CardBlock NoBlock = new CardBlock("", "");

	private static readonly InventorySlot[] BlockSlots = new InventorySlot[6]
	{
		InventorySlot.GearStandard,
		InventorySlot.GearSpecial,
		InventorySlot.GearMelee,
		InventorySlot.GearClass,
		InventorySlot.Consumable,
		InventorySlot.ResourcePack
	};

	private static readonly CardBlock[,] Blocks = new CardBlock[4, 6];

	private static readonly string[] CarryNames = new string[4] { "", "", "", "" };

	private static readonly Analysis?[] CardReport = new Analysis[4];

	private static readonly PlayerKit[] CardKit = new PlayerKit[4];

	private static readonly InventorySlot[] CardHeld = new InventorySlot[4];

	private static readonly bool[] CardDown = new bool[4];

	private static readonly float[] CardInfection = new float[4];

	private static CrosshairAttachment? _aim;

	private static bool _showMission = true;

	private static bool _showTeam = true;

	private static bool _showLower = true;

	private static bool _regionsOpen;

	private static bool _showResources;

	private static bool _hideWasDown;

	private static long _lastLanding = -1L;

	private static readonly List<PresenceLine> NoPresence = new List<PresenceLine>();

	private static Analysis? _rosterOf;

	private static readonly bool[] Known = new bool[4];

	private static StatsClock? _statsClock;

	private static bool _statsDirty;

	private static float _statsNext;

	private static readonly string[] HintNames = new string[3] { "", "", "" };

	private static bool _hintUi;

	private static bool _hintSet;

	private static readonly Shown<(ulong Data, string Close)> FoeTitle = new Shown<(ulong, string)>();

	private static readonly Shown<(int Left, int Full, bool About)> FoeHealth = new Shown<(int, int, bool)>();

	private static readonly Shown<int> HealthLine = new Shown<int>();

	private static readonly Shown<(string First, string Last)> WatchKeys = new Shown<(string, string)>();

	private static readonly List<(string Text, Color Ink, bool Bold)> InfoParts = new List<(string, Color, bool)>();

	private static readonly string?[] Percents = new string[101];

	internal static bool NumbersOn = true;

	internal static int PopsMade;

	private const uint PingMs = 6000u;

	private const uint GameLineMs = 6000u;

	private const float TagHeight = 2f;

	private static readonly (float X, float Y, float Width)[] TagsPlaced = new(float, float, float)[4];

	private const float PickReach = 48f;

	private const float PopSeconds = 1f;

	private const float PopRise = 0.6f;

	private const int PopsMost = 48;

	private static readonly List<Pop> Pops = new List<Pop>();

	private static readonly (string Head, string Body)[] ObjectiveTexts = new(string, string)[3];

	private static readonly (ulong Status, ulong Extra)[] ObjectiveSeen = new(ulong, ulong)[3];

	private static int _timerSeconds = -1;

	private static string _timerTitle = "";

	private static string _timerText = "";

	private static string _reactorText = "";

	private static byte[]? _reactorPayload;

	private const int TerminalRows = 14;

	private const float TerminalMax = 860f;

	private const float TerminalMin = 480f;

	private const float TerminalRow = 26f;

	private static readonly List<(string? Column, string Text)> TerminalShown = new List<(string, string)>();

	private static readonly List<TerminalText> TerminalSource = new List<TerminalText>();

	private static readonly List<string> TerminalBroken = new List<string>();

	private static (List<TerminalText>? Texts, ulong Terminal, int Last, float Wide) _terminalBuilt;

	private static float _terminalColumn;

	private static int _terminalTitleSlot = -1;

	private static string _terminalTitleName = "";

	private static string _terminalTitle = "";

	private static string _typedRaw = "";

	private static string _typedLine = "> ";

	private const float CardWide = 640f;

	private const float CardMost = 214f;

	private const float CardNarrow = 400f;

	private const float CardShort = 66f;

	private const float CardEmpty = 34f;

	private const float CardGap = 6f;

	private const float BlockGap = 8f;

	private const float BlockPx = 15f;

	private const float HeadRow = 44f;

	private const float Row = 34f;

	private const float Cut = 10f;

	private const float PlateAlpha = 1f;

	private const float PanelTitle = 50f;

	private const float PanelFoot = 12f;

	private const float ListLine = 28f;

	private const float ListMaxWidth = 900f;

	private const float ListMaxHeight = 800f;

	private const float ListMinWidth = 460f;

	private const float PopupMax = 860f;

	private const float StatsLegend = 36f;

	private const float Info = 26f;

	private const uint ChatMs = 8000u;

	private const int ChatLines = 4;

	private const float ExitSeconds = 1f;

	private const float TapSeconds = 0.35f;

	private static readonly string[] Numbers = new string[4] { "1", "2", "3", "4" };

	private static HudCanvas? _world;

	private static HudCanvas? _over;

	private static float _missionFull;

	private static float _menuRight;

	private static HudBox _missionBox;

	private static readonly Dictionary<(string Text, float Px, bool Bold, float Width), List<string>> WrapCache = new Dictionary<(string, float, bool, float), List<string>>();

	private static readonly bool[] CardFilled = new bool[4];

	private static bool _cardsOpen;

	private static readonly Color Lit = UIKitColors.Accent;

	private const float MenuMinWidth = 300f;

	private const float MenuRow = 40f;

	private const float MenuText = 44f;

	private const int MenuRows = 4;

	private const float MenuHeight = 176f;

	private static readonly string[] MenuKeys = new string[4] { "screen.outline", "screen.bright", "screen.fog", "screen.hideui" };

	private static readonly HudKeyGuide KeyGuide = new HudKeyGuide();

	private static bool _keysShown;

	private static readonly List<ListRow> EventRows = new List<ListRow>();

	private static readonly List<ListRow> HighlightRows = new List<ListRow>();

	private static readonly List<ListRow> ChatRows = new List<ListRow>();

	private static readonly float[] ListWidths = new float[3];

	private static readonly Shown<uint> DurationClock = new Shown<uint>();

	private static readonly Shown<string>[] ChatLabels = new Shown<string>[5]
	{
		new Shown<string>(),
		new Shown<string>(),
		new Shown<string>(),
		new Shown<string>(),
		new Shown<string>()
	};

	private static readonly Dictionary<ulong, string> ScanTexts = new Dictionary<ulong, string>();

	private const int ScanBarsShown = 3;

	private static readonly NoticeQueue Notices = new NoticeQueue(3);

	private static float _statsWidth;

	private static StatsPage _page;

	private static readonly HudTable TeamTable = new HudTable();

	private static readonly HudTable WeaponTable = new HudTable();

	private static readonly HudTable EnemyTable = new HudTable();

	private static readonly HudTable ResourceTable = new HudTable();

	private static readonly HudTable LevelTable = new HudTable();

	private static readonly Dictionary<string, PageRow> TeamExtra = new Dictionary<string, PageRow>();

	private static readonly StatCell None = new StatCell("—", StatQuality.Empty);

	private const float LevelWidth = 900f;

	private static readonly string[] PageKeys = new string[6] { "stats.page.team", "stats.page.rating", "stats.page.weapons", "stats.page.enemies", "stats.page.resources", "stats.page.level" };

	private static readonly MemberRating?[] Ratings = new MemberRating[4];

	private static readonly float[][] RatingScores = new float[4][]
	{
		Array.Empty<float>(),
		Array.Empty<float>(),
		Array.Empty<float>(),
		Array.Empty<float>()
	};

	private static readonly string[] CardGrades = new string[4] { "", "", "", "" };

	private static readonly Color[] CardGradeColours = new Color[4];

	private static readonly RadarChart[] CardRadars = new RadarChart[4]
	{
		new RadarChart(),
		new RadarChart(),
		new RadarChart(),
		new RadarChart()
	};

	private static readonly RadarChart BigRadar = new RadarChart();

	private static readonly HudTable CompareTable = new HudTable();

	private static string[] _dimensionLabels = Array.Empty<string>();

	private static string[] _ratingTips = Array.Empty<string>();

	private static string _ratingLegend = "";

	private static string _compareFor = "";

	private static int _ratingPick = -1;

	private static int _ratingDrawn = -2;

	private static float _ratingBody = 640f;

	private const float RatingPad = 18f;

	private const float RatingGap = 14f;

	private const float RatingCardHeight = 150f;

	private const float RatingLabel = 34f;

	private const float RatingSide = 150f;

	private const float RatingRadiusMax = 230f;

	private const float RatingRadiusMin = 70f;

	private const float RatingWideMin = 120f;

	private const float CardRadarRadius = 48f;

	private const float SelectedLine = 3.6f;

	private const float OtherLine = 1.4f;

	private const float TipPx = 16f;

	private const float TipPad = 12f;

	private const float TipHeight = 30f;

	internal static bool PointerOnHud { get; private set; }

	internal static bool PointerNearHud
	{
		get
		{
			if (!PointerOnHud)
			{
				return _onHudBefore;
			}
			return true;
		}
	}

	internal static bool WheelTaken { get; private set; }

	private static bool Hidden
	{
		get
		{
			if (!_hidden)
			{
				return ReplayCamera.Flying;
			}
			return true;
		}
	}

	internal static bool Auto => _auto;

	private static HudTable StatsTable => _page switch
	{
		StatsPage.Team => TeamTable,
		StatsPage.Weapons => WeaponTable,
		StatsPage.Enemies => EnemyTable,
		StatsPage.Resources => ResourceTable,
		StatsPage.Rating => CompareTable,
		_ => LevelTable,
	};

	private static Color Dim => Fade(UIKitColors.GameText, 0.85f);

	private static Color Head => Fade(UIKitColors.GameText, 0.8f);

	private static Color Group => UIKitColors.Accent;

	internal static Color SlotColour(int slot)
	{
		return UIKit.PlayerColour(slot);
	}

	private static Color NameColour(int slot, Color otherwise)
	{
		if (slot >= 0 && slot < 4)
		{
			Color? color = NameColours[slot];
			if (color.HasValue)
			{
				return color.GetValueOrDefault();
			}
		}
		return otherwise;
	}

	internal static void Load(UIKitMod ui)
	{
		_ui = ui;
		ReplayKeys.Load(ui);
		_hud = ui.AddHud("Screen", new HudSlot(HudRegion.World), delegate(HudElement hud)
		{
			hud.Effects = false;
			_world = new HudCanvas(hud, -100, -50, -5, -20, -3000);
			_canvas = new HudCanvas(hud, -800, -50, -5, -20, 0, effectsOverPlates: true);
			_over = new HudCanvas(hud, -800, -50, -5, -20, 3000, effectsOverPlates: true);
			_hints = new HintRow(hud);
		});
		if (_hud != null)
		{
			_hud.Visible = false;
		}
		_bar = ui.AddTimeline("Timeline");
		if (_bar != null)
		{
#if FORGECORE_EXTERNAL
			_bar.Seek = ExternalTimeline.SeekOnlyOnRelease(_bar, Replayer.QueueTimelineJump);
#else
			_bar.SeekOnReleaseOnly = true;
			_bar.Seek = Replayer.QueueTimelineJump;
#endif
			_bar.SeekMark = JumpToEvent;
			_bar.PlayPause = delegate
			{
				Replayer.Clock?.Toggle();
			};
			_bar.Step = Step;
			_bar.SpeedChosen = Speed;
			_bar.Skip = delegate(int ms)
			{
				PlaybackClock clock2 = Replayer.Clock;
				if (clock2 != null)
				{
					Replayer.Jump((uint)Math.Clamp(clock2.PositionMs + ms, 0L, clock2.DurationMs));
				}
			};
			_bar.JumpMark = delegate(int direction)
			{
				Analysis report = Replayer.Report;
				if (report != null)
				{
					PlaybackClock clock = Replayer.Clock;
					if (clock != null)
					{
						JumpMark(report, clock.PositionMs, direction > 0);
					}
				}
			};
		}
		_hide = ui.HideGameHud("Replay", GameHudPart.None);
		_aim = ui.AddCrosshairAttachment("Eyes");
		if (_aim != null)
		{
			_aim.Dot = true;
			_aim.Ring = false;
			_aim.Radius = 10f;
			_aim.TickLength = 6f;
			_aim.HideWhileAiming = true;
		}
	}

	internal static Hearing? HearingOf(ulong enemyDataId)
	{
		if (Hearings.TryGetValue(enemyDataId, out var value))
		{
			return value;
		}
		Hearing? hearing = null;
		try
		{
			EnemyDataBlock block = GameDataBlockBase<EnemyDataBlock>.GetBlock((uint)enemyDataId);
			EnemyDetectionDataBlock enemyDetectionDataBlock = ((block == null) ? null : GameDataBlockBase<EnemyDetectionDataBlock>.GetBlock(block.DetectionDataId));
			if (enemyDetectionDataBlock != null)
			{
				hearing = new Hearing(enemyDetectionDataBlock.movementDetectionDistance, enemyDetectionDataBlock.weaponDetectionDistanceMax);
			}
			else
			{
				Once("The detection data of enemy data block " + enemyDataId + " is not loaded; its wake-ups are explained by recorded noises only.");
			}
		}
		catch (Exception ex)
		{
			Once("Reading the detection data of enemy data block " + enemyDataId + " failed: " + ex.Message);
		}
		Hearings[enemyDataId] = hearing;
		return hearing;
	}

	private static void Once(string message)
	{
		if (!_hearingFailed)
		{
			_hearingFailed = true;
			Plugin.Logger.Error(message);
		}
	}

	internal static float FullHealth()
	{
		if (_fullHealth >= 0f)
		{
			return _fullHealth;
		}
		try
		{
			_fullHealth = GameDataBlockBase<PlayerDataBlock>.GetBlock(1u)?.health ?? 0f;
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Reading the full player health failed: " + ex.Message);
			_fullHealth = 0f;
		}
		if (_fullHealth <= 0f)
		{
			Plugin.Logger.Error("PlayerDataBlock 1 gives no full health; damage taken read off health bars is left empty.");
			_fullHealth = 0f;
		}
		return _fullHealth;
	}

	internal static void Tick()
	{
		if (Replayer.Leaving)
		{
			return;
		}
		PlaybackClock clock = Replayer.Clock;
		Timeline track = Replayer.Track;
		if (!Replayer.Active || clock == null || track == null || Replayer.Pending?.Header == null)
		{
			if (_on)
			{
				Off();
			}
			return;
		}
		if (!_on)
		{
			On(Replayer.Pending);
		}
		bool flag = Replayer.GameMenuOpen();
		_menuEsc = flag || _wasCovered;
		_wasCovered = flag;
		if (flag)
		{
			_closeFrom = -1f;
		}
		if (_bar != null)
		{
			_bar.Visible = !Replayer.Preparing && !Hidden && !flag && _showLower;
		}
		if (_aim != null)
		{
			_aim.Visible = !Replayer.Preparing && !Hidden && !flag && FirstPerson.Active && !FirstPerson.Aiming;
		}
		if (_hud != null)
		{
			_hud.Visible = !flag;
		}
		if (flag)
		{
			PointerOnHud = false;
#if FORGECORE_EXTERNAL
			ExternalTimeline.CancelDrag(_bar);
#else
			_bar?.CancelDrag();
#endif
		}
		int num;
		if (!ReplayKeys.Held(ReplayKeys.HideUi))
		{
			num = (ReplayKeys.Pressed(ReplayKeys.HideUi) ? 1 : 0);
			if (num == 0)
			{
				goto IL_013d;
			}
		}
		else
		{
			num = 1;
		}
		if (!_hideWasDown && !_menuEsc && !Replayer.Preparing)
		{
			ToggleHud();
		}
		goto IL_013d;
		IL_013d:
		_hideWasDown = (byte)num != 0;
		if (Replayer.Preparing)
		{
			if (ReplayKeys.Pressed(ReplayKeys.Play))
			{
				Replayer.SkipPreparing();
			}
			Preparing();
			return;
		}
		if (Skipped.Count > _skippedTold && Stopwatch.GetTimestamp() >= _skippedNext)
		{
			_skippedTold = Skipped.Count;
			_skippedNext = Stopwatch.GetTimestamp() + 20 * Stopwatch.Frequency;
			Notices.Push(_ui.Text("toast.skipped", _skippedTold), NoticeTone.Warn, 5f, Frame.UnscaledTime);
		}
		ReplayCamera.Keys(InRecording, clock);
		uint positionMs = clock.PositionMs;
		Analysis report = Replayer.Report;
		MarkKeys(report, positionMs);
		Roster(report, positionMs);
		if (_bar != null)
		{
			_bar.DurationMs = clock.DurationMs;
			_bar.PositionMs = positionMs;
			_bar.Playing = clock.Playing;
			_bar.Speed = clock.Speed;
			if (report != _marked)
			{
				Mark(report);
			}
			if (_statsClock != null)
			{
				_statsDirty |= _statsClock.Advance(positionMs);
				if (_statsDirty && Frame.UnscaledTime >= _statsNext)
				{
					_statsDirty = false;
					_statsNext = Frame.UnscaledTime + 0.25f;
					Statistics(_statsClock.Players, positionMs);
				}
			}
		}
		if (_auto && report != null)
		{
			if (positionMs < _lastSwitchMs)
			{
				_lastSwitchMs = positionMs;
			}
			int num2 = Director.Choose(track.State, report, positionMs, ReplayCamera.Target, _lastSwitchMs, (ReplayCamera.Mode == ViewMode.Eye) ? null : new Func<ulong, bool>(Replayer.Big));
			if (num2 >= 0 && num2 != ReplayCamera.Target)
			{
				if (num2 >= 4)
				{
					ReplayCamera.WatchEnemy(num2, byHand: false);
				}
				else
				{
					Replayer.Follow = num2;
					ReplayCamera.StopEnemy();
				}
				_lastSwitchMs = positionMs;
			}
		}
		Pace(clock, positionMs);
		Draw(track.State, report, positionMs);
		EnemyMarks.On = _outlines && !ReplayCamera.Flying;
		EnemyMarks.Tick(track.State, ReplayCamera.Shown, ReplayCamera.ShownTurn * Vec.Forward);
	}

	private static void ToggleLower()
	{
		_showLower = !_showLower;
		if (!_showLower)
		{
#if FORGECORE_EXTERNAL
			ExternalTimeline.CancelDrag(_bar);
#else
			_bar?.CancelDrag();
#endif
			_showLog = (_showEvents = (_showStats = (_showHighlights = false)));
		}
	}

	private static void ToggleHud()
	{
		_hidden = !_hidden;
		if (_hidden)
		{
#if FORGECORE_EXTERNAL
			ExternalTimeline.CancelDrag(_bar);
#else
			_bar?.CancelDrag();
#endif
		}
	}

	private static void Pace(PlaybackClock clock, uint now)
	{
		bool flag = _auto && clock.Playing && Pacing.Idle(_idle, now);
		if (flag && _paceFrom == 0f && clock.Speed < 8f)
		{
			_paceFrom = clock.Speed;
			Speed(8f);
		}
		else if (!flag && _paceFrom > 0f)
		{
			if (clock.Speed == 8f)
			{
				Speed(_paceFrom);
			}
			_paceFrom = 0f;
		}
	}

	private static void JumpToEvent(uint timeMs)
	{
		Replayer.Jump(Highlights.Before(timeMs));
		Analysis report = Replayer.Report;
		if (report != null)
		{
			int num = Highlights.DownAt(report, timeMs);
			if (num >= 0)
			{
				WatchPlayer(num);
			}
		}
	}

	private static void WatchPlayer(int slot)
	{
		if ((slot >= 0 && slot <= 3) || 1 == 0)
		{
			Replayer.Follow = slot;
			ReplayCamera.StopEnemy();
			ManualChoice();
		}
	}

	internal static void Notice(string key, params object[] args)
	{
		Notices.Push(_ui.Text(key, args), NoticeTone.Info, 3f, Frame.UnscaledTime);
	}

	private static void Preparing()
	{
		HudElement hud = _hud;
		HudCanvas canvas = _canvas;
		if (hud == null || canvas == null || !canvas.Begin())
		{
			return;
		}
		_world?.Clear();
		_over?.Clear();
		if (HudPointer.ScreenBounds(hud, out var left, out var bottom, out var right, out var top))
		{
			float num = (left + right) / 2f;
			float num2 = (bottom + top) / 2f;
			_hints?.Hide();
			canvas.Rect(num, num2, right - left, top - bottom, Black);
			(bool, int, int, int, float, float) tuple = Replayer.PrepareProgress();
			int num3 = 1 + tuple.Item3 + 4;
			float num4 = Math.Clamp((float)((tuple.Item1 ? 1 : 0) + Math.Min(tuple.Item2, tuple.Item3) + tuple.Item4) / (float)num3, 0f, 1f);
			canvas.Text(_ui.Text("screen.preparing"), num, num2 + 58f, 22f, UIKitColors.MenuOver, HudAlign.Centre, bold: true);
			canvas.Text(_ui.Text(tuple.Item1 ? "prepare.waiting" : "prepare.landing", tuple.Item2, tuple.Item3, tuple.Item4, 4), num, num2 + 24f, 16f, UIKitColors.GameText, HudAlign.Centre);
			canvas.Rect(num, num2 - 4f, 480f, 8f, Fade(UIKitColors.GameText, 0.15f));
			if (num4 > 0f)
			{
				canvas.Rect(num - 240f + 480f * num4 / 2f, num2 - 4f, 480f * num4, 8f, UIKitColors.MenuOver);
			}
			canvas.Text(_ui.Text("prepare.skip", Math.Min(tuple.Item5, tuple.Item6).ToString("0", CultureInfo.InvariantCulture), tuple.Item6.ToString("0", CultureInfo.InvariantCulture), ReplayKeys.Name(ReplayKeys.Play)), num, num2 - 32f, 14f, Fade(UIKitColors.GameText, 0.7f), HudAlign.Centre);
		}
		canvas.End();
	}

	private static void MarkKeys(Analysis? analysis, uint now)
	{
		if (ReplayKeys.Pressed(ReplayKeys.Close) && !_menuEsc)
		{
			_closeFrom = Frame.UnscaledTime;
		}
		if (_closeFrom >= 0f)
		{
			float num = Frame.UnscaledTime - _closeFrom;
			if (ReplayKeys.Held(ReplayKeys.Close) && num >= 1f)
			{
				_closeFrom = -1f;
				Replayer.Exit();
				return;
			}
			if (!ReplayKeys.Held(ReplayKeys.Close))
			{
				_closeFrom = -1f;
				if (num < 0.35f)
				{
					CloseTop();
				}
			}
		}
		if (ReplayKeys.Pressed(ReplayKeys.Help))
		{
			_pinKeys = !_pinKeys;
			_showMenu = false;
		}
		if (ReplayKeys.Pressed(ReplayKeys.Chat))
		{
			Panel(Tab.Chat);
			if (_showLog)
			{
				ReplayCamera.SetUi(ui: true);
			}
		}
		if (analysis != null)
		{
			if (ReplayKeys.Pressed(ReplayKeys.NextMark) || ReplayKeys.Pressed(ReplayKeys.MarkForward))
			{
				JumpMark(analysis, now, next: true);
			}
			if (ReplayKeys.Pressed(ReplayKeys.PreviousMark) || ReplayKeys.Pressed(ReplayKeys.MarkBack))
			{
				JumpMark(analysis, now, next: false);
			}
		}
	}

	private static void CloseTop()
	{
		if (ReplayCamera.Flying)
		{
			ReplayCamera.Land();
		}
		else if (_showMenu || _pinKeys)
		{
			_showMenu = (_pinKeys = false);
		}
		else if (_hidden)
		{
			_hidden = false;
		}
		else if (_showEvents || _showLog || _showStats || _showHighlights)
		{
			_showEvents = (_showLog = (_showStats = (_showHighlights = false)));
		}
		else if (ReplayCamera.Enemy >= 0)
		{
			ReplayCamera.StopEnemy();
		}
		else if (ReplayCamera.Ui)
		{
			ReplayCamera.SetUi(ui: false);
		}
		else
		{
			ReplayCamera.GameMenu();
		}
	}

	private static void Panel(Tab tab)
	{
		int num = tab switch
		{
			Tab.Events => _showEvents ? 1 : 0,
			Tab.Highlights => _showHighlights ? 1 : 0,
			Tab.Chat => _showLog ? 1 : 0,
			_ => _showStats ? 1 : 0,
		};
		_showEvents = (_showLog = (_showStats = (_showHighlights = false)));
		_scroll = 0;
		if (num == 0)
		{
			switch (tab)
			{
			case Tab.Events:
				_showEvents = true;
				break;
			case Tab.Highlights:
				_showHighlights = true;
				break;
			case Tab.Chat:
				_showLog = true;
				break;
			default:
				_showStats = true;
				break;
			}
		}
	}

	private static void JumpMark(Analysis analysis, uint now, bool next)
	{
		long num = Highlights.MarkLanding(analysis, now, next, _lastLanding);
		if (num >= 0)
		{
			_lastLanding = num;
			Replayer.Jump((uint)num);
		}
	}

	private static void On(ReplayEntry entry)
	{
		_on = true;
		_statsWidth = 0f;
		_header = entry.Header;
		UIKitColors.Refresh();
		_title = ReplayList.LevelName(entry);
		_subtitle = ((entry.Start == default(DateTime)) ? "" : (entry.Start.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) + "   ")) + (string.IsNullOrEmpty(_header.RecorderName) ? "" : _ui.Text("screen.recorder", PlayerName.Plain(_header.RecorderName), _ui.Text(_header.RecorderIsHost ? "list.host" : "list.client")));
		_hidden = false;
		_scroll = 0;
		_closeFrom = -1f;
		Array.Clear(NoAimTold);
		_skippedTold = 0;
		_skippedNext = 0L;
		Notices.Clear();
		_missionFull = 0f;
		for (int i = 0; i < ReplayFeed.Rows.Length; i++)
		{
			RowTitles[i] = _ui.Text(ReplayFeed.Key(ReplayFeed.Rows[i]));
		}
		_topWeaponTitle = _ui.Text("stats.topweapon");
		_topEnemyTitle = _ui.Text("stats.topenemy");
		_presenceSeen = -1;
		Roster(null, 0u);
		for (int j = 0; j < 4; j++)
		{
			EverHeld[j] = InRecording[j];
		}
		_kills = new List<KillLine>();
		KillTexts.Clear();
		_marked = null;
		_lastSwitchMs = 0u;
		_auto = true;
		_paceFrom = 0f;
		_highlights = new List<Highlight>();
		_idle = new List<IdleSpan>();
		HighlightTexts.Clear();
		Pops.Clear();
		PopsMade = 0;
		_showLog = (_showEvents = (_showStats = (_showHighlights = (_board = (_showMenu = (_pinKeys = false))))));
		_page = StatsPage.Team;
		ChatRows.Clear();
		if (_hud != null)
		{
			_hud.Visible = true;
		}
		if (_bar != null)
		{
			_bar.Visible = true;
			_bar.Colour = UIKitColors.GameText;
			_bar.Backing = Plate();
			_bar.Bare = true;
		}
		ReplayCamera.On();
		if (_hide != null)
		{
			_hide.Active = true;
		}
		_ui.HudAlone = true;
		ReplayAssist.Allies = _outlines;
	}

	private static void Off()
	{
		_on = false;
		if (_hud != null)
		{
			_hud.Visible = false;
		}
		if (_bar != null)
		{
			_bar.Visible = false;
		}
		if (_aim != null)
		{
			_aim.Visible = false;
		}
		ReplayCamera.Off();
		if (_hide != null)
		{
			_hide.Active = false;
		}
		_ui.HudAlone = false;
		EnemyMarks.On = false;
		SpectatorResources.Clear();
		_regionsOpen = false;
		EnemyMarks.Clear();
		_marked = null;
		ClearRating();
	}

	internal static void ManualChoice()
	{
		_auto = false;
	}

	internal static void ToggleAuto()
	{
		_auto = !_auto;
	}

	private static void Step(int direction)
	{
		PlaybackClock clock = Replayer.Clock;
		if (clock != null)
		{
			clock.Step(direction);
			if (direction < 0)
			{
				Replayer.Jump(clock.PositionMs);
			}
		}
	}

	private static void Speed(float speed)
	{
		PlaybackClock clock = Replayer.Clock;
		if (clock != null)
		{
			int num = Array.IndexOf(PlaybackClock.Speeds, speed);
			int num2 = Array.IndexOf(PlaybackClock.Speeds, clock.Speed);
			if (num >= 0 && num2 >= 0)
			{
				clock.ChangeSpeed(num - num2);
			}
		}
	}

	private static void Mark(Analysis? analysis)
	{
		_marked = analysis;
		Array.Clear(ListWidths);
		if (_bar == null)
		{
			return;
		}
		_bar.Marks.Clear();
		_bar.Spans.Clear();
		_bar.Lanes = new string[2]
		{
			_ui.Text("tl.team"),
			_ui.Text("tl.level")
		};
		_bar.PreviousLabel = _ui.Text("tl.prev");
		_bar.NextLabel = _ui.Text("tl.next");
		if (analysis != null)
		{
			Spans(analysis, _bar.Spans);
		}
		ChatRows.Clear();
		if (analysis == null)
		{
			return;
		}
		_kills = analysis.Kills;
		KillTexts.Clear();
		foreach (KillLine kill in _kills)
		{
			SlotHolder slotHolder = HolderAt(analysis, kill.Killer, kill.TimeMs);
			KillTexts.Add((PlayerName.Plain(slotHolder.Name), (kill.Kind == 1) ? MeleeWeapon(slotHolder.Loadout) : ((kill.Kind == 2) ? _ui.Text("feed.explosion") : ((kill.Kind == 3) ? _ui.Text("wp.sentry") : Weapon(slotHolder.Loadout, kill.Wielded))), EnemyName(kill.EnemyDataId)));
		}
		EventRows.Clear();
		int num = 0;
		int i = 0;
		uint[] array = new uint[4];
		bool[] array2 = new bool[4];
		foreach (Marker marker in analysis.Markers)
		{
			string text = ((marker.Slot >= 0 && marker.Slot < 4) ? ("  " + HolderAt(analysis, marker.Slot, marker.TimeMs).Name) : "");
			string text2 = _ui.Text("mark." + marker.Kind.ToString().ToLowerInvariant()) + text;
			if (marker.Kind == MarkerKind.WorldEvent && num < analysis.WorldEvents.Count)
			{
				text2 += WorldEventDetail(analysis.WorldEvents[num++].Line);
			}
			if (marker.Kind == MarkerKind.Note)
			{
				for (; i < analysis.Notes.Count && !analysis.Notes[i].Mark; i++)
				{
				}
				if (i < analysis.Notes.Count)
				{
					NoteLine noteLine = analysis.Notes[i++];
					text2 = noteLine.ModId + "  " + noteLine.Kind + ((noteLine.Payload.Length > 0) ? (": " + ((noteLine.Payload.Length > 60) ? (noteLine.Payload.Substring(0, 60) + "…") : noteLine.Payload)) : "");
				}
			}
			int num2;
			if (marker.Kind == MarkerKind.Ping)
			{
				int slot = marker.Slot;
				if (slot >= 0 && slot < 4 && array2[marker.Slot])
				{
					num2 = ((marker.TimeMs - array[marker.Slot] < 3000) ? 1 : 0);
					goto IL_039e;
				}
			}
			num2 = 0;
			goto IL_039e;
			IL_039e:
			if (marker.Kind == MarkerKind.Ping)
			{
				int slot = marker.Slot;
				if (slot >= 0 && slot < 4)
				{
					array2[marker.Slot] = true;
					array[marker.Slot] = marker.TimeMs;
				}
			}
			if (num2 == 0)
			{
				if (OnBar(marker.Kind))
				{
					_bar.Marks.Add(new TimelineMark(marker.TimeMs, MarkColour(marker.Kind, marker.Slot), text2, MarkLane(marker.Kind), MarkShape(marker.Kind)));
				}
				EventRows.Add(new ListRow(marker.TimeMs, MarkColour(marker.Kind, marker.Slot), text2, EventRows.Count));
			}
		}
		foreach (WakeLine wake in analysis.Wakes)
		{
			int slot = wake.Waker;
			bool flag = slot >= 0 && slot < 4;
			string text3;
			switch (wake.Cause)
			{
			case WakeCause.Sensed:
				slot = wake.Action;
				text3 = ((slot >= 2 && slot <= 10) ? _ui.Text("wake.act." + wake.Action.ToString(CultureInfo.InvariantCulture)) : _ui.Text("wake.sensed"));
				break;
			case WakeCause.Noise:
				text3 = _ui.Text("wake.noise");
				break;
			case WakeCause.Damage:
				text3 = _ui.Text("wake.damage");
				break;
			case WakeCause.Passed:
				text3 = _ui.Text("wake.passed");
				break;
			case WakeCause.Door:
				text3 = _ui.Text("wake.door");
				break;
			case WakeCause.Explosion:
				text3 = _ui.Text("wake.blast");
				break;
			case WakeCause.Sentry:
				text3 = _ui.Text("wake.sentry");
				break;
			default:
				text3 = "";
				break;
			}
			string text4 = text3;
			string text5 = (flag ? PlayerName.Plain(HolderAt(analysis, wake.Waker, wake.TimeMs).Name) : _ui.Text("wake.unknown"));
			string text6 = _ui.Text("wake.line", text5, text4, EnemyName(wake.EnemyDataId)) + ((wake.Chain > 0) ? (" " + _ui.Text("wake.chain", wake.Chain)) : "");
			EventRows.Add(new ListRow(wake.TimeMs, flag ? UIKit.PlayerColour(wake.Waker) : UIKitColors.GameText, text6, EventRows.Count));
		}
		EventRows.Sort((ListRow a, ListRow b) => a.TimeMs.CompareTo(b.TimeMs));
		_highlights = Highlights.Pick(analysis, Replayer.Boss);
		_idle = Pacing.IdleSpans(analysis.Busy, Replayer.Clock?.DurationMs ?? 0);
		HighlightTexts.Clear();
		foreach (Highlight highlight2 in _highlights)
		{
			int slot = highlight2.Slot;
			string text7 = ((slot >= 0 && slot < 4) ? HolderAt(analysis, highlight2.Slot, highlight2.TimeMs).Name : "");
			string text3;
			switch (highlight2.Kind)
			{
			case HighlightKind.MultiKill:
				text3 = _ui.Text("hl.multikill", text7, highlight2.Count);
				break;
			case HighlightKind.Rescue:
			{
				UIKitMod ui = _ui;
				object[] obj = new object[2] { text7, null };
				slot = highlight2.Count;
				obj[1] = ((slot >= 0 && slot < 4) ? HolderAt(analysis, highlight2.Count, highlight2.TimeMs).Name : "?");
				text3 = ui.Text("hl.rescue", obj);
				break;
			}
			case HighlightKind.BossKill:
				text3 = _ui.Text("hl.boss", text7, EnemyName(highlight2.EnemyDataId));
				break;
			default:
				text3 = _ui.Text("hl.wipe");
				break;
			}
			HighlightTexts.Add(text3);
		}
		HighlightRows.Clear();
		for (int j = 0; j < _highlights.Count; j++)
		{
			Highlight highlight = _highlights[j];
			List<ListRow> highlightRows = HighlightRows;
			uint timeMs = highlight.TimeMs;
			Color colour;
			if (highlight.Kind != HighlightKind.Wipe)
			{
				if (highlight.Kind != HighlightKind.Rescue)
				{
					int slot = highlight.Slot;
					colour = ((slot >= 0 && slot < 4) ? SlotColour(highlight.Slot) : UIKitColors.GameText);
				}
				else
				{
					colour = UIKitColors.Good;
				}
			}
			else
			{
				colour = UIKitColors.Alert;
			}
			highlightRows.Add(new ListRow(timeMs, colour, HighlightTexts[j], j));
		}
		foreach (ChatLine item in analysis.Chat)
		{
			List<ListRow> chatRows = ChatRows;
			uint timeMs2 = item.TimeMs;
			int slot = item.Slot;
			chatRows.Add(new ListRow(timeMs2, (slot >= 0 && slot < 4) ? SlotColour(item.Slot) : UIKitColors.GameText, ((item.Slot >= 0) ? PlayerName.Plain(HolderAt(analysis, item.Slot, item.TimeMs).Name) : "?") + ": " + item.Text, ChatRows.Count));
		}
		for (int k = 0; k < 4; k++)
		{
			EverHeld[k] = ReplayFeed.EverHeld(k, _header.Players, analysis.Presence);
		}
		AddBarExtras(analysis);
		BuildPages(analysis);
		BuildRating(analysis);
		_statsClock = new StatsClock(analysis);
		Statistics(_statsClock.Players, Replayer.Clock?.PositionMs ?? 0);
	}

	private static string WorldEventDetail(WorldEventLine line)
	{
		List<string> list = new List<string>(3);
		string[] array = new string[3]
		{
			line.Intel,
			(line.SubHeader + " " + line.SubText).Trim(),
			line.Subtitle
		};
		foreach (string text in array)
		{
			if (text.Length > 0 && !list.Contains(text))
			{
				list.Add(text);
			}
		}
		string text2 = Regex.Replace(string.Join(" / ", list), "\\s*[\\r\\n]+\\s*", " ");
		if (text2.Length > 160)
		{
			text2 = text2.Substring(0, 160) + "...";
		}
		return "  " + ((line.DelayS > 0f) ? (_ui.Text("mark.delay", line.DelayS.ToString("0.#", CultureInfo.InvariantCulture)) + "  ") : "") + text2;
	}

	private static SlotHolder HolderAt(Analysis? analysis, int slot, uint timeMs)
	{
		return ReplayFeed.Holder(slot, timeMs, _header.Players, analysis?.Presence ?? NoPresence, _ui.Text("player.slot", slot + 1));
	}

	private static void Roster(Analysis? analysis, uint now)
	{
		int num = ReplayFeed.PresenceUpTo(analysis?.Presence ?? NoPresence, now);
		if (num == _presenceSeen && analysis == _rosterOf)
		{
			return;
		}
		_presenceSeen = num;
		_rosterOf = analysis;
		for (int i = 0; i < 4; i++)
		{
			SlotHolder slotHolder = HolderAt(analysis, i, now);
			if ((object)slotHolder.Loadout != Loadouts[i])
			{
				CardStatus[i] = null;
			}
			Names[i] = PlayerName.Plain(slotHolder.Name);
			Color?[] nameColours = NameColours;
			int num2 = i;
			string text = PlayerName.Colour(slotHolder.Name);
			nameColours[num2] = ((text != null && ColorUtility.TryParseHtmlString(text, out var color)) ? new Color?(Readable(color)) : null);
			Loadouts[i] = slotHolder.Loadout;
			InRecording[i] = slotHolder.Filled;
			Known[i] = slotHolder.Known;
		}
	}

	private static int MarkLane(MarkerKind kind)
	{
		bool flag = ((kind <= MarkerKind.Revive || kind == MarkerKind.Chat || kind == MarkerKind.Ping) ? true : false);
		return (!flag) ? 1 : 0;
	}

	private static TimelineShape MarkShape(MarkerKind kind)
	{
		switch (kind)
		{
		case MarkerKind.Kill:
			return TimelineShape.Triangle;
		case MarkerKind.Down:
			return TimelineShape.Cross;
		case MarkerKind.Revive:
			return TimelineShape.Plus;
		case MarkerKind.Alarm:
		case MarkerKind.Checkpoint:
			return TimelineShape.Diamond;
		case MarkerKind.Scan:
		case MarkerKind.Terminal:
			return TimelineShape.Square;
		default:
			return TimelineShape.Tick;
		}
	}

	private static void Spans(Analysis analysis, List<TimelineSpan> spans)
	{
		long[] array = new long[3] { -1L, -1L, -1L };
		foreach (ObjectiveLine objective in analysis.Objectives)
		{
			int layer2 = objective.Layer;
			if ((layer2 >= 0 && layer2 <= 2) || 1 == 0)
			{
				ulong status = objective.Status;
				bool flag = status != 0 && status < 40;
				if (flag && array[objective.Layer] < 0)
				{
					array[objective.Layer] = objective.TimeMs;
				}
				else if (!flag && array[objective.Layer] >= 0)
				{
					spans.Add(new TimelineSpan((uint)array[objective.Layer], objective.TimeMs, Colour(objective.Layer)));
					array[objective.Layer] = -1L;
				}
			}
		}
		uint num = Replayer.Clock?.DurationMs ?? 0;
		for (int i = 0; i < 3; i++)
		{
			if (array[i] >= 0 && num > array[i])
			{
				spans.Add(new TimelineSpan((uint)array[i], num, Colour(i)));
			}
		}
		static Color Colour(int layer)
		{
			return layer switch
			{
				1 => Fade(UIKitColors.Warn, 0.8f),
				0 => Fade(UIKitColors.GameText, 0.8f),
				_ => Fade(UIKitColors.Infection, 0.8f),
			};
		}
	}

	private static Color MarkColour(MarkerKind kind, int slot)
	{
		switch (kind)
		{
		case MarkerKind.Kill:
			return (slot >= 0 && slot < 4) ? SlotColour(slot) : UIKitColors.GameText;
		case MarkerKind.Down:
			return UIKitColors.Downed;
		case MarkerKind.Revive:
			return UIKitColors.Good;
		case MarkerKind.Alarm:
		case MarkerKind.Wave:
			return UIKitColors.Alert;
		case MarkerKind.Ping:
			return UIKitColors.Warn;
		case MarkerKind.Chat:
			return UIKitColors.MenuOver;
		case MarkerKind.Note:
			return UIKitColors.Good;
		default:
			return UIKitColors.Faded(UIKitColors.GameText, 0.8f);
		}
	}

	private static void Statistics(PlayerStats[] players, uint now)
	{
		Analysis marked = _marked;
		if (marked == null)
		{
			return;
		}
		_stats = new StatCell[ReplayFeed.Rows.Length, 4];
		float fullHealth = FullHealth();
		bool guessedKills = false;
		bool guessedRest = false;
		for (int i = 0; i < ReplayFeed.Rows.Length; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				StatCell statCell = ReplayFeed.Cell(ReplayFeed.Rows[i], players[j], marked, j, fullHealth);
				if (statCell.Quality == StatQuality.Estimate && Array.IndexOf(ReplayFeed.InferredRows, ReplayFeed.Rows[i]) >= 0)
				{
					guessedRest = true;
				}
				else if (statCell.Quality == StatQuality.Estimate)
				{
					guessedKills = true;
				}
				_stats[i, j] = ((statCell.Quality == StatQuality.Estimate) ? new StatCell(_ui.Text("estimate", statCell.Text), statCell.Quality) : statCell);
			}
		}
		HowTexts.Clear();
		string text = ReplayList.EstimateWhy(guessedKills, guessedRest);
		if (text.Length > 0)
		{
			HowTexts.AddRange(text.Split('\n'));
		}
		for (int k = 0; k < 4; k++)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
			for (int l = 0; l < _kills.Count && l < KillTexts.Count; l++)
			{
				KillLine killLine = _kills[l];
				if (killLine.Killer == k && killLine.TimeMs <= now)
				{
					(string Killer, string Weapon, string Enemy) tuple = KillTexts[l];
					string item = tuple.Weapon;
					string item2 = tuple.Enemy;
					if (item.Length > 0)
					{
						dictionary[item] = ((!dictionary.TryGetValue(item, out var value)) ? 1 : (value + 1));
					}
					dictionary2[item2] = ((!dictionary2.TryGetValue(item2, out var value2)) ? 1 : (value2 + 1));
				}
			}
			TopWeapon[k] = Top(dictionary);
			TopEnemy[k] = Top(dictionary2);
		}
		BuildTeamTable();
	}

	private static string Top(Dictionary<string, int> counts)
	{
		string text = "";
		int num = 0;
		foreach (var (text3, num3) in counts)
		{
			if (num3 > num || (num3 == num && string.CompareOrdinal(text3, text) < 0))
			{
				text = text3;
				num = num3;
			}
		}
		if (num != 0)
		{
			return text + " · " + num.ToString(CultureInfo.InvariantCulture);
		}
		return "";
	}

	private static Color Plate(float alpha = 1f)
	{
		return UIKitColors.Faded(new Color(ReplayPlate.Back.r, ReplayPlate.Back.g, ReplayPlate.Back.b, 1f), Math.Min(1f, 1f * alpha));
	}

	private static Color Fade(Color colour, float alpha)
	{
		return UIKitColors.Faded(colour, alpha);
	}

	private static Color Readable(Color c)
	{
		float num = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
		if (!(num >= 0.45f))
		{
			return Color.Lerp(c, White, (0.45f - num) / (1f - num));
		}
		return c;
	}

	private static void Leaving(HudElement hud, HudCanvas c, float x, float y)
	{
		if (Frame.UnscaledTime - _closeFrom < 0.35f)
		{
			return;
		}
		float num = Math.Clamp((Frame.UnscaledTime - _closeFrom - 0.35f) / 0.65f, 0f, 1f);
		using (HudPointer.Popup(hud, x, y, 360f, 64f))
		{
			c.Plate(x, y, 360f, 64f, 10f, Plate(1.2f));
			c.Text(_ui.Text("exit.hold", ReplayKeys.Name(ReplayKeys.Close)), x, y + 12f, 16f, UIKitColors.MenuOver, HudAlign.Centre, bold: true);
			c.Rect(x, y - 14f, 320f, 6f, Fade(UIKitColors.GameText, 0.15f));
			if (num > 0f)
			{
				c.Rect(x - 160f + 320f * num / 2f, y - 14f, 320f * num, 6f, UIKitColors.Alert);
			}
		}
	}

	private static float CameraButtons(HudCanvas c, float right, float y)
	{
		int follow = Replayer.Follow;
		bool enabled = follow >= 0 && follow <= 3;
		ViewMode mode = ReplayCamera.Mode;
		float right2 = right;
		if (c.Button(ref right2, y, _ui.Text("cam.auto"), _auto, Lit))
		{
			ToggleAuto();
		}
		right2 -= 12f;
		if (c.Button(ref right2, y, _ui.Text("cam.free"), mode == ViewMode.Free, Lit))
		{
			ReplayCamera.SetMode(ViewMode.Free);
		}
		if (c.Button(ref right2, y, _ui.Text("cam.eyes"), mode == ViewMode.Eye, Lit, enabled))
		{
			ReplayCamera.SetMode(ViewMode.Eye);
		}
		if (c.Button(ref right2, y, _ui.Text("cam.chase"), mode == ViewMode.Follow, Lit, enabled))
		{
			ReplayCamera.SetMode(ViewMode.Follow);
		}
		if (c.Button(ref right2, y, _ui.Text("cam.orbit"), mode == ViewMode.Orbit, Lit, enabled))
		{
			ReplayCamera.SetMode(ViewMode.Orbit);
		}
		return right2;
	}

	private static void InfoLine(HudCanvas c, WorldState state, HudBox zone, float y)
	{
		InfoParts.Clear();
		InfoOf(state);
		if (InfoParts.Count == 0 || zone.Width < 48f)
		{
			return;
		}
		float num = -20f;
		foreach (var infoPart in InfoParts)
		{
			num += c.TextWidth(infoPart.Text, 16f, infoPart.Bold) + 20f;
		}
		num = Math.Min(num, zone.Width - 24f);
		float num2 = (zone.Left + zone.Right - num) / 2f;
		TagPlate(c, num2 + num / 2f, y, num + 24f);
		float num3 = num2;
		foreach (var infoPart2 in InfoParts)
		{
			if (num2 + num - num3 < 24f)
			{
				break;
			}
			string text = c.FitText(infoPart2.Text, 16f, infoPart2.Bold, num2 + num - num3);
			if (text.Length > 0)
			{
				num3 += c.Text(text, num3, y, 16f, infoPart2.Ink, HudAlign.Left, infoPart2.Bold) + 20f;
			}
		}
	}

	private static void TagPlate(HudCanvas c, float x, float y, float width)
	{
		c.Plate(x, y, width, 26f, 3f, Plate(0.8f));
	}

	private static void InfoOf(WorldState state)
	{
		int follow = Replayer.Follow;
		bool flag = follow >= 0 && follow <= 3;
		int enemy = ReplayCamera.Enemy;
		if (enemy >= 0 && state.Enemies.TryGetValue(enemy, out (ulong, ulong, float) value))
		{
			Part(FoeTitle.Of((value.Item1, ReplayKeys.Name(ReplayKeys.Close)), ((ulong Data, string Close) v) => _ui.Text("plate.enemy", EnemyName(v.Data), v.Close)), UIKitColors.GameText, bold: true);
			var (text2, flag2) = EnemyHealthText(state, enemy);
			Part(text2, flag2 ? UIKitColors.Warn : UIKitColors.GameText, bold: true);
			return;
		}
		if (!flag)
		{
			Part(_ui.Text("cam.nobody"), UIKitColors.MenuOver, bold: true);
			return;
		}
		Part(Names[follow], NameColour(follow, SlotColour(follow)), bold: true);
		Part(HeldText(follow), UIKitColors.GameText, bold: false);
		Part(HealthLine.Of((CardHealth[follow] >= 0) ? (CardHealth[follow] * 100 / 127) : 0, (int share) => _ui.Text("plate.health", share)), UIKitColors.GameText, bold: true);
		if (ReplayCamera.Mode == ViewMode.Eye && !NoAimTold[follow] && !ReplayExtras.Aim(state, follow, out var _) && !ReplayExtras.Gun(state, follow, out var _))
		{
			NoAimTold[follow] = true;
			Notices.Push(_ui.Text("toast.noaim", Names[follow]), NoticeTone.Warn, 6f, Frame.UnscaledTime);
		}
		static void Part(string text, Color ink, bool bold)
		{
			if (text.Length > 0)
			{
				InfoParts.Add((text, ink, bold));
			}
		}
	}

	private static (string Text, bool Estimated) EnemyHealthText(WorldState state, int enemy)
	{
		if (!state.Enemies.TryGetValue(enemy, out (ulong, ulong, float) value) || !(value.Item3 > 0f))
		{
			return (Text: "", Estimated: false);
		}
		uint timeMs = Replayer.Clock?.PositionMs ?? 0;
		int item = (int)MathF.Round(value.Item3);
		Analysis? marked = _marked;
		if (marked != null && marked.HealthTrack.At(enemy, timeMs, out var remaining))
		{
			return (Text: FoeHealth.Of(((int)MathF.Round(Math.Max(0f, remaining)), item, false), ((int Left, int Full, bool About) v) => FoeHealthText(v)), Estimated: false);
		}
		float num = (float)(state.Poses[enemy].State >> 2) / 31f;
		return (Text: FoeHealth.Of(((int)MathF.Round(num * value.Item3), item, true), ((int Left, int Full, bool About) v) => FoeHealthText(v)), Estimated: true);
	}

	private static string FoeHealthText((int Left, int Full, bool About) v)
	{
		return _ui.Text(v.About ? "plate.foehealthabout" : "plate.foehealth", Whole(v.Left), Whole(v.Full));
	}

	private static string HeldText(int slot)
	{
		if (CardHeld[slot] == InventorySlot.InLevelCarry)
		{
			return CarryNames[slot];
		}
		int num = Array.IndexOf(BlockSlots, CardHeld[slot]);
		object obj;
		if (num >= 0)
		{
			obj = Blocks[slot, num].Name;
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = "";
		}
		return (string)obj;
	}

	private static void Hints(float right, float y, float max)
	{
		HintRow hints = _hints;
		if (hints == null)
		{
			return;
		}
		bool ui = ReplayCamera.Ui;
		string text = (ui ? "Ctrl" : ReplayKeys.Name(ReplayKeys.CameraNext));
		string text2 = (ui ? ReplayKeys.Name(ReplayKeys.Close) : ReplayKeys.Name(ReplayKeys.PlayerNext));
		string text3 = WatchKeys.Of((ReplayKeys.Name(ReplayKeys.Watch[0]), ReplayKeys.Name(ReplayKeys.Watch[3])), ((string First, string Last) v) => v.First + "–" + v.Last);
		if (!_hintSet || ui != _hintUi || text != HintNames[0] || text2 != HintNames[1] || text3 != HintNames[2])
		{
			_hintSet = true;
			_hintUi = ui;
			HintNames[0] = text;
			HintNames[1] = text2;
			HintNames[2] = text3;
			if (ui)
			{
				hints.Set(HintPart.Key(text), HintPart.Word(_ui.Text("hint.back")), HintPart.Key(text2, wide: true), HintPart.Word(_ui.Text("hint.close")));
			}
			else
			{
				hints.Set(HintPart.Key(text), HintPart.Word(_ui.Text("hint.camera")), HintPart.Key(text2, wide: true), HintPart.Word(_ui.Text("hint.player")), HintPart.Key(text3, wide: true), HintPart.Word(_ui.Text("hint.watch")), HintPart.Key("Ctrl", wide: true), HintPart.Word(_ui.Text("hint.mouse")));
			}
		}
		if (hints.Place(right, y) > max)
		{
			hints.Hide();
		}
	}

	private static void Tabs(HudCanvas c, float left, float y)
	{
		float x = left;
		TabButton(c, ref x, y, "tab.events", _showEvents, Tab.Events);
		TabButton(c, ref x, y, "tab.highlights", _showHighlights, Tab.Highlights);
		TabButton(c, ref x, y, "tab.chat", _showLog, Tab.Chat);
		TabButton(c, ref x, y, "tab.stats", _showStats, Tab.Stats);
	}

	private static float TabsWidth(HudCanvas c)
	{
		return c.ButtonWidth(_ui.Text("tab.events")) + c.ButtonWidth(_ui.Text("tab.highlights")) + c.ButtonWidth(_ui.Text("tab.chat")) + c.ButtonWidth(_ui.Text("tab.stats")) + 30f;
	}

	private static void TabButton(HudCanvas c, ref float x, float y, string key, bool on, Tab tab)
	{
		string text = _ui.Text(key);
		float num = c.ButtonWidth(text);
		float right = x + num;
		if (c.Button(ref right, y, text, on, Lit))
		{
			Panel(tab);
		}
		x += num + 10f;
	}

	private static string PercentText(float share)
	{
		int num = Math.Clamp((int)MathF.Round(share * 100f), 0, 100);
		ref string reference = ref Percents[num];
		return reference ?? (reference = num.ToString(CultureInfo.InvariantCulture) + "%");
	}

	private static CardBlock AmmoBlock(string loadout, int slot, int line, int ammo, ulong now)
	{
		string text = GearTypeNames.Name(loadout, line);
		if (text.Length == 0)
		{
			return NoBlock;
		}
		string[] array = loadout.Split('\n');
		Analysis? report = Replayer.Report;
		ulong num = Math.Max((report != null) ? report.AmmoPeak[slot, ammo] : 0, AmmoCaps.Bullets((line < array.Length) ? array[line] : "", line));
		if (num == 0L)
		{
			return new CardBlock(text, "");
		}
		float share = Math.Min(1f, (float)now / (float)num);
		return new CardBlock(text, PercentText(share), share);
	}

	private static void Refresh(int slot, byte[]? status, int health, PlayerKit kit)
	{
		CardHealth[slot] = health;
		Analysis report = Replayer.Report;
		if (status == CardStatus[slot] && kit == CardKit[slot] && report == CardReport[slot])
		{
			return;
		}
		CardStatus[slot] = status;
		CardKit[slot] = kit;
		CardReport[slot] = report;
		for (int i = 0; i < BlockSlots.Length; i++)
		{
			Blocks[slot, i] = NoBlock;
		}
		CarryNames[slot] = "";
		if (status == null)
		{
			CardDown[slot] = false;
			CardInfection[slot] = 0f;
			CardMove[slot] = 0;
			CardHeld[slot] = InventorySlot.None;
			return;
		}
		PayloadReader payloadReader = new PayloadReader(status);
		payloadReader.U();
		CardMove[slot] = (int)payloadReader.U();
		CardHeld[slot] = (InventorySlot)payloadReader.U();
		CardInfection[slot] = Math.Clamp((float)payloadReader.U() / 100f, 0f, 1f);
		ulong now = payloadReader.U();
		ulong now2 = payloadReader.U();
		ulong now3 = payloadReader.U();
		CardDown[slot] = payloadReader.U() == 1;
		string loadout = Loadouts[slot];
		Blocks[slot, 0] = AmmoBlock(loadout, slot, 0, 0, now);
		Blocks[slot, 1] = AmmoBlock(loadout, slot, 1, 1, now2);
		Blocks[slot, 2] = new CardBlock(GearTypeNames.Name(loadout, 2), "");
		Blocks[slot, 3] = AmmoBlock(loadout, slot, 3, 2, now3);
		if (kit.Known)
		{
			if (kit.ConsumableItem != 0)
			{
				Blocks[slot, 4] = new CardBlock(ItemNames.Name(kit.ConsumableItem), kit.ConsumableCount.ToString(CultureInfo.InvariantCulture));
			}
			if (kit.PackItem != 0)
			{
				Blocks[slot, 5] = new CardBlock(ItemNames.Name(kit.PackItem), kit.PackCount.ToString(CultureInfo.InvariantCulture));
			}
			if (kit.CarryItem != 0)
			{
				CarryNames[slot] = ItemNames.Name(kit.CarryItem);
			}
		}
	}

	private static string MeleeWeapon(string loadout)
	{
		string text = Weapon(loadout, 10);
		if (text == null || text.Length <= 0)
		{
			return _ui.Text("feed.melee");
		}
		return text;
	}

	private static string Weapon(string loadout, int wielded)
	{
		int num = Recorded.LineIndex(wielded);
		if (num >= 0)
		{
			return GearTypeNames.Name(loadout, num);
		}
		return "";
	}

	private static string EnemyName(ulong dataId)
	{
		string text;
		try
		{
			text = GameDataBlockBase<EnemyDataBlock>.GetBlock((uint)dataId)?.name;
		}
		catch (Exception)
		{
			text = null;
		}
		if (text == null)
		{
			return _ui.Text("feed.enemy");
		}
		string text2 = UIKit.EnemyName(text);
		if (text2 != null)
		{
			return text2;
		}
		string text3 = "_" + dataId.ToString(CultureInfo.InvariantCulture);
		int num = text.IndexOf('_');
		if (text.EndsWith(text3, StringComparison.Ordinal) && num >= 0 && num < text.Length - text3.Length - 1)
		{
			text = text.Substring(num + 1, text.Length - text3.Length - num - 1);
		}
		return text.Replace('_', ' ');
	}

	private static void PickHighlight(Highlight h)
	{
		Replayer.Jump(h.JumpMs);
		if (h.Kind == HighlightKind.BossKill && h.Entity >= 4)
		{
			ReplayCamera.WatchEnemy(h.Entity);
			ManualChoice();
		}
		else
		{
			WatchPlayer(h.Slot);
		}
	}

	internal static string OpenHighlights(int number)
	{
		if (!_on || Replayer.Report == null)
		{
			return "no replay";
		}
		_showEvents = (_showLog = (_showStats = false));
		_showHighlights = true;
		_scroll = 0;
		if (number < 1)
		{
			return "highlights open count=" + _highlights.Count;
		}
		if (number > _highlights.Count)
		{
			return "highlights open count=" + _highlights.Count + " no highlight " + number;
		}
		Highlight h = _highlights[number - 1];
		PickHighlight(h);
		return "highlight " + number + "/" + _highlights.Count + " kind=" + h.Kind.ToString() + " at=" + h.TimeMs + "ms jump=" + h.JumpMs + "ms slot=" + h.Slot + " entity=" + h.Entity;
	}

	internal static string NumbersState()
	{
		return "damage numbers " + (NumbersOn ? "on" : "off") + " shown=" + Pops.Count + " made=" + PopsMade;
	}

	private static void WorldMarks(HudCanvas c, WorldState state, Analysis? analysis, uint now, HudBox screen, float floor, bool namesOnly = false)
	{
		floor += 11f;
		Camera camera = Players.WorldCamera();
		if (camera == null || (!_outlines && !namesOnly))
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < 4; i++)
		{
			if (InRecording[i] && state.Poses[i].Present && (i != Replayer.Follow || (ReplayCamera.Mode != ViewMode.Eye && !FirstPerson.Active)) && state.Place(i, now, out var x, out var y, out var z, out var _, out var _, out var _, out var _) && OnScreen(camera, new UnityEngine.Vector3(x, y + 2f, z), screen, out var x2, out var y2) && !(y2 < floor))
			{
				float width = c.TextWidth(Names[i], 16f, bold: true) + 16f;
				y2 = TagFree(x2, y2, width, num++);
				TagPlate(c, x2, y2, width);
				c.Text(Names[i], x2, y2, 16f, NameColour(i, SlotColour(i)), HudAlign.Centre, bold: true);
			}
		}
		if (namesOnly || analysis == null)
		{
			return;
		}
		List<PingMark> pings = analysis.Pings;
		for (int num2 = pings.Count - 1; num2 >= 0; num2--)
		{
			PingMark pingMark = pings[num2];
			if (pingMark.TimeMs <= now)
			{
				if (now - pingMark.TimeMs > 6000)
				{
					break;
				}
				if (OnScreen(camera, new UnityEngine.Vector3(pingMark.X, pingMark.Y, pingMark.Z), screen, out var x3, out var y3) && !(y3 < floor))
				{
					Color colour = Fade((pingMark.Slot >= 0) ? SlotColour(pingMark.Slot) : UIKitColors.GameText, 1f - (float)(now - pingMark.TimeMs) / 6000f);
					c.Frame(x3, y3, 22f, 22f, 7f, colour);
					c.Rect(x3, y3, 5f, 5f, colour);
				}
			}
		}
	}

	private static float TagFree(float x, float y, float width, int placed)
	{
		bool flag = true;
		while (flag)
		{
			flag = false;
			for (int i = 0; i < placed; i++)
			{
				(float, float, float) tuple = TagsPlaced[i];
				if (Math.Abs(tuple.Item1 - x) < (tuple.Item3 + width) / 2f && Math.Abs(tuple.Item2 - y) < 28f)
				{
					y = tuple.Item2 + 28f;
					flag = true;
				}
			}
		}
		TagsPlaced[placed] = (X: x, Y: y, Width: width);
		return y;
	}

	internal static void DamagePop(UnityEngine.Vector3 at, float amount, bool weak, bool behind)
	{
		if (_on && NumbersOn && !(amount <= 0f))
		{
			PopsMade++;
			if (Pops.Count >= 48)
			{
				Pops.RemoveAt(0);
			}
			Pops.Add(new Pop(at, amount.ToString((amount < 10f) ? "0.#" : "0", CultureInfo.InvariantCulture), weak ? UIKitColors.Warn : (behind ? UIKitColors.Alert : UIKitColors.MenuOver), Frame.UnscaledTime));
		}
	}

	private static void DamageNumbers(HudCanvas c, HudBox screen, float floor)
	{
		if (Pops.Count == 0)
		{
			return;
		}
		Camera camera = Players.WorldCamera();
		float now = Frame.UnscaledTime;
		Pops.RemoveAll((Pop p) => now - p.Born > 1f);
		if (camera == null)
		{
			return;
		}
		foreach (Pop pop in Pops)
		{
			float num = (now - pop.Born) / 1f;
			if (OnScreen(camera, pop.At + Vec.Up * (0.6f * num), screen, out var x, out var y) && !(y < floor))
			{
				c.Text(pop.Text, x, y, 18f, Fade(pop.Colour, (num > 0.7f) ? ((1f - num) / 0.3f) : 1f), HudAlign.Centre, bold: true);
			}
		}
	}

	internal static int EnemyUnderPointer()
	{
		HudElement hud = _hud;
		Camera camera = Players.WorldCamera();
		if (hud == null || camera == null || !HudPointer.Position(hud, out var x, out var y) || !HudPointer.ScreenBounds(hud, out var left, out var bottom, out var right, out var top))
		{
			return -1;
		}
		HudBox screen = new HudBox(left, bottom, right, top);
		int result = -1;
		float num = 2304f;
		foreach (var (num2, enemyAgent) in Puppeteer.Visible())
		{
			if (!(enemyAgent == null) && !enemyAgent.WasCollected && OnScreen(camera, enemyAgent.transform.position + Vec.Up, screen, out var x2, out var y2))
			{
				float num3 = (x2 - x) * (x2 - x) + (y2 - y) * (y2 - y);
				if (num3 < num)
				{
					num = num3;
					result = num2;
				}
			}
		}
		return result;
	}

	private static bool OnScreen(Camera camera, UnityEngine.Vector3 world, HudBox screen, out float x, out float y)
	{
		UnityEngine.Vector3 vector = camera.WorldToViewportPoint(world);
		x = screen.Left + vector.x * (screen.Right - screen.Left);
		y = screen.Bottom + vector.y * (screen.Top - screen.Bottom);
		if (vector.z > 0f)
		{
			float x2 = vector.x;
			if (x2 >= 0f && x2 <= 1f)
			{
				x2 = vector.y;
				if (x2 >= 0f)
				{
					return x2 <= 1f;
				}
				return false;
			}
		}
		return false;
	}

	private static void TerminalScreen(HudCanvas c, Analysis analysis, uint now, float centre, float middle, float room)
	{
		int follow = Replayer.Follow;
		bool flag = room < 480f;
		if (!flag)
		{
			bool flag2 = ((follow < 0 || follow > 3) ? true : false);
			flag = flag2;
		}
		if (flag || CardMove[follow] != 9 || ReplayCamera.Eyes)
		{
			return;
		}
		float num = Math.Min(room, 860f);
		List<TerminalText> terminalTexts = analysis.TerminalTexts;
		int num2 = terminalTexts.Count - 1;
		while (num2 >= 0 && terminalTexts[num2].TimeMs > now)
		{
			num2--;
		}
		if (!analysis.TerminalOf(follow, now, out var terminal))
		{
			if (num2 < 0)
			{
				return;
			}
			terminal = terminalTexts[num2].Terminal;
		}
		string text = null;
		int num3 = num2;
		while (num3 >= 0 && text == null)
		{
			if (terminalTexts[num3].Terminal == terminal)
			{
				text = (terminalTexts[num3].Typed ? terminalTexts[num3].Text : "");
			}
			num3--;
		}
		(List<TerminalText>? Texts, ulong Terminal, int Last, float Wide) terminalBuilt = _terminalBuilt;
		List<TerminalText> item = terminalBuilt.Texts;
		ulong item2 = terminalBuilt.Terminal;
		int item3 = terminalBuilt.Last;
		float item4 = terminalBuilt.Wide;
		List<TerminalText> list = terminalTexts;
		ulong num4 = terminal;
		int num5 = num2;
		float num6 = num;
		if (item != list || item2 != num4 || item3 != num5 || item4 != num6)
		{
			TerminalLayout(c, terminalTexts, terminal, num2, num - 32f);
			_terminalBuilt = (Texts: terminalTexts, Terminal: terminal, Last: num2, Wide: num);
		}
		if (follow != _terminalTitleSlot || (object)Names[follow] != _terminalTitleName)
		{
			_terminalTitleSlot = follow;
			_terminalTitleName = Names[follow];
			_terminalTitle = _ui.Text("terminal.title", Names[follow]);
		}
		bool flag3 = TerminalShown.Count == 0;
		float num7 = (float)(2 + (flag3 ? 1 : TerminalShown.Count)) * 26f + 24f;
		Chrome(c, new HudBox(centre - num / 2f, middle - num7 / 2f, centre + num / 2f, middle + num7 / 2f));
		float num8 = middle + num7 / 2f - 12f - 13f;
		float num9 = centre - num / 2f + 16f;
		c.Text(c.FitText(_terminalTitle, 16f, bold: true, num - 32f), num9, num8, 16f, NameColour(follow, SlotColour(follow)), HudAlign.Left, bold: true);
		num8 -= 26f;
		if (flag3)
		{
			c.Text(c.FitText(_ui.Text("terminal.empty"), 16f, bold: false, num - 32f), num9, num8, 16f, Fade(UIKitColors.GameText, 0.7f));
			num8 -= 26f;
		}
		foreach (var (text2, text3) in TerminalShown)
		{
			if (!string.IsNullOrEmpty(text2))
			{
				c.Text(text2, num9, num8, 16f, UIKitColors.GameText);
			}
			if (text3.Length > 0)
			{
				c.Text(text3, (text2 == null) ? num9 : (num9 + _terminalColumn), num8, 16f, UIKitColors.GameText);
			}
			num8 -= 26f;
		}
		if ((object)(text ?? "") != _typedRaw)
		{
			_typedRaw = text ?? "";
			_typedLine = "> " + _typedRaw;
		}
		c.Text(c.FitText(_typedLine, 16f, bold: true, num - 32f), num9, num8, 16f, UIKitColors.MenuOver, HudAlign.Left, bold: true);
	}

	private static void TerminalLayout(HudCanvas c, List<TerminalText> texts, ulong terminal, int last, float width)
	{
		TerminalSource.Clear();
		int num = last;
		while (num >= 0 && TerminalSource.Count < 14)
		{
			if (texts[num].Terminal == terminal && !texts[num].Typed)
			{
				TerminalSource.Add(texts[num]);
			}
			num--;
		}
		TerminalSource.Reverse();
		_terminalColumn = 0f;
		foreach (TerminalText item in TerminalSource)
		{
			if (!string.IsNullOrEmpty(item.Column))
			{
				_terminalColumn = Math.Max(_terminalColumn, c.TextWidth(item.Column, 16f) + 24f);
			}
		}
		_terminalColumn = Math.Min(_terminalColumn, width * 0.45f);
		TerminalShown.Clear();
		foreach (TerminalText item2 in TerminalSource)
		{
			c.Wrap(item2.Text, 16f, bold: false, (item2.Column == null) ? width : (width - _terminalColumn), TerminalBroken);
			if (TerminalBroken.Count == 0)
			{
				TerminalBroken.Add("");
			}
			for (int i = 0; i < TerminalBroken.Count; i++)
			{
				TerminalShown.Add(((item2.Column == null) ? null : ((i == 0) ? c.FitText(item2.Column, 16f, bold: false, _terminalColumn - 8f) : ""), TerminalBroken[i]));
			}
		}
		if (TerminalShown.Count > 14)
		{
			TerminalShown.RemoveRange(0, TerminalShown.Count - 14);
		}
	}

	private static (string Head, string Body) ObjectiveLine(int layer, ulong status, ulong extra)
	{
		string text = _ui.Text("objective.layer" + layer);
		UIKitMod ui = _ui;
		object key;
		switch (status)
		{
		case 0uL:
		case 1uL:
		case 2uL:
		case 3uL:
		case 4uL:
		case 5uL:
		case 6uL:
		case 7uL:
		case 8uL:
		case 9uL:
		case 10uL:
		case 11uL:
		case 12uL:
		case 13uL:
		case 14uL:
		case 15uL:
		case 16uL:
		case 17uL:
		case 18uL:
		case 19uL:
		case 20uL:
		case 21uL:
		case 22uL:
		case 23uL:
		case 24uL:
		case 25uL:
		case 26uL:
		case 27uL:
		case 28uL:
		case 29uL:
			key = "objective.active";
			break;
		case 30uL:
		case 31uL:
		case 32uL:
		case 33uL:
		case 34uL:
		case 35uL:
		case 36uL:
		case 37uL:
		case 38uL:
		case 39uL:
			key = "objective.partly";
			break;
		default:
			key = "objective.done";
			break;
		}
		string text2 = ui.Text((string)key);
		string item = "";
		try
		{
			LG_LayerType layer2 = (LG_LayerType)layer;
			int num = (int)(extra & 0xFF);
			if (WardenObjectiveManager.TryGetWardenObjectiveDataForLayer(layer2, num, out var data))
			{
				LocalizedText localizedText = data?.MainObjective;
				if ((object)localizedText != null)
				{
					item = Analysis.Untagged(WardenObjectiveManager.ReplaceFragmentsInString(layer2, num, GameText.Read(localizedText), replaceWithColor: false) ?? "");
				}
			}
		}
		catch (Exception ex)
		{
			Skipped.Note("the text of a recorded objective could not be read", ex.Message);
		}
		return (Head: text + "  ·  " + text2, Body: item);
	}

	private static void SetOutlines(bool on)
	{
		_outlines = on;
		ReplayAssist.Allies = on;
	}

	private static List<string> Wrapped(HudCanvas c, string text, float px, bool bold, float width)
	{
		(string, float, bool, float) key = (text, px, bold, width);
		if (WrapCache.TryGetValue(key, out List<string> value))
		{
			return value;
		}
		List<string> list = new List<string>();
		c.Wrap(text.Replace("\r", ""), px, bold, width, list);
		if (WrapCache.Count >= 1024)
		{
			WrapCache.Clear();
		}
		return WrapCache[key] = list;
	}

	private static void Chrome(HudCanvas c, HudBox box)
	{
		float x = (box.Left + box.Right) / 2f;
		float y = (box.Bottom + box.Top) / 2f;
		c.Plate(x, y, box.Width, box.Height, 10f, Plate());
		c.Frame(x, y, box.Width, box.Height, 10f, Fade(ReplayPlate.Line, 0.75f));
	}

	private static void PanelHead(HudCanvas c, HudBox box, string title)
	{
		c.Rect((box.Left + box.Right) / 2f, box.Top - 25f + 2f, box.Width - 8f, 46f, Fade(ReplayPlate.Line, 0.14f));
		c.Text(title, box.Left + 18f, box.Top - 25f, 20f, UIKitColors.MenuOver, HudAlign.Left, bold: true);
	}

	private static void BeginLayers(HudCanvas world, HudCanvas over)
	{
		world.Begin();
		over.Begin();
	}

	private static void EndLayers(HudCanvas c, HudCanvas world, HudCanvas over)
	{
		c.End();
		world.End();
		over.End();
	}

	private static void Draw(WorldState state, Analysis? analysis, uint now)
	{
		HudElement hud = _hud;
		HudCanvas canvas = _canvas;
		HudCanvas world = _world;
		HudCanvas over = _over;
		if (hud == null || canvas == null || world == null || over == null || !canvas.Begin())
		{
			return;
		}
		BeginLayers(world, over);
		if (!HudPointer.ScreenBounds(hud, out var left, out var bottom, out var right, out var top))
		{
			EndLayers(canvas, world, over);
			return;
		}
		HudBox screen = new HudBox(left, bottom, right, top);
		float x = (left + right) / 2f;
		float num = (bottom + top) / 2f;
		if (Hidden)
		{
			_onHudBefore = PointerOnHud;
			PointerOnHud = false;
			WheelTaken = false;
			_hints?.Hide();
			if (!ReplayCamera.Flying)
			{
				WorldMarks(world, state, null, now, screen, bottom, namesOnly: true);
				float right2 = right - UIKit.SafeMargin;
				float y = top - UIKit.SafeMargin - 22f;
				string text = _ui.Text("screen.showhud") + "  " + ReplayKeys.Name(ReplayKeys.HideUi);
				float num2 = canvas.ButtonWidth(text);
				PointerOnHud = HudPointer.Over(hud, right2 - num2 / 2f, y, num2, 34f);
				if (canvas.Button(ref right2, y, text, on: false, Lit))
				{
					ToggleHud();
				}
			}
			if (_closeFrom >= 0f)
			{
				Leaving(hud, over, x, num);
			}
			EndLayers(canvas, world, over);
			return;
		}
		ReplayZones replayZones = ReplayZones.Of(screen, UIKit.SafeMargin, (!_showLower) ? 0f : (_bar?.Height ?? 0f), 44f, 12f, 640f, TabsWidth(canvas));
		HudBox work = replayZones.Work;
		bool flag = _pinKeys || _overKeys;
		bool flag2 = (_board || ReplayKeys.Held(ReplayKeys.Scores)) && analysis != null;
		float px;
		float py;
		bool pointer = HudPointer.Position(hud, out px, out py);
		_onHudBefore = PointerOnHud;
		bool flag3 = _showMission && On(_missionBox);
		PointerOnHud = !pointer || (_showLower && (py < replayZones.Bottom.Top || On(replayZones.Views) || On(replayZones.Tabs) || On(replayZones.Hints))) || (_showTeam && On(replayZones.Cards)) || flag3 || _showMenu || _pinKeys || _overKeys || _showLog || _showEvents || _showStats || _showHighlights || flag2;
		float y2 = replayZones.Corner.Top - 22f;
		float x2 = replayZones.Corner.Right;
		if (_showTeam)
		{
			Buttons(hud, canvas, ref x2, y2);
		}
		else
		{
			_overMore = (_overKeys = false);
		}
		RegionButtons(hud, canvas, x2, y2);
		if (_showLower)
		{
			Chrome(canvas, replayZones.Bottom);
			float y3 = replayZones.Tabs.Bottom + 22f;
			Hints(replayZones.Hints.Right, replayZones.Hints.Bottom + 22f, replayZones.Hints.Width);
			float num3 = CameraButtons(canvas, replayZones.Views.Right, y3);
			InfoLine(canvas, state, new HudBox(replayZones.Tabs.Right + 24f, replayZones.Views.Bottom, num3 - 24f, replayZones.Views.Top), y3);
			Tabs(canvas, replayZones.Tabs.Left, y3);
		}
		else
		{
			_hints?.Hide();
		}
		float width = (_showMenu ? MenuWidth(canvas, work.Width) : 0f);
		if (!flag && _showTeam)
		{
			Cards(hud, canvas, state, replayZones.Cards);
		}
		bool flag4 = _showStats && !flag2 && analysis != null && !flag;
		bool flag5 = MissionBusy(state) && (!flag4 || StatsWanted() <= replayZones.Mission.Height - _missionFull - 12f);
		float num4 = ((flag || !_showMission) ? work.Top : Mission(canvas, state, replayZones.Mission.Left, work.Top, replayZones.Mission.Width, flag5));
		if (flag5 && !flag && _showMission)
		{
			_missionFull = work.Top - num4;
		}
		_missionBox = ((flag || !_showMission) ? default(HudBox) : new HudBox(replayZones.Mission.Left, num4, replayZones.Mission.Right, work.Top));
		if (!flag && !flag5 && flag3 && ReplayCamera.Ui)
		{
			HudBox hudBox = (_missionBox = new HudBox(replayZones.Mission.Left, Mission(over, state, replayZones.Mission.Left, work.Top, replayZones.Mission.Width, whole: true), replayZones.Mission.Right, work.Top));
			using (HudPointer.Popup(hud, (hudBox.Left + hudBox.Right) / 2f, (hudBox.Bottom + hudBox.Top) / 2f, hudBox.Width, hudBox.Top - hudBox.Bottom))
			{
			}
		}
		HudBox zone = replayZones.Panels(num4 - 12f, 12f);
		float num5 = work.Left;
		_overPanel = false;
		if (_showLower && analysis != null && !flag)
		{
			if (flag4)
			{
				num5 = Stats(hud, canvas, over, zone, middle: false);
			}
			else if (_showLog)
			{
				num5 = ListPanel(hud, canvas, 0, _ui.Text("screen.chat"), _ui.Text("chat.none"), ChatRows, now, zone);
			}
			else if (_showEvents)
			{
				num5 = ListPanel(hud, canvas, 1, _ui.Text("screen.events"), _ui.Text("events.none"), EventRows, now, zone);
			}
			else if (_showHighlights)
			{
				num5 = ListPanel(hud, canvas, 2, _ui.Text("screen.highlights"), _ui.Text("highlights.none"), HighlightRows, now, zone);
			}
			else
			{
				Popups(canvas, analysis, now, zone.Left, zone.Bottom, Math.Min(zone.Width, 860f));
			}
		}
		float num6 = ((num5 > work.Left) ? Math.Max(replayZones.Middle.Left, num5 + 12f) : replayZones.Middle.Left);
		float num7 = replayZones.Middle.Right - num6;
		if (num7 >= 320f && !flag)
		{
			float num8 = (num6 + replayZones.Middle.Right) / 2f;
			float num9 = replayZones.Middle.Top;
			if (_paceFrom > 0f)
			{
				Pill(canvas, _ui.Text("pace.idle"), num8, num9 - 17f, UIKitColors.Warn);
				num9 -= 40f;
			}
			if (analysis != null)
			{
				num9 = GameLog(canvas, analysis, now, num8, num9, num7);
			}
			num9 = ScanBars(canvas, state, num8, num9, num7);
			Toasts(canvas, num8, num9, num7);
		}
		if (analysis != null && !flag)
		{
			TerminalScreen(canvas, analysis, now, (num5 > work.Left) ? ((num5 + replayZones.Cards.Left) / 2f) : ((work.Left + replayZones.Cards.Left) / 2f), num, replayZones.Cards.Left - num5 - 24f);
		}
		if (analysis != null)
		{
			WorldMarks(world, state, analysis, now, screen, work.Bottom);
			DamageNumbers(world, screen, work.Bottom);
		}
		if (_showResources)
		{
			Camera camera = Players.WorldCamera();
			if (camera != null)
			{
				foreach (SpectatorResources.ResourceLabel item in SpectatorResources.Near(camera.transform.position))
				{
					if (OnScreen(camera, item.At + Vec.Up * 0.22f, screen, out var x3, out var y4) && !(y4 < work.Bottom))
					{
						TagPlate(world, x3, y4, world.TextWidth(item.Label, 16f, bold: true) + 16f);
						world.Text(item.Label, x3, y4, 16f, item.Colour, HudAlign.Centre, bold: true);
					}
				}
			}
		}
		if (flag2 && !flag)
		{
			Stats(hud, over, over, work, middle: true);
		}
		if (flag)
		{
			KeysHelp(hud, over, work);
		}
		else
		{
			KeysHidden();
			if (_showTeam && _showMenu)
			{
				Menu(hud, over, _menuRight, replayZones.Corner.Bottom, width);
			}
		}
		if (_closeFrom >= 0f)
		{
			Leaving(hud, over, x, num);
		}
		WheelTaken = ReplayCamera.Ui && pointer && (_overPanel || (_showLower && py < replayZones.Bottom.Top));
		EndLayers(canvas, world, over);
		bool On(HudBox box)
		{
			if (pointer && px >= box.Left && px <= box.Right && py >= box.Bottom)
			{
				return py <= box.Top;
			}
			return false;
		}
	}

	private static void Pill(HudCanvas c, string text, float x, float y, Color ink)
	{
		float width = c.TextWidth(text, 17f, bold: true) + 24f;
		c.Plate(x, y, width, 34f, 6f, Plate());
		c.Text(text, x, y, 17f, ink, HudAlign.Centre, bold: true);
	}

	internal static string Show(string what)
	{
		if (!_on)
		{
			return "no replay";
		}
		if (what.StartsWith("name:", StringComparison.Ordinal))
		{
			string[] array = what.Split(':', 3);
			if (array != null && array.Length == 3 && int.TryParse(array[1], out var result) && result >= 0 && result < 4)
			{
				Names[result] = array[2];
				BuildTeamTable();
				return "slot " + result + " shown as " + array[2];
			}
		}
		_showEvents = (_showLog = (_showStats = (_showHighlights = (_board = (_showMenu = (_pinKeys = false))))));
		_scroll = 0;
		switch (what)
		{
		case "events":
			_showEvents = true;
			break;
		case "highlights":
			_showHighlights = true;
			break;
		case "chat":
			_showLog = true;
			break;
		case "stats:team":
		case "stats":
			_showStats = true;
			_page = StatsPage.Team;
			break;
		case "stats:weapons":
			_showStats = true;
			_page = StatsPage.Weapons;
			break;
		case "stats:enemies":
			_showStats = true;
			_page = StatsPage.Enemies;
			break;
		case "stats:supplies":
			_showStats = true;
			_page = StatsPage.Resources;
			break;
		case "stats:level":
			_showStats = true;
			_page = StatsPage.Level;
			break;
		case "stats:rating":
			_showStats = true;
			_page = StatsPage.Rating;
			break;
		case "board":
			_board = true;
			break;
		case "keys":
			_pinKeys = true;
			break;
		case "view":
			_showMenu = true;
			break;
		}
		return "open: " + what;
	}

	private static float Mission(HudCanvas c, WorldState state, float left, float top, float width, bool whole)
	{
		float num = left + 20f;
		float num2 = width - 40f;
		string text = _ui.Text("screen.replay");
		float num3 = c.TextWidth(text, 15f, bold: true) + 16f;
		float num4 = top - 28f;
		string text2 = c.FitText(_title, 26f, bold: true, num2 - num3 - 12f);
		float num5 = c.Text(text2, num, num4, 26f, UIKitColors.MenuOver, HudAlign.Left, bold: true);
		c.Rect(num + num5 + 12f + num3 / 2f, num4, num3, 26f, UIKitColors.Alert);
		c.Text(text, num + num5 + 12f + num3 / 2f, num4, 15f, White, HudAlign.Centre, bold: true);
		num4 -= 16f;
		if (whole)
		{
			if (_subtitle.Length > 0)
			{
				foreach (string item in Wrapped(c, _subtitle, 16f, bold: false, num2))
				{
					num4 -= 13f;
					c.Text(item, num, num4, 16f, Fade(UIKitColors.GameText, 0.8f));
					num4 -= 13f;
				}
			}
			num4 = MissionDetail(c, state, num, num4, num2);
		}
		else
		{
			string text3 = CurrentObjective(state);
			if (text3 != null && text3.Length > 0)
			{
				num4 -= 15f;
				c.Text(c.FitText(text3, 16f, bold: false, num2), num, num4, 16f, UIKitColors.GameText);
				num4 -= 13f;
			}
		}
		float num6 = num4 - 12f;
		Chrome(c, new HudBox(left, num6, left + width, top));
		c.Rect(left + 3f, (top + num6) / 2f, 4f, top - num6 - 16f, UIKitColors.Alert);
		return num6;
	}

	private static ulong Objective(WorldState state, int layer)
	{
		if (!state.Objects.TryGetValue((Kind: (ushort)58, Key: (ulong)layer), out byte[] value))
		{
			return 0uL;
		}
		PayloadReader payloadReader = new PayloadReader(value);
		payloadReader.U();
		ulong num = payloadReader.U();
		ulong num2 = payloadReader.U();
		if (num != 0L)
		{
			(ulong, ulong) tuple = ObjectiveSeen[layer];
			ulong num3 = num;
			ulong num4 = num2;
			if (tuple.Item1 != num3 || tuple.Item2 != num4 || ObjectiveTexts[layer].Head == null)
			{
				ObjectiveSeen[layer] = (Status: num, Extra: num2);
				ObjectiveTexts[layer] = ObjectiveLine(layer, num, num2);
			}
		}
		return num;
	}

	private static bool MissionBusy(WorldState state)
	{
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			if (Objective(state, i) != 0L)
			{
				num++;
			}
		}
		if (num > 1 || (ReplayExtras.Timer(state, out var timer) && timer.Active))
		{
			return true;
		}
		foreach (var (stateKey2, _) in state.Extras)
		{
			if (stateKey2.Kind == 89)
			{
				return true;
			}
		}
		return false;
	}

	private static string CurrentObjective(WorldState state)
	{
		int num = -1;
		for (int i = 0; i < 3; i++)
		{
			if (num >= 0)
			{
				break;
			}
			ulong num2 = Objective(state, i);
			if (num2 != 0 && num2 < 40)
			{
				num = i;
			}
		}
		if (num < 0 && Objective(state, 0) != 0L)
		{
			num = 0;
		}
		if (num < 0)
		{
			return "";
		}
		var (result, text) = ObjectiveTexts[num];
		if (text.Length <= 0)
		{
			return result;
		}
		return text;
	}

	private static float MissionDetail(HudCanvas c, WorldState state, float x, float y, float inner)
	{
		bool flag = false;
		for (int i = 0; i < 3; i++)
		{
			ulong num = Objective(state, i);
			if (num == 0L)
			{
				continue;
			}
			bool flag2 = num >= 40;
			Color color = i switch
			{
				1 => UIKitColors.Warn,
				0 => UIKitColors.MenuOver,
				_ => UIKitColors.Infection,
			};
			if (!flag)
			{
				y -= 8f;
				c.Rect(x + inner / 2f, y, inner, 1.5f, Fade(ReplayPlate.Line, 0.5f));
				y -= 4f;
				flag = true;
			}
			float num2 = y;
			y -= 14f;
			c.Text(ObjectiveTexts[i].Head, x + 12f, y, 16f, flag2 ? UIKitColors.Good : color, HudAlign.Left, bold: true);
			y -= 14f;
			foreach (string item in Wrapped(c, ObjectiveTexts[i].Body, 16f, bold: false, inner - 12f))
			{
				y -= 12f;
				c.Text(item, x + 12f, y, 16f, flag2 ? Fade(UIKitColors.GameText, 0.7f) : UIKitColors.GameText);
				y -= 13f;
			}
			c.Rect(x + 2f, (num2 + y) / 2f, 3f, num2 - y - 6f, flag2 ? UIKitColors.Good : color);
			y -= 4f;
		}
		if (ReplayExtras.Timer(state, out var timer) && timer.Active)
		{
			if (timer.Seconds != _timerSeconds || timer.Title != _timerTitle)
			{
				_timerSeconds = timer.Seconds;
				_timerTitle = timer.Title;
				_timerText = Analysis.Untagged(timer.Title) + "  " + TimelineMath.Clock((uint)(Math.Max(0, timer.Seconds) * 1000));
			}
			y -= 16f;
			foreach (string item2 in Wrapped(c, _timerText, 18f, bold: true, inner))
			{
				c.Text(item2, x, y, 18f, timer.Blinking ? UIKitColors.Alert : UIKitColors.MenuOver, HudAlign.Left, bold: true);
				y -= 26f;
			}
		}
		foreach (var (stateKey2, array2) in state.Extras)
		{
			if (stateKey2.Kind != 89)
			{
				continue;
			}
			if (array2 != _reactorPayload)
			{
				_reactorPayload = array2;
				_reactorText = (ReplayExtras.ReactorText(state, stateKey2.Key, out string message, out string before, out string after) ? Analysis.Untagged(before + " " + message + " " + after).Replace('\n', ' ') : "");
			}
			foreach (string item3 in Wrapped(c, _reactorText, 16f, bold: false, inner))
			{
				y -= 13f;
				c.Text(item3, x, y, 16f, UIKitColors.Warn);
				y -= 13f;
			}
		}
		return y;
	}

	private static void Cards(HudElement hud, HudCanvas c, WorldState state, HudBox zone)
	{
		int num = 0;
		for (int i = 0; i < 4; i++)
		{
			ref Pose reference = ref state.Poses[i];
			Refresh(i, state.PlayerStatus[i], reference.Present ? reference.State : (-1), state.PlayerKits[i]);
			bool flag;
			CardFilled[i] = (flag = InRecording[i] || (!Known[i] && reference.Present));
			if (flag)
			{
				num++;
			}
		}
		float num2 = Math.Min(214f, (zone.Height - 18f - (float)(4 - num) * 34f) / (float)Math.Max(1, num));
		bool flag2 = _cardsOpen && num2 > 66f;
		float num3 = (flag2 ? zone.Width : Math.Min(400f, zone.Width));
		float num4 = zone.Top;
		for (int j = 0; j < 4; j++)
		{
			float num5 = ((!CardFilled[j]) ? 34f : (flag2 ? num2 : 66f));
			Card(hud, c, state, j, state.Poses[j].Present, CardFilled[j], flag2, new HudBox(zone.Right - num3, num4 - num5, zone.Right, num4));
			num4 -= num5 + 6f;
		}
		float num6 = num4 + 6f;
		_cardsOpen = HudPointer.Over(hud, zone.Right - num3 / 2f, (zone.Top + num6) / 2f, num3, zone.Top - num6);
	}

	private static void Card(HudElement hud, HudCanvas c, WorldState state, int slot, bool present, bool filled, bool open, HudBox box)
	{
		float width = box.Width;
		float height = box.Height;
		float x = (box.Left + box.Right) / 2f;
		float num = (box.Bottom + box.Top) / 2f;
		Color color = SlotColour(slot);
		bool selected = filled && slot == Replayer.Follow;
		bool flag = filled && HudPointer.Hover(hud, x, num, width, height);
		c.Plate(x, num, width, height, 10f, Plate());
		c.Pointed(x, num, width, height, 10f, UIKitColors.MenuOver, flag, flag && HudPointer.PressedOn(hud, x, num, width, height), selected, rest: false);
		c.Rect(box.Left + 4f, num, 5f, height - 12f, filled ? color : Fade(color, 0.35f));
		float y = (filled ? (box.Top - 22f) : num);
		c.Text(Numbers[slot], box.Left + 24f, y, 18f, filled ? color : Fade(color, 0.5f), HudAlign.Centre, bold: true);
		float num2 = box.Left + 40f;
		if (!filled)
		{
			c.Text(_ui.Text("player.empty"), num2, y, 18f, Fade(UIKitColors.GameText, 0.55f), HudAlign.Left, bold: true);
			return;
		}
		float num3 = box.Left + 18f;
		float num4 = box.Right - 14f;
		float num5 = num4;
		if (CardGrades[slot].Length > 0)
		{
			num5 -= Tag(c, CardGrades[slot], CardGradeColours[slot], fill: true, num5, y);
		}
		bool flag2 = ClientInference.Grabbed(CardMove[slot]);
		if (!present)
		{
			num5 -= Tag(c, _ui.Text("player.absent"), Fade(UIKitColors.GameText, 0.65f), fill: false, num5, y);
		}
		else if (CardDown[slot])
		{
			num5 -= Tag(c, _ui.Text("player.down"), UIKitColors.Downed, fill: true, num5, y);
		}
		else if (flag2)
		{
			num5 -= Tag(c, _ui.Text("player.grabbed"), UIKitColors.Grabbed, fill: true, num5, y);
		}
		else if (CardMove[slot] == 9)
		{
			num5 -= Tag(c, _ui.Text("player.terminal"), UIKitColors.MenuOver, fill: false, num5, y);
		}
		if (CarryNames[slot].Length > 0)
		{
			num5 -= Tag(c, _ui.Text("player.carry"), UIKitColors.MenuOver, fill: false, num5, y);
		}
		c.Text(c.FitText(Names[slot], 20f, bold: true, num5 - num2), num2, y, 20f, NameColour(slot, UIKitColors.MenuOver), HudAlign.Left, bold: true);
		float num6 = ((CardHealth[slot] < 0) ? 0f : ((float)CardHealth[slot] / 127f));
		Color colour = UIKitColors.Level(num6);
		float num7 = box.Top - 48f;
		float num8 = num4 - num3 - 56f;
		c.Rect(num3 + num8 / 2f, num7, num8, 10f, Fade(UIKitColors.GameText, 0.18f));
		if (num6 > 0f)
		{
			c.Rect(num3 + num8 * num6 / 2f, num7, num8 * num6, 10f, colour);
		}
		c.Text(PercentText(num6), num4, num7, 16f, colour, HudAlign.Right, bold: true);
		if (CardInfection[slot] > 0f)
		{
			c.Rect(num3 + num8 * CardInfection[slot] / 2f, num7 - 8f, num8 * CardInfection[slot], 3f, UIKitColors.Infection);
		}
		if (ReplayExtras.Gun(state, slot, out var gun) && gun.StaminaPercent >= 0)
		{
			c.Rect(num3 + num8 * (float)gun.StaminaPercent / 200f, num7 - 13f, num8 * (float)gun.StaminaPercent / 100f, 3f, Fade(UIKitColors.GameText, 0.7f));
		}
		float num9 = box.Top - 66f;
		float num10 = (num4 - num3 - 16f) / 3f;
		float num11 = (num9 - box.Bottom - 10f - 8f) / 2f;
		int num12 = 0;
		while (open && num12 < BlockSlots.Length)
		{
			float cx = num3 + (float)(num12 % 3) * (num10 + 8f) + num10 / 2f;
			float cy = num9 - (float)(num12 / 3) * (num11 + 8f) - num11 / 2f;
			Block(c, in Blocks[slot, num12], BlockSlots[num12] == CardHeld[slot], color, cx, cy, num10, num11);
			num12++;
		}
		if (flag && HudPointer.Click(hud, x, num, width, height))
		{
			ReplayCamera.Select(slot);
		}
	}

	private static void Block(HudCanvas c, in CardBlock block, bool held, Color colour, float cx, float cy, float width, float height)
	{
		float x = cx - width / 2f + 8f;
		if (string.IsNullOrEmpty(block.Name))
		{
			c.Frame(cx, cy, width, height, 4f, Fade(ReplayPlate.Line, 0.2f));
			c.Text(_ui.Text("card.none"), x, cy, 15f, Fade(UIKitColors.GameText, 0.45f));
			return;
		}
		if (held)
		{
			c.Rect(cx, cy, width, height, Fade(colour, 0.3f));
		}
		c.Frame(cx, cy, width, height, 4f, held ? UIKitColors.MenuOver : Fade(ReplayPlate.Line, 0.45f));
		float num = Math.Min(12f, height / 4f);
		c.Text(c.FitText(block.Name, 15f, held, width - 16f), x, cy + num, 15f, held ? UIKitColors.MenuOver : UIKitColors.GameText, HudAlign.Left, held);
		if (block.Count.Length > 0)
		{
			c.Text(block.Count, x, cy - num, 16f, (block.Share >= 0f) ? UIKitColors.Level(block.Share) : (held ? UIKitColors.MenuOver : UIKitColors.GameText), HudAlign.Left, bold: true);
		}
	}

	private static float Tag(HudCanvas c, string text, Color colour, bool fill, float right, float y)
	{
		float num = c.TextWidth(text, 15f, bold: true) + 16f;
		if (fill)
		{
			c.Rect(right - num / 2f, y, num, 24f, colour);
		}
		else
		{
			c.Frame(right - num / 2f, y, num, 24f, 4f, Fade(colour, 0.7f));
		}
		c.Text(text, right - num / 2f, y, 15f, fill ? Plate() : colour, HudAlign.Centre, bold: true);
		return num + 8f;
	}

	private static void RegionButtons(HudElement hud, HudCanvas c, float edge, float y)
	{
		HudCanvas c2 = c;
		HudElement hud2 = hud;
		if (Button("screen.regions", _regionsOpen, y))
		{
			_regionsOpen = !_regionsOpen;
		}
		if (_regionsOpen)
		{
			if (Button("screen.regionmission", _showMission, y -= 44f))
			{
				_showMission = !_showMission;
			}
			if (Button("screen.regionteam", _showTeam, y -= 44f))
			{
				_showTeam = !_showTeam;
				_showMenu = (_pinKeys = false);
			}
			if (Button("screen.regionbottom", _showLower, y -= 44f))
			{
				ToggleLower();
			}
			if (Button("screen.regionlight", ReplayAssist.Bright, y -= 44f))
			{
				ReplayAssist.Bright = !ReplayAssist.Bright;
			}
			if (Button("screen.regionresources", _showResources, y - 44f))
			{
				_showResources = !_showResources;
			}
		}
		bool Button(string key, bool on, float at)
		{
			string text = _ui.Text(key);
			float right = edge;
			float num = c2.ButtonWidth(text);
			PointerOnHud |= HudPointer.Over(hud2, right - num / 2f, at, num, 34f);
			return c2.Button(ref right, at, text, on, Lit);
		}
	}

	private static void Buttons(HudElement hud, HudCanvas c, ref float x, float y)
	{
		if (c.Button(ref x, y, _ui.Text("screen.exit"), on: false, UIKitColors.Alert))
		{
			ReplayCamera.GameMenu();
		}
		float num = (_menuRight = x);
		if (c.Button(ref x, y, _ui.Text("screen.view"), _showMenu, Lit))
		{
			_showMenu = !_showMenu;
			_pinKeys = false;
		}
		_overMore = HudPointer.Over(hud, (num + x + 10f) / 2f, y, num - x - 10f, 34f);
		num = x;
		if (c.Button(ref x, y, "?", _pinKeys, Lit))
		{
			_pinKeys = !_pinKeys;
			_showMenu = false;
		}
		_overKeys = HudPointer.Over(hud, (num + x + 10f) / 2f, y, num - x - 10f, 34f);
		if (c.Button(ref x, y, _ui.Text("screen.hideui"), on: false, Lit))
		{
			ToggleHud();
		}
	}

	private static float MenuWidth(HudCanvas c, float room)
	{
		float num = 0f;
		string[] menuKeys = MenuKeys;
		foreach (string key in menuKeys)
		{
			num = Math.Max(num, c.TextWidth(_ui.Text(key), 18f, bold: true));
		}
		return Math.Min(Math.Max(300f, 44f + num + 24f), room);
	}

	private static void Menu(HudElement hud, HudCanvas c, float right, float top, float width)
	{
		float num = top - 176f;
		HudBox box = new HudBox(right - width, num, right, top);
		float num2 = right - width / 2f;
		using (HudPointer.Popup(hud, num2, num + 88f, width, 176f))
		{
			bool flag = HudPointer.Over(hud, num2, num + 88f, width, 176f);
			Chrome(c, box);
			float y = num + 176f - 8f - 20f;
			if (MenuLine(hud, c, num2, width, ref y, 0, _outlines))
			{
				SetOutlines(!_outlines);
			}
			if (MenuLine(hud, c, num2, width, ref y, 1, ReplayAssist.Bright))
			{
				ReplayAssist.Bright = !ReplayAssist.Bright;
			}
			if (MenuLine(hud, c, num2, width, ref y, 2, ReplayAssist.Fog))
			{
				ReplayAssist.Fog = !ReplayAssist.Fog;
			}
			if (MenuLine(hud, c, num2, width, ref y, 3, _hidden))
			{
				if (!_hidden)
				{
					ToggleHud();
				}
				_showMenu = false;
			}
			if (HudPointer.Pressed && !flag && !_overMore)
			{
				_showMenu = false;
			}
		}
	}

	private static bool MenuLine(HudElement hud, HudCanvas c, float cx, float width, ref float y, int line, bool on)
	{
		bool over = HudPointer.Hover(hud, cx, y, width - 12f, 40f);
		c.Pointed(cx, y, width - 12f, 38f, 6f, UIKitColors.MenuOver, over, HudPointer.PressedOn(hud, cx, y, width - 12f, 40f), selected: false, rest: false);
		float num = cx - width / 2f;
		c.Frame(num + 24f, y, 18f, 18f, 8f, on ? UIKitColors.MenuOver : Fade(UIKitColors.GameText, 0.6f));
		if (on)
		{
			c.Rect(num + 24f, y, 9f, 9f, UIKitColors.MenuOver);
		}
		c.Text(c.FitText(_ui.Text(MenuKeys[line]), 18f, on, width - 44f - 16f), num + 44f, y, 18f, on ? UIKitColors.MenuOver : UIKitColors.GameText, HudAlign.Left, on);
		bool result = HudPointer.Click(hud, cx, y, width - 12f, 40f);
		y -= 40f;
		return result;
	}

	private static void KeysHidden()
	{
		_keysShown = false;
	}

	private static KeyGuideRow KeyRow(string text, params string[] keys)
	{
		return new KeyGuideRow(keys, _ui.Text(text));
	}

	private static void KeysHelp(HudElement hud, HudCanvas c, HudBox work)
	{
		if (!_keysShown)
		{
			_keysShown = true;
			string text = _ui.Text("keys.wheel");
			KeyGuide.Set(new KeyGuideGroup[6]
			{
				new KeyGuideGroup(_ui.Text("keys.group.play"), new KeyGuideRow[7]
				{
					KeyRow("keys.play", N(ReplayKeys.Play)),
					KeyRow("keys.speed", N(ReplayKeys.Faster), N(ReplayKeys.Slower)),
					KeyRow("keys.frame", N(ReplayKeys.FrameBack), N(ReplayKeys.FrameForward)),
					KeyRow("keys.ends", N(ReplayKeys.ToStart), N(ReplayKeys.ToEnd)),
					KeyRow("keys.skip", N(ReplayKeys.Back), N(ReplayKeys.Forward)),
					KeyRow("keys.mark", N(ReplayKeys.PreviousMark), N(ReplayKeys.NextMark)),
					KeyRow("keys.mark", N(ReplayKeys.MarkBack), N(ReplayKeys.MarkForward))
				}),
				new KeyGuideGroup(_ui.Text("keys.group.camera"), new KeyGuideRow[5]
				{
					KeyRow("keys.view", N(ReplayKeys.CameraNext), N(ReplayKeys.CameraNextKey)),
					KeyRow("keys.free", N(ReplayKeys.Free)),
					KeyRow("keys.above", N(ReplayKeys.Above)),
					KeyRow("keys.reset", N(ReplayKeys.Reset)),
					KeyRow("keys.distance", text)
				}),
				new KeyGuideGroup(_ui.Text("keys.group.who"), new KeyGuideRow[5]
				{
					KeyRow("keys.next", N(ReplayKeys.PlayerNext), N(ReplayKeys.PlayerNextKey)),
					KeyRow("keys.previous", N(ReplayKeys.PlayerPrevious), N(ReplayKeys.PlayerPreviousKey)),
					KeyRow("keys.watch", N(ReplayKeys.Watch[0]) + "–" + N(ReplayKeys.Watch[3])),
					KeyRow("keys.auto", N(ReplayKeys.Auto)),
					KeyRow("keys.enemy", N(ReplayKeys.Enemy))
				}),
				new KeyGuideGroup(_ui.Text("keys.group.fly"), new KeyGuideRow[4]
				{
					KeyRow("keys.fly", _ui.Text("keys.movekeys")),
					KeyRow("keys.updown", N(ReplayKeys.Rise), N(ReplayKeys.Sink)),
					KeyRow("keys.fast", N(ReplayKeys.Fast)),
					KeyRow("keys.flyspeed", text)
				}),
				new KeyGuideGroup(_ui.Text("keys.group.film"), new KeyGuideRow[3]
				{
					KeyRow("keys.pathmark", N(ReplayKeys.PathMark)),
					KeyRow("keys.pathclear", N(ReplayKeys.PathClear)),
					KeyRow("keys.pathplay", N(ReplayKeys.PathPlay))
				}),
				new KeyGuideGroup(_ui.Text("keys.group.screen"), new KeyGuideRow[6]
				{
					KeyRow("keys.mouse", "Ctrl"),
					KeyRow("keys.scores", N(ReplayKeys.Scores)),
					KeyRow("keys.chat", N(ReplayKeys.Chat)),
					KeyRow("keys.hide", N(ReplayKeys.HideUi)),
					KeyRow("keys.keys", N(ReplayKeys.Help)),
					KeyRow("keys.close", N(ReplayKeys.Close))
				})
			});
		}
		KeyGuide.Layout(c, work.Width - 56f, work.Height - 50f - 56f);
		float num = KeyGuide.Width + 56f;
		float num2 = KeyGuide.Height + 50f + 56f - 16f;
		float num3 = (work.Left + work.Right) / 2f;
		float num4 = (work.Bottom + work.Top) / 2f;
		HudBox box = new HudBox(num3 - num / 2f, num4 - num2 / 2f, num3 + num / 2f, num4 + num2 / 2f);
		using (HudPointer.Popup(hud, num3, num4, num, num2))
		{
			Chrome(c, box);
			PanelHead(c, box, _ui.Text("screen.keys"));
			KeyGuide.Draw(c, box.Left + 28f, box.Top - 50f - 12f, UIKitColors.Accent, UIKitColors.GameText, UIKitColors.MenuOver, Fade(ReplayPlate.Line, 0.2f), Fade(ReplayPlate.Line, 0.7f));
		}
		static string N(KeyAction? action)
		{
			return ReplayKeys.Name(action);
		}
	}

	private static float ListPanel(HudElement hud, HudCanvas c, int list, string title, string empty, List<ListRow> rows, uint now, HudBox zone)
	{
		uint value = Replayer.Clock?.DurationMs ?? 0;
		float num = c.TextWidth(DurationClock.Of(value, (uint ms) => TimelineMath.Clock(ms)), 16f, bold: true) + 8f;
		float num2 = 44f + num + 12f;
		float num3 = Math.Min(zone.Width, 900f);
		if (ListWidths[list] <= 0f)
		{
			float num4 = c.TextWidth(title, 20f, bold: true);
			foreach (ListRow row in rows)
			{
				num4 = Math.Max(num4, c.TextWidth(row.Text, 18f));
			}
			ListWidths[list] = num4 + num2;
		}
		float num5 = Math.Clamp(ListWidths[list], Math.Min(460f, num3), num3);
		float width = num5 - num2;
		float num6 = Math.Min(zone.Height, 800f) - 50f - 12f;
		int i;
		for (i = 0; i < rows.Count && rows[i].TimeMs <= now; i++)
		{
		}
		int num7 = i - (int)(num6 / 28f / 2f);
		int num8 = Math.Clamp(num7 + _scroll, 0, Math.Max(0, rows.Count - 1));
		float num9 = 0f;
		int num10 = 0;
		for (int j = num8; j < rows.Count; j++)
		{
			float num11 = RowHeightOf(c, rows[j].Text, width);
			if (num9 + num11 > num6 && num10 > 0)
			{
				break;
			}
			num9 += num11;
			num10++;
		}
		while (num8 > 0 && num8 + num10 >= rows.Count)
		{
			float num12 = RowHeightOf(c, rows[num8 - 1].Text, width);
			if (num9 + num12 > num6)
			{
				break;
			}
			num9 += num12;
			num10++;
			num8--;
		}
		_scroll = num8 - num7;
		float num13 = 62f + Math.Max(num9, 36f);
		HudBox box = new HudBox(zone.Left, zone.Bottom, zone.Left + num5, zone.Bottom + num13);
		Chrome(c, box);
		PanelHead(c, box, title);
		if (rows.Count == 0)
		{
			c.Text(c.FitText(empty, 18f, bold: false, num5 - 32f), box.Left + 16f, box.Top - 50f - 18f, 18f, Fade(UIKitColors.GameText, 0.7f));
			return box.Right;
		}
		Scroll(hud, (box.Left + box.Right) / 2f, (box.Bottom + box.Top) / 2f, num5, num13);
		float num14 = box.Top - 50f;
		for (int k = num8; k < num8 + num10 && k < rows.Count; k++)
		{
			ListRow listRow = rows[k];
			List<string> list2 = Wrapped(c, listRow.Text, 18f, bold: false, width);
			float num15 = (float)Math.Max(1, list2.Count) * 28f + 6f;
			float y = num14 - num15 / 2f;
			bool over = HudPointer.Hover(hud, box.Left + num5 / 2f, y, num5 - 12f, num15);
			c.Pointed(box.Left + num5 / 2f, y, num5 - 12f, num15 - 2f, 6f, UIKitColors.MenuOver, over, HudPointer.PressedOn(hud, box.Left + num5 / 2f, y, num5 - 12f, num15), selected: false, rest: false);
			bool flag = listRow.TimeMs <= now;
			if (k == i && k > num8)
			{
				c.Rect(box.Left + num5 / 2f, num14, num5 - 16f, 2f, UIKitColors.Accent);
			}
			c.Rect(box.Left + 16f - 4f, y, 4f, num15 - 8f, flag ? listRow.Colour : Fade(listRow.Colour, 0.45f));
			Color colour = (flag ? UIKitColors.GameText : Fade(UIKitColors.GameText, 0.55f));
			float num16 = num14 - 3f - 14f;
			c.Text(listRow.Clock, box.Left + 16f + 12f + num - 8f, num16, 16f, Fade(colour, 0.85f), HudAlign.Right, bold: true);
			for (int l = 0; l < list2.Count; l++)
			{
				c.Text(list2[l], box.Left + 16f + 12f + num + 12f - 4f, num16 - (float)l * 28f, 18f, colour);
			}
			if (HudPointer.Click(hud, box.Left + num5 / 2f, y, num5 - 12f, num15))
			{
				if (list == 2)
				{
					PickHighlight(_highlights[listRow.Index]);
				}
				else
				{
					JumpToEvent(listRow.TimeMs);
				}
			}
			num14 -= num15;
		}
		HudTable.ScrollThumb(c, box.Right - 6f, box.Top - 50f, num6, num8, num10, rows.Count, Fade(ReplayPlate.Line, 0.7f));
		return box.Right;
	}

	private static float RowHeightOf(HudCanvas c, string text, float width)
	{
		return (float)Math.Max(1, Wrapped(c, text, 18f, bold: false, width).Count) * 28f + 6f;
	}

	private static void Scroll(HudElement hud, float cx, float cy, float width, float height)
	{
		if (ReplayCamera.Ui && HudPointer.Over(hud, cx, cy, width, height))
		{
			_overPanel = true;
			float y = UnityEngine.Input.mouseScrollDelta.y;
			if (y != 0f)
			{
				_scroll -= Math.Sign(y);
			}
		}
	}

	private static void Popups(HudCanvas c, Analysis analysis, uint now, float left, float bottom, float room)
	{
		List<ChatLine> chat = analysis.Chat;
		int num = ReplayFeed.NextChat(chat, now + 1);
		float num2 = bottom;
		int num3 = num - 1;
		while (num3 >= 0 && num3 >= num - 4)
		{
			ChatLine chatLine = chat[num3];
			if (now - chatLine.TimeMs > 8000)
			{
				break;
			}
			float num4 = (float)(now - chatLine.TimeMs) / 8000f;
			float alpha = ((num4 > 0.8f) ? ((1f - num4) / 0.2f) : 1f);
			bool flag = chatLine.Slot >= 0 && chatLine.Slot < 4;
			string text = ChatLabels[flag ? chatLine.Slot : 4].Of(flag ? Names[chatLine.Slot] : "?", (string name) => name + ":");
			float num5 = c.TextWidth(text, 18f, bold: true);
			List<string> list = Wrapped(c, chatLine.Text, 18f, bold: false, Math.Max(120f, room - num5 - 36f));
			float num6 = 0f;
			foreach (string item in list)
			{
				num6 = Math.Max(num6, c.TextWidth(item, 18f));
			}
			float num7 = num5 + num6 + 36f + 6f;
			float num8 = (float)Math.Max(1, list.Count) * 28f + 8f;
			c.Plate(left + num7 / 2f, num2 + num8 / 2f, num7, num8, 8f, Plate(alpha));
			c.Rect(left + 3f, num2 + num8 / 2f, 4f, num8 - 10f, Fade(flag ? SlotColour(chatLine.Slot) : UIKitColors.GameText, alpha));
			float num9 = num2 + num8 - 4f - 14f;
			c.Text(text, left + 12f, num9, 18f, Fade(flag ? NameColour(chatLine.Slot, SlotColour(chatLine.Slot)) : UIKitColors.GameText, alpha), HudAlign.Left, bold: true);
			for (int i = 0; i < list.Count; i++)
			{
				c.Text(list[i], left + 12f + num5 + 12f, num9 - (float)i * 28f, 18f, Fade(UIKitColors.MenuOver, alpha));
			}
			num2 += num8 + 6f;
			num3--;
		}
	}

	private static float GameLog(HudCanvas c, Analysis analysis, uint now, float centre, float top, float room)
	{
		List<GameLine> gameLines = analysis.GameLines;
		float width = Math.Min(room, 960f) - 24f;
		int i;
		for (i = 0; i < gameLines.Count && gameLines[i].TimeMs <= now; i++)
		{
		}
		int num = i;
		int num2 = 0;
		while (num > 0 && now - gameLines[num - 1].TimeMs <= 6000)
		{
			num2 += Math.Max(1, Wrapped(c, gameLines[num - 1].Text, 17f, bold: false, width).Count);
			if ((float)num2 > 8f && num < i)
			{
				break;
			}
			num--;
		}
		float num3 = top;
		for (int j = num; j < i; j++)
		{
			GameLine gameLine = gameLines[j];
			List<string> list = Wrapped(c, gameLine.Text, 17f, bold: false, width);
			float num4 = (float)(now - gameLine.TimeMs) / 6000f;
			float alpha = ((num4 > 0.8f) ? ((1f - num4) / 0.2f) : 1f);
			float num5 = 0f;
			foreach (string item in list)
			{
				num5 = Math.Max(num5, c.TextWidth(item, 17f));
			}
			float num6 = (float)list.Count * 28f + 8f;
			c.Plate(centre, num3 - num6 / 2f, num5 + 24f, num6, 6f, Plate(alpha));
			float num7 = num3 - 4f - 14f;
			foreach (string item2 in list)
			{
				c.Text(item2, centre, num7, 17f, Fade(UIKitColors.MenuOver, alpha), HudAlign.Centre);
				num7 -= 28f;
			}
			num3 -= num6 + 6f;
		}
		return num3;
	}

	private static float ScanBars(HudCanvas c, WorldState state, float centre, float top, float room)
	{
		float num = Math.Min(room, 460f);
		float num2 = top;
		int num3 = 0;
		foreach (var (stateKey2, bytes) in state.Objects)
		{
			if (stateKey2.Kind != 21)
			{
				continue;
			}
			PayloadReader payloadReader = new PayloadReader(bytes);
			payloadReader.U();
			ulong num4 = payloadReader.U();
			ulong num5 = payloadReader.U();
			int num6 = (int)(num5 & 0xFF);
			if (num4 == 3 || (num4 == 2 && num6 > 0))
			{
				if (num3++ == 3)
				{
					break;
				}
				if (!ScanTexts.TryGetValue(num5, out string value))
				{
					value = (ScanTexts[num5] = _ui.Text("scan.progress", num6, BitOperations.PopCount((num5 >> 8) & 0xF), (num5 >> 12) & 0xF));
				}
				float num7 = num2 - 29f;
				c.Plate(centre, num7, num, 58f, 10f, Plate());
				c.Text(c.FitText(value, 17f, bold: true, num - 24f), centre, num7 + 10f, 17f, (num4 == 3) ? UIKitColors.MenuOver : UIKitColors.GameText, HudAlign.Centre, bold: true);
				float num8 = num - 24f;
				float num9 = Math.Clamp((float)num6 / 100f, 0f, 1f);
				c.Rect(centre, num7 - 14f, num8, 8f, Fade(UIKitColors.GameText, 0.18f));
				if (num9 > 0f)
				{
					c.Rect(centre - num8 / 2f + num8 * num9 / 2f, num7 - 14f, num8 * num9, 8f, (num4 == 3) ? UIKitColors.MenuOver : UIKitColors.GameText);
				}
				num2 -= 64f;
			}
		}
		return num2;
	}

	private static void Toasts(HudCanvas c, float centre, float top, float room)
	{
		float unscaledTime = Frame.UnscaledTime;
		Notices.Tick(unscaledTime);
		float num = top;
		for (int i = 0; i < Notices.Count; i++)
		{
			float num2 = Notices.Alpha(i, unscaledTime);
			if (num2 <= 0f)
			{
				continue;
			}
			Color colour = ((Notices.Tone(i) == NoticeTone.Warn) ? UIKitColors.Warn : UIKitColors.MenuOver);
			List<string> list = Wrapped(c, Notices.Text(i), 17f, bold: false, Math.Min(room, 800f) - 28f);
			float num3 = 0f;
			foreach (string item in list)
			{
				num3 = Math.Max(num3, c.TextWidth(item, 17f));
			}
			float num4 = (float)list.Count * 28f + 8f;
			c.Plate(centre, num - num4 / 2f, num3 + 28f, num4, 6f, Plate(num2));
			c.Rect(centre - num3 / 2f - 11f, num - num4 / 2f, 4f, num4 - 8f, Fade(colour, num2));
			float num5 = num - 4f - 14f;
			foreach (string item2 in list)
			{
				c.Text(item2, centre, num5, 17f, Fade(colour, num2), HudAlign.Centre);
				num5 -= 28f;
			}
			num -= num4 + 6f;
		}
	}

	private static float StatsWanted()
	{
		return 50f + ((_page == StatsPage.Rating) ? _ratingBody : StatsTable.FullHeight) + 36f;
	}

	private static float Stats(HudElement hud, HudCanvas c, HudCanvas over, HudBox zone, bool middle)
	{
		HudTable statsTable = StatsTable;
		string text = _ui.Text("screen.stats");
		float num = 0f;
		string[] pageKeys = PageKeys;
		foreach (string key in pageKeys)
		{
			num += c.ButtonWidth(_ui.Text(key)) + 10f;
		}
		float num2 = c.TextWidth(text, 20f, bold: true) + 18f + ((HowTexts.Count > 0) ? 40f : 0f) + 28f + num + 12f;
		bool flag = _page == StatsPage.Rating;
		RatingBox box = default(RatingBox);
		if (flag)
		{
			box = RatingLayout(c, zone.Width, zone.Height - 50f - 36f, num2);
			_ratingBody = box.Height;
		}
		else
		{
			statsTable.Layout(c, zone.Width, zone.Height - 50f - 36f, num2);
		}
		float num3 = (_statsWidth = Math.Max(_statsWidth, flag ? box.Width : statsTable.Width));
		float num4 = 50f + (flag ? box.Height : statsTable.Height) + 36f;
		float num5 = (middle ? ((zone.Left + zone.Right - num3) / 2f) : zone.Left);
		float num6 = (middle ? ((zone.Bottom + zone.Top - num4) / 2f) : zone.Bottom);
		HudBox box2 = new HudBox(num5, num6, num5 + num3, num6 + num4);
		float num7 = num5 + num3 / 2f;
		float num8 = num6 + num4 / 2f;
		using (middle ? HudPointer.Popup(hud, num7, num8, num3, num4) : default(PopupScope))
		{
			Chrome(c, box2);
			PanelHead(c, box2, text);
			float num9 = box2.Top - 25f;
			float x = num5 + 18f + c.TextWidth(text, 20f, bold: true) + 14f + 13f;
			bool flag2 = HowTexts.Count > 0 && HudPointer.Over(hud, x, num9, 26f, 26f);
			if (HowTexts.Count > 0)
			{
				c.Frame(x, num9, 26f, 26f, 13f, flag2 ? UIKitColors.MenuOver : Fade(UIKitColors.GameText, 0.8f));
				c.Text("i", x, num9, 16f, flag2 ? UIKitColors.MenuOver : UIKitColors.GameText, HudAlign.Centre, bold: true);
			}
			PageButtons(c, num5 + num2 - 12f, num9);
			Scroll(hud, num7, num8, num3, num4);
			if (flag)
			{
				_scroll = 0;
				RatingBody(hud, c, num5, box2.Top - 50f, box);
			}
			else
			{
				if (_scroll != 0)
				{
					statsTable.Scroll(_scroll);
					_scroll = 0;
				}
				statsTable.Draw(c, num5, box2.Top - 50f);
			}
			c.Text(c.FitText(flag ? _ratingLegend : _ui.Text("stats.legend"), 15f, bold: false, num3 - 40f), num5 + 18f, num6 + 18f, 15f, Fade(UIKitColors.GameText, 0.7f));
			if (flag2)
			{
				How(over, num5 + 8f, num9 - 18f, zone.Width);
			}
			return box2.Right;
		}
	}

	private static void How(HudCanvas c, float left, float top, float room)
	{
		float width = Math.Min(room, 760f) - 36f;
		float num = 0f;
		int num2 = 0;
		foreach (string howText in HowTexts)
		{
			foreach (string item in Wrapped(c, howText, 17f, bold: false, width))
			{
				num = Math.Max(num, c.TextWidth(item, 17f));
				num2++;
			}
		}
		float num3 = num + 36f;
		float num4 = (float)num2 * 28f + 20f;
		Chrome(c, new HudBox(left, top - num4, left + num3, top));
		float num5 = top - 10f - 14f;
		foreach (string howText2 in HowTexts)
		{
			foreach (string item2 in Wrapped(c, howText2, 17f, bold: false, width))
			{
				c.Text(item2, left + 18f, num5, 17f, UIKitColors.GameText);
				num5 -= 28f;
			}
		}
	}

	private static Color StatColour(StatQuality quality)
	{
		return quality switch
		{
			StatQuality.Estimate => UIKitColors.Warn,
			StatQuality.Exact => UIKitColors.MenuOver,
			_ => Fade(UIKitColors.GameText, 0.55f),
		};
	}

	private static TableCell StatTableCell(StatCell cell)
	{
		return new TableCell(cell.Text, StatColour(cell.Quality), cell.Quality == StatQuality.Exact);
	}

	private static StatCell Exact(string text)
	{
		return new StatCell(text, StatQuality.Exact);
	}

	private static StatCell Guess(string text)
	{
		return new StatCell(_ui.Text("estimate", text), StatQuality.Estimate);
	}

	private static string Whole(float value)
	{
		return ((int)MathF.Round(value)).ToString(CultureInfo.InvariantCulture);
	}

	private static string Seconds(float ms)
	{
		return (ms / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " s";
	}

	private static StatCell GuessCount(int count)
	{
		if (count != 0)
		{
			return Guess(count.ToString(CultureInfo.InvariantCulture));
		}
		return Exact("0");
	}

	private static void BuildPages(Analysis analysis)
	{
		Analysis analysis2 = analysis;
		TeamExtra.Clear();
		HudTable[] array = new HudTable[5] { WeaponTable, EnemyTable, ResourceTable, LevelTable, TeamTable };
		foreach (HudTable obj in array)
		{
			obj.Clear();
			obj.First = 0;
		}
		RunReport r = analysis2.Report;
		if (r == null)
		{
			return;
		}
		float full = FullHealth();
		List<int> slots = (from s in Enumerable.Range(0, 4)
			where EverHeld[s]
			select s).ToList();
		Extra("stats.friendgave", delegate(int s)
		{
			float num3 = 0f;
			for (int num4 = 0; num4 < 4; num4++)
			{
				num3 += r.FriendlyDamage[num4, s];
			}
			if (num3 > 0f)
			{
				return Exact(Whole(num3));
			}
			return (r.FriendlyShots[s] <= 0) ? ((!r.FriendlyFireKnown) ? None : Exact("0")) : Guess(_ui.Text("stats.shotsn", r.FriendlyShots[s]));
		});
		Extra("stats.friendtook", delegate(int s)
		{
			if (!r.HurtKnown[s])
			{
				return None;
			}
			float num = 0f;
			for (int num2 = 0; num2 < 4; num2++)
			{
				num += r.FriendlyDamage[s, num2];
			}
			return Exact(Whole(num));
		});
		Extra("stats.downtime", (int s) => Exact(Seconds(r.DownMsOf[s])));
		Extra("stats.rescuetime", (int s) => (r.RescuedOf[s] != 0) ? Exact(Seconds((float)r.RescueMsOf[s] / (float)r.RescuedOf[s])) : None);
		Extra("stats.downcause", delegate(int s)
		{
			List<DownLine> list3 = r.Downs.Where((DownLine d) => d.Slot == s).ToList();
			if (list3.Count == 0)
			{
				return Exact("0");
			}
			IGrouping<(DownCause, ulong, int), DownLine> grouping = (from d in list3
				group d by (Cause: d.Cause, EnemyDataId: d.EnemyDataId, Grab: d.Grab) into g
				orderby g.Count() descending, g.Key.Cause
				select g).First();
			string text3 = CauseText(grouping.Key.Item1, grouping.Key.Item3, grouping.Key.Item2, grouping.First().Attacker, analysis2);
			return (!list3.Exists((DownLine d) => d.Estimated)) ? Exact(text3) : Guess(text3);
		});
		WeaponTable.SetColumns(new string[8]
		{
			_ui.Text("wp.player"),
			_ui.Text("wp.weapon"),
			_ui.Text("wp.shots"),
			_ui.Text("wp.hits"),
			_ui.Text("wp.weak"),
			_ui.Text("wp.damage"),
			_ui.Text("wp.kills"),
			_ui.Text("wp.aim")
		}, Head);
		WeaponTable.SetAlign(1, HudAlign.Left);
		foreach (int item in slots)
		{
			bool flag = true;
			foreach (WeaponStat item2 in r.WeaponsOfSlot(item))
			{
				if (item2.Shots != 0 || !(item2.Damage <= 0f) || item2.Kills != 0)
				{
					bool flag2 = item2.Wielded == -3;
					bool flag3 = item2.Wielded == -2;
					StatCell cell2 = ((flag2 || flag3 || item2.Wielded < 0 || item2.Shots <= 0) ? None : Cell(item == analysis2.RecorderSlot, item2.Hits + "/" + item2.Shots + "  " + (100f * (float)item2.Hits / (float)item2.Shots).ToString("0", CultureInfo.InvariantCulture) + "%"));
					WeaponTable.AddRow(new TableCell(flag ? Who(item) : "", SlotColour(item), Bold: true), new TableCell(WeaponName(analysis2, item, item2.Wielded), UIKitColors.GameText), StatTableCell((item2.Shots == 0) ? None : Exact(item2.Shots.ToString(CultureInfo.InvariantCulture))), StatTableCell(cell2), StatTableCell((flag2 || flag3 || !analysis2.HitsKnown(item)) ? None : Exact(item2.Weak.ToString(CultureInfo.InvariantCulture))), StatTableCell((!analysis2.DamageKnown(item)) ? None : Cell(!item2.Estimated, Whole(item2.Damage))), StatTableCell((!analysis2.KillsKnown(item)) ? None : Cell(!item2.Estimated, item2.Kills.ToString(CultureInfo.InvariantCulture))), StatTableCell((item2.AimKnown && item2.Shots > 0) ? Exact((100f * (float)item2.AimedShots / (float)item2.Shots).ToString("0", CultureInfo.InvariantCulture) + "%") : None));
					flag = false;
				}
			}
		}
		EnemyTable.SetColumns(new string[7]
		{
			_ui.Text("en.enemy"),
			_ui.Text("en.appeared"),
			_ui.Text("en.killed"),
			_ui.Text("en.escaped"),
			_ui.Text("en.time"),
			_ui.Text("en.distance"),
			_ui.Text("en.waste")
		}, Head);
		foreach (EnemyTypeStat item3 in r.EnemyTypes(EnemyName))
		{
			bool exact = analysis2.Exact;
			EnemyTable.AddRow(new TableCell(EnemyName(item3.DataId), UIKitColors.GameText), StatTableCell(Exact(item3.Appeared.ToString(CultureInfo.InvariantCulture))), StatTableCell(Exact(item3.Killed.ToString(CultureInfo.InvariantCulture))), StatTableCell(Exact(item3.Escaped.ToString(CultureInfo.InvariantCulture))), StatTableCell((item3.TtkCount == 0) ? None : Cell(exact, Seconds(item3.MeanTtkSeconds * 1000f))), StatTableCell((item3.DistCount == 0) ? None : Cell(exact, item3.MeanDistance.ToString("0.0", CultureInfo.InvariantCulture) + " m")), StatTableCell(exact ? Exact(Whole(item3.Overkill)) : None));
		}
		string[] array2 = new string[slots.Count + 1];
		array2[0] = "";
		for (int j = 0; j < slots.Count; j++)
		{
			array2[j + 1] = Who(slots[j]);
		}
		ResourceTable.SetColumns(array2, Head);
		for (int k = 0; k < slots.Count; k++)
		{
			ResourceTable.SetHead(k + 1, NameColour(slots[k], UIKitColors.MenuOver), SlotColour(slots[k]));
		}
		ResourceTable.AddSection(_ui.Text("res.group.ammo"), Group);
		Res("res.ammoused", (int s) => Exact(Triple(r.AmmoUsed, s)));
		Res("res.ammogained", (int s) => Exact(Triple(r.AmmoGained, s)));
		ResourceTable.AddSection(_ui.Text("res.group.supplies"), Group);
		Res("res.gave", (int s) => (s != analysis2.RecorderSlot && !analysis2.Exact) ? ((!NoSupply(r.Gave, s)) ? Guess(Triple(r.Gave, s)) : None) : Exact(Triple(r.Gave, s)));
		Res("res.got", (int s) => (!analysis2.Exact) ? ((!NoSupply(r.Got, s)) ? Guess(Triple(r.Got, s)) : None) : Exact(Triple(r.Got, s)));
		ResourceTable.AddSection(_ui.Text("res.group.found"), Group);
		Res("res.ammopickups", (int s) => Exact(r.AmmoPickups[s].ToString(CultureInfo.InvariantCulture)));
		Res("res.packpickups", (int s) => Exact(r.PackPickupsBy[s].ToString(CultureInfo.InvariantCulture)));
		Res("res.boxes", (int s) => GuessCount(r.BoxesBy[s]));
		ResourceTable.AddSection(_ui.Text("res.group.effect"), Group);
		Res("res.healed", (int s) => (!(full <= 0f)) ? ((!(r.HealedShare[s] > 0f)) ? ((!analysis2.Exact) ? None : Exact("0")) : Guess(Whole(r.HealedShare[s] * full))) : None);
		Res("res.ammorestored", (int s) => (r.AmmoRestored[s] <= 0) ? ((!analysis2.Exact) ? None : Exact("0")) : Guess(r.AmmoRestored[s].ToString(CultureInfo.InvariantCulture)));
		Res("res.infection", (int s) => (!(r.InfectionCleared[s] > 0f)) ? ((!analysis2.Exact) ? None : Exact("0")) : Guess(Whole(r.InfectionCleared[s])));
		ResourceTable.AddSection(_ui.Text("res.group.tools"), Group);
		Res("res.sentries", (int s) => GuessCount(r.SentriesPlaced[s]));
		Res("res.sentrydamage", (int s) => (!(r.SentryDamage[s] > 0f)) ? ((!analysis2.Exact && r.SentriesPlaced[s] != 0) ? None : Exact("0")) : Guess(Whole(r.SentryDamage[s])));
		Res("res.sentrykills", (int s) => (r.SentryKills[s] <= 0) ? ((!analysis2.Exact && r.SentriesPlaced[s] != 0) ? None : Exact("0")) : Guess(r.SentryKills[s].ToString(CultureInfo.InvariantCulture)));
		bool foamUnplaced = analysis2.FoamLaunches.Count > r.FoamFired.Sum();
		Res("res.foam", (int s) => (r.FoamFired[s] <= 0 && foamUnplaced) ? None : Exact(r.FoamFired[s].ToString(CultureInfo.InvariantCulture)));
		LevelTable.HeadHeight = 0f;
		LevelTable.SetColumns(new string[1] { "" }, Head);
		Color text0 = UIKitColors.GameText;
		List<(string, Color)> list = new List<(string, Color)>();
		if (r.Danger(out var timeMs, out var hunters))
		{
			list.Add((_ui.Text("lv.tension", hunters, TimelineMath.Clock(timeMs)), UIKitColors.Warn));
		}
		Level("lv.group.tension", list);
		Level("lv.group.waves", r.Waves.Select((WaveStat w) => (_ui.Text("lv.wave", TimelineMath.Clock(w.StartMs), Whole((float)(w.EndMs - w.StartMs) / 1000f), w.Spawned, w.Killed) + (w.Ended ? "" : (" " + _ui.Text("lv.endguess"))), Alert: UIKitColors.Alert)));
		Level("lv.group.scans", r.Scans.Select((ScanSpan s) => (_ui.Text((s.DoneMs >= 0) ? "lv.scan" : "lv.scanopen", TimelineMath.Clock(s.FromMs), Whole((float)((s.DoneMs >= 0) ? (s.DoneMs - s.FromMs) : 0) / 1000f)), text0: text0)));
		Level("lv.group.terminals", r.TerminalSpans.Select((TerminalSpan t) => (_ui.Text("lv.terminal", TimelineMath.Clock(t.FromMs), Who(t.Slot, t.FromMs), Whole((float)(t.ToMs - t.FromMs) / 1000f)), text0: text0)));
		Level("lv.group.zones", from z in r.Zones.Values
			orderby z.FirstMs
			select (_ui.Text("lv.zone", z.Zone, TimelineMath.Clock(z.FirstMs), Who(z.FirstSlot, z.FirstMs), Whole((float)z.StayMs / 1000f)) + ((z.OpenedBy >= 0) ? ("  " + _ui.Text("lv.opened", Who(z.OpenedBy, z.FirstMs))) : ""), text0: text0));
		Level("lv.group.session", r.Session.Where(delegate(SessionLine l)
		{
			SessionKind kind = l.Kind;
			return ((kind == SessionKind.Left || (uint)((int)kind - 3) <= (uint)SessionKind.Left) ? true : false) || (l.Kind == SessionKind.Joined && l.TimeMs > 5000);
		}).Select(delegate(SessionLine l)
		{
			string text2 = TimelineMath.Clock(l.TimeMs);
			UIKitMod ui = _ui;
			string key2 = "lv.session." + l.Kind.ToString().ToLowerInvariant();
			object[] array5 = new object[1];
			int slot2 = l.Slot;
			array5[0] = ((slot2 >= 0 && slot2 < 4) ? Who(l.Slot, l.TimeMs) : "");
			return (text2 + "  " + ui.Text(key2, array5), Dim: Dim);
		}));
		static void Extra(string key, Func<int, StatCell> cell)
		{
			TeamExtra[key] = new PageRow
			{
				Label = _ui.Text(key),
				Cells = PerSlot(cell)
			};
		}
		static void Level(string key, IEnumerable<(string Text, Color Colour)> lines)
		{
			bool flag4 = false;
			foreach (var (text, colour) in lines)
			{
				if (!flag4)
				{
					LevelTable.AddSection(_ui.Text(key), Group);
					flag4 = true;
				}
				List<string> list2 = new List<string>();
				if (_canvas != null)
				{
					_canvas.Wrap(text, LevelTable.Px, bold: false, 900f, list2);
				}
				else
				{
					list2.Add(text);
				}
				foreach (string item4 in list2)
				{
					LevelTable.AddRow(new TableCell(item4, colour));
				}
			}
		}
		static bool NoSupply(int[,] v, int s)
		{
			return v[s, 0] + v[s, 1] + v[s, 2] == 0;
		}
		static StatCell[] PerSlot(Func<int, StatCell> cell)
		{
			StatCell[] array4 = new StatCell[4];
			for (int n = 0; n < 4; n++)
			{
				array4[n] = (EverHeld[n] ? cell(n) : None);
			}
			return array4;
		}
		void Res(string key, Func<int, StatCell> cell)
		{
			TableCell[] array3 = new TableCell[slots.Count + 1];
			array3[0] = new TableCell(_ui.Text(key), Dim);
			for (int m = 0; m < slots.Count; m++)
			{
				array3[m + 1] = StatTableCell(cell(slots[m]));
			}
			ResourceTable.AddRow(array3);
		}
		static string Triple(int[,] v, int s)
		{
			return v[s, 0] + "/" + v[s, 1] + "/" + v[s, 2];
		}
		string Who(int slot, uint at = uint.MaxValue)
		{
			return PlayerName.Plain(HolderAt(analysis2, slot, at).Name);
		}
	}

	private static void BuildTeamTable()
	{
		List<int> slots = (from s in Enumerable.Range(0, 4)
			where EverHeld[s]
			select s).ToList();
		string[] array = new string[slots.Count + 1];
		array[0] = "";
		for (int i = 0; i < slots.Count; i++)
		{
			array[i + 1] = Names[slots[i]];
		}
		TeamTable.Clear();
		TeamTable.SetColumns(array, Head);
		for (int j = 0; j < slots.Count; j++)
		{
			TeamTable.SetHead(j + 1, NameColour(slots[j], UIKitColors.MenuOver), SlotColour(slots[j]));
		}
		TeamTable.AddSection(_ui.Text("stats.group.combat"), Group);
		Live(StatRow.Kills);
		Live(StatRow.Damage);
		Live(StatRow.Hits);
		Live(StatRow.WeakSpots);
		Live(StatRow.Backstabs);
		Most(_topWeaponTitle, TopWeapon);
		Most(_topEnemyTitle, TopEnemy);
		Run("stats.friendgave");
		TeamTable.AddSection(_ui.Text("stats.group.survival"), Group);
		Live(StatRow.Taken);
		Live(StatRow.Downs);
		Run("stats.downtime");
		Run("stats.downcause");
		Run("stats.friendtook");
		Live(StatRow.Dodges);
		TeamTable.AddSection(_ui.Text("stats.group.team"), Group);
		Live(StatRow.Revives);
		Live(StatRow.Rescues);
		Run("stats.rescuetime");
		Live(StatRow.Packs);
		Live(StatRow.Supplied);
		TeamTable.AddSection(_ui.Text("stats.group.field"), Group);
		Live(StatRow.Woken);
		Live(StatRow.Mines);
		BuildCompare();
		void Live(StatRow row)
		{
			TableCell[] array4 = new TableCell[slots.Count + 1];
			array4[0] = new TableCell(RowTitles[(uint)row], Dim);
			for (int m = 0; m < slots.Count; m++)
			{
				array4[m + 1] = StatTableCell(_stats[(uint)row, slots[m]]);
			}
			TeamTable.AddRow(array4);
		}
		void Most(string title, string[] values)
		{
			TableCell[] array3 = new TableCell[slots.Count + 1];
			array3[0] = new TableCell(title, Dim);
			for (int l = 0; l < slots.Count; l++)
			{
				array3[l + 1] = ((values[slots[l]].Length == 0) ? StatTableCell(None) : new TableCell(values[slots[l]], UIKitColors.GameText));
			}
			TeamTable.AddRow(array3);
		}
		void Run(string key)
		{
			if (TeamExtra.TryGetValue(key, out PageRow value))
			{
				TableCell[] array2 = new TableCell[slots.Count + 1];
				array2[0] = new TableCell(value.Label, Dim);
				for (int k = 0; k < slots.Count; k++)
				{
					array2[k + 1] = StatTableCell(value.Cells[slots[k]]);
				}
				TeamTable.AddRow(array2);
			}
		}
	}

	private static StatCell Cell(bool exact, string text)
	{
		if (!exact)
		{
			return Guess(text);
		}
		return Exact(text);
	}

	private static string WeaponName(Analysis analysis, int slot, int wielded)
	{
		switch (wielded)
		{
		case -3:
			return _ui.Text("wp.sentry");
		case -2:
			return _ui.Text("feed.explosion");
		default:
		{
			string text = Weapon(HolderAt(analysis, slot, uint.MaxValue).Loadout, wielded);
			if (text.Length <= 0)
			{
				return _ui.Text("wp.unknown");
			}
			return text;
		}
		}
	}

	private static string CauseText(DownCause cause, int grab, ulong enemy, int attacker, Analysis analysis)
	{
		if (attacker >= 0)
		{
			return _ui.Text("cause.friend", PlayerName.Plain(HolderAt(analysis, attacker, uint.MaxValue).Name));
		}
		string text = ((cause == DownCause.Grabbed) ? _ui.Text("cause.grab." + grab.ToString(CultureInfo.InvariantCulture)) : _ui.Text("cause." + cause.ToString().ToLowerInvariant()));
		if (enemy == 0L)
		{
			return text;
		}
		return text + " · " + EnemyName(enemy);
	}

	private static bool OnBar(MarkerKind kind)
	{
		switch (kind)
		{
		case MarkerKind.Kill:
		case MarkerKind.Down:
		case MarkerKind.Alarm:
		case MarkerKind.Wave:
		case MarkerKind.Scan:
		case MarkerKind.Checkpoint:
		case MarkerKind.Reactor:
		case MarkerKind.WorldEvent:
		case MarkerKind.Ping:
		case MarkerKind.Note:
			return true;
		default:
			return false;
		}
	}

	private static void AddBarExtras(Analysis analysis)
	{
		if (_bar == null)
		{
			return;
		}
		foreach (uint wipe in analysis.Wipes)
		{
			_bar.Marks.Add(new TimelineMark(wipe, UIKitColors.Alert, _ui.Text("mark.wipe"), 0, TimelineShape.Cross));
		}
		foreach (Highlight highlight in _highlights)
		{
			_bar.Marks.Add(new TimelineMark(highlight.TimeMs, UIKitColors.MenuOver, (HighlightTexts.Count > 0) ? HighlightTexts[Math.Min(_highlights.IndexOf(highlight), HighlightTexts.Count - 1)] : _ui.Text("tab.highlights"), 0, TimelineShape.Diamond));
		}
	}

	private static void PageButtons(HudCanvas c, float right, float y)
	{
		float right2 = right;
		for (int num = PageKeys.Length - 1; num >= 0; num--)
		{
			if (c.Button(ref right2, y, _ui.Text(PageKeys[num]), _page == (StatsPage)num, Lit))
			{
				_page = (StatsPage)num;
			}
		}
	}

	private static void BuildRating(Analysis analysis)
	{
		ClearRating();
		RatingTable table = RatingStore.Table;
		_dimensionLabels = new string[RatingMetrics.Dimensions.Length];
		_ratingTips = new string[RatingMetrics.Dimensions.Length + 1];
		for (int i = 0; i < _dimensionLabels.Length; i++)
		{
			_dimensionLabels[i] = _ui.Text("rating.dim." + RatingMetrics.Dimensions[i]);
			_ratingTips[i] = _ui.Text("rating.dim." + RatingMetrics.Dimensions[i] + ".tip");
		}
		_ratingTips[^1] = _ui.Text("rating.total.tip");
		for (int j = 0; j < 4; j++)
		{
			if (!EverHeld[j])
			{
				continue;
			}
			MemberRating memberRating = (Ratings[j] = RatingStore.Rate(analysis, j));
			float[] array = (RatingScores[j] = new float[RatingMetrics.Dimensions.Length]);
			for (int k = 0; k < array.Length; k++)
			{
				int num = k;
				double? num2 = memberRating?.Dimensions[k].Score;
				float num3;
				if (num2.HasValue)
				{
					double valueOrDefault = num2.GetValueOrDefault();
					num3 = (float)valueOrDefault;
				}
				else
				{
					num3 = float.NaN;
				}
				array[num] = num3;
			}
			CardRadars[j].Set(0, array, SlotColour(j), filled: true, 1.8f);
			if (!(memberRating == null) && table != null && memberRating.Grade >= 0)
			{
				CardGrades[j] = table.Grades[memberRating.Grade].Name;
				CardGradeColours[j] = UIKitColors.Level((float)memberRating.Score.Value);
			}
		}
		_ratingLegend = _ui.Text("rating.legend");
		_ratingDrawn = -2;
		BuildCompare();
	}

	private static void ClearRating()
	{
		for (int i = 0; i < 4; i++)
		{
			Ratings[i] = null;
			CardGrades[i] = "";
			CardRadars[i].Clear();
			RatingScores[i] = Array.Empty<float>();
		}
		BigRadar.Clear();
		_ratingPick = -1;
		_ratingDrawn = -2;
		_compareFor = "";
	}

	private static int RatingSelected()
	{
		int ratingPick = _ratingPick;
		if (ratingPick >= 0 && ratingPick < 4 && EverHeld[_ratingPick])
		{
			return _ratingPick;
		}
		int follow = Replayer.Follow;
		if (follow >= 0 && follow < 4 && EverHeld[follow])
		{
			return follow;
		}
		for (int i = 0; i < 4; i++)
		{
			if (EverHeld[i])
			{
				return i;
			}
		}
		return -1;
	}

	private static void ApplyRatingSelection(int selected)
	{
		_ratingDrawn = selected;
		for (int i = 0; i < 4; i++)
		{
			if (EverHeld[i])
			{
				bool flag = i == selected;
				BigRadar.Set(i, RatingScores[i], flag ? SlotColour(i) : Fade(SlotColour(i), 0.6f), flag, flag ? 3.6f : 1.4f);
			}
		}
	}

	private static void BuildCompare()
	{
		List<int> list = new List<int>();
		for (int i = 0; i < 4; i++)
		{
			if (EverHeld[i])
			{
				list.Add(i);
			}
		}
		string text = string.Join("\u0001", list.ConvertAll((int s) => Names[s]));
		if (text == _compareFor)
		{
			return;
		}
		_compareFor = text;
		string[] array = new string[list.Count + 1];
		array[0] = "";
		for (int j = 0; j < list.Count; j++)
		{
			array[j + 1] = Names[list[j]];
		}
		CompareTable.Clear();
		CompareTable.SetColumns(array, Head);
		for (int k = 0; k < list.Count; k++)
		{
			CompareTable.SetHead(k + 1, NameColour(list[k], UIKitColors.MenuOver), SlotColour(list[k]));
		}
		for (int l = 0; l <= RatingMetrics.Dimensions.Length; l++)
		{
			bool flag = l == RatingMetrics.Dimensions.Length;
			double?[] array2 = new double?[list.Count];
			for (int m = 0; m < list.Count; m++)
			{
				array2[m] = (flag ? Ratings[list[m]]?.Score : Ratings[list[m]]?.Dimensions[l].Score);
			}
			TableCell[] array3 = new TableCell[list.Count + 1];
			array3[0] = new TableCell(flag ? _ui.Text("rating.total") : _dimensionLabels[l], flag ? UIKitColors.GameText : Dim, flag);
			for (int n = 0; n < list.Count; n++)
			{
				MemberRating memberRating = Ratings[list[n]];
				double? num = array2[n];
				StatCell obj;
				if (num.HasValue)
				{
					double valueOrDefault = num.GetValueOrDefault();
					obj = (flag ? Cell(!Array.Exists(memberRating.Dimensions, (DimensionScore x) => x.Estimated), (CardGrades[list[n]].Length > 0) ? CardGrades[list[n]] : "—") : Cell(!memberRating.Dimensions[l].Estimated, Whole((float)(valueOrDefault * 100.0))));
				}
				else
				{
					obj = None;
				}
				StatCell statCell = obj;
				if (flag && memberRating != null && memberRating.Grade < 0)
				{
					statCell = None;
				}
				array3[n + 1] = new TableCell(statCell.Text, UIKitColors.Bright);
			}
			CompareTable.AddRow(array3);
		}
	}

	private static RatingBox RatingLayout(HudCanvas c, float maxWidth, float maxHeight, float minWidth)
	{
		float num = maxWidth - 36f;
		CompareTable.Layout(c, num, 600f);
		float width = CompareTable.Width;
		float height = CompareTable.Height;
		float num2 = 200f;
		float val = Math.Min(230f, (num - width - 14f) / 2f - 150f);
		val = Math.Min(val, (maxHeight - num2 - 68f) / 2f);
		bool flag = val >= 120f;
		if (!flag)
		{
			val = Math.Min(230f, num / 2f - 150f);
			val = Math.Min(val, (maxHeight - num2 - height - 14f - 68f) / 2f);
			val = Math.Max(val, 70f);
		}
		float num3 = 2f * (val + 150f);
		float num4 = 2f * (val + 34f);
		float val2 = num2 + (flag ? Math.Max(num4, height) : (num4 + 14f + height));
		float val3 = Math.Max(minWidth, 36f + (flag ? (num3 + 14f + width) : Math.Max(num3, width)));
		val3 = Math.Max(val3, 758f);
		val3 = Math.Min(val3, maxWidth);
		return new RatingBox(val3, Math.Min(val2, maxHeight), flag, val, (val3 - 36f - 42f) / 4f);
	}

	private static void RatingBody(HudElement hud, HudCanvas c, float left, float top, RatingBox box)
	{
		int num = RatingSelected();
		if (num != _ratingDrawn)
		{
			ApplyRatingSelection(num);
		}
		float num2 = left + 18f;
		float num3 = top - 18f;
		for (int i = 0; i < 4; i++)
		{
			RatingCard(hud, c, i, num2 + (float)i * (box.CardWidth + 14f), num3, box.CardWidth, i == num);
		}
		float num4 = num3 - 150f - 14f;
		float num5 = 2f * (box.Radius + 150f);
		Color grid = Fade(UIKitColors.GameText, 0.4f);
		BigRadar.Draw(c, num2 + num5 / 2f, num4 - 34f - box.Radius, box.Radius, grid, _dimensionLabels, 17f, Fade(UIKitColors.GameText, 0.9f));
		float left2 = (box.Wide ? (num2 + num5 + 14f - CompareTable.Pad) : (num2 - CompareTable.Pad));
		float top2 = (box.Wide ? num4 : (num4 - 2f * (box.Radius + 34f) - 14f));
		CompareTable.Draw(c, left2, top2);
		RatingRowTip(hud, c, left2, top2);
	}

	private static void RatingRowTip(HudElement hud, HudCanvas c, float left, float top)
	{
		HudTable compareTable = CompareTable;
		float width = compareTable.Width - 2f * compareTable.Pad;
		float x = left + compareTable.Width / 2f;
		for (int i = compareTable.First; i < compareTable.First + compareTable.Shown && i < _ratingTips.Length; i++)
		{
			float num = top - compareTable.HeadHeight - compareTable.RowHeight / 2f - (float)(i - compareTable.First) * compareTable.RowHeight;
			if (HudPointer.Hover(hud, x, num, width, compareTable.RowHeight))
			{
				string text = _ratingTips[i];
				if (text.Length != 0)
				{
					float num2 = c.TextWidth(text, 16f) + 24f;
					float num3 = left + compareTable.Width - compareTable.Pad;
					float y = num - compareTable.RowHeight / 2f - 15f - 4f;
					c.Plate(num3 - num2 / 2f, y, num2, 30f, 10f, new Color(0.03f, 0.04f, 0.047f, 0.94f));
					c.Text(text, num3 - num2 + 12f, y, 16f, UIKitColors.Bright);
				}
				break;
			}
		}
	}

	private static void RatingCard(HudElement hud, HudCanvas c, int slot, float left, float top, float width, bool selected)
	{
		float x = left + width / 2f;
		float num = top - 75f;
		bool flag = EverHeld[slot];
		Color color = SlotColour(slot);
		bool flag2 = flag && HudPointer.Hover(hud, x, num, width, 150f);
		c.Plate(x, num, width, 150f, 10f, Plate());
		c.Pointed(x, num, width, 150f, 10f, UIKitColors.MenuOver, flag2, flag2 && HudPointer.PressedOn(hud, x, num, width, 150f), selected, rest: false);
		c.Rect(left + 4f, num, 5f, 138f, flag ? color : Fade(color, 0.35f));
		if (!flag)
		{
			c.Text(_ui.Text("player.empty"), left + 22f, num, 18f, Fade(UIKitColors.GameText, 0.55f), HudAlign.Left, bold: true);
			return;
		}
		if (HudPointer.Click(hud, x, num, width, 150f))
		{
			_ratingPick = slot;
		}
		MemberRating memberRating = Ratings[slot];
		c.Text(c.FitText(Names[slot], 18f, bold: true, width - 40f), left + 20f, top - 22f, 18f, color, HudAlign.Left, bold: true);
		float width2 = width - 96f - 50f;
		if (CardGrades[slot].Length > 0)
		{
			c.Text(CardGrades[slot], left + 20f, num - 18f, 46f, CardGradeColours[slot], HudAlign.Left, bold: true);
		}
		else if ((object)memberRating != null && memberRating.State == RatingState.TooFewDimensions)
		{
			c.Text(c.FitText(_ui.Text("rating.fewdims"), 18f, bold: true, width2), left + 20f, num - 18f, 18f, UIKitColors.Warn, HudAlign.Left, bold: true);
		}
		else
		{
			c.Text("—", left + 20f, num - 18f, 30f, Fade(UIKitColors.GameText, 0.55f), HudAlign.Left, bold: true);
		}
		CardRadars[slot].Draw(c, left + width - 48f - 22f, num - 18f, 48f, Fade(UIKitColors.GameText, 0.35f), null, 16f, null, 2);
	}
}
