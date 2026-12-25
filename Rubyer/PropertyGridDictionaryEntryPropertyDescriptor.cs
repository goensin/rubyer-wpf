using System;
using System.ComponentModel;

namespace Rubyer
{
    internal sealed class PropertyGridDictionaryEntryPropertyDescriptor : PropertyDescriptor
    {
        private readonly PropertyGridDictionaryAdapter _adapter;
        private readonly object _key;

        public PropertyGridDictionaryEntryPropertyDescriptor(PropertyGridDictionaryAdapter adapter, object key, string name, Type propertyType)
            : base(string.IsNullOrEmpty(name) ? "(empty)" : name, null)
        {
            _adapter = adapter;
            _key = key;
            PropertyType = propertyType ?? typeof(object);
        }

        public override Type ComponentType => typeof(object);

        public override bool IsReadOnly => _adapter.IsReadOnly;

        public override Type PropertyType { get; }

        public override bool CanResetValue(object component) => false;

        public override object GetValue(object component)
        {
            return _adapter.GetValue(_key);
        }

        public override void ResetValue(object component)
        {
        }

        public override void SetValue(object component, object value)
        {
            if (IsReadOnly)
            {
                return;
            }

            _adapter.SetValue(_key, value);
            OnValueChanged(component, EventArgs.Empty);
        }

        public override bool ShouldSerializeValue(object component) => false;
    }
}
