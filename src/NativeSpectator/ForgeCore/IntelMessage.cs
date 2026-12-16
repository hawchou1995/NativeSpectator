namespace ForgeCore;

public readonly record struct IntelMessage(PUI_WardenIntel Intel, string LastText, string NewText, bool IsAdditional, float Size, float Duration);
