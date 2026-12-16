using GameEvent;
using Il2CppSystem.Collections.Generic;
using Player;

namespace ForgeCore;

public readonly record struct GameEventPost(eGameEvent Event, PlayerAgent? Player, float Value, string? Text, Dictionary<string, string>? Metadata);
