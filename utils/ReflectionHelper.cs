using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace LiveTuningHUD.Utils
{
    /// <summary>
    /// Fast cached reflection helper for reading internal UnityCar properties
    /// (e.g. Drivetrain.rpm, gear, finalDriveRatio, and Axles spring rates)
    /// without incurring expensive reflection overhead on every frame.
    /// </summary>
    public static class ReflectionHelper
    {
        private static readonly Dictionary<string, MemberInfo> MemberCache = new Dictionary<string, MemberInfo>();
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        public static Component FindComponentByTypeName(GameObject go, string typeName)
        {
            if (go == null || string.IsNullOrEmpty(typeName)) return null;
            Component[] components = go.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component c = components[i];
                if (c != null && string.Equals(c.GetType().Name, typeName, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }
            return null;
        }

        private static MemberInfo GetCachedMember(Type type, string memberName)
        {
            string key = type.FullName + "::" + memberName;
            MemberInfo cached;
            if (MemberCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            Type current = type;
            while (current != null)
            {
                FieldInfo field = current.GetField(memberName, Flags);
                if (field != null)
                {
                    MemberCache[key] = field;
                    return field;
                }

                PropertyInfo prop = current.GetProperty(memberName, Flags);
                if (prop != null)
                {
                    MemberCache[key] = prop;
                    return prop;
                }

                current = current.BaseType;
            }

            MemberCache[key] = null;
            return null;
        }

        public static object GetMemberValue(object target, params string[] candidateNames)
        {
            if (target == null || candidateNames == null) return null;
            Type type = target.GetType();

            for (int i = 0; i < candidateNames.Length; i++)
            {
                MemberInfo mi = GetCachedMember(type, candidateNames[i]);
                if (mi == null) continue;

                try
                {
                    FieldInfo fi = mi as FieldInfo;
                    if (fi != null) return fi.GetValue(target);

                    PropertyInfo pi = mi as PropertyInfo;
                    if (pi != null && pi.CanRead) return pi.GetValue(target, null);
                }
                catch
                {
                }
            }
            return null;
        }

        public static float GetFloat(object target, float fallback, params string[] candidateNames)
        {
            object val = GetMemberValue(target, candidateNames);
            if (val == null) return fallback;
            try
            {
                return Convert.ToSingle(val);
            }
            catch
            {
                return fallback;
            }
        }

        public static int GetInt(object target, int fallback, params string[] candidateNames)
        {
            object val = GetMemberValue(target, candidateNames);
            if (val == null) return fallback;
            try
            {
                return Convert.ToInt32(val);
            }
            catch
            {
                return fallback;
            }
        }
    }
}
