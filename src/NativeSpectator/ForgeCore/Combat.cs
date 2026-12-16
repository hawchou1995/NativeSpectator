using System;
using AIGraph;
using Agents;
using Enemies;
using FirstPersonItem;
using Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class Combat
{
	public readonly record struct BulletProfile(float Damage, float Stagger, float Precision, float Range);

	public class Shot
	{
		private const int RayBuffer = 64;

		private readonly Weapon.WeaponHitData _hit = new Weapon.WeaponHitData();

		private readonly Il2CppStructArray<RaycastHit> _rays = new Il2CppStructArray<RaycastHit>(64L);

		public Vector3 Start { get; private set; }

		public Vector3 End { get; private set; }

		public bool HasHit { get; private set; }

		public IDamageable? Receiver
		{
			get
			{
				Collider collider = (HasHit ? _hit.rayHit.collider : null);
				if (!(collider != null))
				{
					return null;
				}
				return collider.GetComponentInParent<IDamageable>();
			}
		}

		public void Trace(BulletWeapon weapon, in BulletProfile profile)
		{
			Camera lookCamera = weapon.Owner.FPItemHolder.m_LookCamera;
			if (lookCamera == null)
			{
				throw new InvalidOperationException("The held gun has no camera.");
			}
			Transform transform = lookCamera.transform;
			Trace(weapon, in profile, transform.position, transform.forward);
		}

		public void Trace(BulletWeapon weapon, in BulletProfile profile, Vector3 origin, Vector3 direction)
		{
			PlayerAgent owner = weapon.Owner;
			FirstPersonItemHolder fPItemHolder = owner.FPItemHolder;
			Camera lookCamera = fPItemHolder.m_LookCamera;
			Transform muzzleAlign = weapon.MuzzleAlign;
			if (lookCamera == null || muzzleAlign == null)
			{
				throw new InvalidOperationException("The held gun has no camera or muzzle.");
			}
			direction.Normalize();
			Prepare(owner, in profile, origin, direction, profile.Range);
			RaycastHit hit;
			Vector3 obj = (Cast(origin, direction, profile.Range, owner, out hit) ? hit.point : (origin + direction * profile.Range));
			Vector3 vector = ShownMuzzle(fPItemHolder, lookCamera, muzzleAlign, origin);
			Vector3 vector2 = obj - vector;
			Start = vector;
			float num = vector2.x * vector2.x + vector2.y * vector2.y + vector2.z * vector2.z;
			if (num < 0.0001f)
			{
				End = vector;
				HasHit = false;
				return;
			}
			float num2 = MathF.Sqrt(num);
			Vector3 vector3 = vector2 / num2;
			float num3 = MathF.Min(profile.Range, num2 + 0.025f);
			Prepare(owner, in profile, vector, vector3, num3);
			HasHit = Cast(vector, vector3, num3, owner, out var hit2);
			End = (HasHit ? hit2.point : (vector + vector3 * num3));
		}

		public void Trace(PlayerAgent owner, in BulletProfile profile, Vector3 start, Vector3 direction)
		{
			direction.Normalize();
			Prepare(owner, in profile, start, direction, profile.Range);
			HasHit = Cast(start, direction, profile.Range, owner, out var hit);
			Start = start;
			End = (HasHit ? hit.point : (start + direction * profile.Range));
		}

		private bool Cast(Vector3 start, Vector3 direction, float range, PlayerAgent owner, out RaycastHit hit)
		{
			if (!ShooterRay(owner, start, direction, range, out hit))
			{
				return false;
			}
			_hit.rayHit = hit;
			return true;
		}

		public bool VisibleTarget(PlayerAgent owner, Vector3 start, Vector3 point, Collider target, out RaycastHit hit)
		{
			Vector3 v = point - start;
			if (Vec.SqrLength(v) < 1E-06f)
			{
				return RayTarget(start, point, target, out hit);
			}
			hit = default(RaycastHit);
			if (!Cast(start, v.normalized, Vec.Length(v) + 0.025f, owner, out var hit2))
			{
				return false;
			}
			IDamageable componentInParent = hit2.collider.GetComponentInParent<IDamageable>();
			IDamageable componentInParent2 = target.GetComponentInParent<IDamageable>();
			if (componentInParent == null || componentInParent2 == null || ReceiverIdentity(componentInParent) != ReceiverIdentity(componentInParent2))
			{
				return false;
			}
			hit = hit2;
			return true;
		}

		public bool RayTarget(Vector3 origin, Vector3 point, Collider target, out RaycastHit hit)
		{
			Vector3 v = point - origin;
			if (Vec.SqrLength(v) < 1E-06f)
			{
				v = target.bounds.center - origin;
			}
			Vector3 vector = ((Vec.SqrLength(v) > 1E-06f) ? v.normalized : Vec.Up);
			if (Vec.SqrLength(target.ClosestPoint(origin) - origin) >= 1E-08f)
			{
				return ReceiverRay(origin, vector, Vec.Length(v) + 0.025f, target, out hit);
			}
			bool inside;
			float num = ReceiverBounds(target, origin, out inside).size.magnitude + 0.05f;
			bool flag = ReceiverRay(origin, vector, num, target, out hit);
			RaycastHit hit2;
			bool flag2 = ReceiverRay(origin + vector * num, -vector, num, target, out hit2, exitsContainingColliders: true);
			if (flag2 && (!flag || hit2.distance < hit.distance))
			{
				hit = hit2;
			}
			if (flag || flag2)
			{
				hit.distance = 0f;
			}
			return flag || flag2;
		}

		public bool ContactTarget(Vector3 origin, Vector3 direction, RaycastHit contact, out RaycastHit hit)
		{
			Collider collider = contact.collider;
			if (collider == null)
			{
				hit = default(RaycastHit);
				return false;
			}
			direction = direction.normalized;
			Vector3 obj = ((contact.distance > 0f) ? contact.point : collider.ClosestPoint(origin));
			float num = Vector3.Dot(obj - origin, direction);
			Vector3 vector = obj - direction * num;
			bool inside;
			Bounds bounds = ReceiverBounds(collider, vector, out inside);
			float num2 = (inside ? (Vec.Length(bounds.size) + 0.05f) : 0f);
			bool num3 = ReceiverRay(vector - direction * num2, direction, MathF.Max(0f, num) + num2 + 0.025f, collider, out hit);
			if (num3)
			{
				hit.distance = contact.distance;
			}
			return num3;
		}

		private static Bounds ReceiverBounds(Collider collider, Vector3 point, out bool inside)
		{
			Bounds bounds = collider.bounds;
			inside = Vec.SqrLength(collider.ClosestPoint(point) - point) < 1E-08f;
			Il2CppReferenceArray<Dam_EnemyDamageLimb> il2CppReferenceArray = collider.GetComponentInParent<IDamageable>()?.GetBaseDamagable()?.TryCast<Dam_EnemyDamageBase>()?.DamageLimbs;
			if (il2CppReferenceArray != null)
			{
				for (int i = 0; i < il2CppReferenceArray.Length; i++)
				{
					Collider collider2 = il2CppReferenceArray[i]?.GetComponent<Collider>();
					if ((object)collider2 != null && collider2.enabled && collider2.gameObject.activeInHierarchy)
					{
						bounds.Encapsulate(collider2.bounds);
						inside |= Vec.SqrLength(collider2.ClosestPoint(point) - point) < 1E-08f;
					}
				}
			}
			return bounds;
		}

		private bool ReceiverRay(Vector3 origin, Vector3 direction, float distance, Collider target, out RaycastHit hit, bool exitsContainingColliders = false)
		{
			hit = default(RaycastHit);
			IDamageable componentInParent = target.GetComponentInParent<IDamageable>();
			if (componentInParent == null)
			{
				return false;
			}
			long num = ReceiverIdentity(componentInParent);
			int num2 = Physics.RaycastNonAlloc(origin, direction, _rays, distance, LayerManager.MASK_BULLETWEAPON_RAY, QueryTriggerInteraction.UseGlobal);
			if (num2 == _rays.Length)
			{
				throw new InvalidOperationException("The limb ray buffer is full; a truncated hit is refused.");
			}
			float num3 = float.PositiveInfinity;
			for (int i = 0; i < num2; i++)
			{
				RaycastHit raycastHit = _rays[i];
				Collider collider = raycastHit.collider;
				IDamageable damageable = collider?.GetComponentInParent<IDamageable>();
				if (collider == null || damageable == null || ReceiverIdentity(damageable) != num)
				{
					continue;
				}
				float num4 = raycastHit.distance;
				if (exitsContainingColliders)
				{
					Vector3 vector = origin + direction * distance;
					if (Vec.SqrLength(collider.ClosestPoint(vector) - vector) >= 1E-08f)
					{
						continue;
					}
					num4 = (raycastHit.distance = distance - num4);
				}
				if (!(num4 >= num3))
				{
					num3 = num4;
					hit = raycastHit;
				}
			}
			return float.IsFinite(num3);
		}

		private void Prepare(PlayerAgent owner, in BulletProfile profile, Vector3 origin, Vector3 direction, float range)
		{
			_hit.owner = owner;
			_hit.fireAtPos = origin;
			_hit.fireDir = direction;
			_hit.hasFireDir = true;
			_hit.angOffsetX = 0f;
			_hit.angOffsetY = 0f;
			_hit.randomSpread = 0f;
			_hit.maxRayDist = range;
			_hit.damage = profile.Damage;
			_hit.staggerMulti = profile.Stagger;
			_hit.precisionMulti = profile.Precision;
			_hit.damageFalloff = new Vector2(profile.Range, profile.Range);
			_hit.vfxBulletHit = null;
			_hit.gearCategoryId = 0u;
		}

		public void ResolveHit(PlayerAgent owner, in BulletProfile profile, Vector3 start, Vector3 direction, RaycastHit hit)
		{
			if (!float.IsFinite(Vec.SqrLength(direction)) || Vec.SqrLength(direction) < 1E-08f)
			{
				throw new InvalidOperationException("The hit has no travel direction.");
			}
			Prepare(owner, in profile, start, direction.normalized, profile.Range);
			_hit.rayHit = hit;
			Start = start;
			End = hit.point;
			HasHit = true;
		}

		public void Apply()
		{
			if (HasHit)
			{
				Submit(_hit);
			}
		}

		public void Apply(float damage, float stagger)
		{
			_hit.damage = damage;
			_hit.staggerMulti = stagger;
			Apply();
		}

		protected virtual void Submit(Weapon.WeaponHitData hit)
		{
			PlayerAgent agent = hit.owner ?? throw new InvalidOperationException("A hit requires its shooter.");
			Collider collider = hit.rayHit.collider;
			if (!(collider == null) && !IsPartOf(collider, agent))
			{
				Bullet(hit);
			}
		}

		public static RaycastHit OverlapContact(Collider collider, Vector3 origin, Vector3 direction)
		{
			RaycastHit result = default(RaycastHit);
			result.m_Collider = collider.GetInstanceID();
			result.point = collider.ClosestPoint(origin);
			result.normal = -direction;
			result.distance = 0f;
			return result;
		}
	}

	private const int ShooterRaySteps = 32;

	private static IntPtr _killing;

	private static Action<EnemyAgent, Agent?>? _killed;

	private static bool _watching;

	private static Action<float, bool, uint>? _ownHit;

	private static Action<OwnHit>? _ownHitOnEnemy;

	private static Action<OwnHitPrediction>? _predicted;

	private static Action<OwnPrediction>? _predictedOnEnemy;

	private static Action<OwnHitCorrection>? _corrected;

	private static Action<OwnCorrection>? _correctedOnEnemy;

	private static readonly PredictionBook Book = new PredictionBook();

	internal static bool OwnHitHeard
	{
		get
		{
			if (_ownHit == null && _ownHitOnEnemy == null && _predicted == null && _predictedOnEnemy == null && _corrected == null)
			{
				return _correctedOnEnemy != null;
			}
			return true;
		}
	}

	public static event Action<EnemyAgent, Agent?>? Killed
	{
		add
		{
			if (!_watching)
			{
				GameHooks.EnemyBulletReceived.Around(delegate((Dam_EnemyDamageBase Receiver, pBulletDamageData Data) call)
				{
					if (Session.IsHost)
					{
						EnemyAgent owner = call.Receiver.Owner;
						if ((object)owner != null)
						{
							return owner.Alive;
						}
					}
					return false;
				}, BulletSettled);
				_watching = true;
			}
			_killed = (Action<EnemyAgent, Agent>)Delegate.Combine(_killed, value);
		}
		remove
		{
			_killed = (Action<EnemyAgent, Agent>)Delegate.Remove(_killed, value);
		}
	}

	public static event Action<OwnHitPrediction>? OwnHitPredicted
	{
		add
		{
			OwnHits.Watch();
			_predicted = (Action<OwnHitPrediction>)Delegate.Combine(_predicted, value);
		}
		remove
		{
			_predicted = (Action<OwnHitPrediction>)Delegate.Remove(_predicted, value);
		}
	}

	public static event Action<OwnHitCorrection>? OwnHitCorrected
	{
		add
		{
			OwnHits.Watch();
			_corrected = (Action<OwnHitCorrection>)Delegate.Combine(_corrected, value);
		}
		remove
		{
			_corrected = (Action<OwnHitCorrection>)Delegate.Remove(_corrected, value);
		}
	}

	public static event Action<float, bool, uint>? OwnHitSettled
	{
		add
		{
			OwnHits.Watch();
			_ownHit = (Action<float, bool, uint>)Delegate.Combine(_ownHit, value);
		}
		remove
		{
			_ownHit = (Action<float, bool, uint>)Delegate.Remove(_ownHit, value);
		}
	}

	public static void Explode(Vector3 position, float radius, float damage, float force)
	{
		if (!(damage <= 0f))
		{
			DamageUtil.DoExplosionDamage(position, radius, damage, LayerManager.MASK_EXPLOSION_TARGETS, LayerManager.MASK_EXPLOSION_BLOCKERS, force > 0f, force);
		}
	}

	public static void Explode(Vector3 position, float radius, float damage, float force, int targetMask, bool applyForce, DamageUtil.ExplosionDamageType type, uint sourceId)
	{
		DamageUtil.DoExplosionDamage_Capsule(position, Vec.Zero, radius, 0f, radius, 0f, damage, targetMask, LayerManager.MASK_EXPLOSION_BLOCKERS, applyForce, force, null, type, sourceId);
	}

	public static bool Noise(Vector3 position, float radius, AIG_CourseNode? node)
	{
		return Noise(position, 0f, radius, 1f, node, NM_NoiseType.InstaDetect, includeNeighbours: true, raycastFirstNode: false);
	}

	public static bool Noise(Vector3 position, float radius, int preferredDimension = -1)
	{
		if (radius > 0f && Level.CourseNodeAt(position, 1f, out AIG_CourseNode node, out int _, preferredDimension))
		{
			return Noise(position, radius, node);
		}
		return false;
	}

	public static bool Noise(Vector3 position, float radiusMin, float radiusMax, float verticalScale, AIG_CourseNode? node, NM_NoiseType type, bool includeNeighbours, bool raycastFirstNode, PlayerAgent? maker = null)
	{
		if (radiusMax <= 0f || node == null || node.WasCollected)
		{
			return false;
		}
		NoiseManager.MakeNoise(new NM_NoiseData
		{
			noiseMaker = ((maker == null) ? null : new INM_NoiseMaker(maker.Pointer)),
			node = node,
			position = position,
			radiusMin = radiusMin,
			radiusMax = radiusMax,
			yScale = verticalScale,
			type = type,
			includeToNeightbourAreas = includeNeighbours,
			raycastFirstNode = raycastFirstNode
		});
		return true;
	}

	public static DamageSettlement Fire(Dam_SyncedDamageBase receiver, float damage, Agent? source)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.FireDamage(damage, source);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Push(Dam_SyncedDamageBase receiver, float strength, Agent? source, Vector3 position, Vector3 direction)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.PushDamage(strength, source, position, direction);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Melee(Dam_EnemyDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction, float staggerMultiplier)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.MeleeDamage(damage, source, position, direction, staggerMultiplier);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement ExplosionDamage(Dam_SyncedDamageBase receiver, float damage, Vector3 position, Vector3 force)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.ExplosionDamage(damage, position, force);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement BulletDamage(Dam_SyncedDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction, Vector3 normal)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.BulletDamage(damage, source, position, direction, normal);
		return new DamageSettlement(health, receiver.Health);
	}

	public static void Force(Dam_EnemyDamageBase receiver, Vector3 origin, float magnitude)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		receiver.SendExplosionForce(origin, magnitude);
	}

	public static bool Bullet(Weapon.WeaponHitData hit)
	{
		return BulletWeapon.BulletHit(hit, doDamage: true);
	}

	public static bool ShooterRay(Agent shooter, Vector3 start, Vector3 direction, float range, out RaycastHit hit)
	{
		if (shooter == null)
		{
			throw new ArgumentNullException("shooter");
		}
		float num = 0f;
		for (int i = 0; i < 32; i++)
		{
			if (!Physics.Raycast(start + direction * num, direction, out hit, range - num, LayerManager.MASK_BULLETWEAPON_RAY, QueryTriggerInteraction.UseGlobal))
			{
				hit = default(RaycastHit);
				return false;
			}
			Collider collider = hit.collider;
			float distance = hit.distance;
			if (collider != null && !IsPartOf(collider, shooter))
			{
				hit.distance = distance + num;
				return true;
			}
			num += distance + 0.01f;
			if (num >= range)
			{
				hit = default(RaycastHit);
				return false;
			}
		}
		hit = default(RaycastHit);
		throw new InvalidOperationException("A ray crossed too many shooter colliders; no hit found.");
	}

	public static long ReceiverIdentity(IDamageable receiver)
	{
		return (receiver.GetBaseDamagable() ?? receiver).Pointer.ToInt64();
	}

	public static bool IsPartOf(Collider collider, Agent agent)
	{
		if (!(collider.GetComponentInParent<IDamageable>()?.GetBaseAgent()?.Pointer == agent.Pointer))
		{
			IntPtr? intPtr = collider.GetComponentInParent<Agent>()?.Pointer;
			IntPtr pointer = agent.Pointer;
			if (!intPtr.HasValue)
			{
				return false;
			}
			if (!intPtr.HasValue)
			{
				return true;
			}
			return intPtr.GetValueOrDefault() == pointer;
		}
		return true;
	}

	public static bool DirectReceiver(Agent context, Collider collider, out long identity)
	{
		identity = 0L;
		if (IsPartOf(collider, context))
		{
			return false;
		}
		IDamageable componentInParent = collider.GetComponentInParent<IDamageable>();
		if (componentInParent == null)
		{
			return false;
		}
		Agent baseAgent = componentInParent.GetBaseAgent();
		if (baseAgent != null && (!baseAgent.Alive || baseAgent.DimensionIndex != context.DimensionIndex))
		{
			return false;
		}
		identity = ReceiverIdentity(componentInParent);
		return true;
	}

	public static void AreaDamage(Vector3 centre, float radius, float damage, float edgeShare, float force, BlastLine line, AIG_CourseNode? room = null, EnemyAgent? struck = null)
	{
		if (radius <= 0f || damage <= 0f || edgeShare < 0f || edgeShare > 1f)
		{
			throw new ArgumentOutOfRangeException("radius");
		}
		if (struck != null && struck.Alive)
		{
			HurtByBlast(struck, damage, centre, force);
		}
		ReadOnlySpan<EnemyAgent> readOnlySpan = Enemies.Near(centre, radius);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			EnemyAgent enemyAgent = readOnlySpan[i];
			if (!(enemyAgent == null) && enemyAgent.Alive && !(enemyAgent == struck) && (room == null || NativeObjects.Same(enemyAgent.CourseNode, room)))
			{
				Vector3 vector = Enemies.AimPoint(enemyAgent);
				if (!((line == BlastLine.FromFloor) ? (!Level.HasSight(centre, vector)) : Physics.Linecast(centre, vector, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore)))
				{
					HurtByBlast(enemyAgent, damage * (1f + (edgeShare - 1f) * Mathf.Clamp01((vector - centre).magnitude / radius)), centre, force);
				}
			}
		}
	}

	private static void HurtByBlast(EnemyAgent enemy, float damage, Vector3 centre, float force)
	{
		Vector3 vector = Enemies.AimPoint(enemy) - centre;
		float magnitude = vector.magnitude;
		DamageSettlement damageSettlement = ExplosionDamage(enemy.Damage, damage, centre, ((magnitude > 0.01f) ? (vector / magnitude) : Vec.Up) * force);
		if (enemy.Alive && damageSettlement.HealthAfter == damageSettlement.HealthBefore)
		{
			Plugin.Logger.ErrorOnce("core-area-damage-no-damage", "a " + damage + " area blast left a " + enemy.EnemyData?.name + " at " + damageSettlement.HealthBefore + " health.");
		}
	}

	public static DamageSettlement BulletDamage(Dam_EnemyDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction, Vector3 normal, bool directionalBonus, int limbIndex, float staggerMultiplier, float precisionMultiplier)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.BulletDamage(damage, source, position, direction, normal, directionalBonus, limbIndex, staggerMultiplier, precisionMultiplier);
		return new DamageSettlement(health, receiver.Health);
	}

	public static void BulletDamage(Dam_EnemyDamageLimb limb, float damage, Agent? source, Vector3 position, Vector3 direction, Vector3 normal, bool directionalBonus, float staggerMultiplier, float precisionMultiplier)
	{
		if (limb == null)
		{
			throw new ArgumentNullException("limb");
		}
		limb.BulletDamage(damage, source, position, direction, normal, directionalBonus, staggerMultiplier, precisionMultiplier);
	}

	public static DamageSettlement Melee(Dam_EnemyDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction, int limbIndex, float staggerMultiplier, float precisionMultiplier)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.MeleeDamage(damage, source, position, direction, limbIndex, staggerMultiplier, precisionMultiplier);
		return new DamageSettlement(health, receiver.Health);
	}

	public static void Kill(Dam_EnemyDamageBase receiver)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		if (receiver.Owner == null || !receiver.Owner.Alive)
		{
			return;
		}
		Vector3 position = receiver.transform.position;
		if (!Session.IsHost)
		{
			Melee(receiver, receiver.DamageMax, null, position, Vector3.up, 0, 1f, 1f);
			return;
		}
		_killing = receiver.Pointer;
		try
		{
			receiver.ProcessReceivedDamage(receiver.DamageMax, null, position, Vector3.up, ES_HitreactType.Heavy, tryForceHitreact: true);
		}
		finally
		{
			_killing = IntPtr.Zero;
		}
	}

	internal static bool TakeKill(Dam_EnemyDamageBase receiver)
	{
		if (_killing == IntPtr.Zero || receiver.Pointer != _killing)
		{
			return false;
		}
		_killing = IntPtr.Zero;
		return true;
	}

	public static DamageSettlement ExplosionDamage(Dam_EnemyDamageBase receiver, float damage, Vector3 position, Vector3 force, int limbIndex)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.ExplosionDamage(damage, position, force, limbIndex);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Melee(Dam_PlayerDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.MeleeDamage(damage, source, position, direction);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Tentacle(Dam_PlayerDamageBase receiver, float damage, Agent? source, Vector3 position)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.TentacleAttackDamage(damage, source, position);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Projectile(Dam_PlayerDamageBase receiver, float damage, Vector3 position)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.ShooterProjectileDamage(damage, position);
		return new DamageSettlement(health, receiver.Health);
	}

	public static DamageSettlement Fall(Dam_PlayerDamageBase receiver, float damage)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		float health = receiver.Health;
		receiver.FallDamage(damage);
		return new DamageSettlement(health, receiver.Health);
	}

	public static bool GunLowered(PlayerAgent owner)
	{
		return HolderLowered(owner.FPItemHolder);
	}

	private static bool HolderLowered(FirstPersonItemHolder? holder)
	{
		if (holder == null)
		{
			return false;
		}
		if (!holder.ItemRelaxedTrigger)
		{
			return holder.CurrentItemState?.TryCast<FPIS_Relaxed>() != null;
		}
		return true;
	}

	public static Vector3 ShownMuzzle(BulletWeapon weapon, Vector3 eye)
	{
		FirstPersonItemHolder fPItemHolder = weapon.Owner.FPItemHolder;
		Camera lookCamera = fPItemHolder.m_LookCamera;
		Transform muzzleAlign = weapon.MuzzleAlign;
		if (lookCamera == null || muzzleAlign == null)
		{
			throw new InvalidOperationException("The held gun has no camera or muzzle.");
		}
		return ShownMuzzle(fPItemHolder, lookCamera, muzzleAlign, eye);
	}

	internal static Vector3 ShownMuzzle(FirstPersonItemHolder holder, Camera camera, Transform muzzle, Vector3 eye)
	{
		Camera itemLayerCamera = holder.m_ItemLayerCamera;
		Vector3 vector;
		if (HolderLowered(holder))
		{
			Transform transform = camera.transform;
			vector = GunPose.RaisedMuzzle(transform.position, transform.right, transform.up, transform.forward);
		}
		else
		{
			Vector3 position = muzzle.position;
			vector = ((itemLayerCamera == null) ? position : camera.ViewportToWorldPoint(itemLayerCamera.WorldToViewportPoint(position)));
		}
		Vector3 vector2 = vector - eye;
		float num = vector2.x * vector2.x + vector2.y * vector2.y + vector2.z * vector2.z;
		if (num <= 0.0001f)
		{
			return vector;
		}
		float num2 = MathF.Sqrt(num);
		Vector3 vector3 = vector2 / num2;
		if (Physics.Raycast(eye, vector3, out var hitInfo, num2, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore))
		{
			vector = hitInfo.point - vector3 * 0.025f;
		}
		return vector;
	}

	public static void RaiseGun(PlayerAgent owner)
	{
		owner.FPItemHolder?.DontRelax();
	}

	public static double HealthPacketStep(double maximum)
	{
		return 2.0 * maximum / 65535.0;
	}

	private static void BulletSettled((Dam_EnemyDamageBase Receiver, pBulletDamageData Data) call, bool wasAlive, bool ran)
	{
		EnemyAgent owner = call.Receiver.Owner;
		if (wasAlive && !(owner == null) && !owner.Alive)
		{
			Agent arg = null;
			if (call.Data.source.TryGet(out var comp))
			{
				arg = comp;
			}
			Plugin.Logger.RaiseEach<EnemyAgent, Agent>(_killed, owner, arg, "core-combat-killed-handler-failed", "Combat.Killed");
		}
	}

	internal static void HearOwnPredictions(Action<OwnPrediction> reader)
	{
		OwnHits.Watch();
		_predictedOnEnemy = (Action<OwnPrediction>)Delegate.Combine(_predictedOnEnemy, reader);
	}

	internal static void HearOwnCorrections(Action<OwnCorrection> reader)
	{
		OwnHits.Watch();
		_correctedOnEnemy = (Action<OwnCorrection>)Delegate.Combine(_correctedOnEnemy, reader);
	}

	internal static void Predict(Dam_EnemyDamageBase receiver, Vector3 at, float damage)
	{
		if (!receiver.IsImortal && OwnHits.Handle(receiver, out var handle))
		{
			float num = OwnHits.Health(receiver);
			long key = OwnHits.Key(handle);
			float before;
			float predicted;
			bool kill;
			if (!OwnHits.HostAnswers)
			{
				OwnPrediction hit = new OwnPrediction(receiver, key, at, Math.Min(Math.Max(0f, damage), Math.Max(0f, num)), num, Kill: false, 0u, Confirmable: false);
				RaisePrediction(in hit);
			}
			else if (!Book.Predict(key, damage, num, Frame.UnscaledTime, out before, out predicted, out kill))
			{
				Plugin.Logger.ErrorOnce("core-prediction-capacity", "More than " + 256 + " hit requests (or " + 128 + " enemies) of this player wait for the host's settlement: the hits past that are not predicted and show when the host settles them.");
			}
			else
			{
				OwnPrediction hit = new OwnPrediction(receiver, key, at, predicted, before, kill, kill ? OwnHits.TypeOf(receiver) : 0u, Confirmable: true);
				RaisePrediction(in hit);
			}
		}
	}

	private static void RaisePrediction(in OwnPrediction hit)
	{
		Plugin.Logger.RaiseEach(_predictedOnEnemy, hit, "core-own-hit-handler-failed", "Combat.HearOwnPredictions");
		Plugin.Logger.RaiseEach(_predicted, new OwnHitPrediction(hit.Damage, hit.Kill, hit.EnemyType, hit.Confirmable), "core-own-hit-handler-failed", "Combat.OwnHitPredicted");
	}

	private static void RaiseCorrection(in OwnHitCorrection change)
	{
		Plugin.Logger.RaiseEach(_corrected, change, "core-own-hit-handler-failed", "Combat.OwnHitCorrected");
	}

	private static void TakeBack(long key, in PredictionClosure closure)
	{
		if (closure.Changed)
		{
			Plugin.Logger.RaiseEach(_correctedOnEnemy, new OwnCorrection(key, closure.AmountDelta, closure.KillDelta), "core-own-hit-handler-failed", "Combat.HearOwnCorrections");
			OwnHitCorrection change = new OwnHitCorrection(closure.AmountDelta, closure.KillDelta, ShowKill: false, 0u);
			RaiseCorrection(in change);
		}
	}

	internal static void Settle(in OwnHit hit, long key, int hits, ushort stamp, byte count)
	{
		PredictionClosure predictionClosure = Book.Settle(key, hits, hit.Damage, hit.Killed, hit.Health, stamp, Frame.UnscaledTime, count);
		if (predictionClosure.Changed)
		{
			OwnHitCorrection change = new OwnHitCorrection(predictionClosure.AmountDelta, predictionClosure.KillDelta, predictionClosure.ShowKill, hit.EnemyType, predictionClosure.Unmatched > 0 && predictionClosure.AmountDelta > 0f);
			RaiseCorrection(in change);
		}
		OwnHit hit2 = hit with
		{
			Key = key,
			DamageDelta = predictionClosure.AmountDelta,
			KillDelta = predictionClosure.KillDelta,
			ShowKill = predictionClosure.ShowKill,
			Unmatched = predictionClosure.Unmatched
		};
		RaiseOwnHit(in hit2);
	}

	internal static void SettleHere(in OwnHit hit, long key, Vector3 at)
	{
		if (hit.Enemy != null)
		{
			OwnPrediction hit2 = new OwnPrediction(hit.Enemy, key, at, hit.Damage, hit.Health + hit.Damage, hit.Killed, hit.EnemyType, Confirmable: true);
			RaisePrediction(in hit2);
		}
		OwnHit hit3 = hit with
		{
			Key = key
		};
		RaiseOwnHit(in hit3);
	}

	internal static void ExpirePredictions()
	{
		if (Book.Open != 0)
		{
			float unscaledTime = Frame.UnscaledTime;
			long key;
			PredictionClosure closure;
			while (Book.Expire(unscaledTime, out key, out closure))
			{
				TakeBack(key, in closure);
			}
		}
	}

	internal static void ClearPredictions()
	{
		long key = 0L;
		PredictionClosure closure = Book.Clear();
		TakeBack(key, in closure);
	}

	internal static void ForgetEnemy(long key)
	{
		Book.Forget(key);
	}

	internal static void EnemyHealthTold(long key, float health, ushort stamp, byte count)
	{
		Book.Known(key, health, stamp, Frame.UnscaledTime, count);
	}

	internal static long EnemyKey(Dam_EnemyDamageBase enemy)
	{
		if (!OwnHits.Handle(enemy, out var handle))
		{
			return 0L;
		}
		return OwnHits.Key(handle);
	}

	internal static float EnemyHealth(long key, Dam_EnemyDamageBase enemy)
	{
		if (Session.IsHost || !Book.Remaining(key, out var level))
		{
			return OwnHits.Health(enemy);
		}
		return level;
	}

	internal static void HearOwnHits(Action<OwnHit> reader)
	{
		OwnHits.Watch();
		_ownHitOnEnemy = (Action<OwnHit>)Delegate.Combine(_ownHitOnEnemy, reader);
	}

	internal static void RaiseOwnHit(in OwnHit hit)
	{
		Plugin.Logger.RaiseEach(_ownHit, hit.Damage, hit.Killed, hit.EnemyType, "core-own-hit-handler-failed", "Combat.OwnHitSettled");
		Plugin.Logger.RaiseEach(_ownHitOnEnemy, hit, "core-own-hit-handler-failed", "Combat.HearOwnHits");
	}
}
