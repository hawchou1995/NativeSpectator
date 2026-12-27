using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using HawReplayFoundation;
using SNetwork;
using HawReplaySteamworks;

namespace ForgeReplay;

// The broadcast endpoint is independent of the GTFO session host.
internal static partial class SpectatorLobby
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void StatusChangedCallback(IntPtr data);

	private const int Port = 947;

	private const string InvitationKey = "forge_replay_live_v2";

	private const int PacketSize = 49152;

	private const long MaxCacheBytes = 1073741824L;

	private const byte Waiting = 0;

	private const byte Data = 1;

	private const byte End = 2;

	private static readonly byte[] _send = new byte[PacketSize];

	private static readonly byte[] _receive = new byte[PacketSize];

	private static readonly IntPtr[] _messages = new IntPtr[8];

	private static readonly ConcurrentQueue<SteamNetConnectionStatusChangedCallback_t> _connectionChanges = new ConcurrentQueue<SteamNetConnectionStatusChangedCallback_t>();

	private static readonly StatusChangedCallback _statusChanged = delegate(IntPtr data)
	{
		_connectionChanges.Enqueue(Marshal.PtrToStructure<SteamNetConnectionStatusChangedCallback_t>(data));
	};

	private static readonly SteamNetworkingConfigValue_t[] _socketOptions = new SteamNetworkingConfigValue_t[1]
	{
		new SteamNetworkingConfigValue_t
		{
			m_eValue = ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_Callback_ConnectionStatusChanged,
			m_eDataType = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Ptr,
			m_val = new SteamNetworkingConfigValue_t.OptionValue
			{
				m_functionPtr = Marshal.GetFunctionPointerForDelegate(_statusChanged)
			}
		}
	};

	private static bool _initialized;

	private static bool _resolverRegistered;

	private static HSteamListenSocket _listener;

	private static HSteamNetConnection _guest;

	private static HSteamNetConnection _host;

	private static CSteamID _invited;

	private static bool _guestConnected;

	private static bool _hostConnected;

	private static bool _playing;

	private static FileStream? _upload;

	private static FileStream? _download;

	private static string? _uploadPath;

	private static string? _watchPath;

	private static float _tickAt;

	private static float _heartbeatAt;

	private static float _lastPacketAt;

	private static float _openAt;

	private static float _advertiseAt;

	private static string _invite = "";

	internal static bool Open => _listener != default(HSteamListenSocket);

	internal static bool Connecting
	{
		get
		{
			if (_host != default(HSteamNetConnection))
			{
				return !_playing;
			}
			return false;
		}
	}

	internal static string RoomStatus { get; private set; } = "";

	internal static string WatchStatus { get; private set; } = "";

	internal static void Shutdown()
	{
		if (Open)
		{
			Toggle();
		}
		StopWatching("");
	}

	private static bool Initialize()
	{
		if (_initialized)
		{
			return true;
		}
		if (!_resolverRegistered)
		{
			string steamPath = Path.Combine(Paths.GameRootPath, "GTFO_Data", "Plugins", "x86_64", "steam_api64.dll");
			try
			{
				NativeLibrary.SetDllImportResolver(typeof(SteamAPI).Assembly, delegate(string library, Assembly _, DllImportSearchPath? _)
				{
					bool flag = ((library == "steam_api" || library == "steam_api64") ? true : false);
					return (!flag || !File.Exists(steamPath)) ? IntPtr.Zero : NativeLibrary.Load(steamPath);
				});
			}
			catch (InvalidOperationException)
			{
			}
			_resolverRegistered = true;
		}
		try
		{
			if (SteamAPI.GetHSteamUser() == default(HSteamUser))
			{
				return false;
			}
			SteamNetworkingUtils.InitRelayNetworkAccess();
			_initialized = true;
			return true;
		}
		catch (Exception ex2)
		{
			Plugin.Logger.ErrorOnce("Steam spectator lobby initialization failed: " + ex2);
			WatchStatus = "Steam 观战接口未就绪。";
			return false;
		}
	}

	internal static void Toggle()
	{
		if (Open)
		{
			StopGuest();
			SteamNetworkingSockets.CloseListenSocket(_listener);
			_listener = default(HSteamListenSocket);
			_invited = default(CSteamID);
			_invite = "";
			SteamFriends.SetRichPresence(InvitationKey, "");
			RoomStatus = "";
		}
		else if (!Plugin.RecordingAllowed)
		{
			RoomStatus = "请启用 ForgeReplay 录像后再开启观战。";
		}
		else if (!Initialize())
		{
			RoomStatus = "Steam 尚未就绪。";
		}
		else
		{
			_listener = SteamNetworkingSockets.CreateListenSocketP2P(Port, _socketOptions.Length, _socketOptions);
			RoomStatus = (Open ? "观战大厅已开启。选择一名好友发送邀请。" : "Steam 无法开启观战大厅。");
		}
	}

	internal static IEnumerable<(CSteamID Id, string Name, bool Invitation)> Friends()
	{
		if (!Initialize())
		{
			yield break;
		}
		string local = "1:" + SteamUser.GetSteamID().m_SteamID;
		int count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
		for (int i = 0; i < count; i++)
		{
			CSteamID friendByIndex = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
			bool flag = SteamFriends.GetFriendRichPresence(friendByIndex, InvitationKey) == local;
			if (flag || (Open && SteamFriends.GetFriendPersonaState(friendByIndex) != 0))
			{
				yield return (Id: friendByIndex, Name: SteamFriends.GetFriendPersonaName(friendByIndex), Invitation: flag);
			}
		}
	}

	internal static void Invite(CSteamID friend)
	{
		if (!Open || !IsFriend(friend))
		{
			return;
		}
		if (_guest != default(HSteamNetConnection) && friend != _invited)
		{
			RoomStatus = "当前已有观众。关闭观战大厅可结束本次观战。";
			return;
		}
		string text = "1:" + friend.m_SteamID;
		if (!SteamFriends.SetRichPresence(InvitationKey, text))
		{
			RoomStatus = "Steam 未能发布邀请，请重试。";
			return;
		}
		_invited = friend;
		_invite = text;
		_advertiseAt = Frame.UnscaledTime + 8f;
		RoomStatus = "已邀请 " + SteamFriends.GetFriendPersonaName(friend) + "。";
	}

	internal static void Join(CSteamID broadcaster)
	{
		if (GameStateManager.CurrentStateName == eGameStateName.NoLobby && !SNet.IsInLobby)
		{
			SNet_Player localPlayer = SNet.LocalPlayer;
			if (((object)localPlayer == null || !localPlayer.IsInSessionHub) && Replayer.Pending == null)
			{
				if (Open)
				{
					WatchStatus = "请先关闭自己的观战大厅。";
				}
				else if (_host == default(HSteamNetConnection) && Initialize() && IsFriend(broadcaster))
				{
					SteamNetworkingIdentity identityRemote = default(SteamNetworkingIdentity);
					identityRemote.SetSteamID(broadcaster);
					_host = SteamNetworkingSockets.ConnectP2P(ref identityRemote, Port, _socketOptions.Length, _socketOptions);
					_lastPacketAt = Frame.UnscaledTime;
					WatchStatus = ((_host == default(HSteamNetConnection)) ? "Steam 无法连接观战大厅。" : "正在连接观战大厅…");
				}
				return;
			}
		}
		WatchStatus = "请先回到主菜单再加入观战大厅。";
	}

	private static bool IsFriend(CSteamID user)
	{
		return SteamFriends.GetFriendRelationship(user) == EFriendRelationship.k_EFriendRelationshipFriend;
	}

	private static void OnConnection(SteamNetConnectionStatusChangedCallback_t change)
	{
		HSteamNetConnection hConn = change.m_hConn;
		ESteamNetworkingConnectionState eState = change.m_info.m_eState;
		if (_host != default(HSteamNetConnection) && hConn == _host)
		{
			if (eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
			{
				_hostConnected = true;
				WatchStatus = "已进入观战大厅，等待房主开局…";
			}
			if (Closed(eState))
			{
				if (_hostConnected)
				{
					ReadGuestPackets();
				}
				if (_host != default(HSteamNetConnection))
				{
					StopWatching("观战大厅连接已关闭。");
				}
			}
		}
		else
		{
			if (!Open || change.m_info.m_hListenSocket != _listener)
			{
				return;
			}
			if (eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting)
			{
				CSteamID steamID = change.m_info.m_identityRemote.GetSteamID();
				if (_guest == default(HSteamNetConnection) && _invited != default(CSteamID) && steamID == _invited && IsFriend(steamID) && SteamNetworkingSockets.AcceptConnection(hConn) == EResult.k_EResultOK)
				{
					_guest = hConn;
					return;
				}
				SteamNetworkingSockets.CloseConnection(hConn, 0, "Invitation required or spectator seat occupied", bEnableLinger: false);
			}
			if (hConn == _guest)
			{
				if (eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
				{
					_guestConnected = true;
					_heartbeatAt = 0f;
					RoomStatus = SteamFriends.GetFriendPersonaName(_invited) + " 已加入观战。";
				}
				if (Closed(eState))
				{
					StopGuest();
				}
			}
		}
	}

	private static bool Closed(ESteamNetworkingConnectionState state)
	{
		return state is ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer
			or ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally;
	}

	internal static void Tick()
	{
		if (!_initialized)
		{
			return;
		}
		float unscaledTime = Frame.UnscaledTime;
		if (!(unscaledTime < _tickAt))
		{
			_tickAt = unscaledTime + 0.1f;
			if (Open || _host != default(HSteamNetConnection))
			{
				SteamNetworkingSockets.RunCallbacks();
			}
			SteamNetConnectionStatusChangedCallback_t result;
			while (_connectionChanges.TryDequeue(out result))
			{
				OnConnection(result);
			}
			if (Open && _invite.Length != 0 && unscaledTime >= _advertiseAt)
			{
				SteamFriends.SetRichPresence(InvitationKey, _invite);
				_advertiseAt = unscaledTime + 8f;
			}
			try
			{
				SendReplay(unscaledTime);
			}
			catch (IOException ex)
			{
				Plugin.Logger.Error("Spectator lobby recording could not be read: " + ex.Message);
				StopGuest();
			}
			if (_hostConnected)
			{
				ReadGuestPackets();
			}
			if (_host != default(HSteamNetConnection) && unscaledTime - _lastPacketAt > 40f)
			{
				StopWatching("Steam 中继连接超时，请重新点击邀请。");
			}
			if (_playing && Replayer.Pending == null)
			{
				_playing = false;
				StopWatching("");
			}
			if (!_playing && _watchPath != null && unscaledTime >= _openAt)
			{
				_openAt = unscaledTime + 0.75f;
				StartPlayback();
			}
		}
	}

	private static void StartPlayback()
	{
		if (_playing || _watchPath == null || GameStateManager.CurrentStateName != eGameStateName.NoLobby || SNet.IsInLobby)
		{
			return;
		}
		SNet_Player localPlayer = SNet.LocalPlayer;
		if (((object)localPlayer == null || !localPlayer.IsInSessionHub) && Ready(_watchPath))
		{
			Replayer.Start(_watchPath, directLive: true);
			_playing = Replayer.Pending != null;
			if (_playing)
			{
				WatchStatus = "正在加载原生观战地图…";
			}
			else
			{
				StopWatching("未能加载关卡，请检查双方的关卡模组。");
			}
		}
	}

	private static void SendReplay(float now)
	{
		if (!_guestConnected)
		{
			return;
		}
		int incomingCount = SteamNetworkingSockets.ReceiveMessagesOnConnection(_guest, _messages, _messages.Length);
		if (incomingCount > 0)
		{
			Release(incomingCount);
			StopGuest();
			return;
		}
		// Late join replays this session from byte zero, including its level header.
		if (_upload == null)
		{
			string filePath = Session.FilePath;
			if (filePath != null)
			{
				_upload = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				_uploadPath = filePath;
			}
		}
		int payloadBytes = _upload?.Read(_send, 1, _send.Length - 1) ?? 0;
		bool reachedEnd = _upload != null && Session.FilePath != _uploadPath && payloadBytes == 0;
		if (!reachedEnd && payloadBytes == 0 && now < _heartbeatAt)
		{
			return;
		}
		_send[0] = reachedEnd ? End : (payloadBytes != 0 ? Data : Waiting);
		GCHandle pinnedPacket = GCHandle.Alloc(_send, GCHandleType.Pinned);
		EResult result;
		try
		{
			result = SteamNetworkingSockets.SendMessageToConnection(_guest, pinnedPacket.AddrOfPinnedObject(), (uint)(payloadBytes + 1), 8, out var _);
		}
		finally
		{
			pinnedPacket.Free();
		}
		if (result == EResult.k_EResultLimitExceeded)
		{
			if (payloadBytes > 0)
			{
				// Steam backpressure: retry exactly this payload on the next tick.
				_upload.Position -= payloadBytes;
			}
			return;
		}
		_heartbeatAt = now + 3f;
		if (reachedEnd || result != EResult.k_EResultOK)
		{
			StopGuest(reachedEnd && result == EResult.k_EResultOK);
		}
	}

	private static void ReadGuestPackets()
	{
		int received = SteamNetworkingSockets.ReceiveMessagesOnConnection(_host, _messages, _messages.Length);
		bool reachedEnd = false;
		try
		{
			for (int i = 0; i < received; i++)
			{
				if (reachedEnd)
				{
					break;
				}
				SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(_messages[i]);
				if (message.m_cbSize < 1 || message.m_cbSize > _receive.Length)
				{
					throw new InvalidDataException("Invalid relay packet.");
				}
				Marshal.Copy(message.m_pData, _receive, 0, message.m_cbSize);
				_lastPacketAt = Frame.UnscaledTime;
				if (message.m_cbSize == 1 && _receive[0] == Waiting)
				{
					continue;
				}
				if (message.m_cbSize == 1 && _receive[0] == End)
				{
					reachedEnd = true;
					continue;
				}
				if (_receive[0] != Data || message.m_cbSize < 2)
				{
					throw new InvalidDataException("Invalid spectator message.");
				}
				if (_download == null)
				{
					string cacheDir = Path.Combine(Paths.CachePath, "ForgeReplaySpectatorLobby");
					Directory.CreateDirectory(cacheDir);
					_watchPath = Path.Combine(cacheDir, Guid.NewGuid().ToString("N") + ".frpl");
					_download = new FileStream(_watchPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
				}
				if (_download.Length + message.m_cbSize > MaxCacheBytes)
				{
					throw new IOException("The spectator cache is full.");
				}
				_download.Write(_receive, 1, message.m_cbSize - 1);
			}
			if (received > 0)
			{
				_download?.Flush();
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException) ? 1 : 0) != 0)
		{
			Plugin.Logger.Error("Spectator lobby download stopped: " + ex.Message);
			StopWatching("观战数据接收失败。");
		}
		finally
		{
			Release(received);
		}
		if (reachedEnd)
		{
			StartPlayback();
			StopWatching("本局转播结束。");
		}
	}

	private static void Release(int count)
	{
		for (int i = 0; i < count; i++)
		{
			SteamNetworkingMessage_t.Release(_messages[i]);
		}
	}

	internal static void StopWatching(string message)
	{
		if (_host != default(HSteamNetConnection))
		{
			SteamNetworkingSockets.CloseConnection(_host, 0, "Spectator disconnected", bEnableLinger: false);
		}
		_host = default(HSteamNetConnection);
		_hostConnected = false;
		_download?.Dispose();
		_download = null;
		if (!_playing && _watchPath != null)
		{
			try
			{
				File.Delete(_watchPath);
			}
			catch (IOException ex)
			{
				Plugin.Logger.Error("Could not clear spectator cache: " + ex.Message);
			}
			_watchPath = null;
		}
		WatchStatus = message;
	}

	private static void StopGuest(bool linger = false)
	{
		if (_guest != default(HSteamNetConnection))
		{
			SteamNetworkingSockets.CloseConnection(_guest, 0, "Spectator stream closed", linger);
		}
		_guest = default(HSteamNetConnection);
		_guestConnected = false;
		_upload?.Dispose();
		_upload = null;
		_uploadPath = null;
		RoomStatus = ((_invited == default(CSteamID)) ? "观战大厅已开启。" : "等待受邀好友加入。");
	}
}
