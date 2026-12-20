using System;
using System.Collections.Generic;
using System.Reflection;

namespace ForgeReplay;

// HawCore is the required front door. The embedded ForgeCore implementation remains an internal
// runtime for replay UI and game hooks, and an installed external ForgeCore may coexist.
// A missing HawCore never falls back to ForgeCore because the package declares HawCore as required.
// Dedupe is per round and business key so a HawCore-authoritative event is emitted once.
// Broadcasts are suppressed while HawCore holds authoritative data.
internal enum CompatSource
{
    HawCore,
    Disabled
}

internal sealed class ForgeCoreCompatBridge
{
    internal const string HawCoreGuid = "HawChow.HawCore";
    private const string HawCorePluginType = "HawCore.HawCorePlugin";

    private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
    private string round = "";

    internal CompatSource Source { get; private set; } = CompatSource.Disabled;

    internal object HawCoreConsumer { get; private set; }

    // True only when HawCore was discovered and its consumer API reports IsReady (handshake Ready).
    internal bool HawCoreAuthoritative
    {
        get
        {
            if (Source != CompatSource.HawCore || HawCoreConsumer == null) return false;
            try
            {
                return HawCoreConsumer.GetType().GetProperty("IsReady")?.GetValue(HawCoreConsumer) is bool flag && flag;
            }
            catch
            {
                return false;
            }
        }
    }

    internal bool AllowBroadcast(string businessKey) => AllowBroadcast(businessKey, HawCoreAuthoritative);

    internal static ForgeCoreCompatBridge Attach(Func<object> discoverHawCore, bool forgeCorePresent, Action<string> log)
    {
        object service = null;
        try
        {
            service = discoverHawCore != null ? discoverHawCore() : null;
        }
        catch (Exception error)
        {
            log?.Invoke("[COMPAT] HawCore probe failed (" + error.GetType().Name + "); required HawCore is unavailable.");
        }

        var bridge = new ForgeCoreCompatBridge { HawCoreConsumer = service };
        if (service != null)
        {
            bridge.Source = CompatSource.HawCore;
            log?.Invoke(forgeCorePresent
                ? "[COMPAT] attached HawCore; external ForgeCore can coexist with the private NativeSpectator core."
                : "[COMPAT] attached HawCore; NativeSpectator uses its private core runtime.");
            return bridge;
        }

        bridge.Source = CompatSource.Disabled;
        log?.Invoke(forgeCorePresent
            ? "[COMPAT] HawCore is required; external ForgeCore cannot replace it, spectator features are disabled."
            : "[COMPAT] HawCore is required and unavailable, spectator features are disabled.");
        return bridge;
    }

    internal static bool HasExternalForgeCore()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, "ForgeCore", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    internal void BeginRound(string roundId)
    {
        round = roundId ?? "";
        seen.Clear();
    }

    internal string CurrentRound => round;

    // True only for the first broadcast of a business key in this round, and never while HawCore
    // holds authoritative data or while both cores are unavailable.
    internal bool AllowBroadcast(string businessKey, bool hawCoreAuthoritative)
    {
        if (Source == CompatSource.Disabled || hawCoreAuthoritative)
        {
            return false;
        }
        if (string.IsNullOrEmpty(businessKey))
        {
            return false;
        }
        return seen.Add(round + "|" + businessKey);
    }

    internal static object DiscoverHawCore() => DiscoverHawCore(AppDomain.CurrentDomain.GetAssemblies());

    internal static object DiscoverHawCore(IEnumerable<Assembly> assemblies)
    {
        if (assemblies == null)
        {
            return null;
        }
        foreach (var assembly in assemblies)
        {
            Type pluginType;
            try
            {
                pluginType = assembly.GetType(HawCorePluginType, false);
            }
            catch
            {
                continue;
            }
            if (pluginType == null)
            {
                continue;
            }
            try
            {
                object current = pluginType.GetProperty("Current", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                if (current == null)
                {
                    continue;
                }
                object consumer = pluginType.GetProperty("Consumer", BindingFlags.Public | BindingFlags.Instance)?.GetValue(current);
                if (consumer != null)
                {
                    return consumer;
                }
            }
            catch
            {
                // An unreadable HawCore entry is treated as absent. The required dependency gate keeps the bridge disabled.
        }
        }
        return null;
    }
}
