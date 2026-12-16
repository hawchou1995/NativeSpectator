namespace ForgeReplay;

internal readonly record struct LoadReport(LoadReportKind Kind, double TotalMs, double BuildingAtMs);
