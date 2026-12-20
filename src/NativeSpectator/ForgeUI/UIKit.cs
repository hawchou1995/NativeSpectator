using System;
using System.Collections.Generic;
using System.IO;
using CellMenu;
using ForgeCore;
using Il2CppInterop.Runtime;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

public static class UIKit
{
	private static readonly GameVitals VitalsReading = new GameVitals();

	internal static readonly GameObjectives ObjectivesReading = new GameObjectives();

	internal static readonly GameInteraction InteractionReading = new GameInteraction();

	private static readonly GameScan ScanReading = new GameScan();

	private static readonly GameSubtitles SubtitlesReading = new GameSubtitles();

	internal static readonly GameInventory InventoryReading = new GameInventory();

	private static readonly GameWardenIntel IntelReading = new GameWardenIntel();

	internal static readonly GamePickups PickupsReading = new GamePickups();

	private static readonly GameBoosters BoostersReading = new GameBoosters();

	internal static readonly GameResupplies ResuppliesReading = new GameResupplies();

	private const float IconUnits = 2.56f;

	private static readonly Dictionary<string, Sprite?> Icons = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, Shader?> Shaders = new Dictionary<string, Shader>(StringComparer.Ordinal);

	private static readonly Dictionary<string, UIKitMod> Mods = new Dictionary<string, UIKitMod>(StringComparer.Ordinal);

	private static readonly Dictionary<string, UITexts> Folders = new Dictionary<string, UITexts>(StringComparer.OrdinalIgnoreCase);

	private const float GameRetrySeconds = 2f;

	private static readonly Dictionary<string, Sprite> GameSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);

	private static float _nextGameScan = float.NegativeInfinity;

	public static GameCompass Compass { get; } = new GameCompass();

	public static GameVitals Vitals
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Vitals);
			return VitalsReading;
		}
	}

	public static GameTeammates Teammates { get; } = new GameTeammates();

	public static GameObjectives Objectives
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Objectives);
			return ObjectivesReading;
		}
	}

	public static GameInteraction Interaction
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Interaction);
			return InteractionReading;
		}
	}

	public static GameScan Scan
	{
		get
		{
			GameScan.Install();
			return ScanReading;
		}
	}

	public static GameSubtitles Subtitles
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Subtitles);
			return SubtitlesReading;
		}
	}

	public static GameInventory Inventory
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Inventory);
			return InventoryReading;
		}
	}

	public static GameWardenIntel Intel
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Intel);
			return IntelReading;
		}
	}

	public static GamePickups Pickups
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Pickups);
			return PickupsReading;
		}
	}

	public static GameBoosters Boosters
	{
		get
		{
			PatchGroups.Ensure(PatchGroup.Boosters);
			return BoostersReading;
		}
	}

	public static GameLocation Location { get; } = new GameLocation();

	public static GameResupplies Resupplies
	{
		get
		{
			GameResupplies.Install();
			return ResuppliesReading;
		}
	}

	public static bool NavMarkersAvailable => NavMarkers.Available;

	public static bool VisorEnabled => Plugin.VisorEnabled;

	public static HudGlowSettings HudGlow { get; } = new HudGlowSettings();

	public static HudFringeSettings HudFringe { get; } = new HudFringeSettings();

	internal static UIKitMod Kit => Mod("HawChow.NativeSpectator.Core");

	public static string Language => UITexts.Language;

	public static bool GameScreenOpen => HudFocus.Away;

	public static float SafeMargin => Plugin.HudSafeMargin;

	public static event Action? LanguageChanged;

	public static Color PlayerColour(int slot)
	{
		return UIKitColors.Player(slot);
	}

	public static float Bearing(Vector3 world)
	{
		Camera camera = HudScreen.WorldCamera();
		if (camera == null)
		{
			return float.NaN;
		}
		Transform transform = camera.transform;
		Vector3 forward = transform.forward;
		Vector3 vector = world - transform.position;
		return ForgeUI.Bearing.Relative(forward.x, forward.z, vector.x, vector.z);
	}

	public static NavMarkerHandle? AddNavMarker(GameObject anchor, string title, bool showDistance = true)
	{
		if (anchor == null)
		{
			throw new ArgumentNullException("anchor");
		}
		try
		{
			if (!NavMarkers.Available)
			{
				throw new InvalidOperationException("the nav marker layer is not available");
			}
			return new NavMarkerHandle(NavMarkers.Place((NavMarkerOption)(showDistance ? 24 : 16), anchor, title ?? "") ?? throw new InvalidOperationException("the nav marker layer refused the marker"), title ?? "");
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-world-marker-could-not-be-placed", "The world marker '" + title + "' could not be placed: " + ex);
			return null;
		}
	}

	public static NavMarkerHandle? AddEnemyMarker(GameObject anchor, Color colour)
	{
		if (anchor == null)
		{
			throw new ArgumentNullException("anchor");
		}
		try
		{
			if (!NavMarkers.Available)
			{
				throw new InvalidOperationException("the nav marker layer is not available");
			}
			NavMarker? obj = NavMarkers.Place(NavMarkerOption.EnemyTitleDistance, anchor, "") ?? throw new InvalidOperationException("the nav marker layer refused the marker");
			obj.SetColor(colour);
			return new NavMarkerHandle(obj, "");
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-enemy-marker-could-not-be-placed", "The enemy marker could not be placed: " + ex);
			return null;
		}
	}

	public static bool PostChatNotice(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			Plugin.Error("ui-chat-notice-needs-text", "A chat notice needs a text.");
			return false;
		}
		try
		{
			SNet_Player localPlayer = SNet.LocalPlayer;
			if (localPlayer == null)
			{
				throw new InvalidOperationException("there is no local player");
			}
			PlayerChatManager.PostChatMessageLocaly(localPlayer, text);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-chat-notice-could-not-be-posted", "The chat notice '" + text + "' could not be posted: " + ex);
			return false;
		}
	}

	public static WeaponListLine ClaimWeaponListLine(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("A weapon list line needs the text it hides.", "name");
		}
		return new WeaponListLine(name, null);
	}

	public static Sprite? LoadIcon(string path)
	{
		string path2 = path;
		if (string.IsNullOrEmpty(path2))
		{
			throw new ArgumentException("An icon needs a file path.", "path");
		}
		if (Icons.TryGetValue(path2, out Sprite value))
		{
			return value;
		}
		return Icons[path2] = IconSprite(() => File.ReadAllBytes(path2), Path.GetFileName(path2), path2);
	}

	public static Sprite? LoadIcon(byte[] png, string name)
	{
		byte[] png2 = png;
		if (png2 == null)
		{
			throw new ArgumentNullException("png");
		}
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("An icon needs a name.", "name");
		}
		string key = "bytes:" + name;
		if (Icons.TryGetValue(key, out Sprite value))
		{
			return value;
		}
		return Icons[key] = IconSprite(() => png2, name, name);
	}

	private static Sprite? IconSprite(Func<byte[]> read, string name, string what)
	{
		try
		{
			string failure;
			Texture2D texture2D = Images.Decode(read(), out failure) ?? throw new InvalidDataException(failure);
			texture2D.name = "ForgeUI.Icon." + name;
			texture2D.hideFlags = HideFlags.HideAndDontSave;
			texture2D.filterMode = FilterMode.Bilinear;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), (float)Math.Max(texture2D.width, texture2D.height) / 2.56f);
			sprite.hideFlags = HideFlags.HideAndDontSave;
			return sprite;
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-icon-could-not-be-loaded", "Icon " + what + " could not be loaded; no picture is shown: " + ex);
			return null;
		}
	}

	public static void GearText(UITexts texts, string find, string key)
	{
		GearNames.Register(texts, find, key, byPacket: false);
	}

	public static void GearName(UITexts texts, string packetName, string key)
	{
		GearNames.Register(texts, packetName, key, byPacket: true);
	}

	public static void GearName(string packetName, Func<string> name)
	{
		GearNames.Register(packetName, name);
	}

	public static Shader? LoadShader(string id, Func<byte[]> bundle, string asset)
	{
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		if (Shaders.TryGetValue(id ?? "", out Shader value))
		{
			return value;
		}
		Shader shader = null;
		try
		{
			AssetBundle bundle2 = Assets.LoadBytes("HawChow.NativeSpectator.Core", id ?? "", bundle()) ?? throw new InvalidOperationException("the bundle cannot be opened");
			shader = Assets.Get<Shader>("HawChow.NativeSpectator.Core", bundle2, asset) ?? throw new InvalidOperationException("the bundle has no shader " + asset);
			if (!shader.isSupported)
			{
				throw new InvalidOperationException("the shader is not supported on this device");
			}
			shader.hideFlags = HideFlags.HideAndDontSave;
		}
		catch (Exception ex)
		{
			shader = null;
			Plugin.Error("ui-shader-could-not-be-loaded", "Shader '" + id + "' could not be loaded: " + ex);
		}
		Shaders[id ?? ""] = shader;
		return shader;
	}

	public static UIKitMod Mod(string modId)
	{
		string text = ModIds.Problem(modId, "mod ID");
		if (text != null)
		{
			throw new ArgumentException("ForgeUI: " + text + ".", "modId");
		}
		if (!Mods.TryGetValue(modId, out UIKitMod value))
		{
			Mods.Add(modId, value = new UIKitMod(modId));
		}
		return value;
	}

	public static string? EnemyName(string? blockName)
	{
		string text = EnemyNames.Key(blockName);
		if (text == null)
		{
			return null;
		}
		return Kit.Text(text);
	}

	public static UITexts Texts(string folder)
	{
		if (string.IsNullOrEmpty(folder))
		{
			throw new ArgumentException("A language folder needs a path.", "folder");
		}
		string fullPath = Path.GetFullPath(folder);
		if (!Folders.TryGetValue(fullPath, out UITexts value))
		{
			Folders.Add(fullPath, value = ForgeUI.Language.InFolder(fullPath, fullPath));
		}
		return value;
	}

	internal static UITexts TextsOf(string fullId)
	{
		return Mod(ModIds.Split(fullId).Mod).Texts;
	}

	internal static void LanguageSwitched()
	{
		try
		{
			MenuBar.LanguageChanged();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-bar-pages-could-not-change", "Menu bar pages could not change language: " + ex);
		}
		Delegate[] array = UIKit.LanguageChanged?.GetInvocationList();
		if (array != null)
		{
			Delegate[] array2 = array;
			foreach (Delegate @delegate in array2)
			{
				try
				{
					((Action)@delegate)();
				}
				catch (Exception ex2)
				{
					Plugin.Error("ui-language-change-listener-failed", "A language change listener (" + @delegate.Method.DeclaringType?.FullName + "." + @delegate.Method.Name + ") failed: " + ex2);
				}
			}
		}
		try
		{
			GearNames.LanguageChanged();
		}
		catch (Exception ex3)
		{
			Plugin.Error("ui-gear-names-screen-could-not-change", "Gear names on screen could not change language: " + ex3);
		}
		try
		{
			RefreshPicker();
		}
		catch (Exception ex4)
		{
			Plugin.Error("ui-picker-could-not-change-language", "The picker could not change language: " + ex4);
		}
	}

	public static void TogglePicker(CM_PlayerLobbyBar bar, PickerSource source)
	{
		Picker.Toggle(bar, source);
	}

	public static void ClosePicker()
	{
		Picker.Close("ClosePicker");
	}

	public static bool IsShowing(PickerSource source)
	{
		return Picker.Current?.Source == source;
	}

	public static void RefreshPicker()
	{
		Picker.Current?.Refresh();
	}

	public static void Ping(PlayerAgent player, Vector3 at, eNavMarkerStyle style = eNavMarkerStyle.PlayerPingLookat)
	{
		GuiManager.AttemptSetPlayerPingStatus(player, visible: true, at, style);
	}

	public static void ClearPing(PlayerAgent player)
	{
		GuiManager.AttemptSetPlayerPingStatus(player, visible: false, Vector3.zero);
	}

	public static bool AimPoint(out Vector3 at)
	{
		at = default(Vector3);
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		if (fPSCamera == null || fPSCamera.WasCollected || fPSCamera.CameraRayObject == null)
		{
			return false;
		}
		at = fPSCamera.CameraRayPos;
		return true;
	}

	public static Sprite? GameSprite(string name)
	{
		if (GameSprites.TryGetValue(name, out Sprite value) && value != null)
		{
			return value;
		}
		if (Frame.UnscaledTime < _nextGameScan)
		{
			return null;
		}
		_nextGameScan = Frame.UnscaledTime + 2f;
		GameSprites.Clear();
		foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
		{
			Sprite sprite = item?.TryCast<Sprite>();
			if ((object)sprite != null)
			{
				GameSprites.TryAdd(sprite.name, sprite);
			}
		}
		if (!GameSprites.TryGetValue(name, out value))
		{
			return null;
		}
		return value;
	}

	public static Sprite? Icon(string name)
	{
		return UIKitIcons.Book.Find(name);
	}

	public static void HideInWeaponList(uint itemId)
	{
		WeaponListHidden.Add(itemId);
	}
}
