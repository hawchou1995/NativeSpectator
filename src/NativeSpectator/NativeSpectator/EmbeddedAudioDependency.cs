using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace NativeSpectator;

internal static class EmbeddedAudioDependency
{
	// Bind before BepInEx discovers either entry point. NVorbis ships as a resource.
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2255", Justification = "Plugin bootstrap must precede audio type resolution.")]
	[ModuleInitializer]
	internal static void Configure()
	{
		Assembly owner = typeof(EmbeddedAudioDependency).Assembly;
		(AssemblyLoadContext.GetLoadContext(owner) ?? AssemblyLoadContext.Default).Resolving += delegate(AssemblyLoadContext loadContext, AssemblyName name)
		{
			if (name.Name != "NVorbis")
			{
				return (Assembly?)null;
			}
			using Stream stream = owner.GetManifestResourceStream("NativeSpectator.Dependencies.NVorbis.dll");
			if (stream == null)
			{
				throw new FileNotFoundException("This build is missing its bundled NVorbis dependency.");
			}
			return loadContext.LoadFromStream(stream);
		};
	}
}
