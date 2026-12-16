using Agents;
using CellMenu;
using ChainedPuzzles;
using Enemies;
using Gear;
using Il2CppSystem;
using LevelGeneration;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class GameHooks
{
	public static class Fire
	{
		public static readonly Bracket<BulletWeapon> BulletWeapon = new Bracket<BulletWeapon>("GameHooks.Fire.BulletWeapon", typeof(BulletWeaponFireHook));

		public static readonly Bracket<Shotgun> Shotgun = new Bracket<Shotgun>("GameHooks.Fire.Shotgun", typeof(ShotgunFireHook));

		public static readonly Bracket<BulletWeaponSynced> BulletWeaponSynced = new Bracket<BulletWeaponSynced>("GameHooks.Fire.BulletWeaponSynced", typeof(BulletWeaponSyncedFireHook));

		public static readonly Bracket<ShotgunSynced> ShotgunSynced = new Bracket<ShotgunSynced>("GameHooks.Fire.ShotgunSynced", typeof(ShotgunSyncedFireHook));
	}

	public static readonly Bracket<EnemyAgent> EnemySetup = new Bracket<EnemyAgent>("GameHooks.EnemySetup", typeof(EnemySetupHook));

	public static readonly Bracket<EnemyAgent> EnemyDead = new Bracket<EnemyAgent>("GameHooks.EnemyDead", typeof(EnemyDeadHook));

	public static readonly Bracket<EnemyAgent> EnemyDespawned = new Bracket<EnemyAgent>("GameHooks.EnemyDespawned", typeof(EnemyDespawnedHook));

	public static readonly Bracket<EnemyAgent> EnemyDestroyed = new Bracket<EnemyAgent>("GameHooks.EnemyDestroyed", typeof(EnemyDestroyedHook));

	public static readonly Bracket<EnemyAI> EnemyModeChanged = new Bracket<EnemyAI>("GameHooks.EnemyModeChanged", typeof(EnemyModeChangedHook));

	public static readonly Bracket<(EnemySync Sync, pEnemySpawnData Data)> EnemySyncSpawned = new Bracket<(EnemySync, pEnemySpawnData)>("GameHooks.EnemySyncSpawned", typeof(EnemySyncSpawnedHook));

	public static readonly Bracket<EnemySync> EnemySyncDespawned = new Bracket<EnemySync>("GameHooks.EnemySyncDespawned", typeof(EnemySyncDespawnedHook));

	public static readonly Bracket<EnemyDamageCall> EnemyDamageReceived = new Bracket<EnemyDamageCall>("GameHooks.EnemyDamageReceived", typeof(EnemyDamageReceivedHook));

	public static readonly Bracket<Dam_EnemyDamageLimb> EnemyLimbDestroyed = new Bracket<Dam_EnemyDamageLimb>("GameHooks.EnemyLimbDestroyed", typeof(EnemyLimbDestroyedHook));

	public static readonly Bracket<Dam_EnemyDamageLimb_Custom> EnemyCustomLimbDestroyed = new Bracket<Dam_EnemyDamageLimb_Custom>("GameHooks.EnemyCustomLimbDestroyed", typeof(EnemyCustomLimbDestroyedHook));

	public static readonly Bracket<Dam_PlayerDamageLocal> LocalPlayerDied = new Bracket<Dam_PlayerDamageLocal>("GameHooks.LocalPlayerDied", typeof(LocalPlayerDiedHook));

	public static readonly Bracket<(Dam_EnemyDamageBase Receiver, pBulletDamageData Data)> EnemyBulletReceived = new Bracket<(Dam_EnemyDamageBase, pBulletDamageData)>("GameHooks.EnemyBulletReceived", typeof(EnemyBulletReceivedHook));

	public static readonly Bracket<(Dam_EnemyDamageBase Receiver, pFullDamageData Data)> EnemyMeleeReceived = new Bracket<(Dam_EnemyDamageBase, pFullDamageData)>("GameHooks.EnemyMeleeReceived", typeof(EnemyMeleeReceivedHook));

	public static readonly Bracket<(Dam_EnemyDamageBase Receiver, Agent? Source, Vector3 Position, float Damage)> EnemyHitSent = new Bracket<(Dam_EnemyDamageBase, Agent, Vector3, float)>("GameHooks.EnemyHitSent", typeof(EnemyHitSentHook));

	public static readonly Bracket<(LG_WeakDoor Door, pDoorState State)> WeakDoorState = new Bracket<(LG_WeakDoor, pDoorState)>("GameHooks.WeakDoorState", typeof(WeakDoorStateHook));

	public static readonly Bracket<(LG_WardenObjective_Reactor Reactor, pReactorState Old, pReactorState New, bool Dropin)> ReactorState = new Bracket<(LG_WardenObjective_Reactor, pReactorState, pReactorState, bool)>("GameHooks.ReactorState", typeof(ReactorStateHook));

	public static readonly Bracket<ReactorMessageCall> ReactorMessage = new Bracket<ReactorMessageCall>("GameHooks.ReactorMessage", typeof(ReactorMessageHook));

	public static readonly Bracket<(ChainedPuzzleInstance Puzzle, pChainedPuzzleState Old, pChainedPuzzleState New)> PuzzleState = new Bracket<(ChainedPuzzleInstance, pChainedPuzzleState, pChainedPuzzleState)>("GameHooks.PuzzleState", typeof(PuzzleStateHook));

	public static readonly Bracket<(LG_ResourceContainer_Sync Container, pResourceContainerItemState New)> ResourceContainerState = new Bracket<(LG_ResourceContainer_Sync, pResourceContainerItemState)>("GameHooks.ResourceContainerState", typeof(ResourceContainerStateHook));

	public static readonly Bracket<(LG_PowerGenerator_Core Generator, pPowerGeneratorState New)> GeneratorState = new Bracket<(LG_PowerGenerator_Core, pPowerGeneratorState)>("GameHooks.GeneratorState", typeof(GeneratorStateHook));

	public static readonly Bracket<(LG_PickupItem_Sync Item, pPickupItemState Old, pPickupItemState New, bool Recall)> PickupItemState = new Bracket<(LG_PickupItem_Sync, pPickupItemState, pPickupItemState, bool)>("GameHooks.PickupItemState", typeof(PickupItemStateHook));

	public static readonly Bracket<(LG_ComputerTerminalCommandInterpreter Interpreter, TERM_Command Command, string Line)> TerminalCommand = new Bracket<(LG_ComputerTerminalCommandInterpreter, TERM_Command, string)>("GameHooks.TerminalCommand", typeof(TerminalCommandHook));

	public static readonly Bracket<NM_NoiseData> NoiseMade = new Bracket<NM_NoiseData>("GameHooks.NoiseMade", typeof(NoiseMadeHook));

	public static readonly Bracket<ES_ScoutScream> ScoutScreamActivated = new Bracket<ES_ScoutScream>("GameHooks.ScoutScreamActivated", typeof(ScoutScreamActivatedHook));

	public static readonly Bracket<ES_ScoutDetection> ScoutDetectionEntered = new Bracket<ES_ScoutDetection>("GameHooks.ScoutDetectionEntered", typeof(ScoutDetectionEnteredHook));

	public static readonly Bracket<(Dam_EnemyDamageBase Receiver, pExplosionDamageData Data)> EnemyExplosionReceived = new Bracket<(Dam_EnemyDamageBase, pExplosionDamageData)>("GameHooks.EnemyExplosionReceived", typeof(EnemyExplosionReceivedHook));

	public static readonly Bracket<SurvivalWave> WaveStopped = new Bracket<SurvivalWave>("GameHooks.WaveStopped", typeof(WaveStoppedHook));

	public static readonly Bracket<(ES_EnemyAttackBase State, Vector3 Target, int AnimIndex)> EnemyAttackStarted = new Bracket<(ES_EnemyAttackBase, Vector3, int)>("GameHooks.EnemyAttackStarted", typeof(EnemyAttackStartedHook));

	public static readonly Bracket<ES_Hitreact> EnemyHitreacted = new Bracket<ES_Hitreact>("GameHooks.EnemyHitreacted", typeof(EnemyHitreactedHook));

	public static readonly Bracket<(Animator Animator, int Hash)> AnimatorCrossFaded = new Bracket<(Animator, int)>("GameHooks.AnimatorCrossFaded", typeof(AnimatorCrossFadedHook));

	public static readonly Bracket<(ES_HibernateWakeUp State, float Distance, float Delay, bool Propagated)> HibernateWakeActivated = new Bracket<(ES_HibernateWakeUp, float, float, bool)>("GameHooks.HibernateWakeActivated", typeof(HibernateWakeActivatedHook));

	public static readonly Bracket<(ES_HibernateWakeUp State, bool Turn, int Index, float Delay, bool Propagated)> HibernateWakeupStarted = new Bracket<(ES_HibernateWakeUp, bool, int, float, bool)>("GameHooks.HibernateWakeupStarted", typeof(HibernateWakeupStartedHook));

	public static readonly Bracket<ES_Hibernate> HibernateDetectionStarted = new Bracket<ES_Hibernate>("GameHooks.HibernateDetectionStarted", typeof(HibernateDetectionStartedHook));

	public static readonly Bracket<ES_Hibernate> HibernateDetectionEnded = new Bracket<ES_Hibernate>("GameHooks.HibernateDetectionEnded", typeof(HibernateDetectionEndedHook));

	public static readonly Bracket<(EB_Hibernating State, NM_NoiseData Noise, float Distance01)> HibernatingNoiseHeard = new Bracket<(EB_Hibernating, NM_NoiseData, float)>("GameHooks.HibernatingNoiseHeard", typeof(HibernatingNoiseHeardHook));

	public static readonly Bracket<EnemyAI> EnemyTargetInjected = new Bracket<EnemyAI>("GameHooks.EnemyTargetInjected", typeof(EnemyTargetInjectedHook));

	public static readonly Bracket<ES_Scream> EnemyScreamStarted = new Bracket<ES_Scream>("GameHooks.EnemyScreamStarted", typeof(EnemyScreamStartedHook));

	public static readonly Bracket<ES_Scream> EnemyScreamed = new Bracket<ES_Scream>("GameHooks.EnemyScreamed", typeof(EnemyScreamedHook));

	public static readonly Bracket<PlayerReceive> PlayerReceived = new Bracket<PlayerReceive>("GameHooks.PlayerReceived", typeof(PlayerReceiveHooks));

	public static readonly Bracket<PLOC_Downed> PlayerRevived = new Bracket<PLOC_Downed>("GameHooks.PlayerRevived", typeof(PlayerRevivedHook));

	public static readonly Bracket<Dam_SyncedDamageBase> HealthSetReceived = new Bracket<Dam_SyncedDamageBase>("GameHooks.HealthSetReceived", typeof(HealthSetReceivedHook));

	public static readonly Bracket<SupplyGift> SupplyGiven = new Bracket<SupplyGift>("GameHooks.SupplyGiven", typeof(SupplyGivenHook));

	public static readonly RayBracket MuzzleRay = new RayBracket("GameHooks.MuzzleRay", typeof(MuzzleRayHook));

	public static readonly RayBracket AlignedRay = new RayBracket("GameHooks.AlignedRay", typeof(AlignedRayHook));

	public static readonly Bracket<(MeleeWeaponFirstPerson Weapon, MeleeWeaponDamageData Data, bool IsPush)> MeleeAttackDamage = new Bracket<(MeleeWeaponFirstPerson, MeleeWeaponDamageData, bool)>("GameHooks.MeleeAttackDamage", typeof(MeleeAttackDamageHook));

	public static readonly Bracket<MWS_Push> PushEntered = new Bracket<MWS_Push>("GameHooks.PushEntered", typeof(PushEnteredHook));

	public static readonly Bracket<SentryGunInstance_Firing_Bullets> SentryFired = new Bracket<SentryGunInstance_Firing_Bullets>("GameHooks.SentryFired", typeof(SentryFiredHook));

	public static readonly Bracket<SentryCall> SentryLifecycle = new Bracket<SentryCall>("GameHooks.SentryLifecycle", typeof(SentryLifecycleHook));

	public static readonly Bracket<MineDeployerInstance> MineSpawned = new Bracket<MineDeployerInstance>("GameHooks.MineSpawned", typeof(MineSpawnedHook));

	public static readonly Bracket<(MineDeployerInstance Mine, PlayerAgent Actor)> MinePickedUp = new Bracket<(MineDeployerInstance, PlayerAgent)>("GameHooks.MinePickedUp", typeof(MinePickedUpHook));

	public static readonly Bracket<ItemSpawn> ItemSpawned = new Bracket<ItemSpawn>("GameHooks.ItemSpawned", typeof(ItemSpawnedHook));

	public static readonly Bracket<FirstPersonItemHolder> FirstPersonHolderLateUpdate = new Bracket<FirstPersonItemHolder>("GameHooks.FirstPersonHolderLateUpdate", typeof(FirstPersonHolderLateUpdateHook));

	public static readonly Bracket<FPS_Render> FirstPersonRender = new Bracket<FPS_Render>("GameHooks.FirstPersonRender", typeof(FirstPersonRenderHook));

	public static readonly Bracket<PlayerSyncIK> SyncIkSolved = new Bracket<PlayerSyncIK>("GameHooks.SyncIkSolved", typeof(SyncIkSolvedHook));

	public static readonly Bracket<(string Log, eGameEventChatLogType Type)> GameLogAdded = new Bracket<(string, eGameEventChatLogType)>("GameHooks.GameLogAdded", typeof(GameLogAddedHook));

	public static readonly Bracket<BulletHitCall> BulletHit = new Bracket<BulletHitCall>("GameHooks.BulletHit", typeof(BulletHitHook));

	public static readonly Bracket<BulletWeapon> BulletWeaponWielded = new Bracket<BulletWeapon>("GameHooks.BulletWeaponWielded", typeof(BulletWeaponWieldedHook));

	public static readonly Bracket<BulletWeapon> BulletWeaponUnwielded = new Bracket<BulletWeapon>("GameHooks.BulletWeaponUnwielded", typeof(BulletWeaponUnwieldedHook));

	public static readonly Bracket<(BulletWeapon Weapon, bool Visible)> MagazineVisibility = new Bracket<(BulletWeapon, bool)>("GameHooks.MagazineVisibility", typeof(MagazineVisibilityHook));

	public static readonly Bracket<BWA_Auto> AutoDryFired = new Bracket<BWA_Auto>("GameHooks.AutoDryFired", typeof(AutoDryFiredHook));

	public static readonly Bracket<BWA_Semi> SemiDryFired = new Bracket<BWA_Semi>("GameHooks.SemiDryFired", typeof(SemiDryFiredHook));

	public static readonly Bracket<GearPartHolder> GearPartsSpawned = new Bracket<GearPartHolder>("GameHooks.GearPartsSpawned", typeof(GearPartsSpawnedHook));

	public static readonly Bracket<ItemEquippable> GearSpawnCompleted = new Bracket<ItemEquippable>("GameHooks.GearSpawnCompleted", typeof(GearSpawnCompletedHook));

	public static readonly Bracket<ItemEquippable> ReloadTriggered = new Bracket<ItemEquippable>("GameHooks.ReloadTriggered", typeof(ReloadTriggeredHook));

	public static readonly Bracket<ItemEquippable> ReloadDone = new Bracket<ItemEquippable>("GameHooks.ReloadDone", typeof(ReloadDoneHook));

	public static readonly Bracket<BackpackDeploy> BackpackDeployed = new Bracket<BackpackDeploy>("GameHooks.BackpackDeployed", typeof(BackpackDeployedHook));

	public static readonly Bracket<ResourcePackFirstPerson> ResourcePackApplied = new Bracket<ResourcePackFirstPerson>("GameHooks.ResourcePackApplied", typeof(ResourcePackAppliedHook));

	public static readonly Bracket<(SentryGunInstance Sentry, pGearSpawnData Data)> SentrySpawned = new Bracket<(SentryGunInstance, pGearSpawnData)>("GameHooks.SentrySpawned", typeof(SentrySpawnedHook));

	public static readonly Bracket<ItemEquippable> ItemUnwielded = new Bracket<ItemEquippable>("GameHooks.ItemUnwielded", typeof(ItemUnwieldedHook));

	public static readonly Bracket<BulletWeaponSynced> SyncedGearSpawnCompleted = new Bracket<BulletWeaponSynced>("GameHooks.SyncedGearSpawnCompleted", typeof(SyncedGearSpawnCompletedHook));

	public static readonly Bracket<(ItemEquippable Item, bool Enabled)> FlashlightSet = new Bracket<(ItemEquippable, bool)>("GameHooks.FlashlightSet", typeof(FlashlightSetHook));

	public static readonly Bracket<GlueGun> GlueBurstFired = new Bracket<GlueGun>("GameHooks.GlueBurstFired", typeof(GlueBurstFiredHook));

	public static readonly Bracket<ThrowingWeapon> ThrowableThrown = new Bracket<ThrowingWeapon>("GameHooks.ThrowableThrown", typeof(ThrowableThrownHook));

	public static readonly Bracket<NoCall> LevelCleanup = new Bracket<NoCall>("GameHooks.LevelCleanup", typeof(LevelCleanupHook));

	public static readonly Bracket<MarkerSpawn> MarkerSpawned = new Bracket<MarkerSpawn>("GameHooks.MarkerSpawned", typeof(MarkerSpawnedHook));

	public static readonly Bracket<PrefabBuild> PrefabBuilt = new Bracket<PrefabBuild>("GameHooks.PrefabBuilt", typeof(PrefabBuiltHook));

	public static readonly Bracket<SurvivalWaveStart> SurvivalWaveStarted = new Bracket<SurvivalWaveStart>("GameHooks.SurvivalWaveStarted", typeof(SurvivalWaveStartedHook));

	public static readonly Bracket<WorldEventCall> WorldEventExecuted = new Bracket<WorldEventCall>("GameHooks.WorldEventExecuted", typeof(WorldEventExecutedHook));

	public static readonly Bracket<ExpeditionEndState> ExpeditionEnded = new Bracket<ExpeditionEndState>("GameHooks.ExpeditionEnded", typeof(ExpeditionEndedHook));

	public static readonly Bracket<ExpeditionFailedCheck> ExpeditionFailedChecked = new Bracket<ExpeditionFailedCheck>("GameHooks.ExpeditionFailedChecked", typeof(ExpeditionFailedCheckedHook));

	public static readonly Bracket<ExpeditionSuccessResult> ExpeditionSuccessCheck = new Bracket<ExpeditionSuccessResult>("GameHooks.ExpeditionSuccessCheck", typeof(ExpeditionSuccessCheckHook));

	public static readonly Bracket<SNet_Player> PlayerDespawned = new Bracket<SNet_Player>("GameHooks.PlayerDespawned", typeof(PlayerDespawnedHook));

	public static readonly Bracket<ChainedPuzzleInstance> ChainedPuzzleInteract = new Bracket<ChainedPuzzleInstance>("GameHooks.ChainedPuzzleInteract", typeof(ChainedPuzzleInteractHook));

	public static readonly LocalItemGate LocalItemHeld = new LocalItemGate("GameHooks.LocalItemHeld", typeof(LocalItemHeldHook));

	public static readonly Bracket<GameEventPost> GameEventPosted = new Bracket<GameEventPost>("GameHooks.GameEventPosted", typeof(GameEventPostedHook));

	public static readonly Bracket<pPlayerSpawnData> PlayerReplicationSpawned = new Bracket<pPlayerSpawnData>("GameHooks.PlayerReplicationSpawned", typeof(PlayerReplicationSpawnedHook));

	public static readonly Bracket<PlayerReplicationManager> PlayerReplicationDespawned = new Bracket<PlayerReplicationManager>("GameHooks.PlayerReplicationDespawned", typeof(PlayerReplicationDespawnedHook));

	public static readonly Bracket<pPlayerSpawnData> PlayerManagerSpawned = new Bracket<pPlayerSpawnData>("GameHooks.PlayerManagerSpawned", typeof(PlayerManagerSpawnedHook));

	public static readonly Bracket<(PUI_GameObjectives Panel, int Id, Func<string> Header, Func<string> Text)> ProgressionObjectiveSet = new Bracket<(PUI_GameObjectives, int, Func<string>, Func<string>)>("GameHooks.ProgressionObjectiveSet", typeof(ProgressionObjectiveSetHook));

	public static readonly Bracket<(PUI_GameObjectives Panel, int Id)> ProgressionObjectiveRemoved = new Bracket<(PUI_GameObjectives, int)>("GameHooks.ProgressionObjectiveRemoved", typeof(ProgressionObjectiveRemovedHook));

	public static readonly Bracket<PUI_GameObjectives> ObjectivesCleaned = new Bracket<PUI_GameObjectives>("GameHooks.ObjectivesCleaned", typeof(ObjectivesCleanedHook));

	public static readonly Bracket<IntelMessage> SubObjectiveShown = new Bracket<IntelMessage>("GameHooks.SubObjectiveShown", typeof(SubObjectiveShownHook));

	public static readonly Bracket<IntelMessage> PrioritySubObjectiveShown = new Bracket<IntelMessage>("GameHooks.PrioritySubObjectiveShown", typeof(PrioritySubObjectiveShownHook));

	public static readonly Bracket<(CM_ExpeditionWindow Window, bool Visible, bool InMenuBar)> ExpeditionWindowVisible = new Bracket<(CM_ExpeditionWindow, bool, bool)>("GameHooks.ExpeditionWindowVisible", typeof(ExpeditionWindowVisibleHook));

	public static readonly Bracket<SNet_SyncManager> MasterMigrationFound = new Bracket<SNet_SyncManager>("GameHooks.MasterMigrationFound", typeof(MasterMigrationFoundHook));

	public static readonly Bracket<SNet_SyncManager> MasterFound = new Bracket<SNet_SyncManager>("GameHooks.MasterFound", typeof(MasterFoundHook));

	public static readonly Bracket<SNet_Player> SessionPlayerAdded = new Bracket<SNet_Player>("GameHooks.SessionPlayerAdded", typeof(SessionPlayerAddedHook));

	public static readonly Bracket<SNet_Player> SessionPlayerRemoved = new Bracket<SNet_Player>("GameHooks.SessionPlayerRemoved", typeof(SessionPlayerRemovedHook));

	public static readonly WieldedSlotGate WieldedSlotBlocked = new WieldedSlotGate("GameHooks.WieldedSlotBlocked", typeof(WieldedSlotBlockedHook));
}
