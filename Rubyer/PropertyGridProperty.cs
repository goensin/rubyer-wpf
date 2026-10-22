using System;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Rubyer
{
    /// <summary>
    /// 属性网格中的一个属性
    /// </summary>
    public class PropertyGridProperty : INotifyPropertyChanged
    {
        private readonly PropertyDescriptor _descriptor;
        private readonly bool _descriptorReadOnly;
        private readonly bool _forceReadOnly;
        private bool _isReadOnly;
        private bool _updating;
        private object _value;
        private DependencyPropertyDescriptor _dependencyDescriptor;

        internal PropertyGridProperty(object component, PropertyDescriptor descriptor, string category, string displayName, string description, int order, bool gridReadOnly)
        {
            Component = component;
            _descriptor = descriptor;
            Name = descriptor.Name;
            DisplayName = displayName;
            Description = description;
            Category = category;
            Order = order;
            PropertyType = descriptor.PropertyType;
            _descriptorReadOnly = descriptor.IsReadOnly;
            _value = SafeGet();
            EditorKind = ResolveEditorKind();
            _forceReadOnly = EditorKind == PropertyGridEditorKind.Text && IsCollection(PropertyType);
            _isReadOnly = gridReadOnly || _descriptorReadOnly || _forceReadOnly;
            EnumValues = CreateEnumValues();
            NumericType = IsIntegral(Nullable.GetUnderlyingType(PropertyType) ?? PropertyType) ? NumericType.Int : NumericType.Double;
            IsThreeState = Nullable.GetUnderlyingType(PropertyType) == typeof(bool);
        }

        /// <summary>
        /// 所属对象
        /// </summary>
        public object Component { get; }

        /// <summary>
        /// 属性名称
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// 说明
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// 分类
        /// </summary>
        public string Category { get; }

        /// <summary>
        /// 排序
        /// </summary>
        public int Order { get; }

        /// <summary>
        /// 属性类型
        /// </summary>
        public Type PropertyType { get; }

        /// <summary>
        /// 编辑器类型
        /// </summary>
        public PropertyGridEditorKind EditorKind { get; }

        /// <summary>
        /// 枚举可选值
        /// </summary>
        public IEnumerable EnumValues { get; }

        /// <summary>
        /// 数值类型
        /// </summary>
        public NumericType NumericType { get; }

        /// <summary>
        /// 布尔值是否三态
        /// </summary>
        public bool IsThreeState { get; }

        /// <summary>
        /// 类型显示名称
        /// </summary>
        public string TypeDisplayName
        {
            get
            {
                var type = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
                return type.Name;
            }
        }

        /// <summary>
        /// 是否只读
        /// </summary>
        public bool IsReadOnly
        {
            get => _isReadOnly;
            private set
            {
                if (_isReadOnly == value)
                {
                    return;
                }

                _isReadOnly = value;
                OnPropertyChanged(nameof(IsReadOnly));
            }
        }

        /// <summary>
        /// 属性值
        /// </summary>
        public object Value
        {
            get => _value;
            set
            {
                if (_updating || IsReadOnly)
                {
                    return;
                }

                var converted = ConvertToPropertyType(value);
                if (Equals(_value, converted))
                {
                    return;
                }

                var oldValue = _value;
                _descriptor.SetValue(Component, converted);
                _updating = true;
                _value = SafeGet();
                _updating = false;
                NotifyEditors();
                ValueChanged?.Invoke(this, oldValue, _value);
            }
        }

        /// <summary>
        /// 文本编辑值
        /// </summary>
        public string TextValue
        {
            get
            {
                if (_forceReadOnly && _value is ICollection collection)
                {
                    return string.Format(CultureInfo.CurrentCulture, "{0} ({1})", TypeDisplayName, collection.Count);
                }

                if (_value == null)
                {
                    return string.Empty;
                }

                var converter = TypeDescriptor.GetConverter(PropertyType);
                if (converter != null && converter.CanConvertTo(typeof(string)))
                {
                    return converter.ConvertToString(null, CultureInfo.CurrentCulture, _value);
                }

                return Convert.ToString(_value, CultureInfo.CurrentCulture);
            }
            set
            {
                if (IsReadOnly)
                {
                    return;
                }

                Value = ConvertFromString(value);
            }
        }

        /// <summary>
        /// 布尔编辑值
        /// </summary>
        public bool? BoolValue
        {
            get => _value is bool boolean ? boolean : (bool?)null;
            set => Value = value;
        }

        /// <summary>
        /// 数值编辑值
        /// </summary>
        public double? NumericValue
        {
            get
            {
                if (_value == null)
                {
                    return null;
                }

                return Convert.ToDouble(_value, CultureInfo.CurrentCulture);
            }
            set
            {
                if (value == null)
                {
                    Value = null;
                    return;
                }

                var targetType = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
                Value = Convert.ChangeType(value.Value, targetType, CultureInfo.CurrentCulture);
            }
        }

        /// <summary>
        /// 日期时间编辑值
        /// </summary>
        public DateTime? DateTimeValue
        {
            get => _value is DateTime dateTime ? dateTime : (DateTime?)null;
            set
            {
                if (value == null)
                {
                    if (Nullable.GetUnderlyingType(PropertyType) != null)
                    {
                        Value = null;
                    }

                    return;
                }

                Value = value.Value;
            }
        }

        /// <summary>
        /// 颜色编辑值
        /// </summary>
        public Color ColorValue
        {
            get => _value is Color color ? color : default;
            set => Value = value;
        }

        /// <summary>
        /// 画刷颜色编辑值
        /// </summary>
        public Color BrushColor
        {
            get => _value is SolidColorBrush brush ? brush.Color : default;
            set => Value = new SolidColorBrush(value);
        }

        /// <summary>
        /// 枚举编辑值
        /// </summary>
        public object EnumValue
        {
            get => _value;
            set => Value = value;
        }

        /// <summary>
        /// 值改变
        /// </summary>
        internal event Action<PropertyGridProperty, object, object> ValueChanged;

        /// <summary>
        /// 属性改变
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        internal void UpdateReadOnly(bool gridReadOnly)
        {
            IsReadOnly = gridReadOnly || _descriptorReadOnly || _forceReadOnly;
        }

        internal void RefreshFromTarget()
        {
            var value = SafeGet();
            if (Equals(_value, value))
            {
                return;
            }

            _value = value;
            if (!_updating)
            {
                NotifyEditors();
            }
        }

        internal void AttachDependencyListener()
        {
            if (!(Component is DependencyObject))
            {
                return;
            }

            _dependencyDescriptor = DependencyPropertyDescriptor.FromProperty(_descriptor);
            _dependencyDescriptor?.AddValueChanged(Component, OnDependencyValueChanged);
        }

        internal void DetachDependencyListener()
        {
            if (_dependencyDescriptor == null || Component == null)
            {
                return;
            }

            _dependencyDescriptor.RemoveValueChanged(Component, OnDependencyValueChanged);
            _dependencyDescriptor = null;
        }

        internal bool Matches(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                return true;
            }

            return Contains(DisplayName, filter)
                || Contains(Name, filter)
                || Contains(Category, filter)
                || Contains(Description, filter);
        }

        private void OnDependencyValueChanged(object sender, EventArgs e)
        {
            RefreshFromTarget();
        }

        private object SafeGet()
        {
            try
            {
                return _descriptor.GetValue(Component);
            }
            catch
            {
                return null;
            }
        }

        private object ConvertFromString(string text)
        {
            if (string.IsNullOrEmpty(text) && (Nullable.GetUnderlyingType(PropertyType) != null || !PropertyType.IsValueType))
            {
                return null;
            }

            var converter = TypeDescriptor.GetConverter(PropertyType);
            if (converter != null && converter.CanConvertFrom(typeof(string)))
            {
                return converter.ConvertFrom(null, CultureInfo.CurrentCulture, text);
            }

            var targetType = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
            return Convert.ChangeType(text, targetType, CultureInfo.CurrentCulture);
        }

        private object ConvertToPropertyType(object value)
        {
            if (value == null)
            {
                if (Nullable.GetUnderlyingType(PropertyType) != null || !PropertyType.IsValueType)
                {
                    return null;
                }

                return _value;
            }

            var targetType = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
            if (targetType.IsInstanceOfType(value))
            {
                return value;
            }

            if (value is string text)
            {
                return ConvertFromString(text);
            }

            var converter = TypeDescriptor.GetConverter(targetType);
            if (converter != null && converter.CanConvertFrom(value.GetType()))
            {
                return converter.ConvertFrom(null, CultureInfo.CurrentCulture, value);
            }

            return Convert.ChangeType(value, targetType, CultureInfo.CurrentCulture);
        }

        private PropertyGridEditorKind ResolveEditorKind()
        {
            var type = PropertyType;
            if (type == typeof(object) && _value != null)
            {
                type = _value.GetType();
            }

            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(bool))
            {
                return PropertyGridEditorKind.Boolean;
            }

            if (type.IsEnum)
            {
                return type.IsDefined(typeof(FlagsAttribute), false) ? PropertyGridEditorKind.Text : PropertyGridEditorKind.Enum;
            }

            if (IsIntegral(type) || type == typeof(float) || type == typeof(double))
            {
                return PropertyGridEditorKind.Numeric;
            }

            if (type == typeof(DateTime))
            {
                return PropertyGridEditorKind.DateTime;
            }

            if (type == typeof(Color))
            {
                return PropertyGridEditorKind.Color;
            }

            if (type == typeof(SolidColorBrush) || (type == typeof(Brush) && (_value == null || _value is SolidColorBrush)))
            {
                return PropertyGridEditorKind.Brush;
            }

            if (IsExpandable(type))
            {
                return PropertyGridEditorKind.Expandable;
            }

            return PropertyGridEditorKind.Text;
        }

        private static bool IsExpandable(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal))
            {
                return false;
            }

            if (typeof(DependencyObject).IsAssignableFrom(type) || typeof(IEnumerable).IsAssignableFrom(type))
            {
                return false;
            }

            var converter = TypeDescriptor.GetConverter(type);
            if (converter != null && converter.CanConvertFrom(typeof(string)) && converter.CanConvertTo(typeof(string)))
            {
                return false;
            }

            return type.IsClass || type.IsValueType;
        }

        private IEnumerable CreateEnumValues()
        {
            var type = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
            if (!type.IsEnum || type.IsDefined(typeof(FlagsAttribute), false))
            {
                return null;
            }

            return Enum.GetValues(type);
        }

        private static bool IsIntegral(Type type)
        {
            return type == typeof(byte)
                || type == typeof(sbyte)
                || type == typeof(short)
                || type == typeof(ushort)
                || type == typeof(int)
                || type == typeof(uint)
                || type == typeof(long)
                || type == typeof(ulong);
        }

        private static bool IsCollection(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);
        }

        private static bool Contains(string source, string filter)
        {
            return !string.IsNullOrEmpty(source) && source.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void NotifyEditors()
        {
            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(TextValue));
            OnPropertyChanged(nameof(BoolValue));
            OnPropertyChanged(nameof(NumericValue));
            OnPropertyChanged(nameof(DateTimeValue));
            OnPropertyChanged(nameof(ColorValue));
            OnPropertyChanged(nameof(BrushColor));
            OnPropertyChanged(nameof(EnumValue));
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
