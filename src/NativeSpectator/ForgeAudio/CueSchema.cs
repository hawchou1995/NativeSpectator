using System.Linq;

namespace ForgeAudio;

internal static class CueSchema
{
	internal static class Bus
	{
		internal static readonly Field Category = new Field("category", FieldKind.Choice, "The global category the bus belongs to; all mods share each category's voice limit.", 0.0, 0.0, null, AudioCategories.Names, "", Required: true);

		internal static readonly Field Gain = new Field("gain", FieldKind.Number, "Volume of every cue on the bus, linear. Use either gain or gainDb.", 0.0, 4.0, 1f);

		internal static readonly Field GainDb = new Field("gainDb", FieldKind.Number, "Volume of every cue on the bus, in decibels. Use either gain or gainDb.", -60.0, 12.0, null, null, "dB");

		internal static readonly Field Seats = new Field("seats", FieldKind.Integer, "How many sounds of the bus may play at once from one emitter; the weakest are faded out for a stronger newcomer.", 1.0, 64.0, 0, null, "sounds");

		internal static readonly Field Duck = new Field("duck", FieldKind.Group, "Lowers other categories while a sound of this bus plays.");

		internal static readonly Field DuckCategories = new Field("duck.categories", FieldKind.List, "The categories to lower.", 1.0, 9.0, null, AudioCategories.Names, "", Required: true);

		internal static readonly Field DuckDb = new Field("duck.db", FieldKind.Number, "How far to lower them.", 0.5, 48.0, 6f, null, "dB");

		internal static readonly Field[] All = new Field[7] { Category, Gain, GainDb, Seats, Duck, DuckCategories, DuckDb };
	}

	internal static class Cue
	{
		internal static readonly Field BusName = new Field("bus", FieldKind.Name, "The bus the cue plays on; it must be defined in \"buses\". The bus decides the category.", 0.0, 0.0, null, null, "", Required: true);

		internal static readonly Field Layers = new Field("layers", FieldKind.List, "The layers mixed into the cue. Without it the cue plays the .ogg file of the same name.", 1.0, 8.0);

		internal static readonly Field Gain = new Field("gain", FieldKind.Range, "Volume, linear; a [min, max] pair lets each play pick between them. Use either gain or gainDb.", 0.0, 4.0, 1f);

		internal static readonly Field GainDb = new Field("gainDb", FieldKind.Range, "Volume in decibels; a [min, max] pair lets each play pick between them.", -60.0, 12.0, null, null, "dB");

		internal static readonly Field Pitch = new Field("pitch", FieldKind.Range, "Playback speed as a factor; a [min, max] pair lets each play pick between them.", 0.1, 3.0, 1f);

		internal static readonly Field Loop = new Field("loop", FieldKind.Flag, "Repeats seamlessly. A loop has exactly one layer with only clips and gain.", 0.0, 0.0, false);

		internal static readonly Field Priority = new Field("priority", FieldKind.Integer, "Higher priority wins when voices run out; 200 and up counts as a warning.", 0.0, 255.0, 100);

		internal static readonly Field MaxVoices = new Field("maxVoices", FieldKind.Integer, "How many plays of the cue may sound at once.", 1.0, 256.0, 8);

		internal static readonly Field MaxPerEmitter = new Field("maxPerEmitter", FieldKind.Integer, "How many plays of the cue may sound at once from one emitter; at most maxVoices.", 1.0, 256.0, 8);

		internal static readonly Field MinInterval = new Field("minInterval", FieldKind.Number, "The shortest gap between two plays of the cue.", 0.0, 60.0, 0f, null, "s");

		internal static readonly Field Environment = new Field("environment", FieldKind.Flag, "Whether room acoustics (occlusion, room tone) apply.", 0.0, 0.0, true);

		internal static readonly Field MaxSeconds = new Field("maxSeconds", FieldKind.Number, "The longest the cue may last; the mix is cut there and fades out. 0 means no cap.", 0.05, 60.0, 0f, null, "s");

		internal static readonly Field Place = new Field("place", FieldKind.Choice, "Where the sound sits: in the listener's head (2d), at a world point (world) or following an object (follow); auto keeps what the caller supplied. A { \"self\", \"other\" } pair sets the local player's own sounds and everyone else's separately.", 0.0, 0.0, "auto", PlaceValues);

		internal static readonly Field Space = new Field("space", FieldKind.Group, "How the cue is heard in space; see the space settings.");

		internal static readonly Field[] All = new Field[14]
		{
			BusName, Layers, Gain, GainDb, Pitch, Loop, Priority, MaxVoices, MaxPerEmitter, MinInterval,
			Environment, MaxSeconds, Place, Space
		};
	}

	internal static class Layer
	{
		internal static readonly Field Clips = new Field("clips", FieldKind.List, "The .ogg files of the layer; each play picks one.", 1.0, 32.0, null, null, "", Required: true);

		internal static readonly Field OffsetMs = new Field("offsetMs", FieldKind.Number, "Delay before the layer starts.", 0.0, 60000.0, 0f, null, "ms");

		internal static readonly Field Gain = new Field("gain", FieldKind.Number, "Layer volume, linear. Use either gain or gainDb.", 0.0, 4.0, 1f);

		internal static readonly Field GainDb = new Field("gainDb", FieldKind.Number, "Layer volume in decibels. Use either gain or gainDb.", -60.0, 12.0, null, null, "dB");

		internal static readonly Field Range = new Field("range", FieldKind.List, "[start, end] seconds of the clip to use.", 0.0, 600.0, null, null, "s");

		internal static readonly Field FadeInMs = new Field("fadeInMs", FieldKind.Number, "Fade-in length.", 0.0, 10000.0, 0f, null, "ms");

		internal static readonly Field FadeOutMs = new Field("fadeOutMs", FieldKind.Number, "Fade-out length.", 0.0, 10000.0, 0f, null, "ms");

		internal static readonly Field Pitch = new Field("pitch", FieldKind.Range, "Layer playback speed as a factor.", 0.1, 3.0, 1f);

		internal static readonly Field Distance = new Field("distance", FieldKind.Group, "The listener distances inside which the layer plays, so a far layer can replace the near one.");

		internal static readonly Field DistanceMin = new Field("distance.min", FieldKind.Number, "Nearest distance.", 0.0, 100000.0, 0f, null, "m");

		internal static readonly Field DistanceMax = new Field("distance.max", FieldKind.Number, "Farthest distance; unbounded when omitted.", 0.0, 100000.0, null, null, "m");

		internal static readonly Field LowpassHz = new Field("lowpassHz", FieldKind.Number, "Low-pass cutoff; 0 leaves the layer unfiltered.", 50.0, 20000.0, 0f, null, "Hz");

		internal static readonly Field[] All = new Field[12]
		{
			Clips, OffsetMs, Gain, GainDb, Range, FadeInMs, FadeOutMs, Pitch, Distance, DistanceMin,
			DistanceMax, LowpassHz
		};
	}

	internal static class Space
	{
		internal static readonly Field Near = new Field("near", FieldKind.Number, "Distance up to which the sound is at full volume.", 0.01, 10000.0, 2f, null, "m");

		internal static readonly Field Far = new Field("far", FieldKind.Number, "Distance beyond which the sound is silent (when cull is on); greater than near.", 0.01, 10000.0, 30f, null, "m");

		internal static readonly Field Curve = new Field("curve", FieldKind.Choice, "Loudness by distance: \"linear\", \"log\", or 2 to 32 [metres, gain] points with increasing metres.", 0.0, 0.0, "linear", CurveShapes);

		internal static readonly Field Blend = new Field("blend", FieldKind.Number, "0 hears the sound flat (no distance loss, no panning), 1 fully positioned.", 0.0, 1.0, 1f);

		internal static readonly Field Spread = new Field("spread", FieldKind.Number, "How much the sound widens, which reduces panning.", 0.0, 180.0, 0f, null, "degrees");

		internal static readonly Field Doppler = new Field("doppler", FieldKind.Number, "How strongly relative motion shifts the pitch.", 0.0, 5.0, 0f);

		internal static readonly Field Cull = new Field("cull", FieldKind.Flag, "Beyond far the sound is silent and takes no voice.", 0.0, 0.0, true);

		internal static readonly Field[] All = new Field[7] { Near, Far, Curve, Blend, Spread, Doppler, Cull };
	}

	internal const int MaxClips = 32;

	internal const int MaxLayers = 8;

	internal const float CurveMetresMax = 10000f;

	internal const float CurveGainMax = 4f;

	internal static readonly string[] PlaceValues = new string[4] { "auto", "2d", "world", "follow" };

	internal static readonly string[] CurveShapes = new string[2] { "linear", "log" };

	internal static string[] Names(Field[] fields)
	{
		return (from field in fields
			where !field.Name.Contains('.')
			select field.Name).ToArray();
	}
}
