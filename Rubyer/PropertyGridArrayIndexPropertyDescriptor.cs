using System;
using System.ComponentModel;

namespace Rubyer
{
    internal sealed class PropertyGridArrayIndexPropertyDescriptor : PropertyDescriptor
    {
        private readonly PropertyGridProperty _arrayProperty;
        private readonly int _index;

        public PropertyGridArrayIndexPropertyDescriptor(PropertyGridProperty arrayProperty, int index, Type propertyType)
            : base($"[{index}]", null)
        {
            _arrayProperty = arrayProperty;
            _index = index;
            PropertyType = propertyType;
        }

        public override Type ComponentType => typeof(PropertyGridProperty);

        public override bool IsReadOnly => _arrayProperty.IsReadOnly;

        public override Type PropertyType { get; }

        public override bool CanResetValue(object component) => false;

        public override object GetValue(object component)
        {
            return (_arrayProperty.Value as Array)?.GetValue(_index);
        }

        public override void ResetValue(object component)
        {
        }

        public override void SetValue(object component, object value)
        {
            if (IsReadOnly || !(_arrayProperty.Value is Array source))
            {
                return;
            }

            var copy = (Array)source.Clone();
            copy.SetValue(value, _index);
            _arrayProperty.Value = copy;
            OnValueChanged(component, EventArgs.Empty);
        }

        public override bool ShouldSerializeValue(object component) => false;
    }
}
