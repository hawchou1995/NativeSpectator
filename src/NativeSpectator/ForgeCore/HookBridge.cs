using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2CppInterop.Common;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Collections.Generic;
using MonoMod.Utils;

namespace ForgeCore;

internal static class HookBridge
{
	private static readonly object Gate = new object();

	private static readonly HashSet<MethodBase> Targets = new HashSet<MethodBase>();

	private static readonly ConditionalWeakTable<DynamicMethodDefinition, object> Repaired = new ConditionalWeakTable<DynamicMethodDefinition, object>();

	private static Harmony? _writer;

	private static bool _copierPatched;

	internal static void Prepare(MethodBase target)
	{
		if (!Il2Cpp(target))
		{
			return;
		}
		IReadOnlyList<ByRefRepair> readOnlyList = HookByRef.Repairs(target);
		if (readOnlyList.Count == 0)
		{
			return;
		}
		lock (Gate)
		{
			if (_writer == null)
			{
				MethodInfo original = HookBridgeBackend.Generator() ?? throw new NotSupportedException("native-hook-bridge-backend-unavailable");
				Harmony harmony = new Harmony("NAinfini.ForgeCore.bridge");
				harmony.Patch(original, null, new HarmonyMethod(typeof(HookBridge), "AfterBridge"));
				_writer = harmony;
			}
			Targets.Add(target);
			if (!_copierPatched && readOnlyList.Any((ByRefRepair repair) => repair.Kind == ByRefKind.ValueRead))
			{
				MethodInfo original2 = HookBridgeBackend.OriginalCopier() ?? throw new NotSupportedException("native-hook-bridge-backend-unavailable");
				_writer.Patch(original2, null, new HarmonyMethod(typeof(HookBridge), "AfterCopy"));
				_copierPatched = true;
			}
		}
	}

	internal static bool Il2Cpp(MethodBase target)
	{
		return Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(target) != null;
	}

	private static void AfterCopy(object __instance, DynamicMethodDefinition __result)
	{
		MethodBase methodBase = (__instance.GetType().GetProperty("Original")?.GetValue(__instance) as MethodBase) ?? throw new InvalidOperationException("native-hook-bridge-target-unavailable");
		bool flag;
		lock (Gate)
		{
			flag = Targets.Contains(methodBase);
		}
		if (flag)
		{
			RepairOriginalCall(methodBase, __result);
		}
	}

	internal static int RepairOriginalCall(MethodBase original, DynamicMethodDefinition copy)
	{
		DynamicMethodDefinition copy2 = copy;
		int num = 0;
		foreach (ByRefRepair item in from repair in HookByRef.Repairs(original)
			where repair.Kind == ByRefKind.ValueRead
			select repair)
		{
			int argument = item.Index + ((!original.IsStatic) ? 1 : 0);
			Mono.Cecil.Cil.MethodBody body = copy2.Definition.Body;
			Instruction[] array = body.Instructions.Where(delegate(Instruction read)
			{
				if (ArgumentOf(read, copy2.Definition.HasThis) == argument)
				{
					Instruction next = read.Next;
					if (next != null && next.OpCode.Code == Mono.Cecil.Cil.Code.Ldind_Ref)
					{
						Instruction next2 = next.Next;
						if (next2 != null && next2.OpCode.Code == Mono.Cecil.Cil.Code.Call && next2.Operand is MethodReference methodReference)
						{
							Instruction next3 = next2.Next;
							if (next3 != null && next3.OpCode.Code == Mono.Cecil.Cil.Code.Stind_I && methodReference.Name == "Il2CppObjectBaseToPtrNotNull")
							{
								return methodReference.ReturnType.FullName == "System.IntPtr";
							}
						}
					}
				}
				return false;
			}).ToArray();
			if (array.Length != 1)
			{
				throw Shape(argument, "expected one boxed by-reference argument of the original call, found " + array.Length);
			}
			ILProcessor iLProcessor = body.GetILProcessor();
			iLProcessor.InsertAfter(array[0].Next.Next, iLProcessor.Create(OpCodes.Call, copy2.Definition.Module.ImportReference(HookBridgeBackend.UnboxMethod)));
			num++;
		}
		return num;
	}

	private static int ArgumentOf(Instruction instruction, bool hasThis)
	{
		Mono.Cecil.Cil.Code code = instruction.OpCode.Code;
		bool flag = ((code == Mono.Cecil.Cil.Code.Ldarg_S || code == Mono.Cecil.Cil.Code.Ldarg) ? true : false);
		if (!flag || !(instruction.Operand is ParameterDefinition parameterDefinition))
		{
			return Argument(instruction);
		}
		return parameterDefinition.Index + (hasThis ? 1 : 0);
	}

	private static void AfterBridge(object __instance, DynamicMethodDefinition __result)
	{
		MethodBase methodBase = (__instance.GetType().GetProperty("Original")?.GetValue(__instance) as MethodBase) ?? throw new InvalidOperationException("native-hook-bridge-target-unavailable");
		bool flag;
		lock (Gate)
		{
			flag = Targets.Contains(methodBase);
		}
		if (flag)
		{
			Repair(methodBase, __result);
		}
	}

	internal static int Repair(MethodBase original, DynamicMethodDefinition bridge)
	{
		IReadOnlyList<ByRefRepair> readOnlyList = HookByRef.Repairs(original);
		if (readOnlyList.Count == 0)
		{
			return 0;
		}
		ParameterInfo[] parameters = original.GetParameters();
		int num = ((!original.IsStatic) ? 1 : 0);
		lock (Repaired)
		{
			if (Repaired.TryGetValue(bridge, out object _))
			{
				return 0;
			}
			ByRefRepair[] array = readOnlyList.Where((ByRefRepair repair) => repair.Kind == ByRefKind.Output).ToArray();
			if (array.Length != 0)
			{
				RepairOutputs(bridge, array, parameters, num);
			}
			foreach (ByRefRepair item in readOnlyList.Where((ByRefRepair repair) => repair.Kind != ByRefKind.Output))
			{
				int argument = item.Index + num;
				switch (item.Kind)
				{
				case ByRefKind.Direct:
					ReadDirect(bridge, argument, parameters[item.Index].ParameterType.GetElementType());
					break;
				case ByRefKind.ValueRead:
					ReadValue(bridge, argument, parameters[item.Index].ParameterType.GetElementType());
					break;
				default:
					throw new InvalidOperationException("native-hook-bridge-kind-unknown");
				}
			}
			Repaired.Add(bridge, new object());
			return readOnlyList.Count;
		}
	}

	private static void RepairOutputs(DynamicMethodDefinition bridge, IReadOnlyList<ByRefRepair> repairs, IReadOnlyList<ParameterInfo> parameters, int instance)
	{
		IReadOnlyList<ParameterInfo> parameters2 = parameters;
		DynamicMethodDefinition bridge2 = bridge;
		(Instruction Read, Instruction Store, VariableDefinition Local, Instruction Copyback, Type Element)[] array = repairs.Select(delegate(ByRefRepair repair)
		{
			Type elementType = parameters2[repair.Index].ParameterType.GetElementType();
			return Validate(bridge2, repair.Index + instance, elementType);
		}).ToArray();
		ILProcessor iLProcessor = bridge2.Definition.Body.GetILProcessor();
		(Instruction, Instruction, VariableDefinition, Instruction, Type)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(Instruction, Instruction, VariableDefinition, Instruction, Type) tuple = array2[i];
			for (Instruction next = tuple.Item1.Next; next != tuple.Item2; next = next.Next)
			{
				next.OpCode = OpCodes.Nop;
				next.Operand = null;
			}
			tuple.Item1.OpCode = OpCodes.Pop;
			tuple.Item1.Operand = null;
			tuple.Item2.OpCode = OpCodes.Nop;
			tuple.Item2.Operand = null;
			Instruction instruction = iLProcessor.Create(OpCodes.Ldloca, tuple.Item3);
			iLProcessor.InsertAfter(tuple.Item1, instruction);
			iLProcessor.InsertAfter(instruction, iLProcessor.Create(OpCodes.Initobj, bridge2.Definition.Module.ImportReference(tuple.Item5)));
			tuple.Item4.OpCode = ExactCopyback(tuple.Item5);
			tuple.Item4.Operand = ((tuple.Item4.OpCode.Code == Mono.Cecil.Cil.Code.Stobj) ? bridge2.Definition.Module.ImportReference(tuple.Item5) : null);
		}
	}

	private static (Instruction Read, Instruction Store, VariableDefinition Local, Instruction Copyback, Type Element) Validate(DynamicMethodDefinition bridge, int argument, Type element)
	{
		Collection<Instruction> instructions = bridge.Definition.Body.Instructions;
		Instruction instruction = Read(instructions, argument);
		string text = TypeName(bridge, element);
		Instruction next = instruction.Next;
		bool flag;
		if (element.IsValueType)
		{
			switch (next?.OpCode.Code)
			{
			case Mono.Cecil.Cil.Code.Stloc_S:
			case Mono.Cecil.Cil.Code.Stloc:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				throw Shape(argument, "the output read is not followed by its local");
			}
		}
		else if (element == typeof(string))
		{
			if (next == null || next.OpCode.Code != Mono.Cecil.Cil.Code.Call || !(next.Operand is MethodReference methodReference) || methodReference.Name != "Il2CppStringToManaged" || methodReference.ReturnType.FullName != "System.String" || methodReference.Parameters.Count != 1)
			{
				throw Shape(argument, "the string output input conversion changed");
			}
			next = next.Next;
		}
		else
		{
			Instruction instruction2 = null;
			int num = 0;
			while (true)
			{
				flag = next != null && num < 12;
				if (flag)
				{
					Mono.Cecil.Cil.Code code = next.OpCode.Code;
					bool flag2 = ((code == Mono.Cecil.Cil.Code.Stloc_S || code == Mono.Cecil.Cil.Code.Stloc) ? true : false);
					flag = !flag2;
				}
				if (!flag)
				{
					break;
				}
				if (next.OpCode.Code == Mono.Cecil.Cil.Code.Newobj)
				{
					if (instruction2 != null)
					{
						throw Shape(argument, "more than one output wrapper construction");
					}
					instruction2 = next;
				}
				else
				{
					switch (next.OpCode.Code)
					{
					case Mono.Cecil.Cil.Code.Nop:
					case Mono.Cecil.Cil.Code.Ldnull:
					case Mono.Cecil.Cil.Code.Dup:
					case Mono.Cecil.Cil.Code.Pop:
					case Mono.Cecil.Cil.Code.Br_S:
					case Mono.Cecil.Cil.Code.Brtrue_S:
					case Mono.Cecil.Cil.Code.Br:
					case Mono.Cecil.Cil.Code.Brtrue:
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (!flag)
					{
						throw Shape(argument, "unexpected " + next.OpCode.ToString() + " in the output input conversion");
					}
				}
				num++;
				next = next.Next;
			}
			if (!(instruction2?.Operand is MethodReference methodReference2) || methodReference2.DeclaringType.FullName != text || methodReference2.Parameters.Count != 1 || methodReference2.Parameters[0].ParameterType.FullName != "System.IntPtr")
			{
				throw Shape(argument, "no output wrapper construction of " + text);
			}
		}
		object obj = next?.Operand;
		VariableDefinition local = obj as VariableDefinition;
		flag = local == null;
		if (!flag)
		{
			Mono.Cecil.Cil.Code code = next.OpCode.Code;
			bool flag2 = ((code == Mono.Cecil.Cil.Code.Stloc_S || code == Mono.Cecil.Cil.Code.Stloc) ? true : false);
			flag = !flag2;
		}
		if (flag || local.VariableType.FullName != text || !Address(next.Next, local))
		{
			throw Shape(argument, "the output local is not the expected " + text);
		}
		Instruction[] array = instructions.Where((Instruction copy) => Argument(copy) == argument && Load(copy.Next, local)).ToArray();
		if (array.Length != 1)
		{
			throw Shape(argument, "expected one output copy-back, found " + array.Length);
		}
		Instruction next2 = array[0].Next.Next;
		if (!element.IsValueType)
		{
			string text2 = ((element == typeof(string)) ? "ManagedStringToIl2Cpp" : "Il2CppObjectBaseToPtr");
			if (next2 == null || next2.OpCode.Code != Mono.Cecil.Cil.Code.Call || !(next2.Operand is MethodReference methodReference3) || methodReference3.Name != text2 || methodReference3.ReturnType.FullName != "System.IntPtr" || methodReference3.Parameters.Count != 1)
			{
				throw Shape(argument, "the output copy-back conversion changed");
			}
			next2 = next2.Next;
		}
		Mono.Cecil.Cil.Code code2 = GeneratedCopyback(element);
		if (next2 == null || next2.OpCode.Code != code2)
		{
			throw Shape(argument, "the output copy-back width changed; expected " + code2.ToString() + ", found " + (next2?.OpCode.Code).ToString());
		}
		return (Read: instruction, Store: next, Local: local, Copyback: next2, Element: element);
	}

	private static Mono.Cecil.Cil.Code GeneratedCopyback(Type element)
	{
		if (!(element == typeof(byte)) && !(element == typeof(sbyte)) && !(element == typeof(bool)))
		{
			if (!(element == typeof(short)) && !(element == typeof(ushort)))
			{
				if (!(element == typeof(int)) && !(element == typeof(uint)))
				{
					if (!(element == typeof(long)) && !(element == typeof(ulong)))
					{
						if (!(element == typeof(float)))
						{
							if (!(element == typeof(double)))
							{
								return Mono.Cecil.Cil.Code.Stind_I;
							}
							return Mono.Cecil.Cil.Code.Stind_R8;
						}
						return Mono.Cecil.Cil.Code.Stind_R4;
					}
					return Mono.Cecil.Cil.Code.Stind_I8;
				}
				return Mono.Cecil.Cil.Code.Stind_I4;
			}
			return Mono.Cecil.Cil.Code.Stind_I2;
		}
		return Mono.Cecil.Cil.Code.Stind_I1;
	}

	private static OpCode ExactCopyback(Type element)
	{
		Type type = (element.IsEnum ? Enum.GetUnderlyingType(element) : element);
		if (type == typeof(byte) || type == typeof(sbyte) || type == typeof(bool))
		{
			return OpCodes.Stind_I1;
		}
		if (type == typeof(char) || type == typeof(short) || type == typeof(ushort))
		{
			return OpCodes.Stind_I2;
		}
		if (type == typeof(int) || type == typeof(uint))
		{
			return OpCodes.Stind_I4;
		}
		if (type == typeof(long) || type == typeof(ulong))
		{
			return OpCodes.Stind_I8;
		}
		if (type == typeof(float))
		{
			return OpCodes.Stind_R4;
		}
		if (type == typeof(double))
		{
			return OpCodes.Stind_R8;
		}
		if (!type.IsValueType || !(type != typeof(IntPtr)) || !(type != typeof(UIntPtr)))
		{
			return OpCodes.Stind_I;
		}
		return OpCodes.Stobj;
	}

	private static void ReadDirect(DynamicMethodDefinition bridge, int argument, Type element)
	{
		Collection<Instruction> instructions = bridge.Definition.Body.Instructions;
		Instruction instruction = Read(instructions, argument);
		string text = TypeName(bridge, element);
		Instruction next = instruction.Next;
		bool flag = next == null;
		if (!flag)
		{
			Mono.Cecil.Cil.Code code = next.OpCode.Code;
			bool flag2 = ((code == Mono.Cecil.Cil.Code.Stloc_S || code == Mono.Cecil.Cil.Code.Stloc) ? true : false);
			flag = !flag2;
		}
		if (!flag)
		{
			object operand = next.Operand;
			VariableDefinition local = operand as VariableDefinition;
			if (local != null && !(local.VariableType.FullName != text) && Address(next.Next, local))
			{
				Instruction[] array = instructions.Where(delegate(Instruction copy)
				{
					bool flag3 = Argument(copy) == argument && Load(copy.Next, local);
					if (flag3)
					{
						bool flag4;
						switch (copy.Next.Next?.OpCode.Code)
						{
						case Mono.Cecil.Cil.Code.Stind_R4:
						case Mono.Cecil.Cil.Code.Stind_R8:
						case Mono.Cecil.Cil.Code.Stind_I:
							flag4 = true;
							break;
						default:
							flag4 = false;
							break;
						}
						flag3 = flag4;
					}
					return flag3;
				}).ToArray();
				if (array.Length != 1)
				{
					throw Shape(argument, "expected one copy-back, found " + array.Length);
				}
				Instruction[] array2 = new Instruction[6]
				{
					instruction,
					next,
					next.Next,
					array[0],
					array[0].Next,
					array[0].Next.Next
				};
				foreach (Instruction obj in array2)
				{
					obj.OpCode = OpCodes.Nop;
					obj.Operand = null;
				}
				return;
			}
		}
		throw Shape(argument, "the local that receives the read is not the expected " + text);
	}

	private static void ReadValue(DynamicMethodDefinition bridge, int argument, Type element)
	{
		Mono.Cecil.Cil.MethodBody body = bridge.Definition.Body;
		Collection<Instruction> instructions = body.Instructions;
		Instruction instruction = Read(instructions, argument);
		Instruction instruction2 = null;
		Instruction next = instruction.Next;
		int num = 0;
		bool flag;
		while (true)
		{
			flag = next != null && num < 12;
			if (flag)
			{
				Mono.Cecil.Cil.Code code = next.OpCode.Code;
				bool flag2 = ((code == Mono.Cecil.Cil.Code.Stloc_S || code == Mono.Cecil.Cil.Code.Stloc) ? true : false);
				flag = !flag2;
			}
			if (!flag)
			{
				break;
			}
			if (next.OpCode.Code == Mono.Cecil.Cil.Code.Newobj)
			{
				if (instruction2 != null)
				{
					throw Shape(argument, "more than one wrapper construction");
				}
				instruction2 = next;
			}
			else
			{
				switch (next.OpCode.Code)
				{
				case Mono.Cecil.Cil.Code.Nop:
				case Mono.Cecil.Cil.Code.Ldnull:
				case Mono.Cecil.Cil.Code.Dup:
				case Mono.Cecil.Cil.Code.Pop:
				case Mono.Cecil.Cil.Code.Br_S:
				case Mono.Cecil.Cil.Code.Brtrue_S:
				case Mono.Cecil.Cil.Code.Br:
				case Mono.Cecil.Cil.Code.Brtrue:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (!flag)
				{
					throw Shape(argument, "unexpected " + next.OpCode.ToString() + " between the read and the local");
				}
			}
			num++;
			next = next.Next;
		}
		string text = TypeName(bridge, element);
		if (!(instruction2?.Operand is MethodReference methodReference) || methodReference.DeclaringType.FullName != text || methodReference.Parameters.Count != 1 || methodReference.Parameters[0].ParameterType.FullName != "System.IntPtr")
		{
			throw Shape(argument, "no wrapper construction of " + text);
		}
		object obj = next?.Operand;
		VariableDefinition local = obj as VariableDefinition;
		flag = local == null;
		if (!flag)
		{
			Mono.Cecil.Cil.Code code = next.OpCode.Code;
			bool flag2 = ((code == Mono.Cecil.Cil.Code.Stloc_S || code == Mono.Cecil.Cil.Code.Stloc) ? true : false);
			flag = !flag2;
		}
		if (flag || local.VariableType.FullName != text || !Address(next.Next, local))
		{
			throw Shape(argument, "the local that receives the wrapper is not the expected " + text);
		}
		Instruction[] array = instructions.Where(delegate(Instruction copy)
		{
			if (Argument(copy) == argument && Load(copy.Next, local))
			{
				Instruction next3 = copy.Next.Next;
				if (next3 != null && next3.OpCode.Code == Mono.Cecil.Cil.Code.Call && next3.Operand is MethodReference methodReference2)
				{
					Instruction next4 = next3.Next;
					if (next4 != null && next4.OpCode.Code == Mono.Cecil.Cil.Code.Stind_I && methodReference2.ReturnType.FullName == "System.IntPtr")
					{
						return methodReference2.Parameters.Count == 1;
					}
				}
			}
			return false;
		}).ToArray();
		if (array.Length != 1)
		{
			throw Shape(argument, "expected one wrapper copy-back, found " + array.Length);
		}
		IntPtr intPtr = HookBridgeBackend.ClassPointer(element);
		if (intPtr == IntPtr.Zero)
		{
			throw new InvalidOperationException("native-hook-bridge-class-unavailable type=" + text);
		}
		ILProcessor iLProcessor = body.GetILProcessor();
		iLProcessor.InsertBefore(instruction, iLProcessor.Create(OpCodes.Ldc_I8, intPtr.ToInt64()));
		instruction.OpCode = OpCodes.Call;
		instruction.Operand = bridge.Definition.Module.ImportReference(HookBridgeBackend.BoxMethod);
		Instruction next2 = array[0].Next.Next.Next.Next;
		for (Instruction instruction3 = array[0]; instruction3 != next2; instruction3 = instruction3.Next)
		{
			instruction3.OpCode = OpCodes.Nop;
			instruction3.Operand = null;
		}
	}

	private static string TypeName(DynamicMethodDefinition bridge, Type type)
	{
		return bridge.Definition.Module.ImportReference(type).FullName;
	}

	private static Instruction Read(IEnumerable<Instruction> instructions, int argument)
	{
		Instruction[] array = instructions.Where((Instruction read) => read.OpCode.Code == Mono.Cecil.Cil.Code.Ldind_I && Argument(read.Previous) == argument).ToArray();
		if (array.Length != 1)
		{
			throw Shape(argument, "expected one pointer-width read of the argument, found " + array.Length);
		}
		return array[0];
	}

	private static bool Address(Instruction? instruction, VariableDefinition local)
	{
		bool flag;
		if (instruction != null)
		{
			Mono.Cecil.Cil.Code code = instruction.OpCode.Code;
			if (code == Mono.Cecil.Cil.Code.Ldloca_S || code == Mono.Cecil.Cil.Code.Ldloca)
			{
				flag = true;
				goto IL_0025;
			}
		}
		flag = false;
		goto IL_0025;
		IL_0025:
		if (flag)
		{
			return instruction.Operand == local;
		}
		return false;
	}

	private static bool Load(Instruction? instruction, VariableDefinition local)
	{
		bool flag;
		if (instruction != null)
		{
			Mono.Cecil.Cil.Code code = instruction.OpCode.Code;
			if (code == Mono.Cecil.Cil.Code.Ldloc_S || code == Mono.Cecil.Cil.Code.Ldloc)
			{
				flag = true;
				goto IL_0025;
			}
		}
		flag = false;
		goto IL_0025;
		IL_0025:
		if (flag)
		{
			return instruction.Operand == local;
		}
		return false;
	}

	private static int Argument(Instruction? instruction)
	{
		switch (instruction?.OpCode.Code)
		{
		case Mono.Cecil.Cil.Code.Ldarg_0:
			return 0;
		case Mono.Cecil.Cil.Code.Ldarg_1:
			return 1;
		case Mono.Cecil.Cil.Code.Ldarg_2:
			return 2;
		case Mono.Cecil.Cil.Code.Ldarg_3:
			return 3;
		case Mono.Cecil.Cil.Code.Ldarg_S:
		case Mono.Cecil.Cil.Code.Ldarg:
		{
			object operand = instruction.Operand;
			return (operand is ParameterDefinition parameterDefinition) ? parameterDefinition.Index : ((operand is int num) ? num : ((operand is short num2) ? num2 : ((operand is byte b) ? b : ((!(operand is sbyte b2)) ? (-1) : b2))));
		}
		default:
			return -1;
		}
	}

	private static InvalidOperationException Shape(int argument, string detail)
	{
		return new InvalidOperationException("native-hook-bridge-shape-changed argument=" + argument + " " + detail);
	}
}
