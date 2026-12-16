using System;
using System.Collections.Generic;
using Agents;
using Enemies;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeCore;

public static class Enemies
{
	private const int InitialCapacity = 256;

	private static Il2CppReferenceArray<Collider> _overlap = new Il2CppReferenceArray<Collider>(256L);

	private static EnemyAgent?[] _found = new EnemyAgent[256];

	private static EnemyLimb[] _limbs = new EnemyLimb[256];

	private static float[] _distances = new float[256];

	private static readonly Dictionary<IntPtr, bool> Seen = new Dictionary<IntPtr, bool>(256);

	private static int _foundCount;

	private static readonly Dictionary<IntPtr, (Collider Collider, EnemyAgent Enemy)> Owners = new Dictionary<IntPtr, (Collider, EnemyAgent)>(256);

	private static readonly Dictionary<IntPtr, List<IntPtr>> LimbKeys = new Dictionary<IntPtr, List<IntPtr>>(256);

	private static readonly Dictionary<IntPtr, int> SlotOf = new Dictionary<IntPtr, int>(256);

	private static readonly Stack<int> Vacant = new Stack<int>();

	private static EnemyAgent?[] _live = new EnemyAgent[256];

	private static int[] _generations = new int[256];

	private static int _slotCount;

	private static int _liveCount;

	private static int _liveVersion;

	private static bool _seeded;

	private static readonly SlowBook<IntPtr> Slows = new SlowBook<IntPtr>();

	private const float ZonePassSeconds = 0.1f;

	private static readonly List<SlowZoneLease> Zones = new List<SlowZoneLease>();

	private static readonly List<IntPtr> ZoneGone = new List<IntPtr>();

	private static float _nextZonePass;

	public static ReadOnlySpan<EnemyAgent?> Live
	{
		get
		{
			EnemyLifeHooks.Ensure();
			if (!_seeded)
			{
				_seeded = true;
				foreach (EnemyAgent item in UnityEngine.Object.FindObjectsOfType<EnemyAgent>())
				{
					if (item != null && item.Alive)
					{
						Register(item);
					}
				}
			}
			return _live.AsSpan(0, _slotCount);
		}
	}

	public static int LiveCount => _liveCount;

	public static int Version => _liveVersion;

	public static int Generation(int slot)
	{
		if ((uint)slot >= (uint)_slotCount)
		{
			return 0;
		}
		return _generations[slot];
	}

	public static ReadOnlySpan<EnemyAgent?> Near(Vector3 position, float radius)
	{
		Collect(position, radius, QueryTriggerInteraction.Collide);
		return _found.AsSpan(0, _foundCount);
	}

	public static ReadOnlySpan<EnemyLimb> Limbs(Vector3 position, float radius, QueryTriggerInteraction triggers)
	{
		return _limbs.AsSpan(0, Collect(position, radius, triggers));
	}

	private static int Collect(Vector3 position, float radius, QueryTriggerInteraction triggers)
	{
		EnemyLifeHooks.Ensure();
		int num;
		for (num = Physics.OverlapSphereNonAlloc(position, radius, _overlap, LayerManager.MASK_ENEMY_DAMAGABLE, triggers); num == _overlap.Length; num = Physics.OverlapSphereNonAlloc(position, radius, _overlap, LayerManager.MASK_ENEMY_DAMAGABLE, triggers))
		{
			_overlap = new Il2CppReferenceArray<Collider>(checked(_overlap.Length * 2));
		}
		if (_found.Length < num)
		{
			Array.Resize(ref _found, num);
		}
		if (_limbs.Length < num)
		{
			_limbs = new EnemyLimb[num];
		}
		Seen.Clear();
		_foundCount = 0;
		int result = 0;
		for (int i = 0; i < num; i++)
		{
			Collider collider = _overlap[i];
			if (collider == null)
			{
				continue;
			}
			EnemyAgent enemyAgent = Owner(collider);
			if (enemyAgent == null)
			{
				continue;
			}
			if (!Seen.TryGetValue(enemyAgent.Pointer, out var value))
			{
				value = enemyAgent.Alive;
				Seen.Add(enemyAgent.Pointer, value);
				if (value)
				{
					_found[_foundCount++] = enemyAgent;
				}
			}
			if (value)
			{
				_limbs[result++] = new EnemyLimb(collider, enemyAgent);
			}
		}
		return result;
	}

	public static Vector3 AimPoint(EnemyAgent enemy)
	{
		Transform aimTarget = enemy.AimTarget;
		if (!(aimTarget != null))
		{
			return enemy.Position + Vec.Up;
		}
		return aimTarget.position;
	}

	public static ReadOnlySpan<EnemyAgent?> NearVisible(Vector3 position, float radius)
	{
		int length = Near(position, radius).Length;
		int length2 = 0;
		for (int i = 0; i < length; i++)
		{
			EnemyAgent enemyAgent = _found[i];
			if (Level.HasSight(position, AimPoint(enemyAgent)))
			{
				_found[length2++] = enemyAgent;
			}
		}
		return _found.AsSpan(0, length2);
	}

	public static ReadOnlySpan<EnemyAgent?> Nearest(Vector3 position, float radius, int limit)
	{
		if (limit < 0)
		{
			throw new ArgumentOutOfRangeException("limit");
		}
		int length = Near(position, radius).Length;
		int num = Math.Min(limit, length);
		if (_distances.Length < length)
		{
			Array.Resize(ref _distances, Math.Max(length, _distances.Length * 2));
		}
		int num2 = 0;
		for (int i = 0; i < length; i++)
		{
			EnemyAgent enemyAgent = _found[i];
			float num3 = Vec.SqrLength(enemyAgent.Position - position);
			if (num2 != num || (num != 0 && !(num3 >= _distances[num - 1])))
			{
				int num4 = ((num2 < num) ? num2++ : (num - 1));
				while (num4 > 0 && _distances[num4 - 1] > num3)
				{
					_found[num4] = _found[num4 - 1];
					_distances[num4] = _distances[num4 - 1];
					num4--;
				}
				_found[num4] = enemyAgent;
				_distances[num4] = num3;
			}
		}
		return _found.AsSpan(0, num);
	}

	public static EnemyAgent? FromCollider(Collider? collider)
	{
		if (collider == null)
		{
			return null;
		}
		EnemyLifeHooks.Ensure();
		EnemyAgent enemyAgent = Owner(collider);
		if (!(enemyAgent != null) || !enemyAgent.Alive)
		{
			return null;
		}
		return enemyAgent;
	}

	private static EnemyAgent? Owner(Collider collider)
	{
		IntPtr pointer = collider.Pointer;
		if (Owners.TryGetValue(pointer, out (Collider, EnemyAgent) value))
		{
			return value.Item2;
		}
		EnemyAgent enemyAgent = collider.GetComponentInParent<IDamageable>()?.GetBaseAgent()?.TryCast<EnemyAgent>();
		if (enemyAgent == null)
		{
			return null;
		}
		Owners.Add(pointer, (collider, enemyAgent));
		if (!LimbKeys.TryGetValue(enemyAgent.Pointer, out List<IntPtr> value2))
		{
			LimbKeys.Add(enemyAgent.Pointer, value2 = new List<IntPtr>());
		}
		value2.Add(pointer);
		return enemyAgent;
	}

	public static EnemyAgent? FromCollider(Collider? collider, Agent context)
	{
		EnemyAgent enemyAgent = FromCollider(collider);
		if (!(enemyAgent != null) || enemyAgent.DimensionIndex != context.DimensionIndex)
		{
			return null;
		}
		return enemyAgent;
	}

	public static SlowLease Slow(EnemyAgent agent, float factor, string owner)
	{
		SlowLease slowLease = new SlowLease(agent, owner);
		Animator animator = ((agent == null || agent.WasCollected) ? null : agent.Anim);
		if (animator == null || animator.WasCollected)
		{
			return slowLease;
		}
		EnemyLifeHooks.Ensure();
		int id;
		float want = Slows.Add(agent.Pointer, animator.speed, factor, out id);
		slowLease.Id = id;
		WriteSpeed(slowLease, animator, want);
		return slowLease;
	}

	internal static bool SlowHeld(SlowLease lease)
	{
		if (lease.Id != 0 && !lease.Enemy.WasCollected)
		{
			return Slows.Has(lease.Enemy.Pointer, lease.Id);
		}
		return false;
	}

	internal static void SlowRefresh(SlowLease lease)
	{
		Animator animator = (lease.Enemy.WasCollected ? null : lease.Enemy.Anim);
		if (!(animator == null) && !animator.WasCollected && lease.Id != 0 && Slows.Refresh(lease.Enemy.Pointer, lease.Id, animator.speed, out var speed) && Math.Abs(animator.speed - speed) > 0.001f)
		{
			WriteSpeed(lease, animator, speed);
		}
	}

	internal static void SlowEnd(SlowLease lease)
	{
		if (lease.Id != 0 && !lease.Enemy.WasCollected)
		{
			Animator anim = lease.Enemy.Anim;
			float speed2;
			if (anim == null || anim.WasCollected)
			{
				Slows.RemoveAll(lease.Enemy.Pointer, 0f, out var _);
			}
			else if (Slows.Remove(lease.Enemy.Pointer, lease.Id, anim.speed, out speed2))
			{
				anim.speed = speed2;
			}
		}
	}

	private static void WriteSpeed(SlowLease lease, Animator anim, float want)
	{
		anim.speed = want;
		lease.ReadBack = Math.Abs(anim.speed - want) <= 0.001f;
		if (!lease.ReadBack)
		{
			Plugin.Logger.ErrorOnce("core-set-enemys-animator-speed-but-read", lease.Owner + " set an enemy's animator speed to " + want + " but read " + anim.speed + " back; that enemy is not slowed.");
		}
	}

	public static SlowZoneLease SlowZone(Vector3 centre, float radius, float factor, float seconds, string owner, Func<EnemyAgent, bool>? admit = null)
	{
		if (!(radius > 0f))
		{
			throw new ArgumentOutOfRangeException("radius");
		}
		if (!(seconds > 0f))
		{
			throw new ArgumentOutOfRangeException("seconds");
		}
		if (!(factor >= 0f))
		{
			throw new ArgumentOutOfRangeException("factor");
		}
		SlowZoneLease slowZoneLease = new SlowZoneLease(centre, radius, factor, Time.time + seconds, owner, admit);
		Zones.Add(slowZoneLease);
		_nextZonePass = 0f;
		return slowZoneLease;
	}

	internal static void TickZones(float now)
	{
		if (Zones.Count == 0 || now < _nextZonePass)
		{
			return;
		}
		_nextZonePass = now + 0.1f;
		for (int num = Zones.Count - 1; num >= 0; num--)
		{
			if (now >= Zones[num].Ends)
			{
				ZoneEnd(Zones[num]);
			}
		}
		foreach (SlowZoneLease zone in Zones)
		{
			zone.Pass++;
			ReadOnlySpan<EnemyAgent> readOnlySpan = Near(zone.Centre, zone.Radius);
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				EnemyAgent enemyAgent = readOnlySpan[i];
				Animator anim = enemyAgent.Anim;
				if (anim == null || anim.WasCollected)
				{
					continue;
				}
				EnemyLocomotion locomotion = enemyAgent.Locomotion;
				if ((locomotion != null && locomotion.CurrentStateEnum == ES_StateEnum.StuckInGlue) || (zone.Admit != null && !zone.Admit(enemyAgent)))
				{
					continue;
				}
				IntPtr pointer = enemyAgent.Pointer;
				if (zone.Leases.TryGetValue(pointer, out SlowZoneLease.Held value))
				{
					if (value.Lease.Active)
					{
						value.Lease.Refresh();
					}
					else
					{
						value.Lease = Slow(enemyAgent, zone.Factor, zone.Owner);
					}
				}
				else
				{
					Dictionary<IntPtr, SlowZoneLease.Held> leases = zone.Leases;
					SlowZoneLease.Held obj = new SlowZoneLease.Held
					{
						Lease = Slow(enemyAgent, zone.Factor, zone.Owner)
					};
					value = obj;
					leases[pointer] = obj;
				}
				value.Pass = zone.Pass;
				if (value.Lease.Active && value.Lease.ReadBack)
				{
					zone.SlowedSet.Add(pointer);
				}
				else if (!value.Lease.ReadBack)
				{
					zone.Mismatches++;
				}
			}
			ZoneGone.Clear();
			foreach (KeyValuePair<IntPtr, SlowZoneLease.Held> lease in zone.Leases)
			{
				if (lease.Value.Pass != zone.Pass)
				{
					ZoneGone.Add(lease.Key);
				}
			}
			foreach (IntPtr item in ZoneGone)
			{
				zone.Leases.Remove(item, out SlowZoneLease.Held value2);
				value2.Lease.Dispose();
			}
			ZoneGone.Clear();
		}
	}

	internal static void ZoneEnd(SlowZoneLease zone)
	{
		if (!zone.Active)
		{
			return;
		}
		zone.Active = false;
		Zones.Remove(zone);
		foreach (SlowZoneLease.Held value in zone.Leases.Values)
		{
			value.Lease.Dispose();
		}
		zone.Leases.Clear();
	}

	public static EnemyAlert Alert(EnemyAgent enemy)
	{
		return Alert(enemy.Alive, enemy.AI, enemy.Locomotion);
	}

	public static EnemyAlert Alert(bool alive, EnemyAI? ai, EnemyLocomotion? locomotion)
	{
		if (!alive || (object)ai == null)
		{
			return EnemyAlert.Off;
		}
		return Alert(ai.Mode, (int)(locomotion?.CurrentStateEnum ?? ES_StateEnum.None));
	}

	public static EnemyAlert Alert(AgentMode mode, int locomotionState)
	{
		return EnemyAlerts.Settle(mode switch
		{
			AgentMode.Off => EnemyAlert.Off,
			AgentMode.Hibernate => EnemyAlert.Sleeping,
			AgentMode.Agressive => EnemyAlert.Hunting,
			_ => EnemyAlert.Awake,
		}, locomotionState);
	}

	internal static void Register(EnemyAgent enemy)
	{
		if (enemy == null || SlotOf.ContainsKey(enemy.Pointer))
		{
			return;
		}
		int num;
		if (Vacant.Count > 0)
		{
			num = Vacant.Pop();
		}
		else
		{
			num = _slotCount++;
			if (num >= _live.Length)
			{
				Array.Resize(ref _live, _live.Length * 2);
				Array.Resize(ref _generations, _live.Length);
			}
			_generations[num]++;
		}
		_live[num] = enemy;
		SlotOf.Add(enemy.Pointer, num);
		_liveCount++;
		_liveVersion++;
	}

	internal static void Unregister(EnemyAgent enemy)
	{
		if (!(enemy == null) && SlotOf.Remove(enemy.Pointer, out var value))
		{
			_live[value] = null;
			_generations[value]++;
			Vacant.Push(value);
			_liveCount--;
			_liveVersion++;
		}
	}

	internal static void Forget(EnemyAgent enemy)
	{
		if (Slows.Count > 0)
		{
			Animator animator = (enemy.WasCollected ? null : enemy.Anim);
			bool flag = animator != null && !animator.WasCollected;
			if (Slows.RemoveAll(enemy.Pointer, flag ? animator.speed : 0f, out var speed) && flag)
			{
				animator.speed = speed;
			}
		}
		if (!LimbKeys.Remove(enemy.Pointer, out List<IntPtr> value))
		{
			return;
		}
		foreach (IntPtr item in value)
		{
			Owners.Remove(item);
		}
	}

	internal static void Clear()
	{
		foreach (SlowZoneLease zone in Zones)
		{
			zone.Active = false;
			zone.Leases.Clear();
		}
		Zones.Clear();
		_nextZonePass = 0f;
		Slows.Clear();
		Array.Clear(_found, 0, _found.Length);
		Array.Clear(_limbs, 0, _limbs.Length);
		Array.Clear(_live, 0, _live.Length);
		_slotCount = (_liveCount = 0);
		_liveVersion++;
		_seeded = false;
		SlotOf.Clear();
		Vacant.Clear();
		Seen.Clear();
		_foundCount = 0;
		Owners.Clear();
		LimbKeys.Clear();
	}
}
