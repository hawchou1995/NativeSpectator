using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ForgeVisual;

public static class LookText
{
	private static readonly Dictionary<Type, PropertyInfo[]> Properties = new Dictionary<Type, PropertyInfo[]>();

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	public static string Write(object look)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Write(stringBuilder, look ?? throw new ArgumentNullException("look"));
		return stringBuilder.ToString();
	}

	public static T? Read<T>(string text) where T : class, new()
	{
		try
		{
			int at = 0;
			return (T)Read(typeof(T), text, ref at);
		}
		catch (Exception ex) when (((ex is FormatException || ex is IndexOutOfRangeException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Plugin.Logger.ErrorOnce("visual-look-text-unreadable", "ForgeVisual: a " + typeof(T).Name + " look could not be read back: " + ex.Message);
			return null;
		}
	}

	private static PropertyInfo[] Of(Type type)
	{
		if (Properties.TryGetValue(type, out PropertyInfo[] value))
		{
			return value;
		}
		List<PropertyInfo> list = new List<PropertyInfo>();
		PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public);
		foreach (PropertyInfo propertyInfo in properties)
		{
			if (propertyInfo.CanRead && propertyInfo.CanWrite && propertyInfo.GetIndexParameters().Length == 0 && propertyInfo.GetSetMethod() != null)
			{
				list.Add(propertyInfo);
			}
		}
		return Properties[type] = list.ToArray();
	}

	private static void Write(StringBuilder text, object look)
	{
		text.Append('{');
		PropertyInfo[] array = Of(look.GetType());
		foreach (PropertyInfo propertyInfo in array)
		{
			object value = propertyInfo.GetValue(look);
			int length = text.Length;
			text.Append(propertyInfo.Name).Append('=');
			if (!Value(text, value))
			{
				text.Length = length;
			}
			else
			{
				text.Append(';');
			}
		}
		text.Append('}');
	}

	private static bool Value(StringBuilder text, object? value)
	{
		if (value != null)
		{
			if (!(value is float num))
			{
				if (!(value is int num2))
				{
					if (!(value is bool flag))
					{
						if (!(value is Enum value2))
						{
							if (!(value is Color color))
							{
								if (!(value is Vector3 vector))
								{
									if (!(value is SpriteSheet spriteSheet))
									{
										if (value is Array array)
										{
											Type elementType = array.GetType().GetElementType();
											if ((object)elementType != null && elementType.IsClass && elementType.Namespace == typeof(LookText).Namespace)
											{
												text.Append('[');
												foreach (object item in array)
												{
													if (item != null)
													{
														Write(text, item);
													}
												}
												text.Append(']');
												return true;
											}
										}
										return false;
									}
									text.Append('@').Append(spriteSheet.Name);
									return true;
								}
								text.Append(vector.x.ToString("R", Inv)).Append(',').Append(vector.y.ToString("R", Inv))
									.Append(',')
									.Append(vector.z.ToString("R", Inv));
								return true;
							}
							text.Append(color.r.ToString("R", Inv)).Append(',').Append(color.g.ToString("R", Inv))
								.Append(',')
								.Append(color.b.ToString("R", Inv))
								.Append(',')
								.Append(color.a.ToString("R", Inv));
							return true;
						}
						text.Append(Convert.ToInt32(value2, Inv).ToString(Inv));
						return true;
					}
					text.Append(flag ? '1' : '0');
					return true;
				}
				text.Append(num2.ToString(Inv));
				return true;
			}
			text.Append(num.ToString("R", Inv));
			return true;
		}
		return false;
	}

	private static object Read(Type type, string text, ref int at)
	{
		Expect(text, ref at, '{');
		object obj = Activator.CreateInstance(type);
		PropertyInfo[] array = Of(type);
		while (text[at] != '}')
		{
			int num = text.IndexOf('=', at);
			string name = text.Substring(at, num - at);
			at = num + 1;
			PropertyInfo propertyInfo = Array.Find(array, (PropertyInfo p) => p.Name == name);
			if (propertyInfo != null && propertyInfo.PropertyType.IsArray)
			{
				Type elementType = propertyInfo.PropertyType.GetElementType();
				Expect(text, ref at, '[');
				List<object> list = new List<object>();
				while (text[at] != ']')
				{
					list.Add(Read(elementType, text, ref at));
				}
				at++;
				Array array2 = Array.CreateInstance(elementType, list.Count);
				for (int i = 0; i < list.Count; i++)
				{
					array2.SetValue(list[i], i);
				}
				propertyInfo.SetValue(obj, array2);
			}
			else if (text[at] == '[')
			{
				int num2 = 0;
				while (true)
				{
					if (text[at] == '[')
					{
						num2++;
					}
					else if (text[at] == ']' && --num2 == 0)
					{
						break;
					}
					at++;
				}
				at++;
			}
			else
			{
				int num3 = text.IndexOf(';', at);
				string raw = text.Substring(at, num3 - at);
				at = num3;
				if (propertyInfo != null)
				{
					object obj2 = Parse(propertyInfo.PropertyType, raw);
					if (obj2 != null)
					{
						propertyInfo.SetValue(obj, obj2);
					}
				}
			}
			Expect(text, ref at, ';');
		}
		at++;
		return obj;
	}

	private static object? Parse(Type type, string raw)
	{
		if (type == typeof(float))
		{
			return float.Parse(raw, Inv);
		}
		if (type == typeof(int))
		{
			return int.Parse(raw, Inv);
		}
		if (type == typeof(bool))
		{
			return raw == "1";
		}
		if (type.IsEnum)
		{
			return Enum.ToObject(type, int.Parse(raw, Inv));
		}
		if (type == typeof(SpriteSheet) && raw.StartsWith("@", StringComparison.Ordinal))
		{
			return SpriteSheet.Get(raw.Substring(1));
		}
		string[] array = raw.Split(',');
		if (type == typeof(Color) && array.Length == 4)
		{
			return new Color(float.Parse(array[0], Inv), float.Parse(array[1], Inv), float.Parse(array[2], Inv), float.Parse(array[3], Inv));
		}
		if (type == typeof(Vector3) && array.Length == 3)
		{
			return new Vector3(float.Parse(array[0], Inv), float.Parse(array[1], Inv), float.Parse(array[2], Inv));
		}
		return null;
	}

	private static void Expect(string text, ref int at, char c)
	{
		if (text[at] != c)
		{
			throw new FormatException("expected '" + c + "' at " + at);
		}
		at++;
	}
}
