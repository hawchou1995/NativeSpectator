namespace ForgeReplay;

internal readonly record struct SaidLine(int Voice, uint Event, uint Seed, uint InDialog, uint StartDialog, uint Subtitle, int Slot);
