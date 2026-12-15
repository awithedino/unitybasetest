using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Escape.Validation
{
    /// <summary>
    /// Validates [RequiredField] members during Awake.
    /// </summary>
    public static class RequiredRef
    {
        private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new Dictionary<Type, FieldInfo[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            FieldCache.Clear();
        }

        public static void Validate(UnityEngine.Object owner)
        {
            if (owner == null)
            {
                return;
            }

            Type ownerType = owner.GetType();
            FieldInfo[] fields = GetRequiredFields(ownerType);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                object value = field.GetValue(owner);

                if (typeof(Array).IsAssignableFrom(field.FieldType))
                {
                    ValidateArray(owner, ownerType, field.Name, value as Array);
                    continue;
                }

                if (IsMissingValue(value))
                {
                    throw new MissingReferenceException(ownerType.Name + " (" + owner.name + "): " + field.Name + " is required.");
                }
            }
        }

        private static void ValidateArray(UnityEngine.Object owner, Type ownerType, string fieldName, Array array)
        {
            if (array == null || array.Length == 0)
            {
                throw new MissingReferenceException(ownerType.Name + " (" + owner.name + "): " + fieldName + " is empty.");
            }

            for (int i = 0; i < array.Length; i++)
            {
                if (IsMissingValue(array.GetValue(i)))
                {
                    throw new MissingReferenceException(ownerType.Name + " (" + owner.name + "): " + fieldName + "[" + i + "] is required.");
                }
            }
        }

        private static bool IsMissingValue(object value)
        {
            return value == null || (value is UnityEngine.Object unityObj && unityObj == null);
        }

        private static FieldInfo[] GetRequiredFields(Type type)
        {
            FieldInfo[] cached;
            if (FieldCache.TryGetValue(type, out cached))
            {
                return cached;
            }

            List<FieldInfo> collected = new List<FieldInfo>();
            Type current = type;
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;

            while (current != null && current != typeof(MonoBehaviour) && current != typeof(ScriptableObject) && current != typeof(object))
            {
                FieldInfo[] declared = current.GetFields(Flags);
                for (int i = 0; i < declared.Length; i++)
                {
                    if (declared[i].IsDefined(typeof(RequiredFieldAttribute), inherit: false))
                    {
                        collected.Add(declared[i]);
                    }
                }
                current = current.BaseType;
            }

            FieldInfo[] result = collected.ToArray();
            FieldCache[type] = result;
            return result;
        }
    }
}
