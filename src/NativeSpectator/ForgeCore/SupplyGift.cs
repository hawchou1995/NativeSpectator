using Player;

namespace ForgeCore;

public readonly record struct SupplyGift(PlayerAgent Receiver, PlayerAgent? Giver, SupplyKind Kind, float Standard, float Special, float Class);
