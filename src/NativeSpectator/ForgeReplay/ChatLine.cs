namespace ForgeReplay;

internal readonly record struct ChatLine(uint TimeMs, int Slot, string Text);
