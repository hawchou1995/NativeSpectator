using System;
using Agents;
using CharacterDestruction;
using Enemies;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using Player;
using UnityEngine;
using UnityEngine.AI;

namespace ForgeCore;

public sealed class EnemyPuppet : IDisposable
{
	private enum EnemyPose : byte
	{
		Walk,
		Sleep,
		Wake,
		Climb,
		Leap
	}

	private readonly string _owner;

	private readonly AgentMode _mode;

	private readonly bool _rootMotion;

	private readonly bool _immortal;

	private readonly bool _noCulling;

	private readonly bool _keepState;

	private readonly float _speed;

	private readonly NavMeshAgent? _nav;

	private readonly bool _navEnabled;

	private readonly IntPtr _pointer;

	private readonly EnemyAI _ai;

	private readonly Animator _anim;

	private readonly Dam_EnemyDamageBase _damage;

	private readonly Transform _transform;

	private bool _disposed;

	private float _actionEnds;

	private bool _acting;

	private Vector3 _placed = new Vector3(float.PositiveInfinity, 0f, 0f);

	private EnemyPose _pose;

	private ES_StateEnum _walkState = ES_StateEnum.PathMove;

	private bool _detecting;

	public EnemyAgent Agent { get; }

	public float Rate
	{
		set
		{
			if (Held)
			{
				Animator anim = Agent.Anim;
				anim.speed = value;
				bool flag = value != 0f;
				if (anim.enabled != flag)
				{
					anim.enabled = flag;
				}
			}
		}
	}

	public int Retaken { get; private set; }

	public bool Held
	{
		get
		{
			if (!_disposed && !NativeObjects.Gone(Agent))
			{
				return Agent.Alive;
			}
			return false;
		}
	}

	public bool Acting => _acting;

	internal EnemyPuppet(EnemyAgent enemy, string owner)
	{
		Agent = enemy;
		_owner = owner;
		_ai = enemy.AI;
		_anim = enemy.Anim;
		_damage = enemy.Damage;
		_transform = enemy.transform;
		_mode = enemy.AI.Mode;
		_rootMotion = enemy.Anim.applyRootMotion;
		_immortal = enemy.Damage.IsImortal;
		_noCulling = enemy.ForceNoAnimationCulling;
		_speed = enemy.Anim.speed;
		_keepState = enemy.Anim.keepAnimatorControllerStateOnDisable;
		_nav = enemy.GetComponent<NavMeshAgent>();
		_navEnabled = _nav != null && _nav.enabled;
		enemy.Anim.keepAnimatorControllerStateOnDisable = true;
		Patches.Ensure("Puppets.AttackHold", typeof(PuppetAttackHook));
		_pointer = enemy.Pointer;
		PuppetAttackHook.Held.Add(_pointer);
		try
		{
			enemy.Locomotion.ChangeState(ES_StateEnum.PathMove);
		}
		catch (Exception ex)
		{
			Log.For(owner).ErrorOnce("core-puppet-enemy-could-not-leave-hibernation", "A puppet enemy could not leave its hibernation state: " + ex);
		}
		Hold();
	}

	private void Hold()
	{
		EnemyAgent agent = Agent;
		agent.AI.Mode = AgentMode.Off;
		agent.AI.SetNavMeshAgent(mode: false);
		if (_nav != null)
		{
			_nav.enabled = false;
		}
		agent.Anim.applyRootMotion = false;
		agent.Damage.IsImortal = true;
		agent.ForceNoAnimationCulling = true;
	}

	private bool Free(EnemyAI ai, Animator anim, Dam_EnemyDamageBase damage)
	{
		if (ai.Mode == AgentMode.Off && (_acting || !anim.applyRootMotion) && damage.IsImortal)
		{
			if (_nav != null)
			{
				return _nav.enabled;
			}
			return false;
		}
		return true;
	}

	public void Drive(Vector3 position, Quaternion rotation, Vector3 velocity)
	{
		if (Held)
		{
			EnemyAgent agent = Agent;
			EnemyAI ai = _ai;
			Animator anim = _anim;
			Dam_EnemyDamageBase damage = _damage;
			if (_acting && agent.Locomotion.CurrentStateEnum == _walkState)
			{
				_acting = false;
				Rehold(keepRootMotion: false);
			}
			if ((_acting || _pose == EnemyPose.Wake) && ai.Mode != 0)
			{
				ai.Mode = AgentMode.Off;
			}
			if (Free(ai, anim, damage))
			{
				Retaken++;
				Hold();
			}
			EndAction();
			if (!_acting)
			{
				anim.applyRootMotion = false;
			}
			if (_pose == EnemyPose.Sleep && !_acting && agent.Locomotion.CurrentStateEnum != ES_StateEnum.Hibernate)
			{
				Retaken++;
				Sleep();
			}
			_transform.SetPositionAndRotation(position, rotation);
			if (Vec.SqrLength(position - _placed) > 0.0001f)
			{
				_placed = position;
				agent.Position = position;
				agent.MovingCuller?.UpdatePosition(agent.DimensionIndex, position);
			}
			if (_pose == EnemyPose.Walk || _acting)
			{
				Vector3 vector = rotation * Vec.Forward;
				PuppetMotion.Local(velocity.x, velocity.z, vector.x, vector.z, out var forward, out var right);
				anim.SetBool(EnemyLocomotion.s_hashMoveOnGround, value: true);
				anim.SetFloat(EnemyLocomotion.s_hashForward, forward);
				anim.SetFloat(EnemyLocomotion.s_hashRight, right);
			}
		}
	}

	public void Stance(ES_StateEnum state, int variant, bool turn = false)
	{
		if (!Held || _acting)
		{
			return;
		}
		EnemyPose enemyPose;
		switch (state)
		{
		case ES_StateEnum.Hibernate:
			enemyPose = EnemyPose.Sleep;
			break;
		case ES_StateEnum.HibernateWakeUp:
			enemyPose = EnemyPose.Wake;
			break;
		case ES_StateEnum.ClimbLadder:
			enemyPose = EnemyPose.Climb;
			break;
		case ES_StateEnum.ShortcutJump:
		case ES_StateEnum.Jump:
			enemyPose = EnemyPose.Leap;
			break;
		default:
			enemyPose = EnemyPose.Walk;
			break;
		}
		EnemyPose enemyPose2 = enemyPose;
		ES_StateEnum eS_StateEnum = ((state == ES_StateEnum.PathMoveFlyer) ? ES_StateEnum.PathMoveFlyer : _walkState);
		if (enemyPose2 == _pose && eS_StateEnum == _walkState)
		{
			return;
		}
		EnemyPose pose = _pose;
		_pose = enemyPose2;
		_walkState = eS_StateEnum;
		try
		{
			Animator anim = Agent.Anim;
			if (enemyPose2 == EnemyPose.Sleep)
			{
				Sleep();
			}
			else
			{
				if (enemyPose2 == EnemyPose.Walk || pose == EnemyPose.Sleep)
				{
					Agent.Locomotion.ChangeState(eS_StateEnum);
				}
				if (enemyPose2 != 0)
				{
					anim.SetBool(EnemyLocomotion.s_hashMoveOnGround, value: false);
					Il2CppStructArray<int> il2CppStructArray = (turn ? EnemyLocomotion.s_hashHibernationWakeupTurns : EnemyLocomotion.s_hashHibernationWakeups);
					int num = enemyPose2 switch
					{
						EnemyPose.Leap => EnemyLocomotion.s_hashJumpStart,
						EnemyPose.Climb => EnemyLocomotion.s_hashClimbLadder,
						_ => (il2CppStructArray != null && il2CppStructArray.Length > 0) ? il2CppStructArray[Math.Abs(variant) % il2CppStructArray.Length] : 0,
					};
					if (num != 0)
					{
						anim.CrossFadeInFixedTime(num, 0.2f);
					}
				}
				Rehold(keepRootMotion: false);
			}
			if (anim.speed == 0f)
			{
				anim.enabled = true;
				anim.speed = 1f;
				anim.Update(3f);
				anim.speed = 0f;
				anim.enabled = false;
			}
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-take-pose", "A puppet enemy could not take the pose of " + state.ToString() + ": " + ex);
		}
	}

	private void Sleep()
	{
		Agent.Locomotion.ChangeState(ES_StateEnum.Hibernate);
		_detecting = false;
		Rehold(keepRootMotion: false);
	}

	public void Heartbeat(float strength, Vector3 sensed)
	{
		if (!Held || _pose != EnemyPose.Sleep || _acting)
		{
			return;
		}
		try
		{
			Agent.Locomotion.Hibernate?.DoHeartbeat(strength, sensed);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-play-heartbeat", "A puppet enemy could not play a heartbeat: " + ex);
		}
	}

	public void Detecting(bool on)
	{
		if (!Held || _pose != EnemyPose.Sleep || _acting || on == _detecting)
		{
			return;
		}
		_detecting = on;
		try
		{
			ES_Hibernate hibernate = Agent.Locomotion.Hibernate;
			if (hibernate != null)
			{
				if (on)
				{
					hibernate.DoStartDetection();
				}
				else
				{
					hibernate.DoEndDetection();
				}
			}
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-show-light", "A puppet enemy could not show its light sleep: " + ex);
		}
	}

	private bool Begin(ES_StateEnum state, float seconds)
	{
		try
		{
			Agent.Locomotion.ChangeState(state);
			_acting = true;
			_pose = EnemyPose.Walk;
			_actionEnds = Time.time + Mathf.Clamp(seconds, 0.3f, 6f);
			return true;
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-enter", "A puppet enemy could not enter " + state.ToString() + ": " + ex);
			return false;
		}
	}

	public void Attack(ES_StateEnum state, Vector3 aim, int animIndex, float seconds, PlayerAgent? target)
	{
		if (!Held || !AbilityReady(state, out EnemyAbility ability) || !Begin(state, seconds))
		{
			return;
		}
		try
		{
			EnemyLocomotion locomotion = Agent.Locomotion;
			ES_EnemyAttackBase eS_EnemyAttackBase = state switch
			{
				ES_StateEnum.StrikerAttack => locomotion.StrikerAttack,
				ES_StateEnum.TankAttack => locomotion.TankAttack,
				ES_StateEnum.TankMultiTargetAttack => locomotion.TankMultiTargetAttack,
				ES_StateEnum.ShooterAttack => locomotion.ShooterAttack,
				_ => null,
			};
			if (eS_EnemyAttackBase == null)
			{
				Rehold(keepRootMotion: true);
				return;
			}
			pES_EnemyAttackData pES_EnemyAttackData = default(pES_EnemyAttackData);
			pES_EnemyAttackData.Position = Agent.Position;
			pES_EnemyAttackData.TargetPosition = aim;
			pES_EnemyAttackData.AnimIndex = (byte)animIndex;
			pES_EnemyAttackData.Duration = seconds;
			pES_EnemyAttackData attackData = pES_EnemyAttackData;
			if (target != null)
			{
				attackData.TargetAgent.Set(target);
			}
			if (ability != null)
			{
				attackData.AbilityType = ability.m_abilityType;
				attackData.AbilityIndex = (byte)ability.AbilityIndex;
			}
			eS_EnemyAttackBase.RecieveAttackStart(attackData);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-start-attack", "A puppet enemy could not start its " + state.ToString() + " attack: " + ex);
		}
		Rehold(keepRootMotion: true);
	}

	private bool AbilityReady(ES_StateEnum state, out EnemyAbility? ability)
	{
		EnemyLocomotion locomotion = Agent.Locomotion;
		ability = null;
		if (state == ES_StateEnum.StrikerAttack)
		{
			ES_StrikerAttack eS_StrikerAttack = locomotion.StrikerAttack?.TryCast<ES_StrikerAttack>();
			if (eS_StrikerAttack != null)
			{
				if (eS_StrikerAttack.m_tentacleAbility == null)
				{
					eS_StrikerAttack.m_tentacleAbility = Agent.GetComponentInChildren<EAB_MovingEnemeyTentacle>(includeInactive: true);
				}
				ability = eS_StrikerAttack.m_tentacleAbility;
				goto IL_009b;
			}
		}
		if (state == ES_StateEnum.ShooterAttack)
		{
			ES_ShooterAttack eS_ShooterAttack = locomotion.ShooterAttack?.TryCast<ES_ShooterAttack>();
			if (eS_ShooterAttack != null)
			{
				if (eS_ShooterAttack.m_projectileAbility == null)
				{
					eS_ShooterAttack.m_projectileAbility = Agent.GetComponentInChildren<EAB_ProjectileShooter>(includeInactive: true);
				}
				ability = eS_ShooterAttack.m_projectileAbility;
				goto IL_009b;
			}
		}
		return true;
		IL_009b:
		return ability != null;
	}

	public void Hitreact(ES_HitreactType type, ImpactDirection direction, int animIndex)
	{
		if (!Held || !Begin(ES_StateEnum.Hitreact, 1f))
		{
			return;
		}
		try
		{
			ES_Hitreact eS_Hitreact = Agent.Locomotion.Hitreact?.TryCast<ES_Hitreact>();
			if (eS_Hitreact == null)
			{
				return;
			}
			Vector3 forward = Agent.transform.forward;
			eS_Hitreact.RecieveStateData(new pES_HitreactData
			{
				StartPosition = Agent.Position,
				RotationDir = forward,
				ReactionType = type,
				ReactionDirection = direction,
				AnimationIndex = (byte)animIndex,
				DeathDelay = 0,
				Propagated = false,
				DamagePos = Agent.Position + forward
			});
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-play-hit", "A puppet enemy could not play a hit reaction: " + ex);
		}
		Rehold(keepRootMotion: true);
	}

	public void Scream(int animIndex, float seconds)
	{
		if (Held && Begin(ES_StateEnum.Scream, seconds))
		{
			try
			{
				Agent.Locomotion.Scream?.TryCast<ES_Scream>()?.OnStateShouldBeActivated(new pES_EnemyScreamData
				{
					AnimIndex = (byte)animIndex
				});
			}
			catch (Exception ex)
			{
				Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-scream", "A puppet enemy could not scream: " + ex);
			}
			Rehold(keepRootMotion: true);
		}
	}

	public void Feelers(bool spread, bool remove = false)
	{
		if (!Held)
		{
			return;
		}
		try
		{
			ES_ScoutDetection scoutDetection = Agent.Locomotion.ScoutDetection;
			if (scoutDetection == null)
			{
				return;
			}
			ScoutAntennaDetection antennaDetection = scoutDetection.m_antennaDetection;
			if (remove || spread)
			{
				if (antennaDetection != null)
				{
					antennaDetection.Despawn();
				}
			}
			else if (antennaDetection != null && antennaDetection.State == eDetectionState.WaitingOut)
			{
				antennaDetection.SetState(eDetectionState.PullingBack, shouldSync: false);
			}
			if (!remove && spread)
			{
				scoutDetection.SpawnAntennaDetection();
				scoutDetection.m_antennaDetection?.SetTargets(new List<AgentTarget>());
			}
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-scout-could-not-show-feelers", "A puppet scout could not show its feelers: " + ex);
		}
	}

	public bool DestroyLimb(int limbId, bool instant)
	{
		if (!Held)
		{
			return false;
		}
		try
		{
			Il2CppReferenceArray<Dam_EnemyDamageLimb> damageLimbs = Agent.Damage.DamageLimbs;
			if (damageLimbs != null && limbId >= 0 && limbId < damageLimbs.Length)
			{
				Dam_EnemyDamageLimb dam_EnemyDamageLimb = damageLimbs[limbId];
				if ((object)dam_EnemyDamageLimb != null)
				{
					if (dam_EnemyDamageLimb.IsDestroyed)
					{
						return true;
					}
					Dam_EnemyDamageLimb_Custom dam_EnemyDamageLimb_Custom = (instant ? dam_EnemyDamageLimb.TryCast<Dam_EnemyDamageLimb_Custom>() : null);
					CD_TriggerEffect cD_TriggerEffect = dam_EnemyDamageLimb_Custom?.m_effectOnDestroy;
					if (cD_TriggerEffect != null)
					{
						dam_EnemyDamageLimb_Custom.m_effectOnDestroy = null;
					}
					try
					{
						dam_EnemyDamageLimb.DestroyLimb(default(sDestructionEventData));
					}
					finally
					{
						if (cD_TriggerEffect != null)
						{
							dam_EnemyDamageLimb_Custom.m_effectOnDestroy = cD_TriggerEffect;
						}
					}
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-show-limb", "A puppet enemy could not show limb " + limbId + " destroyed: " + ex);
			return false;
		}
	}

	private void EndAction()
	{
		if (_acting && Time.time >= _actionEnds)
		{
			Settle();
		}
	}

	private void Rehold(bool keepRootMotion)
	{
		if (Held)
		{
			bool applyRootMotion = Agent.Anim.applyRootMotion;
			Hold();
			if (keepRootMotion)
			{
				Agent.Anim.applyRootMotion = applyRootMotion;
			}
		}
	}

	public void Settle()
	{
		if (Held && _acting)
		{
			_acting = false;
			try
			{
				Agent.Locomotion.ChangeState(_walkState);
			}
			catch (Exception ex)
			{
				Log.For(_owner).ErrorOnce("core-puppet-enemy-could-not-go-back", "A puppet enemy could not go back to walking: " + ex);
			}
			Rehold(keepRootMotion: false);
		}
	}

	public bool Die()
	{
		if (!Held)
		{
			return false;
		}
		PuppetAttackHook.Held.Remove(_pointer);
		Agent.Anim.enabled = true;
		Combat.Kill(Agent.Damage);
		_disposed = true;
		return !Agent.Alive;
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		PuppetAttackHook.Held.Remove(_pointer);
		if (!NativeObjects.Gone(Agent) && Agent.Alive)
		{
			Agent.Damage.IsImortal = _immortal;
			Agent.Anim.enabled = true;
			Agent.Anim.keepAnimatorControllerStateOnDisable = _keepState;
			Agent.Anim.applyRootMotion = _rootMotion;
			Agent.Anim.speed = _speed;
			Agent.ForceNoAnimationCulling = _noCulling;
			if (_nav != null)
			{
				_nav.enabled = _navEnabled;
			}
			Agent.AI.Mode = _mode;
		}
	}
}
