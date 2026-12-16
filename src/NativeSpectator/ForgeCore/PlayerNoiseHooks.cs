using System;
using Agents;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

internal static class PlayerNoiseHooks
{
	[HarmonyPatch(typeof(EnemyDetection), "UpdateDirectionDistanceToTarget_Hibernate")]
	[HarmonyPostfix]
	private static void Postfix(AgentTarget agentTarget)
	{
		if (!PlayerNoise.Active)
		{
			return;
		}
		try
		{
			Agent agent = agentTarget?.m_agent;
			if (!(agent == null))
			{
				Agent.NoiseType noise = agent.Noise;
				int globalID = agent.GlobalID;
				bool movementNoise = (uint)((int)noise - 2) <= (uint)Agent.NoiseType.Run;
				float num = PlayerNoise.Factor(globalID, movementNoise);
				if (num != 1f)
				{
					float distance = agentTarget.m_distance;
					agentTarget.m_distance = distance / num;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-scaling-players-noise-distance-failed", "Scaling a player's noise distance failed: " + ex);
		}
	}
}
