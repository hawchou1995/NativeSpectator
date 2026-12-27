using System;
using System.Collections.Generic;
using System.IO;
using Mono.Cecil;

namespace ForgeReplay;

// Read-only check for leftover ForgeReplay or built-in core plugin DLLs after manual overwrites.
// Never creates, modifies or deletes any file; only reports other DLLs that declare conflicting GUIDs.
internal static class UpgradeDiagnostics
{
	private const string ReplayGuid = "NAinfini.ForgeReplay";
	private const string BuiltInCoreGuid = "HawChow.NativeSpectator.Core";

	internal static List<string> FindConflictingPluginFiles(string pluginsRoot, string? selfLocation = null)
	{
		List<string> found = new List<string>();
		if (string.IsNullOrWhiteSpace(pluginsRoot) || !Directory.Exists(pluginsRoot))
		{
			return found;
		}

		string selfFull = string.IsNullOrWhiteSpace(selfLocation) ? null : Path.GetFullPath(selfLocation);
		StringComparison pathCmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

		foreach (string file in Directory.EnumerateFiles(pluginsRoot, "*.dll", SearchOption.AllDirectories))
		{
			if (!Path.GetFileName(file).StartsWith("NativeSpectator", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			string full = Path.GetFullPath(file);
			if (selfFull != null && string.Equals(full, selfFull, pathCmp))
			{
				continue;
			}

			if (DeclaresConflictingGuid(full))
			{
				found.Add(full);
			}
		}

		found.Sort(StringComparer.Ordinal);
		return found;
	}

	private static bool DeclaresConflictingGuid(string path)
	{
		try
		{
			using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(path);
			foreach (TypeDefinition type in asm.MainModule.Types)
			{
				foreach (CustomAttribute ca in type.CustomAttributes)
				{
					if (!ca.AttributeType.Name.StartsWith("BepInPlugin", StringComparison.Ordinal) || ca.ConstructorArguments.Count == 0)
					{
						continue;
					}

					if (ca.ConstructorArguments[0].Value is string guid && (guid == ReplayGuid || guid == BuiltInCoreGuid))
					{
						return true;
					}
				}
			}
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is BadImageFormatException)
		{
			// Skip unreadable or non-managed files; this optional diagnostic must never block startup.
		}
		return false;
	}
}
