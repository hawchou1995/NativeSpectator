using System.Reflection;
using System.Reflection.Emit;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using Mono.Cecil;
using SemVer = SemanticVersioning.Version;
using SemVerRange = SemanticVersioning.Range;

// Real metadata of the published 1.1.3 integrated DLL (artifacts/NativeSpectator-1.1.3-thunderstore.zip).
const string LegacyCoreVersion = "1.2.0";

// Offline real-assembly regression harness. Each scenario runs in its own process so GTFO-API's
// static s_EventCache and Default AssemblyLoadContext never leak between scenarios.
// Never starts GTFO, never writes to a real profile, and never resolves an external ForgeCore
// implicitly (only when a coexistence scenario explicitly loads it by full path).

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException("FAIL: " + message);
	Console.WriteLine("PASS " + message);
}

AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
{
	string shortName = new AssemblyName(e.Name).Name + ".dll";
	if (shortName == "ForgeCore.dll" && (AppContext.GetData("ALLOW_EXT_FORGECORE") as string) != "1") return null;
	if (shortName == "NVorbis.dll")
	{
		Assembly? owner = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "HawCore");
		if (owner != null) using (Stream? es = owner.GetManifestResourceStream("NativeSpectator.Dependencies.NVorbis.dll"))
		{
			if (es != null) using (var m = new MemoryStream()) { es.CopyTo(m); return Assembly.Load(m.ToArray()); }
		}
	}
	string? bep = AppContext.GetData("BEP") as string;
	List<string> dirs = new List<string> { AppContext.BaseDirectory };
	if (bep != null)
	{
		dirs.Add(Path.Combine(bep, "core"));
		dirs.Add(Path.Combine(bep, "interop"));
		dirs.Add(Path.Combine(bep, "plugins/GTFOModding-GTFO_API"));
	}
	if ((AppContext.GetData("ALLOW_EXT_FORGECORE") as string) == "1" && bep != null)
	{
		dirs.Add(Path.Combine(bep, "plugins/NAinfini-ForgeCore/ForgeCore"));
	}
	foreach (string dir in dirs)
	{
		string p = Path.Combine(dir, shortName);
		if (File.Exists(p)) return Assembly.LoadFrom(p);
	}
	return null;
};

static string FindExternalForgeCore(string bep)
{
	string p = Path.Combine(bep, "plugins", "NAinfini-ForgeCore", "ForgeCore", "ForgeCore.dll");
	if (!File.Exists(p)) throw new FileNotFoundException("External ForgeCore.dll not found under " + bep, p);
	return p;
}

static Assembly HawAssembly() => Assembly.LoadFrom(Environment.GetEnvironmentVariable("HAW_CANDIDATE") ?? throw new InvalidOperationException("HAW_CANDIDATE required"));
static string FoundationPrefix(Assembly a) => a.GetName().Name == "HawCore" ? "HawReplayFoundation." : "ForgeCore.";
static PropertyInfo NetNodeProperty(Assembly asm) =>
	asm.GetType(FoundationPrefix(asm) + "Net", true)!.GetProperty("Node", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;

static object CreateNetNode(Assembly asm, string logId)
{
	var transport = Activator.CreateInstance(asm.GetType(FoundationPrefix(asm) + "GtfoTransport", true)!, nonPublic: true);
	var nodeType = asm.GetType(FoundationPrefix(asm) + "NetNode", true)!;
	var node = Activator.CreateInstance(nodeType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { transport!, logId }, null)!;
	NetNodeProperty(asm).SetValue(null, node);
	return node;
}

static Exception? Capture(Action action)
{
	try { action(); return null; }
	catch (TargetInvocationException tie) { return tie.InnerException ?? tie; }
	catch (Exception ex) { return ex; }
}

static HashSet<string> EventCacheKeys(string bep)
{
	Assembly api = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "GTFO-API")
		?? Assembly.LoadFrom(Path.Combine(bep, "plugins/GTFOModding-GTFO_API/GTFO-API.dll"));
	var field = api.GetType("GTFO.API.NetworkAPI", true)!.GetField("s_EventCache", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
	var dict = (System.Collections.IEnumerable)field.GetValue(null)!;
	var keys = new HashSet<string>(StringComparer.Ordinal);
	foreach (object kv in dict)
	{
		object? k = kv.GetType().GetProperty("Key")?.GetValue(kv) ?? kv.GetType().GetField("Key")?.GetValue(kv);
		if (k is string s) keys.Add(s);
	}
	return keys;
}

static List<(string Guid, string? Version, int Flags)> ReadDeps(Type type)
{
	var result = new List<(string, string?, int)>();
	foreach (var ca in type.GetCustomAttributesData().Where(a => a.AttributeType.Name is "BepInDependency" or "BepInDependencyAttribute"))
	{
		if (ca.ConstructorArguments.Count == 0) continue;
		string guid = (string)ca.ConstructorArguments[0].Value!;
		string? ver = null;
		int flags = 1; // HardDependency
		if (ca.ConstructorArguments.Count >= 2)
		{
			object? v = ca.ConstructorArguments[1].Value;
			if (v is string s) ver = s;
			else if (v != null) flags = Convert.ToInt32(v);
		}
		result.Add((guid, ver, flags));
	}
	return result;
}

static Type[] SafeTypes(Assembly asm)
{
	try { return asm.GetTypes(); }
	catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).Cast<Type>().ToArray(); }
}

static string CorePluginVersion(AssemblyDefinition asm)
{
	foreach (TypeDefinition type in asm.MainModule.Types)
		foreach (CustomAttribute ca in type.CustomAttributes)
			if (ca.AttributeType.Name is "BepInPlugin" or "BepInPluginAttribute" && ca.ConstructorArguments.Count >= 3
				&& (string)ca.ConstructorArguments[0].Value! == "HawChow.NativeSpectator.Core")
				return (string)ca.ConstructorArguments[2].Value!;
	throw new InvalidOperationException("No embedded private Core BepInPlugin");
}

static string CorePluginVersionOfFile(string path)
{
	using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(path);
	return CorePluginVersion(asm);
}

static string CorePluginVersionOfZip(string zipPath)
{
	using var zip = ZipFile.OpenRead(zipPath);
	using var s = zip.GetEntry("BepInEx/plugins/NativeSpectator/NativeSpectator.dll")!.Open();
	using var ms = new MemoryStream();
	s.CopyTo(ms);
	using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(new MemoryStream(ms.ToArray(), writable: false));
	return CorePluginVersion(asm);
}

static void CheckIntegratedMetadata(Assembly asm, string expectedVersion, string oldCoreVersion, string label)
{
    var haw=HawAssembly();
    Require(asm.GetName().Name == "NativeSpectator",label+" retains assembly identity");
    Require(asm.GetType("ForgeReplay.Plugin") != null,label+" contains replay");
    Require(asm.GetType("HawReplayFoundation.Plugin") == null && asm.GetType("ForgeCore.Plugin") == null,label+" contains no foundation implementation");
    Require(haw.GetType("HawReplayFoundation.Plugin") != null && haw.GetType("HawReplayFoundation.NetNode") != null,label+" foundation provided by HawCore");
    Require(asm.GetReferencedAssemblies().Any(r=>r.Name=="HawCore") && !asm.GetReferencedAssemblies().Any(r=>r.Name is "ForgeCore" or "GTFO-API" or "NVorbis"),label+" only HawCore functional runtime reference");
    var pluginType=asm.GetType("ForgeReplay.Plugin")!;
    Require(SafeTypes(asm).Count(t=>t.GetCustomAttributesData().Any(a=>a.AttributeType.Name is "BepInPlugin" or "BepInPluginAttribute"))==1,label+" exactly one Replay plugin");
    var attr=pluginType.GetCustomAttributesData().Single(a=>a.AttributeType.Name is "BepInPlugin" or "BepInPluginAttribute");
    Require((string)attr.ConstructorArguments[0].Value! == "NAinfini.ForgeReplay",label+" keeps Replay GUID");
    Require((string)attr.ConstructorArguments[2].Value! == expectedVersion && (string)pluginType.GetField("Version",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)! == expectedVersion,label+" version consistent");
    var deps=ReadDeps(pluginType);
    Require(deps.Count==1 && deps[0].Guid=="HawChow.HawCore" && deps[0].Flags==1 && SemVerRange.Parse(deps[0].Version!).IsSatisfied(SemVer.Parse("1.2.3")) && !SemVerRange.Parse(deps[0].Version!).IsSatisfied(SemVer.Parse("1.2.2")),label+" exact HawCore minimum, no prior private core dependency");
}
static void CheckCodeViewAndPrivatePaths(byte[] dllBytes, string label, string repoRoot)
{
	using var ms = new MemoryStream(dllBytes, writable: false);
	using var pe = new System.Reflection.PortableExecutable.PEReader(ms);
	int codeViews = 0;
	foreach (var entry in pe.ReadDebugDirectory())
	{
		Require(entry.Type != System.Reflection.PortableExecutable.DebugDirectoryEntryType.EmbeddedPortablePdb, label + " does not embed a portable PDB");
		if (entry.Type == System.Reflection.PortableExecutable.DebugDirectoryEntryType.CodeView)
		{
			codeViews++;
			string cvPath = pe.ReadCodeViewDebugDirectoryData(entry).Path;
			Require(cvPath.StartsWith("/_/", StringComparison.Ordinal) && !Regex.IsMatch(cvPath, "^[A-Za-z]:"), label + " CodeView PDB path is remapped: " + cvPath);
		}
	}
	Require(codeViews >= 1, label + " has a CodeView debug record");
	string ascii = System.Text.Encoding.ASCII.GetString(dllBytes);
	Require(!ascii.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase)
		&& !ascii.Contains("Documents\\PI\\Games", StringComparison.OrdinalIgnoreCase)
		&& !ascii.Contains(repoRoot, StringComparison.OrdinalIgnoreCase), label + " raw bytes contain no username or local repo path");
	using var cecilAsm = AssemblyDefinition.ReadAssembly(new MemoryStream(dllBytes, writable: false));
	var strChecks = new List<string>();
	foreach (var ca in cecilAsm.CustomAttributes) foreach (var a in ca.ConstructorArguments) if (a.Value is string cs) strChecks.Add(cs);
	foreach (var td in cecilAsm.MainModule.Types)
	{
		foreach (var ca in td.CustomAttributes) foreach (var a in ca.ConstructorArguments) if (a.Value is string cs) strChecks.Add(cs);
		foreach (var md in td.Methods)
		{
			if (!md.HasBody) continue;
			foreach (var ins in md.Body.Instructions) if (ins.Operand is string os) strChecks.Add(os);
		}
	}
	string[] badPaths = strChecks.Where(s => Regex.IsMatch(s, @"(?<![A-Za-z])[A-Za-z]:[\\/]") && !s.Contains("://", StringComparison.Ordinal)).ToArray();
	Require(badPaths.Length == 0, label + " string literals contain no Windows drive-absolute private paths");
}

static List<string> FindLeftovers(Assembly asm, string pluginsRoot, string selfLocation)
{
	var m = asm.GetType("ForgeReplay.UpgradeDiagnostics", true)!.GetMethod("FindConflictingPluginFiles", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
	return (List<string>)m.Invoke(null, new object?[] { pluginsRoot, selfLocation })!;
}

static void CheckLeftoverIsReadOnly(string path, string beforeHash)
{
	Require(File.Exists(path), "leftover still exists (never auto-deleted): " + path);
	string afterHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)));
	Require(afterHash == beforeHash, "UpgradeDiagnostics left leftover bytes unchanged (read-only): " + path);
}

static void VerifyOrderedLoadAndHostSync(Assembly loaded, string kind)
{
	// Mirrors real chainloader order: Core plugin first (Net.Node), then ForgeReplay (HostSync.Install).
	CreateNetNode(HawAssembly(), "HawChow.NativeSpectator.Core");
	var hostSync = loaded.GetType("ForgeReplay.HostSync", true)!;
	var install = hostSync.GetMethod("Install", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)!;
	Exception? installError = Capture(() => install.Invoke(null, null));
	Require(installError == null, $"[{kind}] HostSync.Install succeeds after ordered load of chainloader-selected new DLL (Core then ForgeReplay)" + (installError == null ? "" : $" (got {installError.GetType().Name}: {installError.Message})"));
	object? ch = hostSync.GetField("_net", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
	Require(ch != null && ch.GetType().Assembly == HawAssembly()
		&& (string)ch.GetType().GetProperty("ModId")!.GetValue(ch)! == "NAinfini.ForgeReplay"
		&& (string)ch.GetType().GetProperty("Content")!.GetValue(ch)! == "frpl-13",
		$"[{kind}] HostSync channel belongs to chainloader-selected new DLL and keeps protocol mod id / frpl-13 content");
}

string mode = args.Length > 0 ? args[0] : "";

switch (mode)
{
	case "standalone":
	{
		string bep = Path.GetFullPath(args[1]);
		string dll = Path.GetFullPath(args[2]);
		string expectedVersion = args[3];
		AppContext.SetData("BEP", bep);
		AppContext.SetData("ALLOW_EXT_FORGECORE", "0");
		Assembly integrated = Assembly.LoadFrom(dll);
		CheckIntegratedMetadata(integrated, expectedVersion, LegacyCoreVersion, "[standalone]");
		CreateNetNode(HawAssembly(), "HawChow.NativeSpectator.Core");
		Require(NetNodeProperty(HawAssembly()).GetValue(null) != null, "[standalone] private Net.Node initialized with no external ForgeCore");
		object channel = HawAssembly().GetType("HawReplayFoundation.Net", true)!.GetMethod("Open")!.Invoke(null, new object[] { "NAinfini.ForgeReplay" })!;
		Require((string)channel.GetType().GetProperty("ModId")!.GetValue(channel)! == "NAinfini.ForgeReplay", "[standalone] Net.Open(NAinfini.ForgeReplay) succeeds");
		var keys = EventCacheKeys(bep);
		Require(keys.Contains("NativeSpectator/hello") && !keys.Contains("Forge/hello"), "[standalone] HawCore-hosted foundation uses isolated GTFO-API events and leaves Forge/hello free for external ForgeCore");
		break;
	}
	case "coexist":
	{
		// args: bepDir dll expectedExtVersion order expectedVersion
		string bep = Path.GetFullPath(args[1]);
		string dll = Path.GetFullPath(args[2]);
		string expectedExtVersion = args[3];
		string order = args[4];
		string expectedVersion = args[5];
		AppContext.SetData("BEP", bep);
		AppContext.SetData("ALLOW_EXT_FORGECORE", "1");
		Assembly ext = Assembly.LoadFrom(FindExternalForgeCore(bep));
		Require(ext.GetName().Version == Version.Parse(expectedExtVersion), $"external ForgeCore version is {expectedExtVersion}");
		Assembly integrated = Assembly.LoadFrom(dll);
		CheckIntegratedMetadata(integrated, expectedVersion, LegacyCoreVersion, $"[{order}]");

		if (order == "external-first")
		{
			CreateNetNode(ext, "NAinfini.ForgeCore");
			CreateNetNode(HawAssembly(), "HawChow.NativeSpectator.Core");
		}
		else
		{
			CreateNetNode(HawAssembly(), "HawChow.NativeSpectator.Core");
			CreateNetNode(ext, "NAinfini.ForgeCore");
		}
		Require(NetNodeProperty(ext).GetValue(null) != null && NetNodeProperty(HawAssembly()).GetValue(null) != null,
			$"[{order} {expectedExtVersion}] both external and private Net.Node initialized (no duplicate event failure)");
		Require(!ReferenceEquals(NetNodeProperty(ext).GetValue(null), NetNodeProperty(HawAssembly()).GetValue(null)), $"[{order}] external and private network nodes are distinct instances");
		var keys = EventCacheKeys(bep);
		Require(keys.Contains("Forge/hello") && keys.Contains("Forge/world") && keys.Contains("Forge/formats")
			&& keys.Contains("NativeSpectator/hello") && keys.Contains("NativeSpectator/world") && keys.Contains("NativeSpectator/formats"),
			$"[{order}] GTFO-API event cache has both Forge/* (external) and NativeSpectator/* (private) events");

        // Simulate the external ForgeAudio kit claiming its real channel and call the HawCore
        // audio initialization entry point. Verify both orders rather than only NetNode hello.
        var audio = HawAssembly().GetType("HawReplayAudio.SyncPlays", true)!;
        var audioOpen = audio.GetMethod("Open", BindingFlags.Static | BindingFlags.NonPublic)!;
        var extOpen = ext.GetType("ForgeCore.Net", true)!.GetMethod("Open")!;
        if (order == "external-first") extOpen.Invoke(null, new object[] { "NAinfini.ForgeAudio" });
        Exception? audioError = Capture(() => audioOpen.Invoke(null, null));
        Require(audioError == null && audio.GetField("_lossy", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null) != null && audio.GetField("_reliable", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null) != null, $"[{order}] HawCore audio network initializes without collision: {audioError}");
        if (order != "external-first") extOpen.Invoke(null, new object[] { "NAinfini.ForgeAudio" });
        var audioKeys = EventCacheKeys(bep);
        Require(audioKeys.Contains("NAinfini.ForgeAudio/~ready") && audioKeys.Contains("HawChow.NativeSpectator.Core.Audio/~ready"), $"[{order}] independent external and HawCore audio channels");

		// Same path ForgeReplay.Plugin.Load calls: real HostSync.Install on embedded Net.Node.
		var hostSync = integrated.GetType("ForgeReplay.HostSync", true)!;
		var install = hostSync.GetMethod("Install", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)!;
		Exception? installError = Capture(() => install.Invoke(null, null));
		Require(installError == null, $"[{order} {expectedExtVersion}] real HostSync.Install() completes" + (installError == null ? "" : $" (got {installError.GetType().Name}: {installError.Message})"));
		object? ch = hostSync.GetField("_net", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
		Require(ch != null && ch.GetType().Assembly == HawAssembly(), $"[{order}] HostSync channel belongs to HawCore-hosted foundation assembly, not external ForgeCore");
		Require((string)ch!.GetType().GetProperty("ModId")!.GetValue(ch)! == "NAinfini.ForgeReplay" && (string)ch.GetType().GetProperty("Content")!.GetValue(ch)! == "frpl-13",
			$"[{order}] HostSync channel keeps protocol mod id and frpl-13 content");
		Require(NetNodeProperty(ext).GetValue(null) != null, $"[{order}] external ForgeCore Net.Node remains intact after HostSync.Install");
		break;
	}
	case "hooks-resolve":
	{
		string bep = Path.GetFullPath(args[1]);
		string dll = Path.GetFullPath(args[2]);
		AppContext.SetData("BEP", bep);
		AppContext.SetData("ALLOW_EXT_FORGECORE", "0");
		Assembly integrated = Assembly.LoadFrom(dll);
		Assembly interop = Assembly.LoadFrom(Path.Combine(bep, "interop", "Modules-ASM.dll"));
		Assembly harmonyAsm = Assembly.LoadFrom(Path.Combine(bep, "core", "0Harmony.dll"));
		Type hookBridge = HawAssembly().GetType("HawReplayFoundation.HookBridge", true)!;
		MethodInfo il2cpp = hookBridge.GetMethod("Il2Cpp", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
		MethodInfo? target = interop.GetTypes().Where(t => t.IsPublic).OrderBy(t => t.FullName, StringComparer.Ordinal)
			.SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.FirstOrDefault(m => (bool)il2cpp.Invoke(null, new object[] { m })!);
		Require(target != null, "found an interop IL2Cpp target method for Hooks.Resolve test");

		var hooksType = HawAssembly().GetType("HawReplayFoundation.Hooks", true)!;
		MethodInfo resolve = hooksType.GetMethod("Resolve", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
		Type argsType = harmonyAsm.GetType("HarmonyLib.Public.Patching.PatchManager+PatcherResolverEventArgs", true)!;
		object resolveArgs = Activator.CreateInstance(argsType)!;
		argsType.GetProperty("Original")!.SetValue(resolveArgs, target);
		Type delType = typeof(Action<,>).MakeGenericType(typeof(object), argsType);
		MethodInfo invokeMethod = delType.GetMethod("Invoke")!;
		var ab = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ForgeCore"), AssemblyBuilderAccess.Run);
		var tb = ab.DefineDynamicModule("Main").DefineType("ExternalPatcher", System.Reflection.TypeAttributes.Public | System.Reflection.TypeAttributes.Abstract | System.Reflection.TypeAttributes.Sealed);
		var mb = tb.DefineMethod("Patch", System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static, typeof(void), new[] { delType, typeof(object), argsType });
		var il = mb.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		il.Emit(OpCodes.Ldarg_1);
		il.Emit(OpCodes.Ldarg_2);
		il.Emit(OpCodes.Callvirt, invokeMethod);
		il.Emit(OpCodes.Ret);
		Type callerType = tb.CreateType()!;
		MethodInfo callerMethod = callerType.GetMethod("Patch")!;
		Exception? extError = Capture(() => callerMethod.Invoke(null, new object[] { resolve.CreateDelegate(delType), null!, resolveArgs }));
		Require(extError == null, "Hooks.Resolve ignores patcher resolutions from external ForgeCore assembly (no throw, no interference)" + (extError == null ? "" : $" (threw {extError.GetType().Name}: {extError.Message})"));
		Exception? selfError = Capture(() => resolve.Invoke(null, new object?[] { null, resolveArgs }));
		Require(selfError == null || selfError is NotSupportedException, "Hooks.Resolve outside external stack is not breaking non-Forge callers" + (selfError == null ? "" : $" (unexpected {selfError.GetType().Name})"));

		// Existing patches must never be removed wholesale by ResolvePatcher handler.
		using var cecil = AssemblyDefinition.ReadAssembly(HawAssembly().Location);
		var hooksMd = cecil.MainModule.GetType("HawReplayFoundation.Hooks")!.Methods.First(m => m.Name == "Resolve");
		bool callsRemove = hooksMd.Body.Instructions.Any(i => i.Operand is MethodReference mr && mr.Name == "RemovePatch");
		Require(!callsRemove, "Hooks.Resolve never calls PatchInfo.RemovePatch on shared method patch info");
        var own=HawAssembly().GetType("HawCore.ReplaySupportOwnership",true)!;
        own.GetMethod("Bind",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{integrated});
        var isOwn=own.GetMethod("IsOwn",BindingFlags.Static|BindingFlags.NonPublic)!;
        Require((bool)isOwn.Invoke(null,new object[]{integrated.GetType("ForgeReplay.Plugin")!})!, "Replay ownership predicate includes only bound spectator consumer");
        Require((bool)isOwn.Invoke(null,new object[]{hooksType})!, "Replay ownership predicate includes migrated foundation");
        Require(!(bool)isOwn.Invoke(null,new object[]{HawAssembly().GetType("HawCore.HawCorePlugin")!})!, "Replay ownership ignores unrelated HawCore plugin patches");
        Require(!(bool)isOwn.Invoke(null,new object[]{callerType})!, "Replay ownership ignores external ForgeCore caller");

		Type ho = HawAssembly().GetType("HawReplayFoundation.HookOwners", true)!;
		string ownPrefix = (string)ho.GetField("OwnPrefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.GetRawConstantValue()!;
		string obsPrefix = (string)ho.GetField("ObservePrefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.GetRawConstantValue()!;
		Require(ownPrefix.StartsWith("HawChow.NativeSpectator.Core", StringComparison.Ordinal) && obsPrefix.StartsWith("HawChow.NativeSpectator.Core", StringComparison.Ordinal)
			&& ownPrefix != "ForgeCore.Hooks/" && obsPrefix != "ForgeCore.Observe/", "Hooks writer/observer Harmony prefixes are private to NativeSpectator (" + ownPrefix + ")");
		break;
	}
	case "check-zip":
	{
		// args: zipPath repoRoot bepDir expectedVersion
		string zipPath = Path.GetFullPath(args[1]);
		string repoRoot = Path.GetFullPath(args[2]);
		string bep = Path.GetFullPath(args[3]);
		string expectedVersion = args[4];
		AppContext.SetData("BEP", bep);
		AppContext.SetData("ALLOW_EXT_FORGECORE", "0");
		using var zip = ZipFile.OpenRead(zipPath);
		string[] names = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToArray();
		foreach (string required in new[] { "manifest.json", "README.md", "CHANGELOG.md", "icon.png" }) Require(names.Contains(required), $"zip contains {required}");
		using (var doc = JsonDocument.Parse(zip.GetEntry("manifest.json")!.Open()))
		{
			string v = doc.RootElement.GetProperty("version_number").GetString()!;
			Require(v == expectedVersion, $"zip manifest version_number is {expectedVersion}");
			var deps = doc.RootElement.GetProperty("dependencies").EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
			Require(deps.All(d => !d.Contains("ForgeCore", StringComparison.OrdinalIgnoreCase)), "zip manifest declares NO ForgeCore dependency (no auto-pull of external ForgeCore): " + string.Join(", ", deps));
			Require(deps.Any(d => d.StartsWith("HawChow-HawCore-", StringComparison.Ordinal)) && !deps.Any(d => d.StartsWith("GTFOModding-GTFO_API-", StringComparison.Ordinal)) && deps.Any(d => d.StartsWith("BepInEx-BepInExPack_GTFO-", StringComparison.Ordinal)),
				"zip manifest keeps HawCore and BepInEx only; GTFO-API moved to HawCore");
		}
		Require(!string.IsNullOrWhiteSpace(ReadZipText(zip, "README.md")) && !ReadZipText(zip, "README.md").Contains("NAinfini-ForgeCore", StringComparison.Ordinal), "Thunderstore README does not instruct installing external ForgeCore");

		string oldZipPath = Path.Combine(repoRoot, "artifacts/NativeSpectator-1.1.3-thunderstore.zip");
		Require(CorePluginVersionOfZip(oldZipPath) == LegacyCoreVersion, $"real published 1.1.3 zip private Core version is {LegacyCoreVersion}");
		using (var oldZip = ZipFile.OpenRead(oldZipPath))
		{
			string oldCh = ReadZipText(oldZip, "CHANGELOG.md");
			string newCh = ReadZipText(zip, "CHANGELOG.md").Replace("\r\n", "\n");
			string oldNorm = oldCh.Replace("\r\n", "\n").Replace("\r\r\n", "\n");
			string marker113 = "## 1.1.3\n";
			string marker112 = "## 1.1.2\n";
			string oldBlock = SliceBetween(oldNorm, marker113, marker112);
			string newBlock = SliceBetween(newCh, marker113, marker112);
			Require(oldBlock.Length > 10 && oldBlock == newBlock, "published 1.1.3 changelog history preserved verbatim");
			Require(newCh.IndexOf("## " + expectedVersion, StringComparison.Ordinal) >= 0
				&& newCh.IndexOf("## 1.1.4", StringComparison.Ordinal) > newCh.IndexOf("## " + expectedVersion, StringComparison.Ordinal)
				&& newCh.IndexOf("## 1.1.3", StringComparison.Ordinal) > newCh.IndexOf("## 1.1.4", StringComparison.Ordinal), "CHANGELOG orders new version above 1.1.4 above published 1.1.3");
		}

		string[] dlls = names.Where(n => n.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
		const string dllRel = "BepInEx/plugins/NativeSpectator/NativeSpectator.dll";
		Require(dlls.Length == 1 && dlls[0] == dllRel, "zip ships one Replay DLL at 1.1.3-compatible relative path and bundles no external ForgeCore.dll: " + string.Join(", ", dlls));

		string pkgRoot = Path.Combine(repoRoot, "package/plugins/NativeSpectator");
        Require(names.Count(n => n.StartsWith("BepInEx/plugins/NativeSpectator/") && !n.EndsWith("/")) == 4, "Replay package contains only its DLL and three business assets");
		foreach (string rel in new[] { "rating.forge", "ForgeReplay-LICENSE.txt", "ForgeReplay-NOTICE.txt" })
		{
			string entryName = "BepInEx/plugins/NativeSpectator/" + rel;
			Require(names.Contains(entryName), "zip includes replay business asset " + rel);
			using var es = zip.GetEntry(entryName)!.Open();
			using var ms = new MemoryStream();
			es.CopyTo(ms);
			Require(ms.ToArray().SequenceEqual(File.ReadAllBytes(Path.Combine(pkgRoot, rel))), entryName + " matches package asset bytes");
		}

		byte[] dllBytes;
		using (var ds = zip.GetEntry(dllRel)!.Open())
		using (var dms = new MemoryStream()) { ds.CopyTo(dms); dllBytes = dms.ToArray(); }
		CheckCodeViewAndPrivatePaths(dllBytes, "Packaged DLL", repoRoot);
		Assembly asm = Assembly.Load(dllBytes);
		CheckIntegratedMetadata(asm, expectedVersion, LegacyCoreVersion, "Packaged DLL");
		using var cecil = AssemblyDefinition.ReadAssembly(new MemoryStream(dllBytes, writable: false));
		Require(cecil.MainModule.AssemblyReferences.All(r => r.Name != "ForgeCore"), "Packaged DLL Cecil assembly refs contain no ForgeCore");
		Require(!cecil.MainModule.Resources.Any(r => r.Name == "NativeSpectator.Dependencies.NVorbis.dll") && HawAssembly().GetManifestResourceNames().Contains("NativeSpectator.Dependencies.NVorbis.dll"), "NVorbis resource moved to HawCore");
		break;
	}
    case "chainloader":
    {
        string bep=Path.GetFullPath(args[1]), bepRoot=Path.GetFullPath(args[2]), kind=args[3], repoRoot=args[4], expectedVersion=args[5];
        AppContext.SetData("BEP",bep); AppContext.SetData("ALLOW_EXT_FORGECORE","1");
        Directory.SetCurrentDirectory(Path.GetDirectoryName(bepRoot)!);
        Directory.CreateDirectory(Path.Combine(bepRoot,"config"));
        BepInEx.Paths.SetExecutablePath(Path.GetDirectoryName(bepRoot)!,bepRoot,Path.Combine(bepRoot,"cache"),false,Array.Empty<string>());
        var resolver=new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.Combine(bep,"core"));resolver.AddSearchDirectory(Path.Combine(bep,"interop"));
        resolver.AddSearchDirectory(Path.Combine(bep,"plugins/GTFOModding-GTFO_API"));
        string plugins=Path.Combine(bepRoot,"plugins");
        var chain=new OfflineChainloader();
        var infos=new List<PluginInfo>();
        foreach(string file in Directory.EnumerateFiles(plugins,"*.dll",SearchOption.AllDirectories).OrderBy(p=>p,StringComparer.OrdinalIgnoreCase)){
          using var ad=AssemblyDefinition.ReadAssembly(file,new ReaderParameters{AssemblyResolver=resolver});
          foreach(var type in ad.MainModule.Types)
            if(type.CustomAttributes.Any(a=>a.AttributeType.Name is "BepInPlugin" or "BepInPluginAttribute")) infos.Add(chain.BuildInfo(type,Path.GetFullPath(file)));
        }
        var ordered=chain.Order(kind.EndsWith("-reversed")?infos.AsEnumerable().Reverse().ToList():infos);
        foreach(var o in ordered)Console.WriteLine($"BEPINEX-ORDERED {o.Metadata.GUID} at {Path.GetRelativePath(bepRoot,o.Location)}");
        var replay=ordered.Single(i=>i.Metadata.GUID=="NAinfini.ForgeReplay");
        var haw=ordered.Single(i=>i.Metadata.GUID=="HawChow.HawCore");
        var api=ordered.Single(i=>i.Metadata.GUID=="dev.gtfomodding.gtfo-api");
        Require(replay.Metadata.Version.ToString()==expectedVersion,$"{kind}: newest Replay chosen");
        Require(haw.Metadata.Version.ToString()=="1.2.3",$"{kind}: HawCore 1.2.3 chosen");
        Require(ordered.ToList().IndexOf(api)<ordered.ToList().IndexOf(haw) && ordered.ToList().IndexOf(haw)<ordered.ToList().IndexOf(replay),kind+": API -> HawCore -> Replay order");
        var loaded=Assembly.LoadFrom(replay.Location);
        CheckIntegratedMetadata(loaded,expectedVersion,LegacyCoreVersion,kind);
        var leftovers=FindLeftovers(loaded,plugins,replay.Location);
        if(kind.Contains("leftover")){
            Require(leftovers.Count==1,kind+": precisely one conflicting prior Replay/core file diagnosed");
            string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(leftovers[0])));
            CheckLeftoverIsReadOnly(leftovers[0],hash);
            // An old integrated private plugin may still be selected by BepInEx as a different GUID.
            // The new replay checks leftovers before starting its foundation; installation retires the obsolete DLL.
            var text=File.ReadAllText(Path.Combine(repoRoot,"src/NativeSpectator/ForgeReplay/Plugin.cs"));
            Require(text.IndexOf("if (leftovers.Count != 0",StringComparison.Ordinal)>=0 && text.IndexOf("haw.StartReplayFoundation",StringComparison.Ordinal)>=0 && text.IndexOf("if (leftovers.Count != 0",StringComparison.Ordinal)<text.IndexOf("haw.StartReplayFoundation",StringComparison.Ordinal) && text.Contains("return;"),kind+": fail-closed startup guard before HawCore foundation");
        }else{
            Require(leftovers.Count==0 && !ordered.Any(p=>p.Metadata.GUID=="HawChow.NativeSpectator.Core"),kind+": no leftover/embedded Core plugin in new layout");
            if(kind=="with-external"){
                var ext=ordered.Single(o=>o.Metadata.GUID=="NAinfini.ForgeCore");
                CreateNetNode(Assembly.LoadFrom(ext.Location),"NAinfini.ForgeCore");
            }
            VerifyOrderedLoadAndHostSync(loaded,kind);
        }
        break;
    }
	default:
		throw new InvalidOperationException("Unknown mode: " + mode);
}

static string ReadZipText(ZipArchive zip, string name)
{
	using var sr = new StreamReader(zip.GetEntry(name)!.Open());
	return sr.ReadToEnd();
}

static string SliceBetween(string text, string startMarker, string endMarker)
{
	string norm = text.Replace("\r", "");
	int i = norm.IndexOf(startMarker, StringComparison.Ordinal);
	int j = norm.IndexOf(endMarker, StringComparison.Ordinal);
	if (i < 0 || j <= i) return "";
	return norm.Substring(i, j - i);
}

sealed class OfflineChainloader : BaseChainloader<object>
{
	public override object LoadPlugin(PluginInfo info, Assembly assembly) => new object();
	public PluginInfo BuildInfo(TypeDefinition type, string location) => ToPluginInfo(type, location);
	public IList<PluginInfo> Order(IList<PluginInfo> plugins) => ModifyLoadOrder(plugins);
}
