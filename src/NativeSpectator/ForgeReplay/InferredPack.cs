namespace ForgeReplay;

internal readonly record struct InferredPack(uint TimeMs, int User, int Receiver, float HealthFraction, int AmmoGained, int InfectionRemoved);
