using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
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
        private readonly ObservableCollection<PropertyGridProperty> _arrayItems = new ObservableCollection<PropertyGridProperty>();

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
            _value = SafeGet();
            EditType = PropertyType == typeof(object) && _value != null
                ? _value.GetType()
                : Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
            EditorKind = ResolveEditorKind();
            _descriptorReadOnly = IsDescriptorReadOnly(descriptor, EditType, EditorKind, _value);
            _forceReadOnly = EditorKind == PropertyGridEditorKind.Text && IsCollection(PropertyType)
                || PropertyGridDictionaryHelper.IsReadOnlyDictionaryType(PropertyType)
                || IsReadOnlyCollection(_value);
            _isReadOnly = gridReadOnly || _descriptorReadOnly || _forceReadOnly;
            EnumValues = CreateEnumValues();
            NumericType = IsIntegral(EditType) ? NumericType.Int : NumericType.Double;
            IsThreeState = EditType == typeof(bool) && Nullable.GetUnderlyingType(PropertyType) == typeof(bool);
            RefreshArrayItems();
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
        /// 实际值类型，用于声明为 object 的属性
        /// </summary>
        public Type EditType { get; }

        /// <summary>
        /// 编辑器类型
        /// </summary>
        public PropertyGridEditorKind EditorKind { get; }

        /// <summary>
        /// 数组元素
        /// </summary>
        public ObservableCollection<PropertyGridProperty> ArrayItems => _arrayItems;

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
                var typeName = FormatTypeName(EditType);
                if (PropertyGridDictionaryHelper.TryCreateAdapter(_value, out var dictionary))
                {
                    return string.Format(CultureInfo.CurrentCulture, "{0} ({1})", typeName, dictionary.Count);
                }

                return typeName;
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
                if (Equals(_value, converted) || _descriptor.IsReadOnly)
                {
                    return;
                }

                var oldValue = _value;
                _descriptor.SetValue(Component, converted);
                _updating = true;
                _value = SafeGet();
                RefreshArrayItems();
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

                var converter = TypeDescriptor.GetConverter(EditType);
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

                var targetType = EditType;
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
                    if (Nullable.GetUnderlyingType(PropertyType) != null || PropertyType == typeof(object))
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
            foreach (var item in _arrayItems)
            {
                item.UpdateReadOnly(IsReadOnly);
            }
        }

        internal void CommitNestedValue(object value)
        {
            if (IsReadOnly || _descriptor.IsReadOnly)
            {
                return;
            }

            var oldValue = _value;
            var converted = ConvertToPropertyType(value);
            _descriptor.SetValue(Component, converted);
            _value = SafeGet();
            RefreshArrayItems();
            NotifyEditors();
            ValueChanged?.Invoke(this, oldValue, _value);
        }

        internal void RefreshFromTarget()
        {
            var value = SafeGet();
            if (Equals(_value, value))
            {
                RefreshArrayItems();
                return;
            }

            _value = value;
            RefreshArrayItems();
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

            var targetType = EditType;
            var converter = TypeDescriptor.GetConverter(targetType);
            if (converter != null && converter.CanConvertFrom(typeof(string)))
            {
                return converter.ConvertFrom(null, CultureInfo.CurrentCulture, text);
            }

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

            var targetType = PropertyType == typeof(object) && _value != null
                ? EditType
                : Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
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

            if (PropertyGridDictionaryHelper.IsDictionaryType(type))
            {
                return PropertyGridEditorKind.Expandable;
            }

            if (IsEditableCollection(type))
            {
                return PropertyGridEditorKind.Array;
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

        private void RefreshArrayItems()
        {
            if (EditorKind != PropertyGridEditorKind.Array)
            {
                return;
            }

            if (!TryGetCollectionItems(_value, out IList items, out Type elementType))
            {
                _arrayItems.Clear();
                return;
            }

            if (_arrayItems.Count != items.Count)
            {
                _arrayItems.Clear();
                for (int i = 0; i < items.Count; i++)
                {
                    var descriptor = CreateCollectionItemDescriptor(items, i, elementType);
                    _arrayItems.Add(new PropertyGridProperty(this, descriptor, Category, $"[{i}]", string.Empty, i, IsReadOnly));
                }

                OnPropertyChanged(nameof(ArrayItems));
                return;
            }

            foreach (var item in _arrayItems)
            {
                item.RefreshFromTarget();
            }
        }

        private static bool IsExpandable(Type type)
        {
            if (type == typeof(object) || type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal))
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
            var type = EditType;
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

        private static bool IsEditableCollection(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (!IsCollection(type) || type == typeof(string) || PropertyGridDictionaryHelper.IsDictionaryType(type))
            {
                return false;
            }

            return !type.IsArray || type.GetArrayRank() == 1;
        }

        private PropertyDescriptor CreateCollectionItemDescriptor(IList items, int index, Type elementType)
        {
            if (items is Array)
            {
                return new PropertyGridArrayIndexPropertyDescriptor(this, index, elementType);
            }

            return new PropertyGridCollectionIndexPropertyDescriptor(this, index, elementType);
        }

        private static bool TryGetCollectionItems(object value, out IList items, out Type elementType)
        {
            items = null;
            elementType = typeof(object);
            if (value is string || value == null)
            {
                return false;
            }

            if (value is Array array)
            {
                if (array.Rank != 1)
                {
                    return false;
                }

                items = array;
                elementType = array.GetType().GetElementType() ?? typeof(object);
                return true;
            }

            if (value is IList list)
            {
                items = list;
                elementType = GetCollectionElementType(value.GetType()) ?? typeof(object);
                return true;
            }

            if (value is IEnumerable enumerable)
            {
                var values = new ArrayList();
                foreach (var item in enumerable)
                {
                    values.Add(item);
                }

                items = values;
                elementType = GetCollectionElementType(value.GetType()) ?? typeof(object);
                return true;
            }

            return false;
        }

        private static Type GetCollectionElementType(Type type)
        {
            if (type.IsArray)
            {
                return type.GetElementType();
            }

            var enumerableType = typeof(IEnumerable<>);
            foreach (var interfaceType in type.GetInterfaces())
            {
                if (interfaceType.IsGenericType && interfaceType.GetGenericTypeDefinition() == enumerableType)
                {
                    return interfaceType.GetGenericArguments()[0];
                }
            }

            return type.IsGenericType ? type.GetGenericArguments()[0] : typeof(object);
        }

        private static bool IsReadOnlyCollection(object value)
        {
            if (PropertyGridDictionaryHelper.TryCreateAdapter(value, out var dictionary))
            {
                return dictionary.IsReadOnly;
            }

            if (value is string || value == null || value is Array || value is IList list && !list.IsReadOnly && !list.IsFixedSize)
            {
                return false;
            }

            return value is IEnumerable;
        }

        private static bool IsDescriptorReadOnly(PropertyDescriptor descriptor, Type editType, PropertyGridEditorKind editorKind, object value)
        {
            if (HasExplicitReadOnlyAttribute(descriptor))
            {
                return true;
            }

            if (editorKind == PropertyGridEditorKind.Expandable
                && value != null
                && !editType.IsValueType
                && PropertyGridDictionaryHelper.IsDictionaryType(editType))
            {
                return false;
            }

            return descriptor.IsReadOnly;
        }

        private static bool HasExplicitReadOnlyAttribute(PropertyDescriptor descriptor)
        {
            try
            {
                var propertyInfo = descriptor.ComponentType?.GetProperty(descriptor.Name);
                if (propertyInfo != null)
                {
                    var explicitReadOnly = Attribute.GetCustomAttribute(propertyInfo, typeof(ReadOnlyAttribute), true) as ReadOnlyAttribute;
                    return explicitReadOnly != null && explicitReadOnly.IsReadOnly;
                }
            }
            catch
            {
            }

            var readOnlyAttr = descriptor.Attributes[typeof(ReadOnlyAttribute)] as ReadOnlyAttribute;
            return readOnlyAttr != null && readOnlyAttr.IsReadOnly;
        }

        private static string FormatTypeName(Type type)
        {
            if (type == null)
            {
                return string.Empty;
            }

            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var name = type.Name;
            var tickIndex = name.IndexOf('`');
            if (tickIndex >= 0)
            {
                name = name.Substring(0, tickIndex);
            }

            var args = string.Join(", ", type.GetGenericArguments().Select(FormatTypeName));
            return $"{name}<{args}>";
        }

        private static bool Contains(string source, string filter)
        {
            return !string.IsNullOrEmpty(source) && source.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void NotifyEditors()
        {
            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(TypeDisplayName));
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
