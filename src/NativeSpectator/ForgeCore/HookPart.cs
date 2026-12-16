using HarmonyLib;

namespace ForgeCore;

public sealed record HookPart(HarmonyMethod? Prefix = null, HarmonyMethod? Postfix = null, HarmonyMethod? Finalizer = null);
