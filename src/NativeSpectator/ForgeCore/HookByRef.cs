using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ForgeCore;

internal static class HookByRef
{
	private sealed record Reviewed(Type ReturnType, ByRefRepair[] Repairs);

	private static readonly Dictionary<string, Reviewed> Table = new Dictionary<string, Reviewed>(StringComparer.Ordinal)
	{
		["Enemies.EB_Hibernating.OnNoiseDetected(NM_NoiseData&,System.Single)"] = new Reviewed(typeof(void), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		}),
		["Enemies.EB_Patrolling.OnNoiseDetected(NM_NoiseData&,System.Single)"] = new Reviewed(typeof(void), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		}),
		["Enemies.EB_StateBase.OnNoiseDetected(NM_NoiseData&,System.Single)"] = new Reviewed(typeof(void), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		}),
		["Enemies.EnemyAgent.ListenerDetectNoise(NM_NoiseData&,System.Single)"] = new Reviewed(typeof(void), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		}),
		["NoiseManager.ProcessNode(AIGraph.AIG_CourseNode,NM_NoiseData&,System.Boolean,System.Int32&)"] = new Reviewed(typeof(void), new ByRefRepair[1]
		{
			new ByRefRepair(1, ByRefKind.ValueRead)
		}),
		["Enemies.EB_Hibernating.SetNoiseTarget(NM_NoiseData&)"] = new Reviewed(typeof(bool), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		}),
		["Enemies.EB_Patrolling.SetNoiseTarget(NM_NoiseData&)"] = new Reviewed(typeof(bool), new ByRefRepair[1]
		{
			new ByRefRepair(0, ByRefKind.ValueRead)
		})
	};

	internal static IReadOnlyList<ByRefRepair> Repairs(MethodBase target)
	{
		ParameterInfo[] parameters = target.GetParameters();
		if (!parameters.Any((ParameterInfo parameter) => parameter.ParameterType.IsByRef))
		{
			return Array.Empty<ByRefRepair>();
		}
		string key = target.DeclaringType?.FullName + "." + target.Name + "(" + string.Join(",", parameters.Select((ParameterInfo parameter) => parameter.ParameterType.FullName ?? parameter.ParameterType.Name)) + ")";
		Reviewed value;
		ByRefRepair[] array = (Table.TryGetValue(key, out value) ? value.Repairs : Array.Empty<ByRefRepair>());
		List<ByRefRepair> list = new List<ByRefRepair>();
		ParameterInfo[] array2 = parameters;
		foreach (ParameterInfo parameter2 in array2)
		{
			if (!parameter2.ParameterType.IsByRef)
			{
				continue;
			}
			Type elementType = parameter2.ParameterType.GetElementType();
			int num = Array.FindIndex(array, (ByRefRepair entry) => entry.Index == parameter2.Position);
			if (num >= 0)
			{
				if (!(target is MethodInfo methodInfo) || methodInfo.ReturnType != value.ReturnType || !Matches(array[num].Kind, parameter2, elementType))
				{
					throw Unsupported(parameter2, "reviewed-shape-changed");
				}
				list.Add(array[num]);
			}
			else if (parameter2.IsOut)
			{
				if (!SupportsOutput(elementType))
				{
					throw Unsupported(parameter2, "unreviewed");
				}
				list.Add(new ByRefRepair(parameter2.Position, ByRefKind.Output));
			}
			else if (IsDirect(elementType))
			{
				list.Add(new ByRefRepair(parameter2.Position, ByRefKind.Direct));
			}
			else if (!StockBridgeIsCorrect(elementType))
			{
				throw Unsupported(parameter2, "unreviewed");
			}
		}
		return list;
	}

	private static bool Matches(ByRefKind kind, ParameterInfo parameter, Type element)
	{
		if (kind == ByRefKind.ValueRead)
		{
			return IsIl2CppValueType(element) && !parameter.IsOut;
		}
		return false;
	}

	private static bool IsDirect(Type element)
	{
		if (!(element == typeof(float)) && !(element == typeof(double)))
		{
			if (element.IsValueType && !element.IsPrimitive && !element.IsEnum && !IsIl2CppValueType(element))
			{
				return IsBlittable(element);
			}
			return false;
		}
		return true;
	}

	private static bool SupportsOutput(Type element)
	{
		if (!IsIl2CppValueType(element))
		{
			if (!IsDirect(element))
			{
				return StockBridgeIsCorrect(element);
			}
			return true;
		}
		return false;
	}

	private static bool IsBlittable(Type type)
	{
		if (!type.IsPrimitive && !type.IsEnum)
		{
			if (type.IsValueType && !IsIl2CppValueType(type))
			{
				return type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All((FieldInfo field) => IsBlittable(field.FieldType));
			}
			return false;
		}
		return true;
	}

	private static bool StockBridgeIsCorrect(Type element)
	{
		if (!(element == typeof(string)) && (!IsIl2CppObject(element) || IsIl2CppValueType(element)) && !element.IsEnum)
		{
			if (element.IsPrimitive && element != typeof(float))
			{
				return element != typeof(double);
			}
			return false;
		}
		return true;
	}

	private static bool IsIl2CppValueType(Type type)
	{
		return Inherits(type, "Il2CppSystem.ValueType");
	}

	private static bool IsIl2CppObject(Type type)
	{
		return Inherits(type, "Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase");
	}

	private static bool Inherits(Type type, string fullName)
	{
		Type baseType = type.BaseType;
		while (baseType != null)
		{
			if (baseType.FullName == fullName)
			{
				return true;
			}
			baseType = baseType.BaseType;
		}
		return false;
	}

	private static NotSupportedException Unsupported(ParameterInfo parameter, string cause)
	{
		return new NotSupportedException("native-hook-byref-shape-unsupported parameter=" + parameter.Position + " type=" + parameter.ParameterType.FullName + (parameter.IsOut ? " out" : " ref") + " cause=" + cause);
	}
}
