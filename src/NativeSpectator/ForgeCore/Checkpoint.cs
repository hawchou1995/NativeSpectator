using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class Checkpoint
{
	private static int _reloadedFrame = -1;

	public static bool Recalling
	{
		get
		{
			SNet_StateReplicator<pCheckpointState, pCheckpointInteraction> sNet_StateReplicator = CheckpointManager.Current?.m_stateReplicator;
			if (sNet_StateReplicator == null || !sNet_StateReplicator.State.isReloadingCheckpoint)
			{
				return SNet.Capture?.IsRecalling ?? false;
			}
			return true;
		}
	}

	public static bool Settled
	{
		get
		{
			if (Time.frameCount > _reloadedFrame)
			{
				return !Recalling;
			}
			return false;
		}
	}

	internal static void NoteReloaded()
	{
		_reloadedFrame = Time.frameCount;
		GameEvents.NoteCheckpointReloaded();
	}
}
