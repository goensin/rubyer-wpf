using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Rubyer
{
    /// <summary>
    /// 属性网格字典适配器
    /// </summary>
    internal abstract class PropertyGridDictionaryAdapter
    {
        public abstract Type ValueType { get; }

        public abstract bool IsReadOnly { get; }

        public abstract int Count { get; }

        public abstract IEnumerable<object> GetKeys();

        public abstract bool ContainsKey(object key);

        public abstract object GetValue(object key);

        public abstract void SetValue(object key, object value);
    }

    internal sealed class NonGenericDictionaryAdapter : PropertyGridDictionaryAdapter
    {
        private readonly IDictionary _dictionary;

        public NonGenericDictionaryAdapter(IDictionary dictionary, Type valueType)
        {
            _dictionary = dictionary;
            ValueType = valueType ?? typeof(object);
        }

        public override Type ValueType { get; }

        public override bool IsReadOnly => _dictionary.IsReadOnly;

        public override int Count => _dictionary.Count;

        public override IEnumerable<object> GetKeys()
        {
            foreach (DictionaryEntry entry in _dictionary)
            {
                yield return entry.Key;
            }
        }

        public override bool ContainsKey(object key)
        {
            if (key == null)
            {
                return false;
            }

            return _dictionary.Contains(key);
        }

        public override object GetValue(object key)
        {
            if (key == null || !_dictionary.Contains(key))
            {
                return null;
            }

            return _dictionary[key];
        }

        public override void SetValue(object key, object value)
        {
            if (IsReadOnly || key == null)
            {
                return;
            }

            _dictionary[key] = value;
        }
    }

    internal sealed class GenericDictionaryAdapter<TKey, TValue> : PropertyGridDictionaryAdapter
    {
        private readonly IDictionary<TKey, TValue> _dictionary;

        public GenericDictionaryAdapter(IDictionary<TKey, TValue> dictionary)
        {
            _dictionary = dictionary;
        }

        public override Type ValueType => typeof(TValue);

        public override bool IsReadOnly => _dictionary.IsReadOnly;

        public override int Count => _dictionary.Count;

        public override IEnumerable<object> GetKeys()
        {
            foreach (var key in _dictionary.Keys)
            {
                yield return key;
            }
        }

        public override bool ContainsKey(object key)
        {
            return key is TKey typedKey && _dictionary.ContainsKey(typedKey);
        }

        public override object GetValue(object key)
        {
            if (key is TKey typedKey && _dictionary.TryGetValue(typedKey, out var value))
            {
                return value;
            }

            return null;
        }

        public override void SetValue(object key, object value)
        {
            if (IsReadOnly || !(key is TKey typedKey))
            {
                return;
            }

            _dictionary[typedKey] = value == null ? default : (TValue)value;
        }
    }

    internal sealed class ReadOnlyGenericDictionaryAdapter<TKey, TValue> : PropertyGridDictionaryAdapter
    {
        private readonly IReadOnlyDictionary<TKey, TValue> _dictionary;

        public ReadOnlyGenericDictionaryAdapter(IReadOnlyDictionary<TKey, TValue> dictionary)
        {
            _dictionary = dictionary;
        }

        public override Type ValueType => typeof(TValue);

        public override bool IsReadOnly => true;

        public override int Count => _dictionary.Count;

        public override IEnumerable<object> GetKeys()
        {
            foreach (var key in _dictionary.Keys)
            {
                yield return key;
            }
        }

        public override bool ContainsKey(object key)
        {
            return key is TKey typedKey && _dictionary.ContainsKey(typedKey);
        }

        public override object GetValue(object key)
        {
            if (key is TKey typedKey && _dictionary.TryGetValue(typedKey, out var value))
            {
                return value;
            }

            return null;
        }

        public override void SetValue(object key, object value)
        {
        }
    }

    internal static class PropertyGridDictionaryHelper
    {
        public static bool IsDictionaryType(Type type)
        {
            if (type == null)
            {
                return false;
            }

            type = Nullable.GetUnderlyingType(type) ?? type;
            if (typeof(IDictionary).IsAssignableFrom(type))
            {
                return true;
            }

            return FindGenericDictionaryInterface(type, typeof(IDictionary<,>)) != null
                || FindGenericDictionaryInterface(type, typeof(IReadOnlyDictionary<,>)) != null;
        }

        public static bool IsReadOnlyDictionaryType(Type type)
        {
            if (type == null)
            {
                return false;
            }

            type = Nullable.GetUnderlyingType(type) ?? type;
            if (typeof(IDictionary).IsAssignableFrom(type) || FindGenericDictionaryInterface(type, typeof(IDictionary<,>)) != null)
            {
                return false;
            }

            return FindGenericDictionaryInterface(type, typeof(IReadOnlyDictionary<,>)) != null;
        }

        public static bool TryCreateAdapter(object value, out PropertyGridDictionaryAdapter adapter)
        {
            adapter = null;
            if (value == null)
            {
                return false;
            }

            var type = value.GetType();
            if (value is IDictionary nonGeneric)
            {
                var genericInterface = FindGenericDictionaryInterface(type, typeof(IDictionary<,>))
                    ?? FindGenericDictionaryInterface(type, typeof(IReadOnlyDictionary<,>));
                var valueType = genericInterface != null ? genericInterface.GetGenericArguments()[1] : typeof(object);
                adapter = new NonGenericDictionaryAdapter(nonGeneric, valueType);
                return true;
            }

            var genericDictInterface = FindGenericDictionaryInterface(type, typeof(IDictionary<,>));
            if (genericDictInterface != null)
            {
                var args = genericDictInterface.GetGenericArguments();
                var adapterType = typeof(GenericDictionaryAdapter<,>).MakeGenericType(args);
                adapter = (PropertyGridDictionaryAdapter)Activator.CreateInstance(adapterType, value);
                return true;
            }

            var readOnlyDictInterface = FindGenericDictionaryInterface(type, typeof(IReadOnlyDictionary<,>));
            if (readOnlyDictInterface != null)
            {
                var args = readOnlyDictInterface.GetGenericArguments();
                var adapterType = typeof(ReadOnlyGenericDictionaryAdapter<,>).MakeGenericType(args);
                adapter = (PropertyGridDictionaryAdapter)Activator.CreateInstance(adapterType, value);
                return true;
            }

            return false;
        }

        public static string FormatKey(object key)
        {
            return key == null ? string.Empty : Convert.ToString(key, CultureInfo.CurrentCulture) ?? string.Empty;
        }

        private static Type FindGenericDictionaryInterface(Type type, Type genericDefinition)
        {
            if (type.IsInterface && type.IsGenericType && type.GetGenericTypeDefinition() == genericDefinition)
            {
                return type;
            }

            return type.GetInterfaces().FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == genericDefinition);
        }
    }
}
