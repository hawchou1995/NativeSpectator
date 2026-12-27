using System;
using System.Collections.Generic;
using AIGraph;
using HawReplayFoundation;
using GameData;
using Gear;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeReplay;

internal static class Deployables
{
	private sealed class Piece
	{
		internal ushort Kind;

		internal ulong Key;

		internal bool Wanted;

		internal bool Asked;

		internal bool Failed;

		internal int Owner = -1;

		internal uint ItemId;

		internal string? Gear;

		internal Vector3 At;

		internal Quaternion Rotation = Vec.Identity;

		internal float AskAt;

		internal float FirstAsk = -1f;

		internal float RemoveAt = -1f;

		internal float AimUntil;

		internal Vector3 Aim;

		internal SentryGunInstance? Sentry;

		internal MineDeployerInstance? Mine;

		internal bool LaserSet;

		internal long Bullets = -1L;
	}

	private sealed class Blob
	{
		internal uint Id;

		internal ulong Phase;

		internal bool Live;

		internal bool Flown;

		internal Vector3 At;

		internal Vector3 Velocity;

		internal float Volume;

		internal float Expand;

		internal float Scale;

		internal float Strength;

		internal float ShownVolume;

		internal float ShownExpand;

		internal bool Splat;

		internal int Owner = -1;
	}

	private sealed class Flying
	{
		internal bool Seen;

		internal bool Made;

		internal bool Failed;

		internal float AskAt;

		internal float FirstAsk = -1f;

		internal IReplicator? Replicator;

		internal GameObject? Body;

		internal Transform? Place;

		internal FogRepeller_Sphere? Repeller;

		internal GlowstickInstance? Glow;
	}

	private const float RetrySeconds = 0.25f;

	private const float GiveUpSeconds = 30f;

	private const float TriggeredSeconds = 1.5f;

	private const float AimSeconds = 0.6f;

	private const float ExplosionReach = 1.5f;

	private const float ShotReach = 1f;

	private const uint SentryBaseItem = 97u;

	private const uint ExplosiveMineItem = 125u;

	private static readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), Piece> Pieces = new System.Collections.Generic.Dictionary<(ushort, ulong), Piece>();

	private static readonly System.Collections.Generic.Dictionary<uint, Blob> Blobs = new System.Collections.Generic.Dictionary<uint, Blob>();

	private static readonly System.Collections.Generic.List<(ushort, ulong)> PieceGone = new System.Collections.Generic.List<(ushort, ulong)>();

	private static readonly System.Collections.Generic.List<uint> BlobGone = new System.Collections.Generic.List<uint>();

	private static readonly System.Collections.Generic.Dictionary<ulong, uint> LastBurstSound = new System.Collections.Generic.Dictionary<ulong, uint>();

	private const uint BurstGapMs = 400u;

	private static readonly System.Collections.Generic.Dictionary<string, Il2CppSystem.Collections.Generic.List<string>?> ShotLists = new System.Collections.Generic.Dictionary<string, Il2CppSystem.Collections.Generic.List<string>>();

	private static readonly Vector3 Right = Vec.Of(1f, 0f, 0f);

	private static int _foamPasses;

	private const float ThrownSnap = 3f;

	private const float ThrownGlide = 0.06f;

	private static readonly System.Collections.Generic.Dictionary<ulong, Flying> Thrown = new System.Collections.Generic.Dictionary<ulong, Flying>();

	private static readonly System.Collections.Generic.List<ulong> ThrownGone = new System.Collections.Generic.List<ulong>();

	private static byte[]? _lights;

	private static bool _lightsInstant = true;

	internal static void Note(ushort kind, ulong key, ulong value, ulong extra, Vector3 at, PayloadReader read, bool live)
	{
		if (kind == 61)
		{
			NoteFoam(key, value, extra, at, read, live);
			return;
		}
		if (!Pieces.TryGetValue((kind, key), out Piece value2))
		{
			System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), Piece> pieces = Pieces;
			(ushort, ulong) key2 = (kind, key);
			Piece obj = new Piece
			{
				Kind = kind,
				Key = key,
				ItemId = 125u
			};
			value2 = obj;
			pieces[key2] = obj;
		}
		value2.At = at;
		value2.Owner = ((extra == 0L) ? (-1) : ((int)(extra - 1) & 3));
		(float X, float Y, float Z) tuple = read.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		value2.Rotation = Quaternion.Euler(item, item2, item3);
		ulong num = read.U();
		if (num != 0L)
		{
			value2.ItemId = (uint)num;
		}
		if (kind == 32)
		{
			string text = read.Text();
			if (text != null && text.Length > 0)
			{
				value2.Gear = text;
			}
		}
		value2.Wanted = value == 0;
		if (kind == 34 && value == 1 && live)
		{
			value2.Wanted = true;
			value2.RemoveAt = HawReplayFoundation.Frame.UnscaledTime + 1.5f;
		}
	}

	private static void NoteFoam(ulong key, ulong value, ulong extra, Vector3 at, PayloadReader read, bool live)
	{
		uint num = (uint)key;
		if (!Blobs.TryGetValue(num, out Blob value2))
		{
			System.Collections.Generic.Dictionary<uint, Blob> blobs = Blobs;
			Blob obj = new Blob
			{
				Id = num
			};
			value2 = obj;
			blobs[num] = obj;
		}
		(float X, float Y, float Z) tuple = read.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		float expand = (float)read.U() / 1000f;
		float scale = (float)read.U() / 1000f;
		float strength = (float)read.U() / 1000f;
		bool splat = read.U() == 1;
		ulong num2 = read.U();
		value2.Phase = ((!live && value == 0L) ? 2 : value);
		if (value != 2)
		{
			value2.At = at;
			value2.Volume = (float)extra / 1000f;
			value2.Expand = expand;
			value2.Scale = scale;
			if (value == 0L)
			{
				value2.Velocity = new Vector3(item, item2, item3);
				value2.Strength = strength;
				value2.Splat = splat;
				value2.Owner = ((num2 == 0L) ? (-1) : ((int)(num2 - 1) & 3));
			}
		}
	}

	internal static void Restore(WorldState state)
	{
		_lightsInstant = true;
		foreach (Piece value2 in Pieces.Values)
		{
			value2.Wanted = false;
			value2.RemoveAt = -1f;
		}
		foreach (Blob value3 in Blobs.Values)
		{
			value3.Phase = 2uL;
		}
		foreach (var (stateKey2, array2) in state.Objects)
		{
			stateKey2.Deconstruct(out var kind, out var _);
			ushort num = kind;
			byte[] bytes = array2;
			if (num == 32 || num == 34 || num == 61)
			{
				PayloadReader payloadReader = new PayloadReader(bytes);
				ulong key2 = payloadReader.U();
				ulong value = payloadReader.U();
				ulong extra = payloadReader.U();
				(float X, float Y, float Z) tuple = payloadReader.Pos();
				float item = tuple.X;
				float item2 = tuple.Y;
				float item3 = tuple.Z;
				Vector3 at = new Vector3(item, item2, item3);
				Note(num, key2, value, extra, at, payloadReader, live: false);
			}
		}
	}

	internal static SentryGunInstance? SentryNear(Vector3 at)
	{
		SentryGunInstance result = null;
		float num = 1f;
		foreach (Piece value in Pieces.Values)
		{
			if (value.Kind == 32 && !(value.Sentry == null) && !value.Sentry.WasCollected)
			{
				float num2 = Vector3.Distance(value.Sentry.transform.position, at);
				if (num2 <= num)
				{
					num = num2;
					result = value.Sentry;
				}
			}
		}
		return result;
	}

	internal static void Exploded(Vector3 at)
	{
		Piece piece = null;
		float num = 1.5f;
		foreach (Piece value in Pieces.Values)
		{
			if (value.Kind == 34 && value.Wanted)
			{
				float num2 = Vector3.Distance(value.At, at);
				if (num2 <= num)
				{
					num = num2;
					piece = value;
				}
			}
		}
		if (piece != null)
		{
			piece.Wanted = false;
		}
	}

	internal static bool Shot(ulong key, Vector3 at, Vector3 direction, ref ulong audioId, ref int fireMode, out Vector3 muzzle)
	{
		muzzle = at;
		if (!Pieces.TryGetValue((32, key), out Piece value))
		{
			foreach (Piece value2 in Pieces.Values)
			{
				if (value2.Kind == 32 && value2.Sentry != null && Vector3.Distance(value2.At, at) <= 1f)
				{
					value = value2;
					break;
				}
			}
		}
		if (value?.Sentry == null || value.Sentry.WasCollected)
		{
			return false;
		}
		value.Aim = direction;
		value.AimUntil = HawReplayFoundation.Frame.UnscaledTime + 0.6f;
		try
		{
			if (audioId == 0L && value.Gear != null)
			{
				GearIDRange gearIDRange = new GearIDRange(value.Gear);
				audioId = gearIDRange.GetCompID(eGearComponent.AudioSetting);
				fireMode = (int)gearIDRange.GetCompID(eGearComponent.FireMode);
			}
			SentryGunInstance_Firing_Bullets sentryGunInstance_Firing_Bullets = value.Sentry.m_firingComp?.TryCast<SentryGunInstance_Firing_Bullets>();
			if (sentryGunInstance_Firing_Bullets == null)
			{
				return false;
			}
			sentryGunInstance_Firing_Bullets.FireBullet(doDamage: false, targetIsTagged: false);
			if (sentryGunInstance_Firing_Bullets.MuzzleAlign != null)
			{
				muzzle = sentryGunInstance_Firing_Bullets.MuzzleAlign.position;
			}
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("A replayed sentry could not shoot: " + ex.Message);
			return false;
		}
	}

	internal static Il2CppSystem.Collections.Generic.List<string>? FireSound(ulong sentry, uint audioId, int fireMode, uint timeMs)
	{
		WeaponAudioDataBlock block = GameDataBlockBase<WeaponAudioDataBlock>.GetBlock(audioId);
		if (block == null)
		{
			return null;
		}
		Il2CppSystem.Collections.Generic.List<string> list = PerShot(block, fireMode);
		if (list == null || list.Count == 0)
		{
			return null;
		}
		bool flag = ((fireMode == 1 || fireMode == 3 || fireMode == 12) ? true : false);
		if (flag && !block.TriggerBurstAudioForEachShot)
		{
			if (LastBurstSound.TryGetValue(sentry, out var value) && timeMs - value < 400)
			{
				LastBurstSound[sentry] = timeMs;
				return null;
			}
			LastBurstSound[sentry] = timeMs;
		}
		return list;
	}

	private static Il2CppSystem.Collections.Generic.List<string>? PerShot(WeaponAudioDataBlock block, int fireMode)
	{
		switch (fireMode)
		{
		case 2:
		case 11:
			return block.eventOnSyncedAutoFirePerShot3D;
		case 1:
		case 3:
		case 12:
			return block.eventOnSyncedBurstFirePerShot3D;
		default:
			return block.eventOnSemiFire3D;
		}
	}

	internal static Il2CppSystem.Collections.Generic.List<string>? ShotList(string name)
	{
		if (ShotLists.TryGetValue(name, out Il2CppSystem.Collections.Generic.List<string> value))
		{
			return value;
		}
		value = null;
		foreach (WeaponAudioDataBlock allBlock in GameDataBlockBase<WeaponAudioDataBlock>.GetAllBlocks())
		{
			Il2CppSystem.Collections.Generic.List<string>[] array = new Il2CppSystem.Collections.Generic.List<string>[3] { allBlock.eventOnSemiFire3D, allBlock.eventOnSyncedAutoFirePerShot3D, allBlock.eventOnSyncedBurstFirePerShot3D };
			foreach (Il2CppSystem.Collections.Generic.List<string> list in array)
			{
				if (list != null && list.Contains(name))
				{
					value = list;
					break;
				}
			}
			if (value != null)
			{
				break;
			}
		}
		ShotLists[name] = value;
		return value;
	}

	internal static void Frame(uint nowMs)
	{
		WorldStateSetter.KeepMusic();
		float unscaledTime = HawReplayFoundation.Frame.UnscaledTime;
		PieceGone.Clear();
		foreach (var (item, piece2) in Pieces)
		{
			try
			{
				if (piece2.RemoveAt >= 0f && unscaledTime >= piece2.RemoveAt)
				{
					piece2.Wanted = false;
					piece2.RemoveAt = -1f;
				}
				if (!piece2.Wanted)
				{
					if (Remove(piece2))
					{
						PieceGone.Add(item);
					}
				}
				else if (piece2.Kind == 32)
				{
					KeepSentry(piece2, nowMs, unscaledTime);
				}
				else
				{
					KeepMine(piece2, unscaledTime);
				}
			}
			catch (Exception ex)
			{
				Skipped.Note("a replayed " + ((piece2.Kind == 32) ? "sentry" : "mine") + " failed", ex.Message);
				piece2.Failed = true;
			}
		}
		foreach (var item2 in PieceGone)
		{
			Pieces.Remove(item2);
		}
		KeepFoam();
	}

	private static bool Remove(Piece piece)
	{
		if (piece.Asked && piece.Kind == 32 && piece.Sentry == null)
		{
			return false;
		}
		IReplicator replicator = ((piece.Sentry != null && !piece.Sentry.WasCollected) ? piece.Sentry.Replicator : ((piece.Mine != null && !piece.Mine.WasCollected) ? piece.Mine.Replicator : null));
		if (replicator != null)
		{
			Items.Despawn(replicator);
		}
		return true;
	}

	private static bool Waited(Piece piece, float now, string what)
	{
		piece.AskAt = now + 0.25f;
		if (piece.FirstAsk < 0f)
		{
			piece.FirstAsk = now;
		}
		if (now - piece.FirstAsk < 30f)
		{
			return false;
		}
		Skipped.Note("a replayed sentry could not be stood in " + 30f + " s", what);
		piece.Failed = true;
		return true;
	}

	private static void KeepSentry(Piece piece, uint nowMs, float now)
	{
		if (piece.Sentry != null && !piece.Sentry.WasCollected)
		{
			Transform transform = piece.Sentry.transform;
			if (Vec.SqrLength(transform.position - piece.At) > 0.0001f)
			{
				transform.position = piece.At;
			}
			if (now < piece.AimUntil)
			{
				piece.Sentry.UpdateRotation(hasTarget: true, targetIsTagged: false, piece.Aim);
			}
		}
		else
		{
			if (piece.Asked || piece.Failed || now < piece.AskAt)
			{
				return;
			}
			string text = piece.Gear ?? SentryLine(piece.Owner, nowMs) ?? StockSentry();
			if (text == null)
			{
				Skipped.Note("a replayed sentry could not be stood", "the recording names no sentry gear and the game lists none");
				piece.Failed = true;
				return;
			}
			GearIDRange gear = new GearIDRange(text);
			GearAssetReading gearAssetReading = HawReplayFoundation.Gear.Prepare(gear);
			if (gearAssetReading.Status != 0 || HawReplayFoundation.Gear.PrepareSentry().Status != 0)
			{
				Waited(piece, now, gearAssetReading.Detail);
				return;
			}
			PlayerAgent playerAgent = OwnerAgent(piece.Owner);
			if (playerAgent == null)
			{
				Waited(piece, now, "no player's class ammunition is readable");
				return;
			}
			AIG_CourseNode aIG_CourseNode = NodeNear(piece.At, piece.Rotation, piece.Owner);
			if (aIG_CourseNode == null)
			{
				Vector3 at = piece.At;
				Waited(piece, now, "no course node near " + at.ToString());
			}
			else
			{
				piece.Asked = true;
				HawReplayFoundation.Gear.SpawnSentry(gear, SentryMade(piece), piece.At, piece.Rotation, aIG_CourseNode, playerAgent, 1f, 1f);
			}
		}
	}

	private static ItemReplicationManager.delItemCallback SentryMade(Piece piece)
	{
		Piece piece2 = piece;
		return (Action<ISyncedItem, PlayerAgent>)delegate(ISyncedItem item, PlayerAgent _)
		{
			try
			{
				SentryGunInstance sentryGunInstance = item.TryCast<SentryGunInstance>();
				if (sentryGunInstance == null)
				{
					Plugin.Logger.ErrorOnce("The replay's sentry gear spawned something that is not a sentry.");
				}
				else
				{
					sentryGunInstance.enabled = false;
					if (sentryGunInstance.m_interactPickup != null)
					{
						HoldPoint.Disable(sentryGunInstance.m_interactPickup);
					}
					IWarpableObject warpableObject = sentryGunInstance.TryCast<IWarpableObject>();
					if (warpableObject != null)
					{
						Dimension.RemoveWarpable(warpableObject);
					}
					piece2.Sentry = sentryGunInstance;
					piece2.Bullets = -1L;
					if (!Pieces.ContainsKey((piece2.Kind, piece2.Key)))
					{
						Items.Despawn(sentryGunInstance.Replicator);
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("The replay's sentry could not be set up: " + ex.Message);
			}
		};
	}

	private static string? SentryLine(int owner, uint nowMs)
	{
		if (owner >= 0 && IsSentry(Recorded.LoadoutOf(owner), out string line))
		{
			return line;
		}
		ReplayHeader replayHeader = Replayer.Pending?.Header;
		System.Collections.Generic.List<PresenceLine> list = Replayer.Report?.Presence;
		if (list != null)
		{
			for (int num = list.Count - 1; num >= 0; num--)
			{
				if ((owner < 0 || list[num].Slot == owner) && list[num].Loadout != null && IsSentry(list[num].Loadout, out line))
				{
					return line;
				}
			}
		}
		if (replayHeader != null)
		{
			foreach (PlayerEntry player in replayHeader.Players)
			{
				if (IsSentry(player.Loadout, out line))
				{
					return line;
				}
			}
		}
		if (owner < 0)
		{
			return null;
		}
		return SentryLine(-1, nowMs);
	}

	private static string? StockSentry()
	{
		foreach (GearIDRange item in GearManager.GetAllGearForSlot(InventorySlot.GearClass))
		{
			if (item != null && item.GetCompID(eGearComponent.BaseItem) == 97)
			{
				return item.ToJSON().Replace("\n", " ");
			}
		}
		return null;
	}

	private static bool IsSentry(string loadout, out string line)
	{
		line = "";
		string[] array = loadout.Split('\n');
		if (array.Length <= 3)
		{
			return false;
		}
		line = array[3].Trim();
		if (line.Length > 0)
		{
			return new GearIDRange(line).GetCompID(eGearComponent.BaseItem) == 97;
		}
		return false;
	}

	private static PlayerAgent? OwnerAgent(int slot)
	{
		Il2CppSystem.Collections.Generic.List<PlayerAgent>.Enumerator enumerator = PlayerManager.PlayerAgentsInLevel.GetEnumerator();
		while (enumerator.MoveNext())
		{
			PlayerAgent current = enumerator.Current;
			if (current != null && HawReplayFoundation.Gear.SentryAmmoReady(current))
			{
				return current;
			}
		}
		return null;
	}

	private static AIG_CourseNode? NodeNear(Vector3 at, Quaternion rotation, int owner)
	{
		if (Dimension.TryGetCourseNodeFromPos(at, out var courseNode) && courseNode != null)
		{
			return courseNode;
		}
		Vector3[] array = new Vector3[4]
		{
			rotation * Vec.Forward,
			rotation * Vec.Up,
			rotation * Right,
			Vec.Up
		};
		float[] array2 = new float[3] { 0.25f, 0.5f, 1f };
		foreach (float num in array2)
		{
			Vector3[] array3 = array;
			foreach (Vector3 vector in array3)
			{
				if (Dimension.TryGetCourseNodeFromPos(at + vector * num, out courseNode) && courseNode != null)
				{
					return courseNode;
				}
				if (Dimension.TryGetCourseNodeFromPos(at - vector * num, out courseNode) && courseNode != null)
				{
					return courseNode;
				}
			}
		}
		return Players.Local?.CourseNode;
	}

	private static void KeepMine(Piece piece, float now)
	{
		if (piece.Mine != null && !piece.Mine.WasCollected)
		{
			if (!piece.LaserSet)
			{
				piece.LaserSet = true;
				LayLaser(piece.Mine);
			}
		}
		else
		{
			if (piece.Failed || now < piece.AskAt)
			{
				return;
			}
			ItemDataBlock block = GameDataBlockBase<ItemDataBlock>.GetBlock(piece.ItemId);
			if (block == null)
			{
				Skipped.Note("a replayed mine has no item block", piece.ItemId.ToString());
				piece.Failed = true;
				return;
			}
			AIG_CourseNode aIG_CourseNode = NodeNear(piece.At, piece.Rotation, piece.Owner);
			if (aIG_CourseNode == null)
			{
				piece.AskAt = now + 0.25f;
				return;
			}
			ItemSpawnRefusal refusal;
			MineDeployerInstance mineDeployerInstance = Items.Spawn(piece.ItemId, block.inventorySlot, null, ItemMode.Instance, piece.At, piece.Rotation, aIG_CourseNode, out refusal)?.Item?.TryCast<MineDeployerInstance>();
			if (mineDeployerInstance == null)
			{
				if (refusal == ItemSpawnRefusal.NotReady)
				{
					piece.AskAt = now + 0.25f;
					return;
				}
				Skipped.Note("a replayed mine could not be spawned", "item " + piece.ItemId + ": " + refusal);
				piece.Failed = true;
				return;
			}
			mineDeployerInstance.m_detectionEnabled = false;
			mineDeployerInstance.enabled = false;
			Interact_Timed interactPickup = mineDeployerInstance.m_interactPickup;
			if ((object)interactPickup != null && interactPickup != null)
			{
				HoldPoint.Disable(interactPickup);
			}
			piece.Mine = mineDeployerInstance;
			piece.LaserSet = false;
		}
	}

	private static void LayLaser(MineDeployerInstance mine)
	{
		MineDeployerInstance_Detect_Laser mineDeployerInstance_Detect_Laser = mine.m_detectionComp?.TryCast<MineDeployerInstance_Detect_Laser>();
		Transform transform = mineDeployerInstance_Detect_Laser?.m_lineRendererAlign;
		if (!(mineDeployerInstance_Detect_Laser == null) && !(transform == null))
		{
			float num = mineDeployerInstance_Detect_Laser.m_maxLineDistance;
			if (Physics.Raycast(transform.position, transform.forward, out var hitInfo, num, mineDeployerInstance_Detect_Laser.m_scanMask))
			{
				num = hitInfo.distance;
			}
			mineDeployerInstance_Detect_Laser.UpdateDetectionRange(num);
		}
	}

	private static void KeepFoam()
	{
		ProjectileManager current = ProjectileManager.Current;
		if (current == null || Blobs.Count == 0)
		{
			return;
		}
		BlobGone.Clear();
		Il2CppSystem.Collections.Generic.Dictionary<uint, GlueGunProjectile> glueGunProjectiles = current.m_glueGunProjectiles;
		bool flag = ++_foamPasses % 30 == 0;
		foreach (var (num2, blob2) in Blobs)
		{
			try
			{
				if ((blob2.Phase == 0L && blob2.Flown) || (blob2.Phase == 1 && blob2.Live && blob2.Volume == blob2.ShownVolume && !flag))
				{
					continue;
				}
				bool flag2 = glueGunProjectiles?.ContainsKey(num2) ?? false;
				switch (blob2.Phase)
				{
				case 0uL:
					if (!flag2 && !blob2.Flown)
					{
						blob2.Flown = true;
						ProjectileManager.pFireGlue pFireGlue = default(ProjectileManager.pFireGlue);
						pFireGlue.syncID = num2;
						pFireGlue.position = blob2.At;
						pFireGlue.velocity = blob2.Velocity;
						pFireGlue.expandVolume = blob2.Expand;
						pFireGlue.glueStrengthMultiplier = blob2.Strength;
						pFireGlue.allowSplat = blob2.Splat;
						ProjectileManager.pFireGlue data = pFireGlue;
						PlayerAgent playerAgent = OwnerAgentOrAny(blob2.Owner);
						if (!(playerAgent == null))
						{
							data.owner.Set(playerAgent);
							current.DoFireGlue(data);
						}
					}
					break;
				case 1uL:
					if (!flag2 || !blob2.Live)
					{
						current.DoSpawnGlueStatic(new ProjectileManager.pSpawnGlueOnStatic
						{
							syncID = num2,
							position = blob2.At,
							volumeDesc = new GlueVolumeDesc
							{
								volume = blob2.Volume,
								expandVolume = blob2.Expand,
								currentScale = blob2.Scale
							}
						});
						blob2.Live = true;
						blob2.ShownVolume = blob2.Volume;
						blob2.ShownExpand = blob2.Expand;
					}
					else if (blob2.Volume < blob2.ShownVolume)
					{
						current.DoDestroyGlue(new ProjectileManager.pDestroyGlue
						{
							syncID = num2
						});
						blob2.Live = false;
					}
					else if (blob2.Volume > blob2.ShownVolume)
					{
						glueGunProjectiles[num2]?.SyncIncomingMerge(blob2.Volume - blob2.ShownVolume, Mathf.Max(0f, blob2.Expand - blob2.ShownExpand));
						blob2.ShownVolume = blob2.Volume;
						blob2.ShownExpand = blob2.Expand;
					}
					break;
				default:
					if (flag2)
					{
						current.DoDestroyGlue(new ProjectileManager.pDestroyGlue
						{
							syncID = num2
						});
					}
					BlobGone.Add(num2);
					break;
				}
			}
			catch (Exception ex)
			{
				Skipped.Note("a replayed foam blob failed", ex.Message);
				BlobGone.Add(num2);
			}
		}
		foreach (uint item in BlobGone)
		{
			Blobs.Remove(item);
		}
	}

	internal static void World(WorldState state)
	{
		try
		{
			KeepThrown(state);
		}
		catch (Exception ex)
		{
			Skipped.Note("a replayed thrown item failed", ex.Message);
		}
		try
		{
			KeepLights(state);
		}
		catch (Exception ex2)
		{
			Plugin.Logger.ErrorOnce("The recorded zone lights could not be shown: " + ex2.Message);
		}
		try
		{
			KeepAmmo(state);
		}
		catch (Exception ex3)
		{
			Plugin.Logger.ErrorOnce("A replayed sentry's ammunition could not be shown: " + ex3.Message);
		}
	}

	private static void KeepAmmo(WorldState state)
	{
		foreach (Piece value2 in Pieces.Values)
		{
			if (value2.Kind != 32 || value2.Sentry == null || value2.Sentry.WasCollected)
			{
				continue;
			}
			if (!state.Extras.TryGetValue((Kind: (ushort)93, Key: value2.Key), out byte[] value))
			{
				if (value2.Bullets == -1)
				{
					value2.Bullets = -2L;
					value2.Sentry.Ammo = value2.Sentry.Ammo;
				}
				continue;
			}
			PayloadReader payloadReader = PayloadReader.Over(value);
			payloadReader.U();
			long num = (long)payloadReader.U();
			if (num != value2.Bullets)
			{
				value2.Bullets = num;
				value2.Sentry.Ammo = (float)num * value2.Sentry.CostOfBullet;
			}
		}
	}

	private static void KeepLights(WorldState state)
	{
		if (!state.Extras.TryGetValue((Kind: (ushort)66, Key: 0uL), out byte[] value) || value == _lights)
		{
			return;
		}
		bool num = _lights != null && value.AsSpan().SequenceEqual(_lights);
		_lights = value;
		if (!num)
		{
			ZoneLightMap zoneLightMap = ReplayExtras.Lights(state);
			if (zoneLightMap != null)
			{
				WorldStates.ZoneLights(zoneLightMap.Modes, _lightsInstant);
			}
			_lightsInstant = false;
		}
	}

	private static void KeepThrown(WorldState state)
	{
		foreach (Flying value3 in Thrown.Values)
		{
			value3.Seen = false;
		}
		float unscaledTime = HawReplayFoundation.Frame.UnscaledTime;
		ulong key;
		foreach (ThrownState item2 in ReplayExtras.ThrownNow(state))
		{
			if (!Thrown.TryGetValue(item2.Key, out Flying value))
			{
				value = (Thrown[item2.Key] = new Flying());
			}
			value.Seen = true;
			if ((!value.Made && !MakeThrown(value, item2, unscaledTime)) || value.Body == null || value.Body.WasCollected)
			{
				continue;
			}
			Vector3 vector = new Vector3(item2.X, item2.Y, item2.Z);
			Transform? place = value.Place;
			Vector3 position = place.position;
			place.position = ((Vec.SqrLength(position - vector) > 9f) ? vector : Vector3.Lerp(position, vector, 1f - Mathf.Exp((0f - HawReplayFoundation.Frame.UnscaledDeltaTime) / 0.06f)));
			if (value.Glow != null && !value.Glow.WasCollected && value.Glow.m_state == eFadeState.One)
			{
				value.Glow.m_progression = 1f;
			}
			if (value.Repeller == null || value.Repeller.WasCollected)
			{
				continue;
			}
			key = item2.Extra & 0xF;
			bool flag = ((key - 2 <= 1) ? true : false);
			bool flag2 = flag;
			eFogRepellerSphereState currentState = value.Repeller.CurrentState;
			flag = (uint)((int)currentState - 2) <= (uint)eFogRepellerSphereState.Initialize;
			bool flag3 = flag;
			if (flag2)
			{
				float num = (float)(item2.Extra >> 4) / 10f;
				if (num > 0f)
				{
					value.Repeller.Range = num;
				}
				value.Repeller.InfiniteDuration = true;
				if (!flag3)
				{
					value.Repeller.StartRepelling();
				}
			}
			else if (flag3)
			{
				value.Repeller.StopRepelling();
			}
		}
		ThrownGone.Clear();
		foreach (System.Collections.Generic.KeyValuePair<ulong, Flying> item3 in Thrown)
		{
			item3.Deconstruct(out key, out var value2);
			ulong item = key;
			Flying flying2 = value2;
			if (!flying2.Seen)
			{
				if (flying2.Replicator != null && !flying2.Replicator.WasCollected && flying2.Body != null && !flying2.Body.WasCollected)
				{
					Items.Despawn(flying2.Replicator);
				}
				ThrownGone.Add(item);
			}
		}
		foreach (ulong item4 in ThrownGone)
		{
			Thrown.Remove(item4);
		}
	}

	private static bool MakeThrown(Flying flying, ThrownState thrown, float now)
	{
		if (flying.Failed || now < flying.AskAt)
		{
			return false;
		}
		ItemDataBlock block = GameDataBlockBase<ItemDataBlock>.GetBlock(thrown.ItemId);
		Vector3 vector = new Vector3(thrown.X, thrown.Y, thrown.Z);
		if (block == null || !Dimension.TryGetCourseNodeFromPos(vector, out var courseNode) || courseNode == null)
		{
			if (block == null)
			{
				flying.Failed = true;
				Skipped.Note("a replayed thrown item has no item block", thrown.ItemId.ToString());
			}
			else
			{
				flying.AskAt = now + 0.25f;
			}
			return false;
		}
		ItemSpawnRefusal refusal;
		ItemReplicator itemReplicator = Items.Spawn(thrown.ItemId, block.inventorySlot, null, ItemMode.Instance, vector, Vec.Identity, courseNode, out refusal);
		Item item = itemReplicator?.Item?.TryCast<Item>();
		if (item == null)
		{
			if (refusal == ItemSpawnRefusal.NotReady)
			{
				if (flying.FirstAsk < 0f)
				{
					flying.FirstAsk = now;
				}
				if (now - flying.FirstAsk < 30f)
				{
					flying.AskAt = now + 0.25f;
					return false;
				}
			}
			flying.Failed = true;
			Skipped.Note("a replayed thrown item could not be spawned", "item " + thrown.ItemId + ": " + refusal);
			return false;
		}
		flying.Made = true;
		flying.Replicator = itemReplicator.TryCast<IReplicator>();
		flying.Body = item.gameObject;
		flying.Place = item.transform;
		foreach (Rigidbody componentsInChild in item.GetComponentsInChildren<Rigidbody>(includeInactive: true))
		{
			componentsInChild.isKinematic = true;
		}
		foreach (Collider componentsInChild2 in item.GetComponentsInChildren<Collider>(includeInactive: true))
		{
			componentsInChild2.enabled = false;
		}
		GrenadeBase grenadeBase = item.TryCast<GrenadeBase>();
		if (grenadeBase != null)
		{
			grenadeBase.enabled = false;
		}
		flying.Repeller = item.TryCast<FogRepellerInstance>()?.m_repellerSphere;
		flying.Glow = item.TryCast<GlowstickInstance>();
		return true;
	}

	private static PlayerAgent? OwnerAgentOrAny(int slot)
	{
		return Players.Local;
	}

	internal static void Clear()
	{
		Pieces.Clear();
		Blobs.Clear();
		Thrown.Clear();
		_lights = null;
		_lightsInstant = true;
	}
}
