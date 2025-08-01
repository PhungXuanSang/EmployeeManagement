// Extensions/EnumExtensions.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace MyWeb.Extensions
{
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum enumValue)
        {
            return enumValue.GetType()
                .GetMember(enumValue.ToString())
                .FirstOrDefault()?
                .GetCustomAttribute<DisplayAttribute>()?
                .Name ?? enumValue.ToString();
        }

        // Overload for other enum types
        public static string GetDisplayName<T>(this T enumValue) where T : struct, Enum
        {
            return enumValue.GetType()
                .GetMember(enumValue.ToString())
                .FirstOrDefault()?
                .GetCustomAttribute<DisplayAttribute>()?
                .Name ?? enumValue.ToString();
        }
    }
}
