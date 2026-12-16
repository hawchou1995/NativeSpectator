using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed record ExitScanProbe(string Source, long Identity, Func<bool> IsActive, Func<bool> IsSolved, Action Deactivate, IReadOnlyList<ExitScanScannerProbe> Scanners);
