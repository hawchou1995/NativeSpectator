using System.Linq;
using ForgeCore;

namespace ForgeAudio;

internal sealed class CueHandle
{
	internal readonly AudioLibrary Library;

	internal readonly CueDefinition Definition;

	internal readonly BusDefinition Bus;

	internal readonly MixProfile[] Profiles;

	internal readonly ClipLease[]?[] Clips;

	internal readonly int Variants;

	internal double NextAllowed;

	internal int LastVariant = -1;

	internal readonly int Seen;

	internal CueHandle(AudioLibrary library, CueDefinition definition, BusDefinition bus, MixProfile[] profiles, ClipLease[]?[] clips)
	{
		Library = library;
		Definition = definition;
		Bus = bus;
		Profiles = profiles;
		Clips = clips;
		Variants = clips.First((ClipLease[] stretch) => stretch != null).Length;
		Seen = RecordingNames.Of(library.Identity + "/" + definition.Name);
	}
}
