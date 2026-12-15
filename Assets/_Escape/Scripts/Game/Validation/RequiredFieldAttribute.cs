using System;

namespace Escape.Validation
{
    /// <summary>
    /// Marks a serialized reference or array field as required during Awake validation.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public sealed class RequiredFieldAttribute : Attribute
    {
    }
}
