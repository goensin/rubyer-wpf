using System;
using System.Collections;
using System.ComponentModel;

namespace Rubyer
{
    internal sealed class PropertyGridCollectionIndexPropertyDescriptor : PropertyDescriptor
    {
        private readonly PropertyGridProperty _collectionProperty;
        private readonly int _index;

        public PropertyGridCollectionIndexPropertyDescriptor(PropertyGridProperty collectionProperty, int index, Type propertyType)
            : base($"[{index}]", null)
        {
            _collectionProperty = collectionProperty;
            _index = index;
            PropertyType = propertyType ?? typeof(object);
        }
        
        public override Type ComponentType => typeof(PropertyGridProperty);

        public override bool IsReadOnly => _collectionProperty.IsReadOnly || !(_collectionProperty.Value is IList list) || list.IsReadOnly || list.IsFixedSize;

        public override Type PropertyType { get; }

        public override bool CanResetValue(object component) => false;

        public override object GetValue(object component)
        {
            return _collectionProperty.Value is IList list && _index >= 0 && _index < list.Count
                ? list[_index]
                : null;
        }

        public override void ResetValue(object component)
        {
        }

        public override void SetValue(object component, object value)
        {
            if (IsReadOnly || !(_collectionProperty.Value is IList list) || _index < 0 || _index >= list.Count)
            {
                return;
            }

            list[_index] = value;
            OnValueChanged(component, EventArgs.Empty);
        }

        public override bool ShouldSerializeValue(object component) => false;
    }
}
