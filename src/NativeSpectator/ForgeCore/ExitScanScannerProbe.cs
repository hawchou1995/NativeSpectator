using System;

namespace ForgeCore;

internal sealed record ExitScanScannerProbe(string Name, Func<ExitScanScannerState> Read, Action Stop);
