using System;
using Iced.Intel;

namespace ForgeCore;

internal static class HookPrologue
{
	internal const int OverwriteLength = 6;

	internal const int SnapshotLength = 32;

	internal static string? Rejection(byte[] code)
	{
		if (code.Length != 32)
		{
			return "invalid-or-truncated-native-prologue";
		}
		Decoder decoder = Decoder.Create(64, new ByteArrayCodeReader(code));
		while (decoder.IP < 6)
		{
			decoder.Decode(out var instruction);
			if (instruction.IsInvalid)
			{
				return "invalid-or-truncated-native-prologue";
			}
			if (instruction.FlowControl == FlowControl.UnconditionalBranch && instruction.Length == 5 && instruction.GetOpKind(0) == OpKind.NearBranch64)
			{
				bool flag = true;
				for (int i = (int)decoder.IP; i < Math.Max((int)decoder.IP + 1, 6); i++)
				{
					flag &= code[i] == 204;
				}
				if (flag)
				{
					return null;
				}
			}
			bool flag2;
			switch (instruction.FlowControl)
			{
			case FlowControl.UnconditionalBranch:
			case FlowControl.IndirectBranch:
			case FlowControl.Return:
			case FlowControl.Interrupt:
			case FlowControl.Exception:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (flag2)
			{
				return "short-or-branch-native-body";
			}
			if (instruction.FlowControl == FlowControl.ConditionalBranch)
			{
				return "unsupported-native-prologue:conditional-branch@" + (decoder.IP - (uint)instruction.Length);
			}
			FlowControl flowControl = instruction.FlowControl;
			if ((uint)(flowControl - 5) <= 1u)
			{
				return "unsupported-native-prologue:call@" + (decoder.IP - (uint)instruction.Length);
			}
			if (instruction.Code == Code.Mov_r64_imm64 && decoder.IP > 6)
			{
				return "unsupported-native-prologue:mov-imm64-straddle@" + (decoder.IP - (uint)instruction.Length);
			}
			for (int j = 0; j < instruction.OpCount; j++)
			{
				if (instruction.GetOpKind(j) == OpKind.Register && !instruction.GetOpRegister(j).IsGPR())
				{
					return "unsupported-native-prologue:" + instruction.Mnemonic.ToString() + "@" + (decoder.IP - (uint)instruction.Length);
				}
			}
			flag2 = instruction.Encoding != EncodingKind.Legacy;
			if (!flag2)
			{
				bool flag3;
				switch (instruction.Mnemonic)
				{
				case Mnemonic.Add:
				case Mnemonic.And:
				case Mnemonic.Cmp:
				case Mnemonic.Dec:
				case Mnemonic.Inc:
				case Mnemonic.Lea:
				case Mnemonic.Mov:
				case Mnemonic.Movsx:
				case Mnemonic.Movsxd:
				case Mnemonic.Movzx:
				case Mnemonic.Nop:
				case Mnemonic.Or:
				case Mnemonic.Pop:
				case Mnemonic.Push:
				case Mnemonic.Sub:
				case Mnemonic.Test:
				case Mnemonic.Xchg:
				case Mnemonic.Xor:
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = !flag3;
			}
			if (flag2)
			{
				return "unsupported-native-prologue:" + instruction.Mnemonic.ToString() + "@" + (decoder.IP - (uint)instruction.Length);
			}
		}
		return null;
	}
}
