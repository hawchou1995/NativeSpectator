using System;
using System.Collections.Generic;
using ForgeCore;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using SNetwork;
using UnityEngine;
using UnityEngine.UI;

namespace ForgeUI;

internal static class GameHud
{
	private sealed class Collapsed
	{
		internal IntPtr Key;

		internal Transform Node;

		internal Vector3 Home;

		internal GameHudPart Part;
	}

	[PatchGroup(PatchGroup.HudHides)]
	[HarmonyPatch(typeof(PUI_LocalPlayerStatus), "UpdateStamina")]
	private static class StaminaUpdate
	{
		private static bool Prefix(PUI_LocalPlayerStatus __instance)
		{
			if ((Hidden & GameHudPart.Stamina) == 0)
			{
				return true;
			}
			if (__instance.m_staminaWarningLooping)
			{
				__instance.m_staminaWarningLooping = false;
			}
			return false;
		}
	}

	internal static readonly GameHudClaims Claims = new GameHudClaims();

	private static readonly Registry<object> Handles = new Registry<object>();

	private static readonly Dictionary<string, object> ById = new Dictionary<string, object>(StringComparer.Ordinal);

	private const int Parts = 16;

	private static bool _glassOff;

	private static (float Skew, float Amount, float Opacity, float Hud) _homeGlass;

	private static (float Skew, float Amount, float Opacity, float Hud) _setGlass;

	private const float Recheck = 0.25f;

	private const float MissingRecheck = 3f;

	private static float _nextMissing;

	private static readonly List<Component>[] Watched = NewLists<Component>();

	private static readonly int[] Signatures = new int[16];

	private static GameHudPart _stale;

	private static bool _changed;

	private const GameHudPart WithRoots = GameHudPart.Vitals | GameHudPart.WeaponList | GameHudPart.Objectives | GameHudPart.Crosshair | GameHudPart.Interaction | GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.Subtitles | GameHudPart.Teammates | GameHudPart.Compass | GameHudPart.CrosshairFeedback | GameHudPart.ScreenFlash | GameHudPart.Watermark;

	private static readonly List<Transform>[] Covered = NewLists<Transform>();

	private static readonly List<Renderer>[] LooseRenderers = NewLists<Renderer>();

	private static readonly List<Behaviour>[] LooseGraphics = NewLists<Behaviour>();

	private static readonly Dictionary<IntPtr, Renderer>[] OffRenderers = NewMaps<Renderer>();

	private static readonly Dictionary<IntPtr, Behaviour>[] OffGraphics = NewMaps<Behaviour>();

	private static float _nextCheck;

	private static readonly Dictionary<IntPtr, Collapsed> Applied = new Dictionary<IntPtr, Collapsed>();

	private static readonly List<Collapsed> Order = new List<Collapsed>();

	private static readonly Dictionary<IntPtr, (Transform Node, GameHudPart Part)> Wanted = new Dictionary<IntPtr, (Transform, GameHudPart)>();

	private static readonly Dictionary<IntPtr, Renderer> DeferredRenderers = new Dictionary<IntPtr, Renderer>();

	private static readonly Dictionary<IntPtr, Behaviour> DeferredGraphics = new Dictionary<IntPtr, Behaviour>();

	private static readonly List<(GameObject Root, IntPtr Transform)> OwnRoots = new List<(GameObject, IntPtr)>();

	private static readonly HashSet<IntPtr> OwnTransforms = new HashSet<IntPtr>();

	private static readonly List<Component> RootList = new List<Component>();

	private static readonly List<Component> KeptRoots = new List<Component>();

	private static readonly HashSet<IntPtr> Protected = new HashSet<IntPtr>();

	private static readonly HashSet<IntPtr> Ancestors = new HashSet<IntPtr>();

	internal static GameHudPart Hidden { get; private set; }

	internal static Vector3 HomeScale(Transform node)
	{
		if (!Applied.TryGetValue(node.Pointer, out Collapsed value))
		{
			return node.localScale;
		}
		return value.Home;
	}

	private static List<T>[] NewLists<T>()
	{
		List<T>[] array = new List<T>[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = new List<T>();
		}
		return array;
	}

	private static Dictionary<IntPtr, T>[] NewMaps<T>()
	{
		Dictionary<IntPtr, T>[] array = new Dictionary<IntPtr, T>[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = new Dictionary<IntPtr, T>();
		}
		return array;
	}

	internal static bool Register(string id, object handle)
	{
		PatchGroups.Ensure(PatchGroup.HudHides);
		string text = Handles.Add(id, handle);
		if (text == null)
		{
			ById[id] = handle;
			return true;
		}
		Plugin.Error("ui-game-hud-claim-not-added", "Game HUD claim not added: " + text + ".");
		return false;
	}

	internal static void Unregister(string id, object handle)
	{
		if (Handles.Remove(id, handle))
		{
			ById.Remove(id);
		}
	}

	internal static bool CanHold(out string why)
	{
		why = Problem(out var _) ?? "";
		return why.Length == 0;
	}

	private static string? Problem(out GameHudRelease reason)
	{
		reason = GameHudRelease.LeftLevel;
		if (!GameEventSources.InLevel)
		{
			reason = (SNet.IsInLobby ? GameHudRelease.LeftLevel : GameHudRelease.Disconnected);
			return "not in a level";
		}
		PlayerAgent local = Players.Local;
		if (local == null || local.WasCollected || !local.Alive)
		{
			reason = GameHudRelease.PlayerDied;
			return "the local player is not alive";
		}
		return null;
	}

	internal static void ReleaseAll(GameHudRelease why)
	{
		if (!Claims.AnyActive)
		{
			return;
		}
		Claims.ReleaseAll(delegate(GameHudClaims.Claim claim)
		{
			if (!ById.TryGetValue(claim.Id, out object value))
			{
				return;
			}
			try
			{
				if (value is GameHudHide gameHudHide)
				{
					gameHudHide.OnReleased(why);
				}
				else if (value is GameChatMove gameChatMove)
				{
					gameChatMove.OnReleased(why);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-game-hud-claim-release-callback-failed", "Game HUD claim '" + claim.Id + "' release callback failed: " + ex);
			}
		});
		Apply();
	}

	internal static void LateUpdate()
	{
		try
		{
			if (Claims.AnyActive && Problem(out var reason) != null)
			{
				ReleaseAll(reason);
			}
			Apply();
			MoveChat();
			if (PatchGroups.Has(PatchGroup.Inventory))
			{
				UIKit.InventoryReading.Tick();
			}
			if (PatchGroups.Has(PatchGroup.Pickups))
			{
				UIKit.PickupsReading.Tick();
			}
			if (PatchGroups.Has(PatchGroup.Interaction))
			{
				UIKit.InteractionReading.Tick();
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-game-hud-claims-failed-update", "Game HUD claims failed to update: " + ex);
		}
	}

	private static void Apply()
	{
		GameHudPart gameHudPart = ((!HudFocus.Away) ? Claims.Hidden : GameHudPart.None);
		bool inLevel = GameEventSources.InLevel;
		if (inLevel)
		{
			GiveBackDeferred();
		}
		GameHudPart gameHudPart2 = Hidden & ~gameHudPart;
		if (gameHudPart2 != 0)
		{
			for (int i = 0; i < 16; i++)
			{
				if (((uint)gameHudPart2 & (uint)(1 << i)) != 0)
				{
					Release(i, inLevel);
				}
			}
			_stale |= gameHudPart;
			_changed = true;
		}
		if (gameHudPart != Hidden)
		{
			_stale |= gameHudPart & ~Hidden;
			Hidden = gameHudPart;
		}
		Glass((gameHudPart & GameHudPart.GlassReflection) != 0, (gameHudPart & GameHudPart.GlassCurve) != 0, Hud.AloneMod != null);
		if (gameHudPart == GameHudPart.None)
		{
			_stale = GameHudPart.None;
			if (_changed)
			{
				_changed = false;
				Reconcile();
			}
			return;
		}
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime >= _nextCheck)
		{
			_nextCheck = unscaledTime + 0.25f;
			bool flag = unscaledTime >= _nextMissing;
			if (flag)
			{
				_nextMissing = unscaledTime + 3f;
			}
			for (int j = 0; j < 16; j++)
			{
				GameHudPart gameHudPart3 = (GameHudPart)(1 << j);
				if ((gameHudPart & gameHudPart3) != 0 && (Signature(j) != Signatures[j] || (flag && Watched[j].Count == 0 && ((GameHudPart.Vitals | GameHudPart.WeaponList | GameHudPart.Objectives | GameHudPart.Crosshair | GameHudPart.Interaction | GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.Subtitles | GameHudPart.Teammates | GameHudPart.Compass | GameHudPart.CrosshairFeedback | GameHudPart.ScreenFlash | GameHudPart.Watermark) & gameHudPart3) != 0)))
				{
					_stale |= gameHudPart3;
				}
			}
		}
		GameHudPart gameHudPart4 = _stale & gameHudPart;
		if (gameHudPart4 != 0)
		{
			_stale = GameHudPart.None;
			Collect(gameHudPart, gameHudPart4);
			_changed = true;
		}
		if (_changed)
		{
			_changed = false;
			Reconcile();
		}
		KeepCollapsed(gameHudPart);
	}

	private static void KeepCollapsed(GameHudPart hidden)
	{
		for (int num = Order.Count - 1; num >= 0; num--)
		{
			Collapsed collapsed = Order[num];
			if (NativeObjects.Gone(collapsed.Node))
			{
				Applied.Remove(collapsed.Key);
				Order.RemoveAt(num);
			}
			else if (collapsed.Node.localScale != Vector3.zero)
			{
				collapsed.Node.localScale = Vector3.zero;
			}
		}
		for (int i = 0; i < 16; i++)
		{
			if (((uint)hidden & (uint)(1 << i)) == 0)
			{
				continue;
			}
			foreach (Renderer item in LooseRenderers[i])
			{
				if (!NativeObjects.Gone(item) && item.enabled)
				{
					item.enabled = false;
					OffRenderers[i][item.Pointer] = item;
				}
			}
			foreach (Behaviour item2 in LooseGraphics[i])
			{
				if (!NativeObjects.Gone(item2) && item2.enabled)
				{
					item2.enabled = false;
					OffGraphics[i][item2.Pointer] = item2;
				}
			}
		}
	}

	private static void Reconcile()
	{
		Wanted.Clear();
		for (int i = 0; i < 16; i++)
		{
			foreach (Transform item in Covered[i])
			{
				if (!NativeObjects.Gone(item))
				{
					Wanted[item.Pointer] = (item, (GameHudPart)(1 << i));
				}
			}
		}
		for (int num = Order.Count - 1; num >= 0; num--)
		{
			Collapsed collapsed = Order[num];
			(Transform, GameHudPart) value;
			if (NativeObjects.Gone(collapsed.Node))
			{
				Applied.Remove(collapsed.Key);
				Order.RemoveAt(num);
			}
			else if (!Wanted.TryGetValue(collapsed.Key, out value))
			{
				collapsed.Node.localScale = collapsed.Home;
				Applied.Remove(collapsed.Key);
				Order.RemoveAt(num);
			}
			else
			{
				collapsed.Part = value.Item2;
			}
		}
		foreach (KeyValuePair<IntPtr, (Transform, GameHudPart)> item2 in Wanted)
		{
			if (!Applied.ContainsKey(item2.Key))
			{
				Collapsed collapsed2 = new Collapsed
				{
					Key = item2.Key,
					Node = item2.Value.Item1,
					Home = item2.Value.Item1.localScale,
					Part = item2.Value.Item2
				};
				Applied[item2.Key] = collapsed2;
				Order.Add(collapsed2);
				collapsed2.Node.localScale = Vector3.zero;
			}
		}
	}

	private static void Glass(bool reflectionOff, bool curveOff, bool opaque)
	{
		if (!reflectionOff && !curveOff && !opaque)
		{
			if (_glassOff)
			{
				_glassOff = false;
				SetGlass(_homeGlass);
			}
			return;
		}
		(float, float, float, float) tuple = (UI_Apply.s_skewing, UI_Apply.s_reflectionAmount, UI_Apply.s_reflectionOpacity, UI_Apply.s_opacity);
		(float, float, float, float) tuple2;
		if (_glassOff)
		{
			tuple2 = tuple;
			(float, float, float, float) setGlass = _setGlass;
			if (tuple2.Item1 == setGlass.Item1 && tuple2.Item2 == setGlass.Item2 && tuple2.Item3 == setGlass.Item3 && tuple2.Item4 == setGlass.Item4)
			{
				goto IL_008a;
			}
		}
		_homeGlass = tuple;
		goto IL_008a;
		IL_008a:
		_glassOff = true;
		(float, float, float, float) tuple3 = (_setGlass = (Skew: curveOff ? 0f : _homeGlass.Skew, Amount: reflectionOff ? 0f : _homeGlass.Amount, Opacity: reflectionOff ? 0f : _homeGlass.Opacity, Hud: opaque ? 1f : _homeGlass.Hud));
		tuple2 = tuple;
		(float, float, float, float) tuple4 = tuple3;
		if (tuple2.Item1 != tuple4.Item1 || tuple2.Item2 != tuple4.Item2 || tuple2.Item3 != tuple4.Item3 || tuple2.Item4 != tuple4.Item4)
		{
			SetGlass(tuple3);
		}
	}

	private static void SetGlass((float Skew, float Amount, float Opacity, float Hud) glass)
	{
		UI_Apply.SetParameters(glass.Skew, glass.Amount, glass.Opacity, UI_Apply.s_pixelPatternOpacity, UI_Apply.s_mirrorOpacity, UI_Apply.s_backgroundIntensity, glass.Hud);
		UI_Apply.ApplySetttings();
	}

	private static void Release(int part, bool inLevel)
	{
		if (inLevel)
		{
			foreach (Renderer value in OffRenderers[part].Values)
			{
				if (!NativeObjects.Gone(value))
				{
					value.enabled = true;
				}
			}
			foreach (Behaviour value2 in OffGraphics[part].Values)
			{
				if (!NativeObjects.Gone(value2))
				{
					value2.enabled = true;
				}
			}
		}
		else
		{
			foreach (KeyValuePair<IntPtr, Renderer> item in OffRenderers[part])
			{
				DeferredRenderers[item.Key] = item.Value;
			}
			foreach (KeyValuePair<IntPtr, Behaviour> item2 in OffGraphics[part])
			{
				DeferredGraphics[item2.Key] = item2.Value;
			}
		}
		OffRenderers[part].Clear();
		OffGraphics[part].Clear();
		LooseRenderers[part].Clear();
		LooseGraphics[part].Clear();
		Covered[part].Clear();
		Watched[part].Clear();
	}

	private static void GiveBackDeferred()
	{
		if (DeferredRenderers.Count == 0 && DeferredGraphics.Count == 0)
		{
			return;
		}
		foreach (Renderer value in DeferredRenderers.Values)
		{
			if (!NativeObjects.Gone(value))
			{
				value.enabled = true;
			}
		}
		foreach (Behaviour value2 in DeferredGraphics.Values)
		{
			if (!NativeObjects.Gone(value2))
			{
				value2.enabled = true;
			}
		}
		DeferredRenderers.Clear();
		DeferredGraphics.Clear();
	}

	private static int Signature(int part)
	{
		int num = 17;
		foreach (Component item in Watched[part])
		{
			if (item == null || item.WasCollected)
			{
				return -1;
			}
			Transform transform = item.transform;
			int childCount = transform.childCount;
			num = num * 31 + item.Pointer.GetHashCode();
			if (childCount > 64)
			{
				num = num * 31 + childCount;
				continue;
			}
			int num2 = 0;
			for (int i = 0; i < childCount; i++)
			{
				Transform child = transform.GetChild(i);
				if (!OwnTransforms.Contains(child.Pointer))
				{
					num2++;
					num = num * 31 + child.childCount;
				}
			}
			num = num * 31 + num2;
		}
		return num;
	}

	private static void Collect(GameHudPart hidden, GameHudPart parts)
	{
		PlayerGuiLayer playerLayer = GuiManager.PlayerLayer;
		GatherProtected(hidden, playerLayer);
		for (int i = 0; i < 16; i++)
		{
			if (((uint)parts & (uint)(1 << i)) == 0)
			{
				continue;
			}
			Covered[i].Clear();
			LooseRenderers[i].Clear();
			LooseGraphics[i].Clear();
			Watched[i].Clear();
			GameHudPart gameHudPart = (GameHudPart)(1 << i);
			if (gameHudPart == GameHudPart.GlassShatter)
			{
				PlayerAgent local = Players.Local;
				HUDGlassShatter hUDGlassShatter = ((local == null) ? null : local.FPSCamera?.HUDGlassShatter);
				if (hUDGlassShatter != null && !hUDGlassShatter.WasCollected)
				{
					LooseGraphics[i].Add(hUDGlassShatter);
				}
			}
			else
			{
				RootList.Clear();
				Roots(gameHudPart, playerLayer, RootList);
				foreach (Component root in RootList)
				{
					Cover(i, root.transform, root: true);
				}
				if (gameHudPart == GameHudPart.Teammates && playerLayer?.Root != null)
				{
					Watched[i].Add(playerLayer.Root);
				}
			}
			Signatures[i] = Signature(i);
		}
	}

	private static void Cover(int part, Transform node, bool root)
	{
		IntPtr pointer = node.Pointer;
		if (!root && Protected.Contains(pointer))
		{
			return;
		}
		if (root)
		{
			Watched[part].Add(node);
		}
		if (!Ancestors.Contains(pointer))
		{
			Covered[part].Add(node);
			return;
		}
		if (!root)
		{
			Watched[part].Add(node);
		}
		foreach (Renderer component in node.GetComponents<Renderer>())
		{
			LooseRenderers[part].Add(component);
		}
		foreach (Graphic component2 in node.GetComponents<Graphic>())
		{
			LooseGraphics[part].Add(component2);
		}
		for (int i = 0; i < node.childCount; i++)
		{
			Cover(part, node.GetChild(i), root: false);
		}
	}

	internal static void Own(GameObject root)
	{
		IntPtr pointer = root.transform.Pointer;
		OwnRoots.Add((root, pointer));
		OwnTransforms.Add(pointer);
	}

	private static void Roots(GameHudPart part, PlayerGuiLayer? layer, List<Component> into)
	{
		switch (part)
		{
		case GameHudPart.Vitals:
			Root(into, layer?.m_playerStatus);
			break;
		case GameHudPart.WeaponList:
			Root(into, layer?.Inventory);
			break;
		case GameHudPart.Objectives:
			Root(into, layer?.m_wardenObjective);
			Root(into, layer?.m_objectiveTimer);
			Root(into, layer?.m_wardenIntel);
			break;
		case GameHudPart.Crosshair:
		{
			Il2CppReferenceArray<GuiLayerComp> il2CppReferenceArray = GuiManager.CrosshairLayer?.m_crosshairs;
			if (il2CppReferenceArray != null)
			{
				for (int i = 0; i < il2CppReferenceArray.Length; i++)
				{
					Root(into, il2CppReferenceArray[i]);
				}
			}
			break;
		}
		case GameHudPart.CrosshairFeedback:
			FeedbackRoots(into);
			break;
		case GameHudPart.Interaction:
		{
			InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
			if (interactionLayer != null && !interactionLayer.WasCollected)
			{
				Root(into, interactionLayer.m_interactPrompt);
				Root(into, interactionLayer.m_message);
				Root(into, interactionLayer.m_timer);
			}
			break;
		}
		case GameHudPart.NavMarkers:
			Root(into, NavMarkers.Layer?.Root);
			break;
		case GameHudPart.Chat:
			Root(into, layer?.m_gameEventLog);
			break;
		case GameHudPart.Subtitles:
			Root(into, layer?.m_subtitles);
			break;
		case GameHudPart.Teammates:
			if (!(layer?.Root != null))
			{
				break;
			}
			{
				foreach (PUI_TeammateStatusItem componentsInChild in layer.Root.GetComponentsInChildren<PUI_TeammateStatusItem>(includeInactive: true))
				{
					Root(into, componentsInChild);
				}
				break;
			}
		case GameHudPart.Compass:
			Root(into, layer?.m_compass);
			break;
		case GameHudPart.ScreenFlash:
			Root(into, layer?.m_screenFlashOverlay);
			break;
		case GameHudPart.Watermark:
			Root(into, GuiManager.WatermarkLayer?.m_watermark?.m_watermarkText);
			break;
		}
	}

	private static void Root(List<Component> into, Component? root)
	{
		if (root != null && !root.WasCollected)
		{
			into.Add(root);
		}
	}

	private static void GatherProtected(GameHudPart hidden, PlayerGuiLayer? layer)
	{
		Protected.Clear();
		Ancestors.Clear();
		for (int num = OwnRoots.Count - 1; num >= 0; num--)
		{
			var (gameObject, item) = OwnRoots[num];
			if (NativeObjects.Gone(gameObject))
			{
				OwnRoots.RemoveAt(num);
				OwnTransforms.Remove(item);
			}
			else
			{
				Spare(gameObject.transform);
			}
		}
		PUI_SkipText pUI_SkipText = layer?.m_skipText;
		if (pUI_SkipText != null && !pUI_SkipText.WasCollected)
		{
			Spare(pUI_SkipText.transform);
		}
		KeptRoots.Clear();
		for (int i = 0; i < 16; i++)
		{
			GameHudPart gameHudPart = (GameHudPart)(1 << i);
			if ((hidden & gameHudPart) == 0 && ((GameHudPart.Vitals | GameHudPart.WeaponList | GameHudPart.Objectives | GameHudPart.Crosshair | GameHudPart.Interaction | GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.Subtitles | GameHudPart.Teammates | GameHudPart.Compass | GameHudPart.CrosshairFeedback | GameHudPart.ScreenFlash | GameHudPart.Watermark) & gameHudPart) != 0 && gameHudPart != GameHudPart.Teammates)
			{
				Roots(gameHudPart, layer, KeptRoots);
			}
		}
		foreach (Component keptRoot in KeptRoots)
		{
			Spare(keptRoot.transform);
		}
	}

	private static void Spare(Transform node)
	{
		Protected.Add(node.Pointer);
		Transform parent = node.parent;
		while (parent != null && Ancestors.Add(parent.Pointer))
		{
			parent = parent.parent;
		}
	}

	private static void FeedbackRoots(List<Component> into)
	{
		CrosshairGuiLayer crosshairLayer = GuiManager.CrosshairLayer;
		if (crosshairLayer == null || crosshairLayer.WasCollected)
		{
			return;
		}
		AddFeedback(crosshairLayer.m_allHitIndicators, into);
		AddFeedback(crosshairLayer.m_hitIndicators, into);
		AddFeedback(crosshairLayer.m_weakspotHitIndicators, into);
		AddFeedback(crosshairLayer.m_noDamageHitIndicators, into);
		Root(into, crosshairLayer.m_hitIndicatorFriendly);
		Root(into, crosshairLayer.m_crosshairFriendlyTarget);
		Root(into, crosshairLayer.m_pingIndicator);
		Il2CppReferenceArray<GuiLayerComp> crosshairs = crosshairLayer.m_crosshairs;
		if (crosshairs != null)
		{
			for (int i = 0; i < crosshairs.Length; i++)
			{
				GuiLayerComp guiLayerComp = crosshairs[i];
				if (guiLayerComp == null || guiLayerComp.WasCollected)
				{
					continue;
				}
				foreach (ChargeUpCrosshair componentsInChild in guiLayerComp.GetComponentsInChildren<ChargeUpCrosshair>(includeInactive: true))
				{
					Root(into, componentsInChild);
				}
				foreach (MeleeCrosshair componentsInChild2 in guiLayerComp.GetComponentsInChildren<MeleeCrosshair>(includeInactive: true))
				{
					Root(into, componentsInChild2);
				}
			}
		}
		Root(into, crosshairLayer.m_circleCrosshair?.m_chargeupImage);
	}

	private static void AddFeedback(Il2CppReferenceArray<CrosshairHitIndicator>? indicators, List<Component> into)
	{
		if (indicators != null)
		{
			for (int i = 0; i < indicators.Length; i++)
			{
				Root(into, indicators[i]);
			}
		}
	}

	private static void MoveChat()
	{
		GameChatMove gameChatMove = null;
		if (!HudFocus.Away)
		{
			GameHudClaims.Claim chatWinner = Claims.ChatWinner;
			if (chatWinner != null && ById.TryGetValue(chatWinner.Id, out object value))
			{
				gameChatMove = value as GameChatMove;
			}
		}
		foreach (object item in Handles.Ordered)
		{
			if (item is GameChatMove gameChatMove2)
			{
				gameChatMove2.Space.Visible = gameChatMove2 == gameChatMove;
			}
		}
		ChatDock.Update(gameChatMove);
	}

	internal static void LevelEnded()
	{
		try
		{
			ReleaseAll(GameHudRelease.LevelEnded);
			ChatDock.Reset();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-releasing-game-hud-claims-at-level", "Releasing the game HUD claims at level cleanup failed: " + ex);
		}
	}
}
