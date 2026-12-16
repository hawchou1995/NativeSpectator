using System;
using System.Collections.Generic;
using CellMenu;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

public sealed class UIKitMod
{
	private static readonly Registry<InteractPrompt> Prompts = new Registry<InteractPrompt>();

	private static readonly Registry<object> ScreenEntries = new Registry<object>();

	private readonly Dictionary<object, int> _warmedFor = new Dictionary<object, int>();

	private UITexts? _texts;

	public bool HudAlone
	{
		get
		{
			return Hud.AloneMod == Id;
		}
		set
		{
			if (value)
			{
				Hud.AloneMod = Id;
			}
			else if (Hud.AloneMod == Id)
			{
				Hud.AloneMod = null;
			}
		}
	}

	public string Id { get; }

	public UITexts Texts => _texts ?? (_texts = Language.ForPlugin(Id));

	public ConfirmTicket Confirm(UIText title, UIText body, Action<ConfirmAnswer> answered, UIText? confirm = null, UIText? cancel = null)
	{
		if (answered == null)
		{
			throw new ArgumentNullException("answered");
		}
		return ConfirmDialogs.Ask(this, new ConfirmQuestion(this, title, body, answered, confirm, cancel));
	}

	public CrosshairAttachment? AddCrosshairAttachment(string name)
	{
		string text = Full(name, "crosshair attachment");
		if (text == null)
		{
			return null;
		}
		CrosshairAttachment crosshairAttachment = new CrosshairAttachment(text);
		if (!CrosshairAttachments.Add(crosshairAttachment))
		{
			return null;
		}
		return crosshairAttachment;
	}

	public EnemyHealthBar? AddEnemyHealthBars(string name, EnemyHealthBarStyle? style = null)
	{
		string text = Full(name, "enemy health bars");
		if (text == null)
		{
			return null;
		}
		if (style == null)
		{
			style = new EnemyHealthBarStyle();
		}
		string text2 = style.Problem();
		if (text2 != null)
		{
			Plugin.Error("ui-enemy-health-bars-not-added", text + ": enemy health bars not added: " + text2 + ".");
			return null;
		}
		return EnemyHealthBars.Add(new EnemyHealthBar(text, style));
	}

	public GameHudHide? HideGameHud(string name, GameHudPart keep = GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.CrosshairFeedback | GameHudPart.GlassCurve)
	{
		string text = Full(name, "game HUD claim");
		if (text == null)
		{
			return null;
		}
		GameHudHide gameHudHide = new GameHudHide(text, GameHud.Claims.AddHide(text, keep));
		if (GameHud.Register(text, gameHudHide))
		{
			return gameHudHide;
		}
		GameHud.Claims.Remove(gameHudHide.Claim);
		return null;
	}

	public GameHudHide? HideGameHudParts(string name, GameHudPart parts)
	{
		string text = Full(name, "game HUD claim");
		if (text == null)
		{
			return null;
		}
		GameHudHide gameHudHide = new GameHudHide(text, GameHud.Claims.AddHideOnly(text, parts));
		if (GameHud.Register(text, gameHudHide))
		{
			return gameHudHide;
		}
		GameHud.Claims.Remove(gameHudHide.Claim);
		return null;
	}

	public GameChatMove? MoveGameChat(string name, HudRegion region = HudRegion.BottomRight, int priority = 0, float width = 460f, int lines = 6)
	{
		string text = Full(name, "game HUD claim");
		if (text == null)
		{
			return null;
		}
		lines = ChatDockMath.Lines(lines);
		width = Math.Max(20f, width);
		ChatSpace chatSpace = Hud.Add(text, new ChatSpace(), new HudSlot(region, priority, width, ChatDockMath.SlotHeight(lines, 20f, 25f)));
		if (chatSpace == null)
		{
			return null;
		}
		chatSpace.Visible = false;
		GameChatMove gameChatMove = new GameChatMove(text, GameHud.Claims.AddChatMove(text, priority), chatSpace, width, lines);
		if (GameHud.Register(text, gameChatMove))
		{
			return gameChatMove;
		}
		GameHud.Claims.Remove(gameChatMove.Claim);
		chatSpace.Remove();
		return null;
	}

	public WeaponListLine ClaimWeaponListLine(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("A weapon list line needs the text it claims.", "name");
		}
		return new WeaponListLine(name, Texts);
	}

	public InteractPrompt? AddInteractPrompt(string name)
	{
		string text = Full(name, "interaction prompt");
		if (text == null)
		{
			return null;
		}
		InteractPrompt interactPrompt = new InteractPrompt(text);
		string text2 = Prompts.Add(text, interactPrompt);
		if (text2 == null)
		{
			return interactPrompt;
		}
		Plugin.Error("ui-interaction-prompt-not-added", "Interaction prompt not added: " + text2 + ".");
		return null;
	}

	public NavMarkerHandle? AddCountdownMarker(Vector3 position, UIText name, float arriveAt, Color accent)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		GameObject gameObject = new GameObject("ForgeUI.CountdownMarker");
		gameObject.transform.position = position;
		MarkerCountdown markerCountdown = new MarkerCountdown(position, name, Texts, arriveAt, accent);
		NavMarkerHandle navMarkerHandle = UIKit.AddNavMarker(gameObject, markerCountdown.Label());
		if (navMarkerHandle == null)
		{
			UnityEngine.Object.Destroy(gameObject);
			return null;
		}
		navMarkerHandle.Attach(gameObject, markerCountdown);
		return navMarkerHandle;
	}

	public HitFeedback? AddHitFeedback(string name, HitFeedbackStyle? style = null)
	{
		string text = Full(name, "hit feedback");
		if (text == null)
		{
			return null;
		}
		if (style == null)
		{
			style = new HitFeedbackStyle();
		}
		string text2 = style.Problem();
		if (text2 != null)
		{
			Plugin.Error("ui-hit-feedback-not-added", text + ": hit feedback not added: " + text2 + ".");
			return null;
		}
		return HitFeedbacks.Add(new HitFeedback(text, style));
	}

	public KeyAction? AddKeyAction(string name, string nameKey, string groupKey, string defaultKey, KeyMode mode = KeyMode.Press, string context = "", KeyModes allowed = KeyModes.All)
	{
		return KeyBinds.Add(this, name, nameKey, groupKey, defaultKey, mode, context, allowed);
	}

	public void TakeGameInput(string context)
	{
		KeyBinds.Book.TakeGameInput(context);
	}

	public LobbyStrip? AddLobbyStrip(string name, Func<SNet_Player, IReadOnlyList<LobbyStripItem>?> items, int maxItems = 6)
	{
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		string text = Full(name, "lobby strip");
		if (text == null)
		{
			return null;
		}
		LobbyStrip lobbyStrip = new LobbyStrip(text, this, items, Math.Clamp(maxItems, 1, 12));
		if (!LobbyStrips.Add(lobbyStrip))
		{
			return null;
		}
		return lobbyStrip;
	}

	public ScreenPowerOn? AddPowerOn(string name, PowerOnSpec spec)
	{
		if (spec == null)
		{
			throw new ArgumentNullException("spec");
		}
		if (spec.Timeline == null || spec.Timeline.Panels != spec.Panels.Count)
		{
			Plugin.Error("ui-power-not-registered-timeline-must-name", "Power-on '" + name + "' not registered: its timeline must name a block for each of its " + spec.Panels.Count + " panels.");
			return null;
		}
		string text = Full(name, "screen layer");
		if (text == null)
		{
			return null;
		}
		ScreenPowerOn screenPowerOn = new ScreenPowerOn(text, spec);
		if (!Register(text, screenPowerOn))
		{
			return null;
		}
		return screenPowerOn;
	}

	public string? WarmNextLayer()
	{
		string value = Id + "/";
		IReadOnlyList<object> ordered = ScreenEntries.Ordered;
		for (int i = 0; i < ordered.Count; i++)
		{
			object obj = ordered[i];
			string text = ((obj is ScreenPanels screenPanels) ? screenPanels.Id : ((obj is ScreenPowerOn screenPowerOn) ? screenPowerOn.Id : ((obj is HitEdge hitEdge) ? hitEdge.Id : ((!(obj is Visor visor)) ? "" : visor.Id))));
			string text2 = text;
			if (!text2.StartsWith(value, StringComparison.Ordinal) || (_warmedFor.TryGetValue(obj, out var value2) && value2 == ScreenLayer.Generation))
			{
				continue;
			}
			if (!(obj is ScreenPanels screenPanels2))
			{
				if (!(obj is ScreenPowerOn screenPowerOn2))
				{
					if (!(obj is HitEdge hitEdge2))
					{
						if (obj is Visor visor2)
						{
							visor2.Warm();
						}
						else
						{
							_ = 0;
						}
					}
					else
					{
						hitEdge2.Warm();
					}
				}
				else
				{
					screenPowerOn2.Warm();
				}
			}
			else
			{
				screenPanels2.Warm();
			}
			_warmedFor[obj] = ScreenLayer.Generation;
			return text2;
		}
		return null;
	}

	internal static bool Register(string id, object entry)
	{
		string text = ScreenEntries.Add(id, entry);
		if (text == null)
		{
			return true;
		}
		Plugin.Error("ui-screen-layer-not-registered", "Screen layer not registered: " + text + ".");
		return false;
	}

	public HitEdge? AddHitEdge(string name)
	{
		string text = Full(name, "screen layer");
		if (text == null)
		{
			return null;
		}
		HitEdge hitEdge = new HitEdge(text);
		if (!Register(text, hitEdge))
		{
			return null;
		}
		ScreenStack.AddEdge(hitEdge);
		return hitEdge;
	}

	public ScreenEffect PushScreenEffect(ScreenChannel channel, in ScreenEffectSpec spec)
	{
		return ScreenStack.PushOwned(Id, channel, in spec);
	}

	public Visor? AddVisor(string name)
	{
		string text = Full(name, "screen layer");
		if (text == null)
		{
			return null;
		}
		Visor visor = new Visor(text);
		if (!Register(text, visor))
		{
			return null;
		}
		return visor;
	}

	public TeammateTagSource? AddTeammateTag(string name, Func<SNet_Player, TeammateTag> read, TeammateTagPlace place = TeammateTagPlace.Row)
	{
		if (read == null)
		{
			throw new ArgumentNullException("read");
		}
		string text = Full(name, "teammate tag");
		if (text != null)
		{
			return TeammateTags.Add(new TeammateTagSource(text, read, place));
		}
		return null;
	}

	public HudLoadout? AddLoadout(string name, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		HudLoadout hudLoadout = ((text == null) ? null : Hud.Add(text, new HudLoadout(), slot ?? new HudSlot(HudRegion.BottomRight, 10, 340f, 330f)));
		if (hudLoadout != null)
		{
			hudLoadout.Element.Entry.WeaponListStandIn = true;
		}
		return hudLoadout;
	}

	public HudSegmentBar? AddSegmentBar(string name, Func<float> value, int segments, HudSlot? slot = null)
	{
		if (value == null)
		{
			throw new ArgumentNullException("value");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudSegmentBar(value, Math.Max(1, segments)), slot ?? new HudSlot(HudRegion.TopCenter, 50, 600f, 44f));
		}
		return null;
	}

	public HudArcGauge? AddArcGauge(string name, Func<float> value, ArcSide side)
	{
		if (value == null)
		{
			throw new ArgumentNullException("value");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudArcGauge(value, side), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudBearingArc? AddBearingArc(string name, int capacity = 24, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudBearingArc(Math.Clamp(capacity, 1, 256)), slot ?? new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudSilhouette? AddSilhouette(string name, IReadOnlyList<Sprite?> layers, HudSlot? slot = null)
	{
		if (layers == null)
		{
			throw new ArgumentNullException("layers");
		}
		string text = Full(name, "HUD element");
		if (text == null)
		{
			return null;
		}
		for (int i = 0; i < layers.Count; i++)
		{
			if (layers[i] == null)
			{
				Plugin.Error("ui-silhouette-layer-has-no-picture", "Silhouette '" + text + "': layer " + i + " has no picture; that layer is not drawn.");
			}
		}
		return Hud.Add(text, new HudSilhouette(layers), slot ?? new HudSlot(HudRegion.BottomLeft, 0, 170f, 190f));
	}

	public HudObjectives? AddObjectives(string name, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudObjectives(), slot ?? new HudSlot(HudRegion.Notices, 100, 480f, 160f));
		}
		return null;
	}

	public HudInteraction? AddInteraction(string name)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudInteraction(), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudSubtitles? AddSubtitles(string name)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudSubtitles(), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudTeammates? AddTeammates(string name, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudTeammates(), slot ?? new HudSlot(HudRegion.BottomLeft, 40, 400f, 220f));
		}
		return null;
	}

	public HudVitals? AddVitals(string name, HudLook look)
	{
		if (look == null)
		{
			throw new ArgumentNullException("look");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudVitals(look), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudResupply? AddResupply(string name, HudLook look)
	{
		if (look == null)
		{
			throw new ArgumentNullException("look");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudResupply(look), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudLabel? AddLabel(string name, params Func<string>[] lines)
	{
		return AddLabel(name, null, lines);
	}

	public HudLabel? AddLabel(string name, HudSlot? slot, params Func<string>[] lines)
	{
		if (lines == null || lines.Length == 0)
		{
			throw new ArgumentException("A label needs at least one line.", "lines");
		}
		for (int i = 0; i < lines.Length; i++)
		{
			if (lines[i] == null)
			{
				throw new ArgumentException("A label line is null.", "lines");
			}
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudLabel((Func<string>[])lines.Clone()), slot ?? new HudSlot(HudRegion.TopLeft, 0, 320f, 21f * (float)lines.Length + 8f));
		}
		return null;
	}

	public HudTimeline? AddTimeline(string name)
	{
		string text = Full(name, "time bar");
		if (text == null)
		{
			return null;
		}
		HudTimeline hudTimeline = Hud.Add(text, new HudTimeline(), new HudSlot(HudRegion.World));
		if (hudTimeline != null)
		{
			hudTimeline.Visible = false;
		}
		return hudTimeline;
	}

	public HudWheel? AddWheel(string name, KeyAction key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		string text = Full(name, "HUD element");
		if (text == null)
		{
			return null;
		}
		HudWheel hudWheel = Hud.Add(text, new HudWheel(key), new HudSlot(HudRegion.World));
		if (hudWheel != null)
		{
			hudWheel.Visible = false;
		}
		return hudWheel;
	}

	public HudBootMessage? AddBootMessage(string name, BootMessageBeats beats, BootMessageLook look, HudSlot? slot = null)
	{
		if (beats == null)
		{
			throw new ArgumentNullException("beats");
		}
		if (look == null)
		{
			throw new ArgumentNullException("look");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudBootMessage(beats, look), slot ?? new HudSlot(HudRegion.CenterBanner, 100, look.Width, look.Height));
		}
		return null;
	}

	internal UIKitMod(string id)
	{
		Id = id;
	}

	public string Text(string key)
	{
		return Texts.Text(key);
	}

	public string Text(string key, params object?[] args)
	{
		return Texts.Text(key, args);
	}

	internal string? Full(string name, string what)
	{
		string text = ModIds.Problem(name, what + " name");
		if (text == null)
		{
			return ModIds.Join(Id, name);
		}
		Plugin.Error("ui-not-added", Id + ": " + what + " not added: " + text + ".");
		return null;
	}

	public LobbyButton? AddLobbyButton(string name, LobbyArea area, LobbyWidth width, UIText title, Action<CM_PlayerLobbyBar> onClick, Func<string>? note = null, Func<CM_PlayerLobbyBar, bool>? visible = null)
	{
		if (onClick == null)
		{
			throw new ArgumentNullException("onClick");
		}
		if (!Enum.IsDefined(typeof(LobbyArea), area))
		{
			throw new ArgumentOutOfRangeException("area");
		}
		if (!Enum.IsDefined(typeof(LobbyWidth), width))
		{
			throw new ArgumentOutOfRangeException("width");
		}
		string text = Full(name, "lobby button");
		if (text != null)
		{
			return LobbyButtons.Add(new LobbyButton(text, this, area, width, title ?? UIText.Empty, onClick, note, visible));
		}
		return null;
	}

	public MenuBarButton? AddMenuBarButton(string name, UIText title, Action onClick)
	{
		if (onClick == null)
		{
			throw new ArgumentNullException("onClick");
		}
		string text = Full(name, "menu bar button");
		if (text != null)
		{
			return MenuBar.Add(new MenuBarButton(text, this, title ?? UIText.Empty, onClick, null, null));
		}
		return null;
	}

	public MenuBarButton? AddMenuBarPage(string name, UIText title, Action<MenuBarPage> build, Action? clicked = null)
	{
		if (build == null)
		{
			throw new ArgumentNullException("build");
		}
		string text = Full(name, "menu bar page");
		if (text != null)
		{
			return MenuBar.Add(new MenuBarButton(text, this, title ?? UIText.Empty, clicked, build, null));
		}
		return null;
	}

	public MenuBarButton? AddMenuBarScreen(string name, UIText title, Action<MenuScreen> build, Action? clicked = null)
	{
		if (build == null)
		{
			throw new ArgumentNullException("build");
		}
		string text = Full(name, "menu bar screen");
		if (text != null)
		{
			return MenuBar.Add(new MenuBarButton(text, this, title ?? UIText.Empty, clicked, null, build));
		}
		return null;
	}

	public bool AddSettings(string name, SettingsBlock block, IReadOnlyList<SettingsRow> rows, Action? onReset = null)
	{
		string text = Full(name, "settings rows");
		if (text != null)
		{
			return SettingsPages.AddRows(this, text, block, rows, onReset);
		}
		return false;
	}

	public string SettingsReadback(string name)
	{
		return SettingsPages.Readback(ModIds.Join(Id, name));
	}

	public HudElement? AddHud(string name, HudSlot slot, Action<HudElement> build)
	{
		if (build == null)
		{
			throw new ArgumentNullException("build");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(new HudElement(text, build, slot));
		}
		return null;
	}

	public HudSkillSlot? AddSkillSlot(string name, Func<float> remaining, float cooldown, UIText? key = null, HudSlot? slot = null)
	{
		if (remaining == null)
		{
			throw new ArgumentNullException("remaining");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudSkillSlot(remaining, cooldown, key ?? UIText.Empty), slot ?? new HudSlot(HudRegion.BottomLeft, 20, 98f, 136f));
		}
		return null;
	}

	public HudKeyHint? AddKeyHint(string name, KeyCode key, UIText label, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudKeyHint(() => UIKitKeys.Name(key), label ?? UIText.Empty), slot ?? new HudSlot(HudRegion.WeaponList, 0, 220f, 30f));
		}
		return null;
	}

	public HudKeyHint? AddKeyHint(string name, InputAction action, UIText label, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudKeyHint(() => UIKitKeys.Binding(action, action.ToString()), label ?? UIText.Empty), slot ?? new HudSlot(HudRegion.WeaponList, 0, 220f, 30f));
		}
		return null;
	}

	public HudKeyHint? AddKeyHint(string name, KeyAction action, UIText label, HudSlot? slot = null)
	{
		KeyAction action2 = action;
		if (action2 == null)
		{
			throw new ArgumentNullException("action");
		}
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudKeyHint(() => action2.Name, label ?? UIText.Empty), slot ?? new HudSlot(HudRegion.WeaponList, 0, 220f, 30f));
		}
		return null;
	}

	public HudHintLine? AddHintLine(string name, HudSlot? slot = null)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudHintLine(), slot ?? new HudSlot(HudRegion.WeaponList, 0, 300f, 30f));
		}
		return null;
	}

	public HudPlaced? AddPlaced(string name, HudPlacement placement)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudPlaced(placement), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public HudCommandList? AddCommandList(string name, UIText title, UIText heldTitle, UIText heldLabel, int maxItems, int maxSteps)
	{
		if (maxItems < 1 || maxSteps < 1)
		{
			throw new ArgumentOutOfRangeException("maxItems", "A command list needs at least one command with one step.");
		}
		string text = Full(name, "HUD element");
		if (text == null)
		{
			return null;
		}
		HudCommandList hudCommandList = Hud.Add(text, new HudCommandList(title ?? UIText.Empty, heldTitle ?? UIText.Empty, heldLabel ?? UIText.Empty, maxItems, maxSteps), new HudSlot(HudRegion.World));
		if (hudCommandList == null)
		{
			return null;
		}
		hudCommandList.Visible = false;
		hudCommandList.Glass = HideGameHud(name + "Glass", GameHudPart.Vitals | GameHudPart.WeaponList | GameHudPart.Objectives | GameHudPart.Crosshair | GameHudPart.Interaction | GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.Subtitles | GameHudPart.Teammates | GameHudPart.Compass | GameHudPart.CrosshairFeedback | GameHudPart.ScreenFlash | GameHudPart.GlassShatter | GameHudPart.Stamina | GameHudPart.Watermark | GameHudPart.GlassCurve);
		return hudCommandList;
	}

	public HudBanner? AddBanner(string name, int priority = 0)
	{
		return BannerView.Register(this, name, priority);
	}

	public HudNotices? AddNotices(string name)
	{
		return NoticesView.Register(this, name);
	}

	public HudWaypoints? AddWaypoints(string name, int capacity = 16)
	{
		string text = Full(name, "HUD element");
		if (text != null)
		{
			return Hud.Add(text, new HudWaypoints(Math.Clamp(capacity, 1, 64)), new HudSlot(HudRegion.World));
		}
		return null;
	}

	public IconPack? Icons(string pack)
	{
		string text = IconNames.CheckPack(pack);
		if (text != null)
		{
			throw new ArgumentException("ForgeUI: " + text + ".", "pack");
		}
		if (!UIKitIcons.Book.ClaimPack(pack, Id))
		{
			return null;
		}
		return new IconPack(this, pack);
	}
}
