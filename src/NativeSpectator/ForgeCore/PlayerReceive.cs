using Agents;

namespace ForgeCore;

public readonly record struct PlayerReceive(PlayerReceiveKind Kind, Dam_PlayerDamageBase Receiver, float Amount, pAgent Source);
