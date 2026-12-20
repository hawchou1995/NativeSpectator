using System;
using System.Collections.Generic;
using System.Reflection;

namespace ForgeReplay;

// Task 4: the HawCore front door and ForgeCore compatibility boundary. HawCore is preferred when a
// loaded HawCore plugin exposes its consumer API; otherwise the existing ForgeCore path continues. When
// neither is available the bridge reports Disabled and refuses broadcasts instead of throwing.
// Dedupe is per round and business key: a duplicate broadcast, or any ForgeCore broadcast while
// HawCore holds authoritative data, is suppressed so events/UI appear once.
internal enum CompatSource
{
    HawCore,
    ForgeCoreLegacy,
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
            log?.Invoke("[COMPAT] HawCore probe failed (" + error.GetType().Name + "); using ForgeCore legacy path.");
        }

        var bridge = new ForgeCoreCompatBridge { HawCoreConsumer = service };
        if (service != null)
        {
            bridge.Source = CompatSource.HawCore;
            log?.Invoke("[COMPAT] attached HawCore; ForgeCore broadcasts are deduplicated and suppressed while HawCore is authoritative.");
        }
        else if (forgeCorePresent)
        {
            bridge.Source = CompatSource.ForgeCoreLegacy;
            log?.Invoke("[COMPAT] HawCore is not loaded; NativeSpectator keeps the legacy ForgeCore path.");
        }
        else
        {
            bridge.Source = CompatSource.Disabled;
            log?.Invoke("[COMPAT] neither HawCore nor ForgeCore is available; spectator compatibility is safely disabled.");
        }
        return bridge;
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
                // An unreadable HawCore entry is treated as absent; the legacy path stays available.
            }
        }
        return null;
    }
}
