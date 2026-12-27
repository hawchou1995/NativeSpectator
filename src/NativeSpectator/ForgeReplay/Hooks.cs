using System;
using System.Collections.Generic;
using Agents;
using ChainedPuzzles;
using Enemies;
using HawReplayFoundation;
using HawReplayUI;
using GameData;
using Gear;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeReplay;

internal static class Hooks
{
	[HarmonyPatch]
	private static class OwnDamage
	{
		[HarmonyPatch(typeof(Dam_EnemyDamageLimb), "BulletDamage")]
		[HarmonyPrefix]
		private static void Bullet(Dam_EnemyDamageLimb __instance, float dam, Agent sourceAgent, Vector3 position, Vector3 direction, bool allowDirectionalBonus, float precisionMulti, uint gearCategoryId)
		{
			Own(__instance, 0uL, dam, sourceAgent, precisionMulti, position, direction, allowDirectionalBonus, gearCategoryId, 1f, 1f);
		}

		[HarmonyPatch(typeof(Dam_EnemyDamageLimb), "MeleeDamage")]
		[HarmonyPrefix]
		private static void Melee(Dam_EnemyDamageLimb __instance, float dam, Agent sourceAgent, Vector3 position, Vector3 direction, float precisionMulti, float backstabberMulti, float sleeperMulti, uint gearCategoryId)
		{
			Own(__instance, 1uL, dam, sourceAgent, precisionMulti, position, direction, directional: true, gearCategoryId, backstabberMulti, sleeperMulti);
		}

		private static void Own(Dam_EnemyDamageLimb limb, ulong kind, float amount, Agent? source, float precision, Vector3 position, Vector3 direction, bool directional, uint gear, float backstabber, float sleeper)
		{
			if (!Rec.On || HawReplayFoundation.Session.IsHost)
			{
				return;
			}
			try
			{
				PlayerAgent playerAgent = source?.TryCast<PlayerAgent>();
				Dam_EnemyDamageBase @base = limb.m_base;
				if (playerAgent == null || !playerAgent.IsLocallyOwned || @base == null)
				{
					return;
				}
				float num = (directional ? limb.ApplyDamageFromBehindBonus(1f, position, direction) : 1f);
				bool behind = num > 1.001f;
				float num2 = limb.TestDamageModifiers(amount, precision);
				if (directional)
				{
					num2 = ((backstabber == 1f) ? (num2 * num) : limb.ApplyDamageFromBehindBonus(num2, position, direction, backstabber));
				}
				if (sleeper != 1f)
				{
					EnemyAgent owner = @base.Owner;
					if ((object)owner != null && owner.Locomotion?.CurrentStateEnum == ES_StateEnum.Hibernate)
					{
						num2 *= sleeper;
					}
				}
				EnemyDamage(@base, kind, num2, (ulong)playerAgent.PlayerSlotIndex, limb.m_limbID, settled: false, 0f, lethal: false, 0f, behind, gear, Vector3.Distance(playerAgent.transform.position, position));
			}
			catch (System.Exception error)
			{
				Rec.Fail("enemy-hurt", error);
			}
		}
	}

	[HarmonyPatch]
	private static class ShotHeavy
	{
		[HarmonyPatch(typeof(MWS_AttackHeavy), "Enter")]
		[HarmonyPostfix]
		private static void Heavy(MWS_AttackHeavy __instance)
		{
			Melee.Swing(__instance.m_weapon.Owner, 1uL);
		}
	}

	[HarmonyPatch]
	internal static class Melee
	{
		private static PlayerAgent? _pressed;

		[HarmonyPatch(typeof(MWS_AttackLight), "Enter")]
		[HarmonyPostfix]
		private static void Light(MWS_AttackLight __instance)
		{
			if (Rec.On)
			{
				_pressed = __instance.m_weapon.Owner;
			}
		}

		internal static void Settle()
		{
			PlayerAgent pressed = _pressed;
			if (pressed == null)
			{
				return;
			}
			try
			{
				MWS_Base mWS_Base = (pressed.WasCollected ? null : pressed.Inventory?.WieldedItem?.TryCast<MeleeWeaponFirstPerson>()?.CurrentState);
				if (mWS_Base == null)
				{
					_pressed = null;
				}
				else if (mWS_Base.TryCast<MWS_ChargeUp>() != null)
				{
					_pressed = null;
					NoteCharge(pressed, charging: true);
				}
				else if (mWS_Base.TryCast<MWS_AttackHeavy>() != null)
				{
					_pressed = null;
				}
				else if (mWS_Base.TryCast<MWS_AttackLight>() == null || !InputLease.Held(InputAction.Fire))
				{
					_pressed = null;
					Swing(pressed, 0uL);
				}
			}
			catch (System.Exception error)
			{
				_pressed = null;
				Rec.Fail("melee", error);
			}
		}

		internal static void Reset()
		{
			_pressed = null;
		}

		internal static void Swing(PlayerAgent? owner, ulong kind)
		{
			if (owner == null || !Rec.On)
			{
				return;
			}
			try
			{
				Rec.Begin().U((ulong)owner.PlayerSlotIndex).U(kind)
					.U(1uL);
				Rec.Emit(12);
			}
			catch (System.Exception error)
			{
				Rec.Fail("melee", error);
			}
		}
	}

	[HarmonyPatch]
	private static class SecurityDoor
	{
		[HarmonyPatch(typeof(LG_SecurityDoor), "OnSyncDoorStatusChange")]
		[HarmonyPostfix]
		private static void Changed(LG_SecurityDoor __instance, pDoorState state)
		{
			try
			{
				DoorState(__instance, Rec.Key(__instance), state, 0f);
			}
			catch (System.Exception error)
			{
				Rec.Fail("door", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Scan
	{
		[HarmonyPatch(typeof(CP_Bioscan_Core), "OnSyncStateChange")]
		[HarmonyPostfix]
		private static void Changed(CP_Bioscan_Core __instance, eBioscanStatus status, float progress, Il2CppSystem.Collections.Generic.List<PlayerAgent> playersInScan, int playersMax)
		{
			try
			{
				ulong num = 0uL;
				if (playersInScan != null)
				{
					Il2CppSystem.Collections.Generic.List<PlayerAgent>.Enumerator enumerator = playersInScan.GetEnumerator();
					while (enumerator.MoveNext())
					{
						PlayerAgent current = enumerator.Current;
						if (current != null)
						{
							num |= (ulong)(1L << (current.PlayerSlotIndex & 3));
						}
					}
				}
				ulong extra = (uint)Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f) | (num << 8) | ((ulong)(uint)System.Math.Clamp(playersMax, 0, 15) << 12);
				World(21, __instance, Rec.Key(__instance), (ulong)(int)status, extra);
			}
			catch (System.Exception error)
			{
				Rec.Fail("scan", error);
			}
		}
	}

	[HarmonyPatch]
	private static class WaveStart
	{
		[HarmonyPatch(typeof(SurvivalWave), "StartWave")]
		[HarmonyPostfix]
		private static void Started(SurvivalWave __instance)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Rec.Begin().U(1uL).U(WaveId(__instance))
					.U((__instance.m_settings == null) ? 0 : __instance.m_settings.persistentID)
					.U(__instance.m_populationDataID)
					.U((ulong)(int)__instance.m_spawnType);
				Rec.Emit(23);
			}
			catch (System.Exception error)
			{
				Rec.Fail("wave", error);
			}
		}
	}

	[HarmonyPatch]
	private static class ChatMessage
	{
		[HarmonyPatch(typeof(PlayerChatManager), "PostChatMessageLocaly")]
		[HarmonyPostfix]
		private static void Posted(SNet_Player fromPlayer, string message)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Rec.Begin().U((ulong)((fromPlayer == null) ? 255 : fromPlayer.PlayerSlotIndex())).Text(message);
				Rec.Emit(29);
			}
			catch (System.Exception error)
			{
				Rec.Fail("chat", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Interact
	{
		[HarmonyPatch(typeof(PlayerSync), "SendGenericInteract")]
		[HarmonyPrefix]
		private static void Local(PlayerSync __instance, pGenericInteractAnimation.TypeEnum type)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot(__instance.m_agent), (ulong)(int)type);
			}
			catch (System.Exception error)
			{
				Rec.Fail("interact", error);
			}
		}

		[HarmonyPatch(typeof(PlayerInventorySynced), "SyncGenericInteract")]
		[HarmonyPrefix]
		private static void Remote(PlayerInventorySynced __instance, pGenericInteractAnimation.TypeEnum type)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot(__instance.Owner), (ulong)(int)type);
			}
			catch (System.Exception error)
			{
				Rec.Fail("interact", error);
			}
		}

		private static void Write(ulong slot, ulong type)
		{
			if (!Repeated(LastInteract, slot, type))
			{
				Rec.Begin().U(slot).U(type);
				Rec.Emit(30);
			}
		}
	}

	[HarmonyPatch]
	private static class Throw
	{
		[HarmonyPatch(typeof(PlayerSync), "SendThrowStatus")]
		[HarmonyPrefix]
		private static void Local(PlayerSync __instance, pPlayerThrowStatus.StatusEnum status)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot(__instance.m_agent), (ulong)status);
			}
			catch (System.Exception error)
			{
				Rec.Fail("throw", error);
			}
		}

		[HarmonyPatch(typeof(PlayerInventorySynced), "SyncThrowState")]
		[HarmonyPrefix]
		private static void Remote(PlayerInventorySynced __instance, pPlayerThrowStatus.StatusEnum status)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot(__instance.Owner), (ulong)status);
			}
			catch (System.Exception error)
			{
				Rec.Fail("throw", error);
			}
		}

		private static void Write(ulong slot, ulong status)
		{
			if (!Repeated(LastThrow, slot, status))
			{
				Rec.Begin().U(slot).U(status);
				Rec.Emit(31);
			}
		}
	}

	private static class Sentry
	{
		private static readonly System.Collections.Generic.Dictionary<ulong, ulong> Shown = new System.Collections.Generic.Dictionary<ulong, ulong>();

		internal static void Placed(SentryGunInstance __instance)
		{
			try
			{
				Deployed(32, __instance, Rec.Key(__instance), 0uL, 0uL, __instance.GearIDRange);
				Ammo(__instance);
			}
			catch (System.Exception error)
			{
				Rec.Fail("sentry", error);
			}
		}

		private static void Ammo(SentryGunInstance sentry)
		{
			float costOfBullet = sentry.CostOfBullet;
			ulong num = ((costOfBullet > 0f) ? Pack(sentry.Ammo / costOfBullet, 1f) : 0);
			ulong num2 = Rec.Key(sentry);
			if (!Shown.TryGetValue(num2, out var value) || value != num)
			{
				Shown[num2] = num;
				Rec.Begin().U(num2).U(num);
				Rec.EmitState(93, num2, 0, 0);
			}
		}

		internal static void Reset()
		{
			Shown.Clear();
		}

		internal static void Removed(SentryGunInstance __instance)
		{
			try
			{
				Deployed(32, __instance, Rec.Key(__instance), 1uL, 0uL, __instance.GearIDRange);
			}
			catch (System.Exception error)
			{
				Rec.Fail("sentry", error);
			}
		}

		internal static void Fired(SentryGunInstance_Firing_Bullets __instance)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				GameObject gameObject = __instance.gameObject;
				Transform transform = gameObject.transform;
				Vector3 position = transform.position;
				SentryGunInstance componentInParent = __instance.GetComponentInParent<SentryGunInstance>();
				Transform muzzleAlign = __instance.MuzzleAlign;
				Vector3 vector = ((muzzleAlign != null) ? muzzleAlign.forward : transform.forward);
				WeaponAudioDataBlock audioData = __instance.m_audioData;
				Rec.Begin().U(Rec.Key(gameObject)).Pos(position.x, position.y, position.z)
					.U((componentInParent == null) ? 0 : Rec.Key(componentInParent))
					.Pos(vector.x, vector.y, vector.z)
					.U((audioData == null) ? 0 : audioData.persistentID)
					.U((ulong)__instance.m_fireMode);
				Rec.Emit(33);
				if (componentInParent != null)
				{
					Ammo(componentInParent);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("sentry-shot", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Mine
	{
		private const uint ExplosionHurtMs = 500u;

		private static ulong _exploder = 255uL;

		private static uint _explodedAt;

		internal static void Reset()
		{
			_exploder = 255uL;
			_explodedAt = 0u;
		}

		internal static ulong LastExploder()
		{
			if (PlayerRecorder.Now - _explodedAt > 500)
			{
				return 255uL;
			}
			return _exploder;
		}

		internal static void Placed(MineDeployerInstance __instance)
		{
			State(__instance, 0uL);
		}

		[HarmonyPatch(typeof(MineDeployerInstance), "SyncedTrigger")]
		[HarmonyPostfix]
		private static void Triggered(MineDeployerInstance __instance)
		{
			State(__instance, 1uL);
		}

		internal static void PickedUp(MineDeployerInstance __instance)
		{
			State(__instance, 2uL);
		}

		private static void State(MineDeployerInstance mine, ulong state)
		{
			try
			{
				Deployed(34, mine, Rec.Key(mine), state, (mine.ItemDataBlock == null) ? 0 : mine.ItemDataBlock.persistentID);
			}
			catch (System.Exception error)
			{
				Rec.Fail("mine", error);
			}
		}

		[HarmonyPatch(typeof(MineDeployerInstance_Detonate_Explosive), "DoExplode")]
		[HarmonyPrefix]
		private static void Exploded(MineDeployerInstance_Detonate_Explosive __instance)
		{
			if (Rec.On)
			{
				try
				{
					MineDeployerInstance componentInParent = __instance.GetComponentInParent<MineDeployerInstance>();
					ulong num = ((componentInParent == null) ? 0 : OwnerExtra(componentInParent));
					_exploder = ((num == 0L) ? 255 : (num - 1));
					_explodedAt = PlayerRecorder.Now;
				}
				catch (System.Exception error)
				{
					Rec.Fail("explosion", error);
				}
			}
			if (__instance == null || !Rec.On)
			{
				return;
			}
			try
			{
				Vector3 position = __instance.transform.position;
				Rec.Begin().U(0uL).Pos(position.x, position.y, position.z)
					.U(Pack(__instance.m_damageMax, 10f))
					.U(Pack(__instance.m_damageMin, 10f))
					.U(Pack(__instance.m_distanceMin, 10f))
					.U(Pack(__instance.m_distanceMax, 10f));
				Rec.Emit(35);
			}
			catch (System.Exception error2)
			{
				Rec.Fail("explosion", error2);
			}
		}

		[HarmonyPatch(typeof(MineDeployerInstance_Detonate_Glue), "DoExplode")]
		[HarmonyPrefix]
		private static void Foamed(MineDeployerInstance_Detonate_Glue __instance)
		{
			Boom(__instance.gameObject, 1uL);
		}

		private static void Boom(GameObject? thing, ulong kind)
		{
			if (thing == null || !Rec.On)
			{
				return;
			}
			try
			{
				Vector3 position = thing.transform.position;
				Rec.Begin().U(kind).Pos(position.x, position.y, position.z);
				Rec.Emit(35);
			}
			catch (System.Exception error)
			{
				Rec.Fail("explosion", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Tongue
	{
		[HarmonyPatch(typeof(MovingEnemyTentacleBase), "Attack", new System.Type[]
		{
			typeof(Agent),
			typeof(Il2CppSystem.Action)
		})]
		[HarmonyPostfix]
		private static void AtAgent(MovingEnemyTentacleBase __instance)
		{
			Launched(__instance);
		}

		[HarmonyPatch(typeof(MovingEnemyTentacleBase), "Attack", new System.Type[]
		{
			typeof(Vector3),
			typeof(Il2CppSystem.Action)
		})]
		[HarmonyPostfix]
		private static void AtPlace(MovingEnemyTentacleBase __instance)
		{
			Launched(__instance);
		}

		private static void Launched(MovingEnemyTentacleBase tentacle)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				EnemyAgent owner = tentacle.m_owner;
				int num = EnemyRecorder.Entity(owner);
				if (num < 0)
				{
					return;
				}
				Il2CppArrayBase<MovingEnemyTentacleBase> componentsInChildren = owner.GetComponentsInChildren<MovingEnemyTentacleBase>(includeInactive: true);
				int num2 = 0;
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					if (componentsInChildren[i].Pointer == tentacle.Pointer)
					{
						num2 = i;
						break;
					}
				}
				PlayerAgent playerTarget = tentacle.PlayerTarget;
				Vector3 vector = Reach(tentacle, playerTarget);
				Rec.Begin().U((ulong)num).U(2uL)
					.Pos(vector.x, vector.y, vector.z)
					.U((playerTarget == null) ? 0 : ((ulong)playerTarget.PlayerSlotIndex + 1uL))
					.U((ulong)num2);
				Rec.Emit(36);
			}
			catch (System.Exception error)
			{
				Rec.Fail("tongue", error);
			}
		}

		[HarmonyPatch(typeof(MovingEnemyTentacleBase), "OnAttackIsOut")]
		[HarmonyPostfix]
		private static void Out(MovingEnemyTentacleBase __instance)
		{
			Phase(__instance, 0uL);
		}

		[HarmonyPatch(typeof(MovingEnemyTentacleBase), "AttackIn")]
		[HarmonyPostfix]
		private static void In(MovingEnemyTentacleBase __instance)
		{
			Phase(__instance, 1uL);
		}

		private static void Phase(MovingEnemyTentacleBase tentacle, ulong phase)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(tentacle.m_owner);
				if (num >= 0)
				{
					PlayerAgent playerTarget = tentacle.PlayerTarget;
					Vector3 vector = Reach(tentacle, playerTarget);
					Rec.Begin().U((ulong)num).U(phase)
						.Pos(vector.x, vector.y, vector.z)
						.U((playerTarget == null) ? 0 : ((ulong)playerTarget.PlayerSlotIndex + 1uL));
					Rec.Emit(36);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("tongue", error);
			}
		}

		private static Vector3 Reach(MovingEnemyTentacleBase tentacle, PlayerAgent? target)
		{
			if (!tentacle.m_hasStaticTargetPos)
			{
				if (!(target != null))
				{
					return tentacle.transform.position;
				}
				return target.Position;
			}
			return tentacle.m_staticTargetPos;
		}
	}

	[HarmonyPatch]
	internal static class Projectiles
	{
		private static readonly System.Collections.Generic.Dictionary<int, (Vector3 At, ulong Type)> Flying = new System.Collections.Generic.Dictionary<int, (Vector3, ulong)>();

		private static readonly System.Collections.Generic.HashSet<int> Stopped = new System.Collections.Generic.HashSet<int>();

		private static readonly System.Collections.Generic.HashSet<int> Now = new System.Collections.Generic.HashSet<int>();

		private static readonly System.Collections.Generic.List<int> Ended = new System.Collections.Generic.List<int>();

		private const float StillMetres = 0.01f;

		internal static void Reset()
		{
			Flying.Clear();
			Stopped.Clear();
			Now.Clear();
			Ended.Clear();
		}

		internal static void Sample()
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				ProjectileManager current = ProjectileManager.Current;
				Il2CppSystem.Collections.Generic.List<ProjectileTargeting> list = ((current == null) ? null : current.m_projectiles);
				if ((list == null || list.Count == 0) && Flying.Count == 0 && Stopped.Count == 0)
				{
					return;
				}
				Now.Clear();
				if (list != null)
				{
					for (int i = 0; i < list.Count; i++)
					{
						ProjectileTargeting projectileTargeting = list[i];
						if (projectileTargeting == null)
						{
							continue;
						}
						int instanceID = projectileTargeting.GetInstanceID();
						Now.Add(instanceID);
						if (Stopped.Contains(instanceID))
						{
							continue;
						}
						Transform transform = projectileTargeting.transform;
						Vector3 position = transform.position;
						Vector3 forward = transform.forward;
						(Vector3, ulong) value;
						bool flag = Flying.TryGetValue(instanceID, out value);
						if (flag && (!projectileTargeting.m_active || Vec.SqrLength(position - value.Item1) < 0.0001f))
						{
							Stopped.Add(instanceID);
							End(instanceID, position);
							continue;
						}
						if (!flag)
						{
							value = (position, TypeOf(current, projectileTargeting));
						}
						Flying[instanceID] = (position, value.Item2);
						Rec.Begin().U(3uL).U(Rec.Key(instanceID))
							.Pos(position.x, position.y, position.z)
							.U(value.Item2)
							.Pos(forward.x, forward.y, forward.z);
						Rec.Emit(37);
					}
				}
				Ended.Clear();
				foreach (int key in Flying.Keys)
				{
					if (!Now.Contains(key))
					{
						Ended.Add(key);
					}
				}
				foreach (int item in Ended)
				{
					End(item, Flying[item].At);
				}
				Stopped.RemoveWhere((int id) => !Now.Contains(id));
			}
			catch (System.Exception error)
			{
				Rec.Fail("projectile-flight", error);
			}
		}

		private static void End(int id, Vector3 p)
		{
			Flying.Remove(id);
			Rec.Begin().U(4uL).U(Rec.Key(id))
				.Pos(p.x, p.y, p.z);
			Rec.Emit(37);
		}

		private static ulong TypeOf(ProjectileManager manager, ProjectileTargeting projectile)
		{
			Il2CppReferenceArray<GameObject> projectilePrefabs = manager.m_projectilePrefabs;
			string name = projectile.gameObject.name;
			if (projectilePrefabs == null)
			{
				return 0uL;
			}
			for (int i = 0; i < projectilePrefabs.Length; i++)
			{
				if (projectilePrefabs[i] != null && name.StartsWith(projectilePrefabs[i].name + "(", System.StringComparison.Ordinal))
				{
					return (ulong)i + 1uL;
				}
			}
			return 0uL;
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoFireTargeting")]
		[HarmonyPostfix]
		private static void Targeting(ProjectileManager.pFireTargeting data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Vector3 position = data.position;
				Vector3 forward = data.forward;
				Agent comp;
				PlayerAgent playerAgent = ((!data.target.TryGet(out comp)) ? null : comp?.TryCast<PlayerAgent>());
				Rec.Begin().U(0uL).U(0uL)
					.Pos(position.x, position.y, position.z)
					.U((ulong)System.Math.Max(0, data.burstSize))
					.U((ulong)(int)data.type)
					.Pos(forward.x, forward.y, forward.z)
					.U((playerAgent == null) ? 0 : ((ulong)playerAgent.PlayerSlotIndex + 1uL));
				Rec.Emit(37);
			}
			catch (System.Exception error)
			{
				Rec.Fail("projectile", error);
			}
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoFireGlue")]
		[HarmonyPostfix]
		private static void Glue(ProjectileManager.pFireGlue data)
		{
			Emit(1uL, data.syncID, data.position);
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Foam(data.syncID, 0uL, data.position, default(GlueVolumeDesc), data.velocity, data.expandVolume, data.glueStrengthMultiplier, data.allowSplat, (data.owner.TryGet(out var comp) && comp != null) ? ((ulong)comp.PlayerSlotIndex + 1uL) : 0);
			}
			catch (System.Exception error)
			{
				Rec.Fail("foam", error);
			}
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoSpawnGlueStatic")]
		[HarmonyPostfix]
		private static void LandedStatic(ProjectileManager.pSpawnGlueOnStatic data)
		{
			Landed(data.syncID, data.volumeDesc);
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoSpawnGlueOnEnemyAgent")]
		[HarmonyPostfix]
		private static void LandedEnemy(ProjectileManager.pSpawnGlueOnEnemyAgent data)
		{
			Landed(data.syncID, data.volumeDesc);
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoSpawnGlueOnStaticEnemy")]
		[HarmonyPostfix]
		private static void LandedStaticEnemy(ProjectileManager.pSpawnGlueOnStaticEnemy data)
		{
			Landed(data.syncID, data.volumeDesc);
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoSpawnGlueOnDoor")]
		[HarmonyPostfix]
		private static void LandedDoor(ProjectileManager.pSpawnGlueOnDoor data)
		{
			Landed(data.syncID, data.volumeDesc);
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoMergeGlue")]
		[HarmonyPostfix]
		private static void Merged(ProjectileManager.pMergeGlue data)
		{
			if (data.mergeToNothing || !Rec.On || !Live(data.mergeTargetSyncID, out GlueGunProjectile glue))
			{
				return;
			}
			try
			{
				Foam(data.mergeTargetSyncID, 1uL, glue.transform.position, glue.m_volumeDesc, Vec.Zero, 0f, 0f, splat: false, 0uL);
			}
			catch (System.Exception error)
			{
				Rec.Fail("foam", error);
			}
		}

		private static void Landed(uint id, GlueVolumeDesc volume)
		{
			if (!Rec.On || !Live(id, out GlueGunProjectile glue))
			{
				return;
			}
			try
			{
				Foam(id, 1uL, glue.transform.position, volume, Vec.Zero, 0f, 0f, splat: false, 0uL);
			}
			catch (System.Exception error)
			{
				Rec.Fail("foam", error);
			}
		}

		private static bool Live(uint id, out GlueGunProjectile glue)
		{
			glue = null;
			Il2CppSystem.Collections.Generic.Dictionary<uint, GlueGunProjectile> dictionary = ProjectileManager.Current?.m_glueGunProjectiles;
			if (dictionary == null || !dictionary.ContainsKey(id))
			{
				return false;
			}
			glue = dictionary[id];
			return glue != null;
		}

		private static void Foam(uint id, ulong phase, Vector3 p, GlueVolumeDesc volume, Vector3 velocity, float expand, float strength, bool splat, ulong owner)
		{
			ulong num = id;
			bool flag = phase == 0;
			Rec.Begin().U(num).U(phase)
				.U(Pack(volume.volume, 1000f))
				.Pos(p.x, p.y, p.z)
				.Pos(velocity.x, velocity.y, velocity.z)
				.U(Pack(flag ? Mathf.Max(0f, expand) : volume.expandVolume, 1000f))
				.U(Pack(volume.currentScale, 1000f))
				.U(Pack(strength, 1000f))
				.U((ulong)(splat ? 1 : 0))
				.U(owner);
			Rec.EmitState(61, num, 0, 0);
		}

		[HarmonyPatch(typeof(ProjectileManager), "DoDestroyGlue")]
		[HarmonyPostfix]
		private static void GlueGone(ProjectileManager.pDestroyGlue data)
		{
			Emit(2uL, data.syncID, Vec.Zero);
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Foam(data.syncID, 2uL, Vec.Zero, default(GlueVolumeDesc), Vec.Zero, 0f, 0f, splat: false, 0uL);
			}
			catch (System.Exception error)
			{
				Rec.Fail("foam", error);
			}
		}

		private static void Emit(ulong kind, ulong id, Vector3 p)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Rec.Begin().U(kind).U(id)
					.Pos(p.x, p.y, p.z);
				Rec.Emit(37);
			}
			catch (System.Exception error)
			{
				Rec.Fail("projectile", error);
			}
		}
	}

	private static class Scream
	{
		internal static void Screamed(ES_Scream state)
		{
			Emit(state.m_enemyAgent, 0uL, (ulong)System.Math.Max(0, state.m_lastAnimIndex));
		}

		internal static void Scouted(ES_ScoutScream state)
		{
			Emit(state.m_enemyAgent, 1uL, 0uL);
		}

		private static void Emit(EnemyAgent? enemy, ulong kind, ulong animation)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(enemy);
				if (num < 0)
				{
					return;
				}
				uint now = PlayerRecorder.Now;
				if (kind != 0L || !LastScream.TryGetValue(num, out var value) || now - value > 100)
				{
					if (kind == 0L)
					{
						LastScream[num] = now;
					}
					Rec.Begin().U((ulong)num).U(kind)
						.U(animation);
					Rec.Emit(38);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("scream", error);
			}
		}
	}

	private static class EnemyAct
	{
		internal static void Attack(ES_EnemyAttackBase state, Vector3 aim, int animation)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(state.m_enemyAgent);
				if (num >= 0)
				{
					float value = Mathf.Max(0f, state.m_attackWindupDuration) + Mathf.Max(0f, state.m_attackDoneTimer);
					Rec.Begin().U((ulong)num).U((ulong)(int)state.m_stateEnum)
						.U((ulong)Mathf.Max(0, animation))
						.Pos(aim.x, aim.y, aim.z)
						.U((ulong)Mathf.RoundToInt(Mathf.Clamp(value, 0f, 20f) * 1000f));
					Rec.Emit(49);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("enemy-attack", error);
			}
		}

		internal static void Hitreact(ES_Hitreact state)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(state.m_enemyAgent);
				if (num >= 0)
				{
					pES_HitreactData data = state.m_data;
					Rec.Begin().U((ulong)num).U((ulong)(int)data.ReactionType)
						.U((ulong)(int)data.ReactionDirection)
						.U(data.AnimationIndex);
					Rec.Emit(50);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("enemy-hit", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Wake
	{
		private static int _propagating = -1;

		private static readonly System.Collections.Generic.Dictionary<System.IntPtr, int> HandedBy = new System.Collections.Generic.Dictionary<System.IntPtr, int>();

		private static bool _hearing;

		private static int _noiseMaker = -1;

		internal static void Reset()
		{
			_propagating = -1;
			HandedBy.Clear();
			_hearing = false;
			_noiseMaker = -1;
		}

		[HarmonyPatch(typeof(EnemyAgent), "PropagateTargetLimited")]
		[HarmonyPrefix]
		private static void PropagatingLimited(EnemyAgent __instance)
		{
			if (Rec.On)
			{
				_propagating = EnemyRecorder.Entity(__instance);
			}
		}

		[HarmonyPatch(typeof(EnemyAgent), "PropagateTargetLimited")]
		[HarmonyFinalizer]
		private static System.Exception? PropagatedLimited(System.Exception? __exception)
		{
			_propagating = -1;
			return __exception;
		}

		[HarmonyPatch(typeof(EnemyAgent), "PropagateTargetFull")]
		[HarmonyPrefix]
		private static void PropagatingFull(EnemyAgent __instance)
		{
			if (Rec.On)
			{
				_propagating = EnemyRecorder.Entity(__instance);
			}
		}

		[HarmonyPatch(typeof(EnemyAgent), "PropagateTargetFull")]
		[HarmonyFinalizer]
		private static System.Exception? PropagatedFull(System.Exception? __exception)
		{
			_propagating = -1;
			return __exception;
		}

		internal static void Handed(EnemyAI ai, bool ran)
		{
			if (!Rec.On || _propagating < 0)
			{
				return;
			}
			try
			{
				EnemyAgent enemyAgent = ai.m_enemyAgent;
				if ((object)enemyAgent != null)
				{
					HandedBy[enemyAgent.Pointer] = _propagating;
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("wake-pass", error);
			}
		}

		internal static bool Hearing((EB_Hibernating State, NM_NoiseData Noise, float Distance01) call)
		{
			if (!Rec.On)
			{
				return false;
			}
			_hearing = true;
			_noiseMaker = -1;
			try
			{
				_noiseMaker = (call.Noise.noiseMaker?.TryCast<PlayerAgent>())?.PlayerSlotIndex ?? (-1);
			}
			catch (System.Exception error)
			{
				Rec.Fail("wake-noise", error);
			}
			return true;
		}

		internal static void Heard()
		{
			_hearing = false;
		}

		internal static void Activated((ES_HibernateWakeUp State, float Distance, float Delay, bool Propagated) call, bool ran)
		{
			if (!ran || !Rec.On)
			{
				return;
			}
			var (eS_HibernateWakeUp, value, value2, flag) = call;
			try
			{
				EnemyAgent enemyAgent = eS_HibernateWakeUp.m_enemyAgent;
				int num = EnemyRecorder.Entity(enemyAgent);
				if (num >= 0)
				{
					EnemyRecorder.Hot(num);
					int value3;
					int num2 = (HandedBy.Remove(enemyAgent.Pointer, out value3) ? value3 : (-1));
					AgentTarget agentTarget = enemyAgent.AI?.Target;
					int num3 = (_hearing ? _noiseMaker : ((agentTarget?.m_agent?.TryCast<PlayerAgent>())?.PlayerSlotIndex ?? (-1)));
					Rec.Begin().U((ulong)num).U((ulong)(flag ? 1 : 0))
						.U(Pack(value, 10f))
						.U(Pack(value2, 1000f))
						.U((flag && num2 >= 0) ? ((ulong)num2 + 1uL) : 0)
						.U((ulong)((agentTarget == null) ? ((AgentTargetDetectionType)255) : agentTarget.m_detectionType))
						.U((ulong)(_hearing ? 1 : 0))
						.U((num3 < 0) ? 0 : ((ulong)num3 + 1uL))
						.U((ulong)((agentTarget == null) ? Agent.NoiseType.None : agentTarget.noiseType));
					Rec.Emit(53);
					if (HostSync.Sending)
					{
						HostSync.Wake(enemyAgent, flag, _hearing, (int)(agentTarget?.m_detectionType ?? ((AgentTargetDetectionType)7)), (num3 >= 0) ? (num3 + 1) : 0, (int)(agentTarget?.noiseType ?? Agent.NoiseType.None), flag ? num2 : (-1));
					}
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("wake", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Scout
	{
		internal static void On(ES_ScoutDetection __instance)
		{
			Emit(__instance.m_owner, 1uL);
		}

		[HarmonyPatch(typeof(ES_ScoutDetection), "CommonExit")]
		[HarmonyPostfix]
		private static void Off(ES_ScoutDetection __instance)
		{
			Emit(__instance.m_owner, 0uL);
		}

		private static void Emit(EnemyAgent? enemy, ulong on)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(enemy);
				if (num >= 0)
				{
					Rec.Begin().U((ulong)num).U(on);
					Rec.Emit(39);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("scout", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Noise
	{
		internal static void Made(NM_NoiseData noiseData)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot(noiseData.noiseMaker?.TryCast<PlayerAgent>()), (ulong)(int)noiseData.type, noiseData.position, noiseData.radiusMax);
			}
			catch (System.Exception error)
			{
				Rec.Fail("noise", error);
			}
		}

		[HarmonyPatch(typeof(NoiseManager), "ReceiveNoise")]
		[HarmonyPrefix]
		private static void Received(pNM_NoiseData data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Write(Slot((!data.noiseMaker.TryGet(out var comp)) ? null : comp?.TryCast<PlayerAgent>()), (ulong)(int)data.type, data.position, data.radiusMax);
			}
			catch (System.Exception error)
			{
				Rec.Fail("noise", error);
			}
		}

		private static void Write(ulong slot, ulong type, Vector3 p, float radius)
		{
			Rec.Begin().U(slot).U(type)
				.Pos(p.x, p.y, p.z)
				.U(Pack(radius, 10f));
			Rec.Emit(40);
		}
	}

	[HarmonyPatch]
	private static class Ping
	{
		[HarmonyPatch(typeof(PlayerAgent), "TriggerMarkerPing")]
		[HarmonyPostfix]
		private static void Pinged(PlayerAgent __instance, Vector3 worldPos)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Rec.Begin().U(Slot(__instance)).Pos(worldPos.x, worldPos.y, worldPos.z);
				Rec.Emit(41);
			}
			catch (System.Exception error)
			{
				Rec.Fail("ping", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Environment
	{
		[HarmonyPatch(typeof(EnvironmentStateManager), "OnStateChange")]
		[HarmonyPostfix]
		private static void Changed(pEnvironmentState newState)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				uint currentFogID = EnvironmentStateManager.GetCurrentFogID(eDimensionIndex.Reality);
				pLightSequenceData latestLightSequenceInteraction = newState.LatestLightSequenceInteraction;
				Rec.Begin().U(0uL).U(currentFogID)
					.U((ulong)Mathf.Max(0, latestLightSequenceInteraction.SectionCount))
					.Pos(latestLightSequenceInteraction.Position.x, latestLightSequenceInteraction.Position.y, latestLightSequenceInteraction.Position.z);
				Rec.EmitState(44, 0uL, 0, 0);
				ZoneLights(newState);
			}
			catch (System.Exception error)
			{
				Rec.Fail("environment", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Presence
	{
		[HarmonyPatch(typeof(PlayerSync), "OnSpawn")]
		[HarmonyPostfix]
		private static void Joined(PlayerSync __instance)
		{
			Emit(__instance, 1uL);
		}

		[HarmonyPatch(typeof(PlayerSync), "OnDespawn")]
		[HarmonyPrefix]
		private static void Left(PlayerSync __instance)
		{
			Emit(__instance, 0uL);
		}

		private static void Emit(PlayerSync sync, ulong joined)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				PlayerAgent agent = sync.m_agent;
				SNet_Player sNet_Player = ((agent == null) ? null : agent.Owner);
				Write(Slot(agent), joined, (sNet_Player == null) ? "" : sNet_Player.NickName, (sNet_Player == null) ? "" : Session.Loadout(sNet_Player));
			}
			catch (System.Exception error)
			{
				Rec.Fail("presence", error);
			}
		}

		internal static void Write(ulong slot, ulong joined, string name, string loadout)
		{
			Rec.Begin().U(slot).U(joined)
				.Text(name)
				.Text(loadout, 8192);
			Rec.Emit(45);
			if (joined == 1 && slot <= 3)
			{
				PlayerRecorder.NoteLoadout((int)slot, loadout);
			}
		}
	}

	[HarmonyPatch]
	private static class ReviveBy
	{
		[HarmonyPatch(typeof(AgentReplicatedActions), "DoPlayerRevive")]
		[HarmonyPrefix]
		private static void Revive(AgentReplicatedActions.pPlayerReviveAction data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				if (data.TargetPlayer.TryGet(out var comp) && data.SourcePlayer.TryGet(out var comp2))
				{
					Rec.Begin().U(Slot(comp)).U(Slot(comp2));
					Rec.Emit(56);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("revive-by", error);
			}
		}
	}

	private static class Supply
	{
		internal static void Given(SupplyGift gift)
		{
			Write(gift.Giver, gift.Receiver, (ulong)gift.Kind);
		}

		private static void Write(PlayerAgent? giver, PlayerAgent receiver, ulong kind)
		{
			if (giver == null || !Rec.On)
			{
				return;
			}
			try
			{
				ulong num = Slot(giver);
				ulong num2 = Slot(receiver);
				Rec.Begin().U(num).U(num2)
					.U(kind);
				Rec.Emit(57);
				if (HostSync.Sending && giver.IsLocallyOwned && num <= 3 && num2 <= 3)
				{
					HostSync.Supply((int)num, (int)num2, (int)kind);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("supply", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Disinfection
	{
		[HarmonyPatch(typeof(LG_DisinfectionStation), "SyncStatusChanged")]
		[HarmonyPostfix]
		private static void Changed(LG_DisinfectionStation __instance, eDisinfectionStationStatus newStatus)
		{
			try
			{
				World(59, __instance, Rec.Key(__instance), (ulong)(int)newStatus, 0uL);
			}
			catch (System.Exception error)
			{
				Rec.Fail("disinfection", error);
			}
		}
	}

	[HarmonyPatch]
	private static class Say
	{
		[HarmonyPatch(typeof(PlayerVoiceManager), "DoSayLine")]
		[HarmonyPostfix]
		private static void Said(PlayerVoiceManager __instance, PlayerVoiceManager.pSayLine data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Il2CppReferenceArray<PlayerVoice> playerVoices = __instance.m_playerVoices;
				PlayerVoice playerVoice = ((playerVoices != null && data.playerID >= 0 && data.playerID < playerVoices.Length) ? playerVoices[data.playerID] : null);
				PlayerAgent playerAgent = ((playerVoice == null) ? null : playerVoice.m_owner);
				Rec.Begin().U((ulong)System.Math.Max(0, data.playerID)).U(data.eventID)
					.U(data.seed)
					.U(data.inDialogID)
					.U(data.startDialogID)
					.U(data.subtitleId)
					.U((playerAgent == null) ? 0 : ((ulong)playerAgent.PlayerSlotIndex + 1uL));
				Rec.Emit(64);
			}
			catch (System.Exception error)
			{
				Rec.Fail("say", error);
			}
		}
	}

	[HarmonyPatch]
	private static class TerminalOutput
	{
		private static int _depth;

		private static bool Outer => _depth++ == 0;

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(TerminalLineType),
			typeof(string),
			typeof(float),
			typeof(TerminalSoundType),
			typeof(TerminalSoundType)
		})]
		[HarmonyPrefix]
		private static void Typed(LG_ComputerTerminalCommandInterpreter __instance, TerminalLineType type, string line, float time)
		{
			if (Outer)
			{
				TerminalPrinted(__instance, (ulong)type, time, line);
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(TerminalLineType),
			typeof(string),
			typeof(float),
			typeof(TerminalSoundType),
			typeof(TerminalSoundType)
		})]
		[HarmonyFinalizer]
		private static void TypedDone()
		{
			_depth--;
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(string),
			typeof(bool)
		})]
		[HarmonyPrefix]
		private static void Plain(LG_ComputerTerminalCommandInterpreter __instance, string originalLine)
		{
			if (Outer)
			{
				TerminalPrinted(__instance, 255uL, 0f, originalLine);
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(string),
			typeof(bool)
		})]
		[HarmonyFinalizer]
		private static void PlainDone()
		{
			_depth--;
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[] { typeof(Il2CppSystem.Collections.Generic.List<string>) })]
		[HarmonyPrefix]
		private static void Lines(LG_ComputerTerminalCommandInterpreter __instance, Il2CppSystem.Collections.Generic.List<string> lines)
		{
			if (Outer && lines != null)
			{
				for (int i = 0; i < lines.Count; i++)
				{
					TerminalPrinted(__instance, 255uL, 0f, lines[i]);
				}
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[] { typeof(Il2CppSystem.Collections.Generic.List<string>) })]
		[HarmonyFinalizer]
		private static void LinesDone()
		{
			_depth--;
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(uint),
			typeof(bool)
		})]
		[HarmonyPrefix]
		private static void Numbered(LG_ComputerTerminalCommandInterpreter __instance, uint originalLine)
		{
			if (Outer && Rec.On && InPlay)
			{
				TerminalPrinted(__instance, 255uL, 0f, GameText.Read(originalLine));
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutput", new System.Type[]
		{
			typeof(uint),
			typeof(bool)
		})]
		[HarmonyFinalizer]
		private static void NumberedDone()
		{
			_depth--;
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutputWithPrefixAndTabbedIndentation")]
		[HarmonyPrefix]
		private static void Prefixed(LG_ComputerTerminalCommandInterpreter __instance, string prefix, string textToIndent, bool spacing)
		{
			if (Outer)
			{
				TerminalPrinted(__instance, (ulong)(spacing ? 254 : 253), 0f, prefix + "\t" + textToIndent);
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "AddOutputWithPrefixAndTabbedIndentation")]
		[HarmonyFinalizer]
		private static void PrefixedDone()
		{
			_depth--;
		}
	}

	[HarmonyPatch]
	private static class TerminalUse
	{
		[HarmonyPatch(typeof(LG_ComputerTerminalManager), "DoChangeTerminalState")]
		[HarmonyPostfix]
		private static void State(LG_ComputerTerminalManager.pTerminalState data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				LG_ComputerTerminal terminal = LG_ComputerTerminalManager.GetTerminal(data.ID);
				if (!(terminal == null))
				{
					ulong key = Rec.Key(terminal);
					ulong num = PlayerOf(data.interactingPlayer);
					if (num != 0L)
					{
						TerminalUser[key] = num;
					}
					World(74, terminal, key, (ulong)System.Math.Max(0, data.state), num);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("terminal-state", error);
			}
		}

		[HarmonyPatch(typeof(LG_ComputerTerminalManager), "DoSendTerminalString")]
		[HarmonyPostfix]
		private static void Typed(LG_ComputerTerminalManager.pTerminalString data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				LG_ComputerTerminal terminal = LG_ComputerTerminalManager.GetTerminal(data.ID);
				if (!(terminal == null))
				{
					Rec.Begin().U(Rec.Key(terminal)).Text(data.inputString.data);
					Rec.Emit(75);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("terminal-input", error);
			}
		}
	}

	[HarmonyPatch]
	private static class LockHook
	{
		[HarmonyPatch(typeof(LG_WeakLock), "OnSyncStatusChanged")]
		[HarmonyPostfix]
		private static void Lock(LG_WeakLock __instance, eWeakLockStatus status, bool open)
		{
			try
			{
				World(76, __instance, Rec.Key(__instance), (ulong)(int)status, (ulong)(open ? 1 : 0));
			}
			catch (System.Exception error)
			{
				Rec.Fail("weak-lock", error);
			}
		}
	}

	[HarmonyPatch]
	private static class BulkheadHook
	{
		[HarmonyPatch(typeof(LG_BulkheadDoorController_Core), "OnStateChange")]
		[HarmonyPostfix]
		private static void Bulkhead(LG_BulkheadDoorController_Core __instance, pBulkheadDCState newState)
		{
			try
			{
				World(77, __instance, Rec.Key(__instance), (ulong)(int)newState.status, PlayerOf(newState.playerThatChangedTheState));
			}
			catch (System.Exception error)
			{
				Rec.Fail("bulkhead", error);
			}
		}
	}

	[HarmonyPatch]
	private static class HsuHook
	{
		[HarmonyPatch(typeof(LG_HSUActivator_Core), "OnStateChange")]
		[HarmonyPostfix]
		private static void Hsu(LG_HSUActivator_Core __instance, pHSUActivatorState newState)
		{
			try
			{
				World(78, __instance, Rec.Key(__instance), (ulong)(int)newState.status, (ulong)(newState.isSequenceIncomplete ? 1 : 0));
			}
			catch (System.Exception error)
			{
				Rec.Fail("hsu", error);
			}
		}
	}

	[HarmonyPatch]
	private static class PortalHook
	{
		[HarmonyPatch(typeof(LG_DimensionPortal), "OnStateChange")]
		[HarmonyPostfix]
		private static void Portal(LG_DimensionPortal __instance, pDimensionPortalState newState)
		{
			try
			{
				World(79, __instance, Rec.Key(__instance), (ulong)(int)newState.status, (ulong)(newState.isClosed ? 1 : 0) | (ulong)(newState.isSequenceIncomplete ? 2 : 0));
			}
			catch (System.Exception error)
			{
				Rec.Fail("portal", error);
			}
		}
	}

	[HarmonyPatch]
	private static class ClusterHook
	{
		[HarmonyPatch(typeof(LG_PowerGeneratorCluster), "SetFogIndex")]
		[HarmonyPostfix]
		private static void Cluster(LG_PowerGeneratorCluster __instance, int index)
		{
			try
			{
				World(80, __instance, Rec.Key(__instance), (ulong)System.Math.Max(0, index), 0uL);
			}
			catch (System.Exception error)
			{
				Rec.Fail("generator-cluster", error);
			}
		}
	}

	[HarmonyPatch]
	private static class TurbineHook
	{
		[HarmonyPatch(typeof(HeavyFogRepellerGlobalState), "OnStateChange")]
		[HarmonyPostfix]
		private static void Turbine(HeavyFogRepellerGlobalState __instance, pCarryItemWithGlobalState_State newState)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				ulong num = Rec.Key(__instance);
				Vector3 vector = ((newState.owner == eCarryItemWithGlobalStateOwner.StaticPosition) ? newState.staticPosition : __instance.transform.position);
				Rec.Begin().U(num).U(newState.status)
					.U((ulong)(int)newState.owner)
					.Pos(vector.x, vector.y, vector.z)
					.U(PlayerOf(newState.player));
				Rec.EmitState(81, num, 0, 0);
			}
			catch (System.Exception error)
			{
				Rec.Fail("fog-turbine", error);
			}
		}
	}

	[HarmonyPatch]
	private static class PuzzleClusterHook
	{
		[HarmonyPatch(typeof(CP_Cluster_Core), "OnSyncStateChange")]
		[HarmonyPostfix]
		private static void PuzzleCluster(CP_Cluster_Core __instance, eClusterStatus newStatus, float progress)
		{
			try
			{
				World(82, __instance, Rec.Key(__instance), (ulong)(int)newStatus, Pack(Mathf.Clamp01(progress), 100f));
			}
			catch (System.Exception error)
			{
				Rec.Fail("cluster", error);
			}
		}
	}

	[HarmonyPatch]
	private static class LaidHook
	{
		[HarmonyPatch(typeof(CP_Holopath_Spline), "GeneratePath")]
		[HarmonyPostfix]
		private static void Laid(CP_Holopath_Spline __instance, Vector3 from, Vector3 to)
		{
			Path(__instance, 0uL, from, to);
		}

		[HarmonyPatch(typeof(CP_Holopath_Spline), "Reveal")]
		[HarmonyPostfix]
		private static void Revealed(CP_Holopath_Spline __instance)
		{
			Path(__instance, 1uL, Vec.Zero, __instance.TipPos);
		}

		private static void Path(CP_Holopath_Spline spline, ulong phase, Vector3 from, Vector3 to)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				ulong num = Rec.Key(spline);
				Vector3 position = spline.transform.position;
				Rec.Begin().U(num).U(phase)
					.U(0uL)
					.Pos(position.x, position.y, position.z)
					.Pos(from.x, from.y, from.z)
					.Pos(to.x, to.y, to.z);
				Rec.EmitState(83, num, 0, 0);
			}
			catch (System.Exception error)
			{
				Rec.Fail("holopath", error);
			}
		}
	}

	[HarmonyPatch]
	private static class ScanMovedHook
	{
		[HarmonyPatch(typeof(CP_BasicMovable), "OnStateChange")]
		[HarmonyPostfix]
		private static void ScanMoved(CP_BasicMovable __instance, pMovableStateSync newState)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				CP_Bioscan_Core component = __instance.GetComponent<CP_Bioscan_Core>();
				ulong num = ((component != null) ? Rec.Key(component) : Rec.Key(__instance));
				Vector3 position = __instance.transform.position;
				Rec.Begin().U(num).U(Pack(newState.lerp, 1000f))
					.U((ulong)(newState.paused ? 1 : 0))
					.Pos(position.x, position.y, position.z);
				Rec.EmitState(84, num, 0, 0);
			}
			catch (System.Exception error)
			{
				Rec.Fail("scan-move", error);
			}
		}
	}

	[HarmonyPatch]
	private static class HeldHook
	{
		[HarmonyPatch(typeof(Interact_Timed), "OnInteractorStateChanged")]
		[HarmonyPostfix]
		private static void Held(Interact_Timed __instance, PlayerAgent sourceAgent, bool state)
		{
			if (!Rec.On || sourceAgent == null || sourceAgent.WasCollected || __instance == null || __instance.WasCollected)
			{
				return;
			}
			try
			{
				Vector3 position = __instance.transform.position;
				Rec.Begin().U(Slot(sourceAgent)).U((ulong)(state ? 1 : 0))
					.Pos(position.x, position.y, position.z);
				Rec.EmitState(87, Slot(sourceAgent), 0, 0);
			}
			catch (System.Exception error)
			{
				Rec.Fail("interact-hold", error);
			}
		}
	}

	[HarmonyPatch]
	private static class RemoteChargeHook
	{
		[HarmonyPatch(typeof(MeleeWeaponThirdPerson), "ReceiveClassItemSync")]
		[HarmonyPrefix]
		private static void Before(MeleeWeaponThirdPerson __instance, out (bool Charging, bool Firing) __state)
		{
			__state = default((bool, bool));
			if (!Rec.On)
			{
				return;
			}
			try
			{
				__state = (Charging: __instance.IsCharging, Firing: __instance.m_lastSyncData.inFireMode);
			}
			catch (System.Exception error)
			{
				Rec.Fail("melee-charge", error);
			}
		}

		[HarmonyPatch(typeof(MeleeWeaponThirdPerson), "ReceiveClassItemSync")]
		[HarmonyPostfix]
		private static void RemoteCharge(MeleeWeaponThirdPerson __instance, PlayerInventoryBase.pSimpleItemSyncData __0, (bool Charging, bool Firing) __state)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				PlayerAgent owner = __instance.Owner;
				if (__0.inFireMode && !__state.Firing && owner != null && owner != Players.Local)
				{
					Melee.Swing(owner, (ulong)(__state.Charging ? 1 : 0));
				}
				NoteCharge(owner, __instance.IsCharging);
			}
			catch (System.Exception error)
			{
				Rec.Fail("melee-charge", error);
			}
		}
	}

	[HarmonyPatch]
	private static class MeleeHitHook
	{
		[HarmonyPatch(typeof(MeleeWeaponThirdPerson), "IncomingMeleeHit")]
		[HarmonyPrefix]
		private static void Incoming(pMeleeHitPacketStruct data)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				PlayerAgent comp;
				ulong value = ((data.WielderAgent.TryGet(out comp) && comp != null) ? ((ulong)comp.PlayerSlotIndex + 1uL) : 0);
				Rec.Begin().U(value).Pos(data.Position.x, data.Position.y, data.Position.z)
					.Pos(data.Normal.x, data.Normal.y, data.Normal.z)
					.U((ulong)(data.SpawnDecal ? 1 : 0))
					.U((ulong)Mathf.Max(0, data.MaterialID))
					.U(data.FeedbackID);
				Rec.Emit(100);
			}
			catch (System.Exception error)
			{
				Rec.Fail("melee-hit", error);
			}
		}
	}

	[HarmonyPatch]
	private static class HeartbeatHook
	{
		[HarmonyPatch(typeof(ES_Hibernate), "DoHeartbeat")]
		[HarmonyPostfix]
		private static void Heartbeat(ES_Hibernate __instance, float heartbeatStrength, Vector3 detectPos)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				int num = EnemyRecorder.Entity(__instance.m_enemyAgent);
				if (num >= 0)
				{
					Rec.Begin().U((ulong)num).U(Pack(heartbeatStrength, 100f))
						.Pos(detectPos.x, detectPos.y, detectPos.z);
					Rec.Emit(70);
				}
			}
			catch (System.Exception error)
			{
				Rec.Fail("enemy-beat", error);
			}
		}
	}

	private sealed class ThrownItem
	{
		internal Item Item;

		internal ulong Key;

		internal ulong ItemId;

		internal ulong Owner;

		internal ulong Phase = ulong.MaxValue;

		internal ulong Extra;

		internal Vector3 Last;
	}

	private static readonly System.Type[] Features = new System.Type[36]
	{
		typeof(ShotHeavy),
		typeof(Melee),
		typeof(SecurityDoor),
		typeof(Scan),
		typeof(WaveStart),
		typeof(ChatMessage),
		typeof(Interact),
		typeof(Throw),
		typeof(Mine),
		typeof(Tongue),
		typeof(Projectiles),
		typeof(Scout),
		typeof(Noise),
		typeof(Ping),
		typeof(Wake),
		typeof(Environment),
		typeof(Presence),
		typeof(OwnDamage),
		typeof(ReviveBy),
		typeof(Disinfection),
		typeof(Say),
		typeof(TerminalOutput),
		typeof(TerminalUse),
		typeof(LockHook),
		typeof(BulkheadHook),
		typeof(HsuHook),
		typeof(PortalHook),
		typeof(ClusterHook),
		typeof(TurbineHook),
		typeof(PuzzleClusterHook),
		typeof(LaidHook),
		typeof(ScanMovedHook),
		typeof(HeldHook),
		typeof(RemoteChargeHook),
		typeof(HeartbeatHook),
		typeof(MeleeHitHook)
	};

	private const ulong OtherHurt = 6uL;

	private static ulong _hurtKind = 6uL;

	private static int _hurtKindFrame = -1;

	private static PlayerAgent? Shooter;

	private static ulong ShooterGun;

	private static System.IntPtr _pendingOn;

	private static ulong _pendingKind;

	private static ulong _pendingAttacker;

	private static bool _pendingDirectional;

	private static int _pendingFrame = -1;

	private static readonly System.Collections.Generic.Dictionary<ulong, Vector3> ItemHome = new System.Collections.Generic.Dictionary<ulong, Vector3>();

	private const uint RepeatMs = 100u;

	private static string? _lastLog;

	private static uint _lastLogMs;

	private static readonly (ulong Type, uint At)[] LastInteract = new(ulong, uint)[4];

	private static readonly (ulong Type, uint At)[] LastThrow = new(ulong, uint)[4];

	private static readonly System.Collections.Generic.Dictionary<int, uint> LastScream = new System.Collections.Generic.Dictionary<int, uint>();

	private static readonly System.Collections.Generic.HashSet<uint> SoundNoted = new System.Collections.Generic.HashSet<uint>();

	private static readonly (int Status, int Extra, bool Known, int Tail)[] LastObjective = new(int, int, bool, int)[3];

	private static int _lastMusic = -1;

	private static readonly System.Collections.Generic.Dictionary<ulong, ulong> TerminalUser = new System.Collections.Generic.Dictionary<ulong, ulong>();

	private static readonly bool[] Charging = new bool[4];

	private static string? _lastIntel;

	private static (bool Visible, string Message, string Prefix, string Suffix)? _lastReactorText;

	private static byte[]? _lastLights;

	private static readonly System.Collections.Generic.List<ThrownItem> ThrownItems = new System.Collections.Generic.List<ThrownItem>();

	private static readonly System.Collections.Generic.Dictionary<ushort, (bool Exploded, bool Glued)> SpitterStates = new System.Collections.Generic.Dictionary<ushort, (bool, bool)>();

	private static (bool Active, int Seconds, bool Blink, string Title) _lastTimer;

	private const float ThrownStep = 0.05f;

	private const int InstanceMode = 3;

	private static PUI_ObjectiveTimer? _timer;

	private static GameObject? _timerObject;

	private static bool InPlay => GameStateManager.CurrentStateName == eGameStateName.InLevel;

	internal static void Install()
	{
		Harmony harmony = new Harmony("NAinfini.ForgeReplay.recorder");
		System.Type[] features = Features;
		foreach (System.Type type in features)
		{
			try
			{
				harmony.CreateClassProcessor(type).Patch();
			}
			catch (System.Exception ex)
			{
				Plugin.Logger.Error("The " + type.Name + " recording hook could not be put on, so that part is not recorded: " + ex.Message);
			}
		}
		InstallBrackets();
		InstallMoreBrackets();
		InstallWorldBrackets();
		GameEvents.CheckpointReached += delegate
		{
			if (Rec.On)
			{
				Rec.Begin().U(0uL);
				Rec.Emit(28);
			}
		};
		GameEvents.MasterChanged += HostChanged;
		Items.Spawned += delegate(pItemSpawnData data, ItemReplicator replicator)
		{
			if (!Rec.On)
			{
				return;
			}
			try
			{
				Vector3 position = data.position;
				LG_PickupItem_Sync lG_PickupItem_Sync = ((data.mode != ItemMode.Pickup) ? null : replicator?.Item?.GetComponentInChildren<LG_PickupItem_Sync>());
				Rec.Begin().U(data.itemData.itemID_gearCRC).Pos(position.x, position.y, position.z)
					.U((ulong)data.mode)
					.U((lG_PickupItem_Sync == null) ? 0 : Rec.Key(lG_PickupItem_Sync))
					.U(0uL);
				Rec.Emit(26);
				NoteSpawned(data, replicator);
			}
			catch (System.Exception error)
			{
				Rec.Fail("item-spawn", error);
			}
		};
		GameEvents.CheckpointReloaded += delegate
		{
			if (Rec.On)
			{
				Rec.Begin().U(1uL);
				Rec.Emit(28);
				PlayerRecorder.Unsettled();
			}
		};
	}

	internal static void ItemCensus()
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			LG_PickupItem_Sync[] array = LevelFind.All<LG_PickupItem_Sync>();
			foreach (LG_PickupItem_Sync lG_PickupItem_Sync in array)
			{
				Item item = lG_PickupItem_Sync.item;
				if (!(item == null) && !item.WasCollected && lG_PickupItem_Sync.GetCurrentState().status == ePickupItemStatus.PlacedInLevel)
				{
					Vector3 position = lG_PickupItem_Sync.transform.position;
					Rec.Begin().U(item.pItemData.itemID_gearCRC).Pos(position.x, position.y, position.z)
						.U(2uL)
						.U(Rec.Key(lG_PickupItem_Sync))
						.U(1uL);
					Rec.Emit(26);
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("item-census", error);
		}
	}

	private static void Subscribe(string feature, System.Action subscribe)
	{
		try
		{
			subscribe();
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.Error("The " + feature + " recording hook could not be put on, so that part is not recorded: " + ex.Message);
		}
	}

	private static void InstallBrackets()
	{
		Subscribe("Pack", delegate
		{
			GameHooks.ResourcePackApplied.Before(PackUsed);
		});
		Subscribe("Supply", delegate
		{
			GameHooks.SupplyGiven.Before(Supply.Given);
		});
		Subscribe("EnemyDeath", delegate
		{
			GameHooks.EnemyDead.Before(EnemyRecorder.NoteDead);
		});
		Subscribe("PlayerHurt.Kind", delegate
		{
			GameHooks.PlayerReceived.Before(PlayerReceived);
		});
		Subscribe("PlayerHurt", delegate
		{
			PlayerHits.Watch("NAinfini.ForgeReplay", PlayerHit);
		});
		Subscribe("EnemyHurt.Settled", delegate
		{
			GameHooks.EnemyDamageReceived.Around<float>(SettleEnter, SettleLeave);
		});
		Subscribe("HealthSync", delegate
		{
			GameHooks.HealthSetReceived.Around((Dam_SyncedDamageBase receiver) => (!Rec.On) ? 0f : receiver.Health, HealthSynced);
		});
		Subscribe("EnemyLimb", delegate
		{
			GameHooks.EnemyCustomLimbDestroyed.After(EnemyLimbDestroyed);
		});
		Subscribe("EnemyHurt.Bullet", delegate
		{
			GameHooks.EnemyBulletReceived.Before(delegate((Dam_EnemyDamageBase Receiver, pBulletDamageData Data) call)
			{
				Pending(call.Receiver, 0uL, Attacker(call.Data.source), call.Data.allowDirectionalBonus);
			});
		});
		Subscribe("EnemyHurt.Melee", delegate
		{
			GameHooks.EnemyMeleeReceived.Before(delegate((Dam_EnemyDamageBase Receiver, pFullDamageData Data) call)
			{
				Pending(call.Receiver, 1uL, Attacker(call.Data.source), directional: true);
			});
		});
		Subscribe("EnemyHurt.Explosion", delegate
		{
			GameHooks.EnemyExplosionReceived.Before(delegate((Dam_EnemyDamageBase Receiver, pExplosionDamageData Data) call)
			{
				if (Rec.On)
				{
					Pending(call.Receiver, 2uL, Mine.LastExploder(), directional: false);
				}
			});
		});
		Subscribe("Shots", delegate
		{
			WatchShooter(GameHooks.Fire.BulletWeapon, (BulletWeapon weapon) => weapon);
			WatchShooter(GameHooks.Fire.Shotgun, (Shotgun weapon) => weapon);
			WatchShooter(GameHooks.Fire.BulletWeaponSynced, (BulletWeaponSynced weapon) => weapon);
			WatchShooter(GameHooks.Fire.ShotgunSynced, (ShotgunSynced weapon) => weapon);
		});
		Subscribe("ShotLight", delegate
		{
			GameHooks.AlignedRay.Around(RayEnter, RayExit);
		});
		Subscribe("ShotPush", delegate
		{
			GameHooks.PushEntered.After(delegate(MWS_Push push, bool _)
			{
				Melee.Swing(push.m_weapon.Owner, 2uL);
			});
		});
		Subscribe("Revived", delegate
		{
			GameHooks.PlayerRevived.Before(delegate(PLOC_Downed downed)
			{
				if (!Rec.On)
				{
					return;
				}
				try
				{
					Rec.Begin().U((ulong)downed.m_owner.PlayerSlotIndex);
					Rec.Emit(14);
				}
				catch (System.Exception error7)
				{
					Rec.Fail("revive", error7);
				}
			});
		});
		Subscribe("WeakDoor", delegate
		{
			GameHooks.WeakDoorState.After(delegate((LG_WeakDoor Door, pDoorState State) call, bool _)
			{
				try
				{
					DoorState(call.Door, Rec.Key(call.Door), call.State, call.Door.m_healthMax);
				}
				catch (System.Exception error6)
				{
					Rec.Fail("door", error6);
				}
			});
		});
		Subscribe("Puzzle", delegate
		{
			GameHooks.PuzzleState.After(delegate((ChainedPuzzleInstance Puzzle, pChainedPuzzleState Old, pChainedPuzzleState New) call, bool _)
			{
				try
				{
					World(22, call.Puzzle, Rec.Key(call.Puzzle), (ulong)(int)call.New.status, 0uL);
				}
				catch (System.Exception error5)
				{
					Rec.Fail("puzzle", error5);
				}
			});
		});
		Subscribe("Wake", delegate
		{
			GameHooks.HibernateWakeActivated.After(Wake.Activated);
		});
		Subscribe("WaveStop", delegate
		{
			GameHooks.WaveStopped.After(delegate(SurvivalWave wave, bool _)
			{
				if (!Rec.On)
				{
					return;
				}
				try
				{
					Rec.Begin().U(0uL).U(WaveId(wave));
					Rec.Emit(23);
				}
				catch (System.Exception error4)
				{
					Rec.Fail("wave", error4);
				}
			});
		});
		Subscribe("TerminalCommand", delegate
		{
			GameHooks.TerminalCommand.After(delegate((LG_ComputerTerminalCommandInterpreter Interpreter, TERM_Command Command, string Line) call, bool _)
			{
				if (!Rec.On)
				{
					return;
				}
				try
				{
					LG_ComputerTerminal terminal = call.Interpreter.m_terminal;
					if (!(terminal == null))
					{
						Vector3 position = terminal.transform.position;
						ulong num = Rec.Key(terminal);
						Rec.Begin().U(num).Pos(position.x, position.y, position.z)
							.Text(call.Line)
							.U((ulong)(int)call.Command)
							.U(TerminalUserOf(num));
						Rec.Emit(24);
					}
				}
				catch (System.Exception error3)
				{
					Rec.Fail("terminal", error3);
				}
			});
		});
		Subscribe("GeneratorState", delegate
		{
			GameHooks.GeneratorState.After(delegate((LG_PowerGenerator_Core Generator, pPowerGeneratorState New) call, bool _)
			{
				try
				{
					World(25, call.Generator, Rec.Key(call.Generator), (ulong)(int)call.New.status, PlayerOf(call.New.playerThatChangedTheState));
				}
				catch (System.Exception error2)
				{
					Rec.Fail("generator", error2);
				}
			});
		});
		Subscribe("ItemPicked", delegate
		{
			GameHooks.PickupItemState.After(delegate((LG_PickupItem_Sync Item, pPickupItemState Old, pPickupItemState New, bool Recall) call, bool _)
			{
				try
				{
					ItemState(call.Item, Rec.Key(call.Item), call.New);
				}
				catch (System.Exception error)
				{
					Rec.Fail("item-state", error);
				}
			});
		});
	}

	private static ulong WaveId(SurvivalWave wave)
	{
		return (ulong)wave.Pointer.ToInt64();
	}

	private static void HurtKind(ulong kind)
	{
		_hurtKind = kind;
		_hurtKindFrame = Time.frameCount;
	}

	private static void PlayerReceived(PlayerReceive call)
	{
		if (Rec.On)
		{
			HurtKind(call.Kind switch
			{
				PlayerReceiveKind.Bullet => 0uL,
				PlayerReceiveKind.Melee => 1uL,
				PlayerReceiveKind.Explosion => 2uL,
				PlayerReceiveKind.TentacleAttack => 3uL,
				PlayerReceiveKind.ShooterProjectile => 4uL,
				PlayerReceiveKind.Fall => 5uL,
				_ => 6uL,
			});
		}
	}

	private static void PlayerHit(Dam_PlayerDamageBase receiver, float damage, Agent? source)
	{
		if (!Rec.On || damage <= 0f)
		{
			return;
		}
		try
		{
			ulong num = ((_hurtKindFrame == Time.frameCount) ? _hurtKind : 6);
			_hurtKindFrame = -1;
			PlayerAgent playerAgent = source?.TryCast<PlayerAgent>();
			ulong attacker = ((playerAgent != null || source == null) ? 0 : EnemyAttacker(source.TryCast<EnemyAgent>()));
			PlayerDamage(receiver, num, damage, attacker, (playerAgent == null) ? 0 : ((ulong)playerAgent.PlayerSlotIndex + 1uL));
			if (HostSync.Sending)
			{
				PlayerAgent owner = receiver.Owner;
				if ((object)owner != null && !owner.WasCollected)
				{
					HostSync.Hurt(owner.PlayerSlotIndex, (int)num, damage, playerAgent?.PlayerSlotIndex ?? (-1), (source?.TryCast<EnemyAgent>()?.GlobalID).GetValueOrDefault());
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("player-hurt", error);
		}
	}

	private static uint GunKey(BulletWeapon gun)
	{
		return gun.m_archeType?.m_archetypeData?.persistentID ?? gun.ItemDataBlock?.persistentID ?? 0;
	}

	private static void WatchShooter<TWeapon>(Bracket<TWeapon> fire, System.Func<TWeapon, BulletWeapon> asWeapon)
	{
		System.Func<TWeapon, BulletWeapon> asWeapon2 = asWeapon;
		fire.Around(delegate(TWeapon weapon)
		{
			BulletWeapon bulletWeapon = asWeapon2(weapon);
			Shooter = bulletWeapon.Owner;
			if (!Rec.On)
			{
				return true;
			}
			try
			{
				uint num = GunKey(bulletWeapon);
				ShooterGun = num;
				NoteWeaponSound(num, bulletWeapon);
			}
			catch (System.Exception error)
			{
				Rec.Fail("weapon-sound", error);
			}
			return true;
		}, delegate
		{
			Shooter = null;
		}, delegate
		{
			Shooter = null;
		});
	}

	private static ulong HitKind(Weapon.WeaponHitData data)
	{
		Collider collider = data.rayHit.collider;
		if (collider == null)
		{
			return 1uL;
		}
		if (collider.GetComponent<Dam_EnemyDamageLimb>() != null)
		{
			return 2uL;
		}
		if (!(collider.GetComponentInParent<PlayerAgent>() != null))
		{
			return 1uL;
		}
		return 3uL;
	}

	private static bool RayEnter(Transform muzzle, ref Weapon.WeaponHitData data, Vector3 origin)
	{
		return true;
	}

	private static void RayExit(bool state, Transform muzzle, ref Weapon.WeaponHitData data, Vector3 originPos, ref bool result, bool ran)
	{
		PlayerAgent shooter = Shooter;
		if (shooter == null || !Rec.On)
		{
			return;
		}
		try
		{
			Vector3 point = data.rayHit.point;
			ulong num = (result ? HitKind(data) : 0);
			int playerSlotIndex = shooter.PlayerSlotIndex;
			Rec.Begin().U((ulong)playerSlotIndex).U(ShooterGun)
				.Pos(originPos.x, originPos.y, originPos.z)
				.Pos(point.x, point.y, point.z)
				.U((ulong)(result ? 1 : 0))
				.U(num);
			Rec.Emit(11);
			if (HostSync.Sending && shooter.IsLocallyOwned)
			{
				HostSync.Ray(playerSlotIndex, num == 2);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("shot", error);
		}
	}

	private static ulong EnemyAttacker(EnemyAgent? enemy)
	{
		int num = EnemyRecorder.Entity(enemy);
		if (num >= 0)
		{
			return (ulong)num + 1uL;
		}
		return 0uL;
	}

	internal static ulong SlotOf(Agent? source)
	{
		PlayerAgent playerAgent = source?.TryCast<PlayerAgent>();
		if (!(playerAgent == null) && !playerAgent.WasCollected && !(playerAgent.Owner == null))
		{
			return (ulong)playerAgent.PlayerSlotIndex;
		}
		return 255uL;
	}

	private static ulong Attacker(pAgent source)
	{
		if (!source.TryGet(out var comp))
		{
			return 255uL;
		}
		return SlotOf(comp);
	}

	private static void Pending(Dam_EnemyDamageBase receiver, ulong kind, ulong attacker, bool directional)
	{
		if (Rec.On)
		{
			_pendingOn = receiver.Pointer;
			_pendingKind = kind;
			_pendingAttacker = attacker;
			_pendingDirectional = directional;
			_pendingFrame = Time.frameCount;
		}
	}

	private static float SettleEnter(EnemyDamageCall call)
	{
		if (!Rec.On)
		{
			return 0f;
		}
		return call.Receiver.Health;
	}

	private static void SettleLeave(EnemyDamageCall call, float before, bool ran)
	{
		if (!Rec.On || _pendingFrame != Time.frameCount || _pendingOn != call.Receiver.Pointer)
		{
			return;
		}
		_pendingFrame = -1;
		try
		{
			float health = call.Receiver.Health;
			float taken = Mathf.Max(0f, before - Mathf.Max(0f, health));
			bool flag = before > 0f && health <= 0f;
			PlayerAgent playerAgent = call.Source?.TryCast<PlayerAgent>();
			bool behind = _pendingKind != 2 && (_pendingKind == 1 || _pendingDirectional) && Behind(call.Receiver, call.LimbId, call.Position, call.Direction);
			EnemyDamage(call.Receiver, _pendingKind, call.Damage, _pendingAttacker, call.LimbId, settled: true, taken, flag, flag ? Mathf.Max(0f, call.Damage - before) : 0f, behind, call.GearCategoryId, (playerAgent == null) ? 0f : Vector3.Distance(playerAgent.transform.position, call.Position));
		}
		catch (System.Exception error)
		{
			Rec.Fail("enemy-hurt", error);
		}
	}

	private static bool Behind(Dam_EnemyDamageBase receiver, int limbId, Vector3 position, Vector3 direction)
	{
		Dam_EnemyDamageLimb dam_EnemyDamageLimb = Limb(receiver, limbId);
		if (dam_EnemyDamageLimb != null)
		{
			return dam_EnemyDamageLimb.ApplyDamageFromBehindBonus(1f, position, direction) > 1.001f;
		}
		return false;
	}

	private static Dam_EnemyDamageLimb? Limb(Dam_EnemyDamageBase receiver, int limbId)
	{
		Il2CppReferenceArray<Dam_EnemyDamageLimb> damageLimbs = receiver.DamageLimbs;
		if (damageLimbs != null && limbId >= 0 && limbId < damageLimbs.Length)
		{
			return damageLimbs[limbId];
		}
		return null;
	}

	private static void EnemyDamage(Dam_EnemyDamageBase damage, ulong kind, float amount, ulong attacker, int limbId, bool settled, float taken, bool lethal, float overkill, bool behind, uint gear, float distance)
	{
		EnemyAgent owner = damage.Owner;
		int num = EnemyRecorder.Entity(owner);
		if (num >= 0)
		{
			EnemyRecorder.Hot(num);
			Dam_EnemyDamageLimb dam_EnemyDamageLimb = Limb(damage, limbId);
			int num2 = (int)((!(dam_EnemyDamageLimb == null)) ? dam_EnemyDamageLimb.m_type : eLimbDamageType.Normal);
			float value = ((dam_EnemyDamageLimb == null) ? 1f : (num2 switch
			{
				2 => dam_EnemyDamageLimb.m_armorDamageMulti,
				1 => dam_EnemyDamageLimb.m_weakspotDamageMulti,
				_ => 1f,
			}));
			Rec.Begin().U((ulong)num).U(kind)
				.U(Pack(amount, 10f))
				.U(attacker)
				.U((ulong)Mathf.Max(0, limbId))
				.U((ulong)(settled ? 1 : 0))
				.U(Pack(taken, 10f))
				.U((ulong)(lethal ? 1 : 0))
				.U(Pack(overkill, 10f))
				.U((ulong)Mathf.Clamp(num2, 0, 2))
				.U(Pack(value, 100f))
				.U((ulong)(behind ? 1 : 0))
				.U(gear)
				.U(Pack(distance, 100f));
			Rec.Emit(3);
			if (settled && attacker < 4 && HostSync.Sending && (object)owner != null)
			{
				EnemyAgent enemy = owner;
				HostSync.Hit(enemy, (int)kind, (int)attacker, Mathf.Clamp(num2, 0, 2), lethal, behind, taken, gear, distance);
			}
		}
	}

	private static void HealthSynced(Dam_SyncedDamageBase receiver, float before, bool ran)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			Dam_EnemyDamageBase dam_EnemyDamageBase = receiver.TryCast<Dam_EnemyDamageBase>();
			if ((object)dam_EnemyDamageBase != null)
			{
				int num = EnemyRecorder.Entity(dam_EnemyDamageBase.Owner);
				if (num >= 0)
				{
					Rec.Begin().U((ulong)num).U(Pack(before, 10f))
						.U(Pack(dam_EnemyDamageBase.Health, 10f));
					Rec.Emit(90);
				}
				return;
			}
			Dam_PlayerDamageBase dam_PlayerDamageBase = receiver.TryCast<Dam_PlayerDamageBase>();
			if ((object)dam_PlayerDamageBase != null)
			{
				int num2 = dam_PlayerDamageBase.Owner?.PlayerSlotIndex ?? (-1);
				if (num2 >= 0)
				{
					Rec.Begin().U((ulong)num2).U(Pack(before, 10f))
						.U(Pack(dam_PlayerDamageBase.Health, 10f));
					Rec.Emit(91);
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("health-sync", error);
		}
	}

	private static void PlayerDamage(Dam_PlayerDamageBase damage, ulong kind, float amount, ulong attacker, ulong fromPlayer)
	{
		int num = damage.Owner?.PlayerSlotIndex ?? (-1);
		if (num >= 0)
		{
			Rec.Begin().U((ulong)num).U(kind)
				.U(Pack(amount, 10f))
				.U(attacker)
				.U(fromPlayer);
			Rec.Emit(13);
		}
	}

	private static void EnemyLimbDestroyed(Dam_EnemyDamageLimb_Custom limb, bool ran)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			int num = EnemyRecorder.Entity(limb.m_base?.Owner);
			if (num >= 0)
			{
				Rec.Begin().U((ulong)num).U((ulong)limb.m_limbID);
				Rec.Emit(4);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("enemy-limb", error);
		}
	}

	private static void PackUsed(ResourcePackFirstPerson pack)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			PlayerAgent owner = pack.Owner;
			if (!(owner == null))
			{
				Rec.Begin().U((ulong)owner.PlayerSlotIndex).U(pack.ItemDataBlock?.persistentID ?? 0);
				Rec.Emit(15);
				if (HostSync.Sending && owner.IsLocallyOwned)
				{
					HostSync.Pack(owner.PlayerSlotIndex);
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("pack", error);
		}
	}

	private static void World(ushort kind, Component? thing, ulong key, ulong state, ulong extra = 0uL)
	{
		if (!(thing == null) && Rec.On)
		{
			Vector3 position = thing.transform.position;
			Rec.Begin().U(key).U(state)
				.U(extra)
				.Pos(position.x, position.y, position.z);
			Rec.EmitState(kind, key, 0, 0);
		}
	}

	private static void DoorState(Component door, ulong key, pDoorState state, float health)
	{
		if (!(door == null) && Rec.On)
		{
			Vector3 position = door.transform.position;
			Rec.Begin().U(key).U((ulong)(int)state.status)
				.U(0uL)
				.Pos(position.x, position.y, position.z)
				.U(PlayerOf(state.instigator))
				.U(Pack(state.damageTaken, 10f))
				.U(Pack(health, 10f))
				.U(Pack(Mathf.Clamp01(state.glueRel), 100f));
			Rec.EmitState(20, key, 0, 0);
		}
	}

	private static void ItemState(Component item, ulong key, pPickupItemState state)
	{
		if (!(item == null) && Rec.On)
		{
			Vector3 position = item.transform.position;
			if (!ItemHome.TryGetValue(key, out var value))
			{
				value = (ItemHome[key] = position);
			}
			Rec.Begin().U(key).U((ulong)(int)state.status)
				.U(0uL)
				.Pos(position.x, position.y, position.z)
				.U(PlayerOf(state.pPlayer))
				.U(Pack(state.custom.ammo, 100f))
				.U((ulong)(state.placement.droppedOnFloor ? 1 : 0))
				.U((ulong)(state.placement.linkedToMachine ? 1 : 0))
				.Pos(value.x, value.y, value.z);
			Rec.EmitState(27, key, 0, 0);
		}
	}

	private static void InstallMoreBrackets()
	{
		Subscribe("Sentry.Placed", delegate
		{
			GameHooks.SentryLifecycle.After(delegate(SentryCall call, bool _)
			{
				if (call.Step == SentryStep.GearSpawnComplete)
				{
					Sentry.Placed(call.Sentry);
				}
			});
		});
		Subscribe("Sentry.Shot", delegate
		{
			GameHooks.SentryFired.Before(Sentry.Fired);
		});
		Subscribe("Sentry.Removed", delegate
		{
			GameHooks.SentryLifecycle.After(delegate(SentryCall call, bool _)
			{
				SentryStep step = call.Step;
				if ((uint)(step - 1) <= 2u)
				{
					Sentry.Removed(call.Sentry);
				}
			});
		});
		Subscribe("Mine.Placed", delegate
		{
			GameHooks.MineSpawned.After(delegate(MineDeployerInstance mine, bool _)
			{
				Mine.Placed(mine);
			});
		});
		Subscribe("Mine.PickedUp", delegate
		{
			GameHooks.MinePickedUp.After(delegate((MineDeployerInstance Mine, PlayerAgent Actor) call, bool _)
			{
				Mine.PickedUp(call.Mine);
			});
		});
		Subscribe("Scream.Scouted", delegate
		{
			GameHooks.ScoutScreamActivated.After(delegate(ES_ScoutScream scream, bool _)
			{
				Scream.Scouted(scream);
			});
		});
		Subscribe("Reload", delegate
		{
			GameHooks.ReloadTriggered.After(delegate(ItemEquippable item, bool _)
			{
				Reloaded(item);
			});
		});
		Subscribe("Scream", delegate
		{
			GameHooks.EnemyScreamStarted.After(delegate(ES_Scream scream, bool _)
			{
				Scream.Screamed(scream);
			});
			GameHooks.EnemyScreamed.After(delegate(ES_Scream scream, bool _)
			{
				Scream.Screamed(scream);
			});
		});
		Subscribe("EnemyAttack", delegate
		{
			GameHooks.EnemyAttackStarted.After(delegate((ES_EnemyAttackBase State, Vector3 Target, int AnimIndex) call, bool _)
			{
				EnemyAct.Attack(call.State, call.Target, call.AnimIndex);
			});
		});
		Subscribe("EnemyHitreact", delegate
		{
			GameHooks.EnemyHitreacted.After(delegate(ES_Hitreact state, bool _)
			{
				EnemyAct.Hitreact(state);
			});
		});
		Subscribe("Scout.On", delegate
		{
			GameHooks.ScoutDetectionEntered.After(delegate(ES_ScoutDetection scout, bool _)
			{
				Scout.On(scout);
			});
		});
		Subscribe("Wake.Handed", delegate
		{
			GameHooks.EnemyTargetInjected.After(Wake.Handed);
		});
		Subscribe("Wake.Noise", delegate
		{
			GameHooks.HibernatingNoiseHeard.Around<bool>(Wake.Hearing, delegate
			{
				Wake.Heard();
			}, delegate
			{
				Wake.Heard();
			});
		});
		Subscribe("WakeUp", delegate
		{
			GameHooks.HibernateWakeupStarted.After(WakeUp);
		});
		Subscribe("SleepSense", delegate
		{
			GameHooks.HibernateDetectionStarted.After(SleepSensed);
			GameHooks.HibernateDetectionEnded.After(SleepSensed);
		});
		Subscribe("Noise.Made", delegate
		{
			GameHooks.NoiseMade.Before(Noise.Made);
		});
		Subscribe("ResourceBox", delegate
		{
			GameHooks.ResourceContainerState.After(delegate((LG_ResourceContainer_Sync Container, pResourceContainerItemState New) call, bool _)
			{
				try
				{
					World(42, call.Container, Rec.Key(call.Container), (ulong)call.New.status, 0uL);
				}
				catch (System.Exception error4)
				{
					Rec.Fail("resource-box", error4);
				}
			});
		});
		Subscribe("Reactor", delegate
		{
			GameHooks.ReactorState.After(delegate((LG_WardenObjective_Reactor Reactor, pReactorState Old, pReactorState New, bool Dropin) call, bool _)
			{
				try
				{
					ReactorState(call.Reactor, call.New);
				}
				catch (System.Exception error3)
				{
					Rec.Fail("reactor", error3);
				}
			});
		});
		Subscribe("ReactorText", delegate
		{
			GameHooks.ReactorMessage.After(delegate(ReactorMessageCall call, bool _)
			{
				if (!Rec.On)
				{
					return;
				}
				try
				{
					(bool, string, string, string) tuple = (call.Visible, call.Message, call.TimerPrefix, call.TimerSuffix);
					(bool, string, string, string)? lastReactorText = _lastReactorText;
					if (lastReactorText.HasValue)
					{
						(bool, string, string, string) valueOrDefault = lastReactorText.GetValueOrDefault();
						(bool, string, string, string) tuple2 = valueOrDefault;
						(bool, string, string, string) tuple3 = tuple;
						if (tuple2.Item1 == tuple3.Item1 && tuple2.Item2 == tuple3.Item2 && tuple2.Item3 == tuple3.Item3 && tuple2.Item4 == tuple3.Item4)
						{
							return;
						}
					}
					_lastReactorText = tuple;
					ulong num = Rec.Key(call.Reactor);
					Rec.Begin().U(num).U((ulong)(call.Visible ? 1 : 0))
						.Text(call.Message, 500)
						.Text(call.TimerPrefix)
						.Text(call.TimerSuffix);
					Rec.EmitState(89, num, 0, 0);
				}
				catch (System.Exception error2)
				{
					Rec.Fail("reactor-text", error2);
				}
			});
		});
		Subscribe("GameLog", delegate
		{
			GameHooks.GameLogAdded.After(delegate((string Log, eGameEventChatLogType Type) call, bool _)
			{
				if (!Rec.On)
				{
					return;
				}
				try
				{
					uint now = PlayerRecorder.Now;
					if (!(call.Log == _lastLog) || now - _lastLogMs > 100)
					{
						_lastLog = call.Log;
						_lastLogMs = now;
						Rec.Begin().U((ulong)call.Type).Text(call.Log);
						Rec.Emit(47);
					}
				}
				catch (System.Exception error)
				{
					Rec.Fail("game-log", error);
				}
			});
		});
	}

	private static void ReactorState(LG_WardenObjective_Reactor reactor, pReactorState state)
	{
		if (Rec.On)
		{
			ulong num = Rec.Key(reactor);
			Vector3 position = reactor.transform.position;
			Rec.Begin().U(num).U((ulong)state.status)
				.U((ulong)Mathf.RoundToInt(Mathf.Clamp01(state.stateProgress) * 100f))
				.Pos(position.x, position.y, position.z)
				.U((ulong)System.Math.Max(0, state.stateCount))
				.U((ulong)(state.verifyFailed ? 1 : 0))
				.Text(reactor.CurrentStateOverrideCode);
			Rec.EmitState(43, num, 0, 0);
		}
	}

	private static bool Repeated((ulong Type, uint At)[] last, ulong slot, ulong type)
	{
		if (slot > 3)
		{
			return false;
		}
		uint now = PlayerRecorder.Now;
		var (num, num2) = last[slot];
		last[slot] = (Type: type, At: now);
		if (num == type && num2 != 0)
		{
			return now - num2 <= 100;
		}
		return false;
	}

	internal static void ResetRecordingState()
	{
		SoundNoted.Clear();
		LastScream.Clear();
		System.Array.Clear(LastInteract);
		System.Array.Clear(LastThrow);
		_lastLog = null;
		System.Array.Clear(LastObjective);
		Mine.Reset();
		Sentry.Reset();
		Melee.Reset();
		Projectiles.Reset();
		Wake.Reset();
		PlayerRecorder.ForgetLoadouts();
		_lastMusic = -1;
		ResetWorldState();
	}

	private static string ShotSound(BulletWeapon weapon)
	{
		WeaponAudioDataBlock audioData = weapon.AudioData;
		eWeaponFireMode eWeaponFireMode = weapon.ArchetypeData?.FireMode ?? eWeaponFireMode.Semi;
		if (audioData != null)
		{
			Il2CppSystem.Collections.Generic.List<string> events;
			if ((eWeaponFireMode == eWeaponFireMode.Auto || eWeaponFireMode == eWeaponFireMode.SentryGunAuto) ? true : false)
			{
				events = audioData.eventOnSyncedAutoFirePerShot3D;
			}
			else
			{
				bool flag = ((eWeaponFireMode == eWeaponFireMode.Burst || eWeaponFireMode == eWeaponFireMode.SemiBurst || eWeaponFireMode == eWeaponFireMode.SentryGunBurst) ? true : false);
				events = (flag ? audioData.eventOnSyncedBurstFirePerShot3D : audioData.eventOnSemiFire3D);
			}
			string text = First(events);
			if (text != null)
			{
				return text;
			}
			string text2 = First(audioData.eventOnSemiFire3D);
			if (text2 != null)
			{
				return text2;
			}
		}
		Il2CppStringArray il2CppStringArray = weapon.m_audioFireSemi;
		if (il2CppStringArray == null || il2CppStringArray.Length == 0)
		{
			il2CppStringArray = weapon.m_audioFireBurst;
		}
		if (il2CppStringArray == null || il2CppStringArray.Length <= 0)
		{
			return "";
		}
		return il2CppStringArray[0];
	}

	private static string? First(Il2CppSystem.Collections.Generic.List<string>? events)
	{
		if (events == null)
		{
			return null;
		}
		for (int i = 0; i < events.Count; i++)
		{
			if (!string.IsNullOrEmpty(events[i]))
			{
				return events[i];
			}
		}
		return null;
	}

	private static ulong FlashClass(BulletWeapon weapon)
	{
		if (weapon.TryCast<Shotgun>() != null || weapon.TryCast<ShotgunSynced>() != null)
		{
			return 2uL;
		}
		ItemDataBlock itemDataBlock = weapon.ItemDataBlock;
		return (ulong)((itemDataBlock != null && itemDataBlock.inventorySlot == InventorySlot.GearClass) ? 1 : 0);
	}

	private static ulong Pack(float value, float scale)
	{
		return (ulong)Mathf.Max(0, Mathf.RoundToInt(value * scale));
	}

	private static void NoteWeaponSound(uint itemId, BulletWeapon? weapon)
	{
		if (!(weapon == null) && SoundNoted.Add(itemId))
		{
			string text = ShotSound(weapon);
			PayloadWriter payloadWriter = Rec.Begin().U(itemId).Text(text)
				.U(FlashClass(weapon));
			ArchetypeDataBlock archetypeDataBlock = weapon.m_archeType?.m_archetypeData;
			if (archetypeDataBlock != null)
			{
				payloadWriter.U(Pack(archetypeDataBlock.Damage, 100f)).U(Pack(archetypeDataBlock.DamageFalloff.x, 10f)).U(Pack(archetypeDataBlock.DamageFalloff.y, 10f))
					.U(Pack(BulletWeapon.s_falloffMin, 100f));
			}
			Rec.EmitState(48, itemId, 0, 0);
		}
	}

	private static void Reloaded(ItemEquippable item)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			Rec.Begin().U(Slot(item.Owner));
			Rec.Emit(52);
		}
		catch (System.Exception error)
		{
			Rec.Fail("reload", error);
		}
	}

	private static ulong Slot(PlayerAgent? player)
	{
		if (!(player == null) && !player.WasCollected && !(player.Owner == null))
		{
			return (ulong)player.PlayerSlotIndex;
		}
		return 255uL;
	}

	private static ulong OwnerExtra(Item item)
	{
		PlayerAgent owner = item.Owner;
		if (!(owner == null) && !owner.WasCollected && !(owner.Owner == null))
		{
			return (ulong)owner.PlayerSlotIndex + 1uL;
		}
		return 0uL;
	}

	private static void Deployed(ushort kind, Item item, ulong key, ulong state, ulong itemId, GearIDRange? gear = null)
	{
		if (Rec.On)
		{
			Transform transform = item.transform;
			Vector3 position = transform.position;
			Vector3 eulerAngles = transform.eulerAngles;
			PayloadWriter payloadWriter = Rec.Begin().U(key).U(state)
				.U(OwnerExtra(item))
				.Pos(position.x, position.y, position.z)
				.Pos(eulerAngles.x, eulerAngles.y, eulerAngles.z)
				.U(itemId);
			if (kind == 32)
			{
				payloadWriter.Text((gear == null) ? "" : gear.ToJSON().Replace("\n", " "), 8192);
			}
			Rec.EmitState(kind, key, 0, 0);
		}
	}

	private static void WakeUp((ES_HibernateWakeUp State, bool Turn, int Index, float Delay, bool Propagated) call, bool ran)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			int num = EnemyRecorder.Entity(call.State.m_enemyAgent);
			if (num >= 0)
			{
				EnemyRecorder.Hot(num);
				Rec.Begin().U((ulong)num).U((ulong)(call.Turn ? 1 : 0))
					.U((ulong)System.Math.Max(0, call.Index))
					.U(Pack(call.Delay, 1000f))
					.U((ulong)(call.Propagated ? 1 : 0));
				Rec.Emit(92);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("wake-up", error);
		}
	}

	private static void SleepSensed(ES_Hibernate hibernate, bool ran)
	{
		if (Rec.On)
		{
			EnemyRecorder.Mind(hibernate.m_enemyAgent);
		}
	}

	internal static void GearChanged(SNet_Player owner, int slot, string loadout)
	{
		try
		{
			Presence.Write((ulong)slot, 1uL, owner.NickName, loadout);
		}
		catch (System.Exception error)
		{
			Rec.Fail("presence", error);
		}
	}

	internal static void PollMusic()
	{
		if (!Rec.On)
		{
			return;
		}
		MusicMachine machine = MusicManager.Machine;
		if ((object)machine == null)
		{
			return;
		}
		try
		{
			int currentState = (int)machine.CurrentState;
			if (currentState != _lastMusic)
			{
				_lastMusic = currentState;
				Rec.Begin().U(0uL).U((ulong)currentState)
					.U(0uL)
					.Pos(0f, 0f, 0f);
				Rec.EmitState(60, 0uL, 0, 0);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("music", error);
		}
	}

	internal static void PollObjective()
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			pWardenObjectiveState currentState = WardenObjectiveManager.CurrentState;
			Objective(0, (int)currentState.main_status, (int)currentState.main_subObj, currentState.main_chainIndex, currentState);
			Objective(1, (int)currentState.second_status, (int)currentState.second_subObj, currentState.second_chainIndex, currentState);
			Objective(2, (int)currentState.third_status, (int)currentState.third_subObj, currentState.third_chainIndex, currentState);
		}
		catch (System.Exception error)
		{
			Rec.Fail("objective", error);
		}
	}

	private static void Objective(int layer, int status, int sub, int chain, pWardenObjectiveState state)
	{
		int num = sub * 256 + chain;
		int num2 = (state.forceWinOnDeath ? 1 : 0) | (state.exitWaveTriggered ? 2 : 0);
		float main_startTime = state.main_startTime;
		float second_startTime = state.second_startTime;
		float third_startTime = state.third_startTime;
		float extraTime = state.extraTime;
		uint customSubObjectiveHeaderID = state.customSubObjectiveHeaderID;
		uint customSubObjectiveTextID = state.customSubObjectiveTextID;
		int num3 = HashCode.Combine(main_startTime, second_startTime, third_startTime, extraTime, customSubObjectiveHeaderID, customSubObjectiveTextID, num2);
		(int, int, bool, int) tuple = LastObjective[layer];
		int num4 = num;
		int num5 = num3;
		if (tuple.Item1 != status || tuple.Item2 != num4 || !tuple.Item3 || tuple.Item4 != num5)
		{
			LastObjective[layer] = (Status: status, Extra: num, Known: true, Tail: num3);
			Rec.Begin().U((ulong)layer).U((ulong)status)
				.U((ulong)num)
				.Pos(0f, 0f, 0f)
				.U(Pack(main_startTime, 10f))
				.U(Pack(second_startTime, 10f))
				.U(Pack(third_startTime, 10f))
				.U(Pack(extraTime, 10f))
				.U(customSubObjectiveHeaderID)
				.U(customSubObjectiveTextID)
				.U((ulong)num2);
			Rec.EmitState(58, (ulong)layer, 0, 0);
		}
	}

	internal static void HostChanged()
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			Rec.Begin().U(GameEvents.Master).U((ulong)(HawReplayFoundation.Session.IsHost ? 1 : 0));
			Rec.Emit(46);
		}
		catch (System.Exception error)
		{
			Rec.Fail("host-changed", error);
		}
	}

	private static void InstallWorldBrackets()
	{
		Subscribe("WorldEvent", delegate
		{
			GameHooks.WorldEventExecuted.After(delegate(WorldEventCall call, bool _)
			{
				WorldEventRan(call.Data, call.Result);
			});
		});
		Subscribe("Intel.Sub", delegate
		{
			GameHooks.SubObjectiveShown.After(delegate(IntelMessage call, bool _)
			{
				Intel(1uL, call.NewText, call.Duration);
			});
		});
		Subscribe("Intel.Priority", delegate
		{
			GameHooks.PrioritySubObjectiveShown.After(delegate(IntelMessage call, bool _)
			{
				Intel(2uL, call.NewText, call.Duration);
			});
		});
		Subscribe("Intel.Warden", delegate
		{
			UIKit.Intel.Changed += delegate
			{
				if (!UIKit.Intel.IsSubObjective)
				{
					Intel(0uL, UIKit.Intel.Text, UIKit.Intel.Duration);
				}
			};
		});
	}

	private static void ResetWorldState()
	{
		TerminalUser.Clear();
		System.Array.Clear(Charging);
		_lastIntel = null;
		_lastReactorText = null;
		_lastLights = null;
		ThrownItems.Clear();
		SpitterStates.Clear();
		ItemHome.Clear();
		_lastTimer = default((bool, int, bool, string));
	}

	private static ulong PlayerOf(SNetStructs.pPlayer player)
	{
		if (!player.TryGetPlayer(out var player2) || !(player2 != null) || player2.PlayerSlotIndex() < 0)
		{
			return 0uL;
		}
		return (ulong)player2.PlayerSlotIndex() + 1uL;
	}

	private static void WorldEventRan(WardenObjectiveEventData data, bool accepted)
	{
		if (!Rec.On || data == null)
		{
			return;
		}
		try
		{
			Vector3 position = data.Position;
			Rec.Begin().U((ulong)data.Type).U((ulong)(accepted ? 1 : 0))
				.U((ulong)data.Trigger)
				.U((ulong)(int)data.Layer)
				.U((ulong)data.DimensionIndex)
				.U((ulong)data.LocalIndex)
				.U(Pack(data.Delay, 100f))
				.U(Pack(data.Duration, 100f))
				.U((ulong)(data.Enabled ? 1 : 0))
				.U(data.SoundID)
				.U(data.DialogueID)
				.U(data.FogSetting)
				.U(Pack(data.FogTransitionDuration, 100f))
				.U((ulong)System.Math.Max(0, data.Count))
				.U(data.EnemyID)
				.Pos(position.x, position.y, position.z)
				.Text(data.WardenIntel?.ToString())
				.Text(data.CustomSubObjectiveHeader?.ToString())
				.Text(data.CustomSubObjective?.ToString())
				.Text(data.SoundSubtitle?.ToString())
				.Text(data.WorldEventObjectFilter);
			Rec.Emit(65);
		}
		catch (System.Exception error)
		{
			Rec.Fail("world-event", error);
		}
	}

	private static void Intel(ulong kind, string? text, float duration)
	{
		if (!Rec.On || string.IsNullOrEmpty(text) || (text == _lastIntel && kind == 0L))
		{
			return;
		}
		try
		{
			if (kind == 0L)
			{
				_lastIntel = text;
			}
			Rec.Begin().U(kind).U(Pack(duration, 10f))
				.Text(text, 1000);
			Rec.Emit(67);
		}
		catch (System.Exception error)
		{
			Rec.Fail("intel", error);
		}
	}

	internal static void ZoneLights(pEnvironmentState state)
	{
		Il2CppReferenceArray<pEnvironmentLightStateDimension> dimensionLightState = state.DimensionLightState;
		if (!Rec.On || dimensionLightState == null)
		{
			return;
		}
		PayloadWriter payloadWriter = Rec.Begin().U(0uL).U((ulong)dimensionLightState.Length);
		for (int i = 0; i < dimensionLightState.Length; i++)
		{
			Il2CppReferenceArray<pEnvironmentLightStateLayer> layerLightState = dimensionLightState[i].LayerLightState;
			int num = layerLightState?.Length ?? 0;
			payloadWriter.U((ulong)num);
			for (int j = 0; j < num; j++)
			{
				Il2CppStructArray<byte> zoneLightsState = layerLightState[j].ZoneLightsState;
				int num2 = zoneLightsState?.Length ?? 0;
				payloadWriter.U((ulong)num2);
				for (int k = 0; k < num2; k++)
				{
					payloadWriter.U(zoneLightsState[k]);
				}
			}
		}
		pLightSequenceData latestLightSequenceInteraction = state.LatestLightSequenceInteraction;
		payloadWriter.U((ulong)System.Math.Max(0, latestLightSequenceInteraction.SectionCount)).U(Pack(latestLightSequenceInteraction.SectionDelay, 1000f)).Pos(latestLightSequenceInteraction.Position.x, latestLightSequenceInteraction.Position.y, latestLightSequenceInteraction.Position.z);
		System.ReadOnlySpan<byte> built = Rec.Built;
		if (_lastLights == null || !built.SequenceEqual(_lastLights))
		{
			_lastLights = built.ToArray();
			Rec.EmitState(66, 0uL, 0, 0);
		}
	}

	internal static void PollLights()
	{
		if (_lastLights != null || !Rec.On || !InPlay)
		{
			return;
		}
		try
		{
			EnvironmentStateManager current = EnvironmentStateManager.Current;
			if (current != null)
			{
				SNet_StateReplicator<pEnvironmentState, pEnvironmentInteraction> stateReplicator = current.m_stateReplicator;
				if (stateReplicator != null)
				{
					ZoneLights(stateReplicator.State);
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("zone-lights", error);
		}
	}

	private static void TerminalPrinted(LG_ComputerTerminalCommandInterpreter interpreter, ulong type, float wait, string? line)
	{
		if (!Rec.On || string.IsNullOrEmpty(line) || !InPlay)
		{
			return;
		}
		try
		{
			LG_ComputerTerminal terminal = interpreter.m_terminal;
			if (!(terminal == null))
			{
				Rec.Begin().U(Rec.Key(terminal)).U(type)
					.U(Pack(wait, 1000f))
					.Text(line, 2000);
				Rec.Emit(73);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("terminal-line", error);
		}
	}

	private static ulong TerminalUserOf(ulong key)
	{
		if (!TerminalUser.TryGetValue(key, out var value))
		{
			return 0uL;
		}
		return value;
	}

	internal static void NoteCharge(PlayerAgent? owner, bool charging)
	{
		if (!(owner == null))
		{
			int playerSlotIndex = owner.PlayerSlotIndex;
			if ((uint)playerSlotIndex < 4u && Charging[playerSlotIndex] != charging)
			{
				Charging[playerSlotIndex] = charging;
				Rec.Begin().U((ulong)playerSlotIndex).U((ulong)(charging ? 1 : 0));
				Rec.EmitState(63, (ulong)playerSlotIndex, 0, 0);
			}
		}
	}

	internal static void NoteSpawned(pItemSpawnData data, ItemReplicator replicator)
	{
		if (data.mode == ItemMode.Instance && replicator != null)
		{
			Item item = replicator.Item;
			if (!(item == null) && !(item.TryCast<MineDeployerInstance>() != null) && !(item.TryCast<SentryGunInstance>() != null))
			{
				ThrownItems.Add(new ThrownItem
				{
					Item = item,
					Key = Rec.Key(item),
					ItemId = data.itemData.itemID_gearCRC,
					Owner = OwnerExtra(item)
				});
				System.Collections.Generic.List<ThrownItem> thrownItems = ThrownItems;
				ThrownPoll(thrownItems[thrownItems.Count - 1]);
			}
		}
	}

	internal static void PollThrown()
	{
		for (int num = ThrownItems.Count - 1; num >= 0; num--)
		{
			if (!ThrownPoll(ThrownItems[num]))
			{
				ThrownItems.RemoveAt(num);
			}
		}
	}

	private static bool ThrownPoll(ThrownItem thrown)
	{
		try
		{
			Item item = thrown.Item;
			if (item == null || item.WasCollected || !item.gameObject.activeInHierarchy)
			{
				ThrownWrite(thrown, 2uL, thrown.Last, thrown.Extra);
				return false;
			}
			Vector3 position = item.transform.position;
			bool num = Vec.SqrLength(position - thrown.Last) > 0.0025000002f;
			ulong num2 = ThrownExtra(item);
			ulong num3 = (ulong)((!num) ? 1 : 0);
			if (num || num3 != thrown.Phase || num2 != thrown.Extra)
			{
				ThrownWrite(thrown, num3, position, num2);
			}
			return true;
		}
		catch (System.Exception error)
		{
			Rec.Fail("thrown", error);
			try
			{
				ThrownWrite(thrown, 2uL, thrown.Last, thrown.Extra);
			}
			catch (System.Exception error2)
			{
				Rec.Fail("thrown", error2);
			}
			return false;
		}
	}

	private static ulong ThrownExtra(Item item)
	{
		GlowstickInstance glowstickInstance = item.TryCast<GlowstickInstance>();
		if (glowstickInstance != null)
		{
			return (ulong)glowstickInstance.GlowStickColor;
		}
		FogRepeller_Sphere fogRepeller_Sphere = item.TryCast<FogRepellerInstance>()?.m_repellerSphere;
		if ((object)fogRepeller_Sphere != null)
		{
			return (ulong)fogRepeller_Sphere.CurrentState | (Pack(fogRepeller_Sphere.Range, 10f) << 4);
		}
		return 0uL;
	}

	private static void ThrownWrite(ThrownItem thrown, ulong phase, Vector3 p, ulong extra)
	{
		thrown.Phase = phase;
		thrown.Last = p;
		thrown.Extra = extra;
		if (Rec.On)
		{
			Rec.Begin().U(thrown.Key).U(phase)
				.U(extra)
				.Pos(p.x, p.y, p.z)
				.U(thrown.ItemId)
				.U(thrown.Owner);
			Rec.EmitState(72, thrown.Key, 0, 0);
		}
	}

	internal static void PollSpitters()
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.List<InfectionSpitter> s_allSpitters = InfectionSpitter.s_allSpitters;
			if (s_allSpitters == null)
			{
				return;
			}
			for (int i = 0; i < s_allSpitters.Count; i++)
			{
				InfectionSpitter infectionSpitter = s_allSpitters[i];
				if (!(infectionSpitter == null))
				{
					(bool, bool) tuple = (infectionSpitter.m_isExploding, infectionSpitter.m_isGlued);
					ushort spitterIndex = infectionSpitter.m_spitterIndex;
					SpitterStates.TryGetValue(spitterIndex, out (bool, bool) value);
					(bool, bool) tuple2 = value;
					(bool, bool) tuple3 = tuple;
					if (tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2)
					{
						SpitterStates[spitterIndex] = tuple;
						Vector3 position = infectionSpitter.m_position;
						Rec.Begin().U(spitterIndex).U((ulong)(tuple.Item1 ? 1 : (tuple.Item2 ? 2 : 0)))
							.U(0uL)
							.Pos(position.x, position.y, position.z);
						Rec.EmitState(85, spitterIndex, 0, 0);
					}
				}
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("spitter", error);
		}
	}

	internal static void PollTimer()
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			if (_timer == null || _timerObject == null)
			{
				_timer = GuiManager.PlayerLayer?.m_objectiveTimer;
				if (_timer == null)
				{
					return;
				}
				_timerObject = _timer.gameObject;
			}
			PUI_ObjectiveTimer timer = _timer;
			bool activeInHierarchy = _timerObject.activeInHierarchy;
			(bool, int, bool, string) tuple = (activeInHierarchy, activeInHierarchy ? Mathf.CeilToInt(Mathf.Max(0f, timer.m_lastSetTimer)) : 0, activeInHierarchy && timer.IsBlinking, activeInHierarchy ? (timer.CurrentTimerTitle ?? "") : "");
			(bool, int, bool, string) tuple2 = tuple;
			(bool, int, bool, string) lastTimer = _lastTimer;
			if ((tuple2.Item1 != lastTimer.Item1 || tuple2.Item2 != lastTimer.Item2 || tuple2.Item3 != lastTimer.Item3 || !(tuple2.Item4 == lastTimer.Item4)) && (tuple.Item1 || _lastTimer.Active))
			{
				_lastTimer = tuple;
				Rec.Begin().U(0uL).U((ulong)(tuple.Item1 ? 1 : 0))
					.U((ulong)tuple.Item2)
					.U((ulong)(tuple.Item3 ? 1 : 0))
					.Text(tuple.Item4);
				Rec.EmitState(68, 0uL, 0, 0);
			}
		}
		catch (System.Exception error)
		{
			Rec.Fail("objective-timer", error);
		}
	}
}
