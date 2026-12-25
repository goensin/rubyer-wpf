using Rubyer.Commons.KnownBoxes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Rubyer
{
    /// <summary>
    /// 属性网格。通过 <see cref="SelectedObject"/> 反射可浏览属性，并按类型生成编辑器。
    /// </summary>
    [StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(PropertyGridItem))]
    public class PropertyGrid : ItemsControl
    {
        private readonly ObservableCollection<object> _entries = new ObservableCollection<object>();
        private readonly List<PropertyGridProperty> _properties = new List<PropertyGridProperty>();
        private readonly Dictionary<string, PropertyGridCategory> _categories = new Dictionary<string, PropertyGridCategory>();
        private PropertyGridItem _selectedContainer;
        private PropertyGridDictionaryAdapter _dictionaryAdapter;
        private bool _listening;
        private bool _reloading;

        static PropertyGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertyGrid), new FrameworkPropertyMetadata(typeof(PropertyGrid)));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGrid"/> class.
        /// </summary>
        public PropertyGrid()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #region events

        /// <summary>
        /// 属性值改变
        /// </summary>
        public static readonly RoutedEvent PropertyValueChangedEvent = EventManager.RegisterRoutedEvent(
            "PropertyValueChanged", RoutingStrategy.Bubble, typeof(EventHandler<PropertyValueChangedEventArgs>), typeof(PropertyGrid));

        /// <summary>
        /// 属性值改变
        /// </summary>
        public event EventHandler<PropertyValueChangedEventArgs> PropertyValueChanged
        {
            add { AddHandler(PropertyValueChangedEvent, value); }
            remove { RemoveHandler(PropertyValueChangedEvent, value); }
        }

        #endregion events

        #region properties

        /// <summary>
        /// 选中对象
        /// </summary>
        public static readonly DependencyProperty SelectedObjectProperty =
            DependencyProperty.Register("SelectedObject", typeof(object), typeof(PropertyGrid), new PropertyMetadata(null, OnSelectedObjectChanged));

        /// <summary>
        /// 选中对象
        /// </summary>
        public object SelectedObject
        {
            get { return GetValue(SelectedObjectProperty); }
            set { SetValue(SelectedObjectProperty, value); }
        }

        /// <summary>
        /// 选中属性
        /// </summary>
        public static readonly DependencyProperty SelectedPropertyProperty =
            DependencyProperty.Register("SelectedProperty", typeof(PropertyGridProperty), typeof(PropertyGrid), new PropertyMetadata(null));

        /// <summary>
        /// 选中属性
        /// </summary>
        public PropertyGridProperty SelectedProperty
        {
            get { return (PropertyGridProperty)GetValue(SelectedPropertyProperty); }
            set { SetValue(SelectedPropertyProperty, value); }
        }

        /// <summary>
        /// 是否显示分类
        /// </summary>
        /// <remarks>
        /// 分类标题样式请通过 HeaderHelper 附加属性统一配置。
        /// </remarks>
        public static readonly DependencyProperty ShowCategoriesProperty =
            DependencyProperty.Register("ShowCategories", typeof(bool), typeof(PropertyGrid), new PropertyMetadata(BooleanBoxes.TrueBox, OnViewOptionChanged));

        /// <summary>
        /// 是否显示分类
        /// </summary>
        public bool ShowCategories
        {
            get { return (bool)GetValue(ShowCategoriesProperty); }
            set { SetValue(ShowCategoriesProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否显示搜索框
        /// </summary>
        public static readonly DependencyProperty ShowSearchBoxProperty =
            DependencyProperty.Register("ShowSearchBox", typeof(bool), typeof(PropertyGrid), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 是否显示搜索框
        /// </summary>
        public bool ShowSearchBox
        {
            get { return (bool)GetValue(ShowSearchBoxProperty); }
            set { SetValue(ShowSearchBoxProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否显示属性说明
        /// </summary>
        public static readonly DependencyProperty ShowDescriptionProperty =
            DependencyProperty.Register("ShowDescription", typeof(bool), typeof(PropertyGrid), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 是否显示属性说明
        /// </summary>
        public bool ShowDescription
        {
            get { return (bool)GetValue(ShowDescriptionProperty); }
            set { SetValue(ShowDescriptionProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否只读
        /// </summary>
        public static readonly DependencyProperty IsReadOnlyProperty =
            DependencyProperty.Register("IsReadOnly", typeof(bool), typeof(PropertyGrid), new PropertyMetadata(BooleanBoxes.FalseBox, OnIsReadOnlyChanged));

        /// <summary>
        /// 是否只读
        /// </summary>
        public bool IsReadOnly
        {
            get { return (bool)GetValue(IsReadOnlyProperty); }
            set { SetValue(IsReadOnlyProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否为嵌入的子属性网格
        /// </summary>
        public static readonly DependencyProperty IsEmbeddedProperty =
            DependencyProperty.Register("IsEmbedded", typeof(bool), typeof(PropertyGrid), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否为嵌入的子属性网格
        /// </summary>
        public bool IsEmbedded
        {
            get { return (bool)GetValue(IsEmbeddedProperty); }
            set { SetValue(IsEmbeddedProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 属性名称列宽度
        /// </summary>
        public static readonly DependencyProperty LabelWidthProperty =
            DependencyProperty.Register("LabelWidth", typeof(GridLength), typeof(PropertyGrid), new PropertyMetadata(new GridLength(160)));

        /// <summary>
        /// 属性名称列宽度
        /// </summary>
        public GridLength LabelWidth
        {
            get { return (GridLength)GetValue(LabelWidthProperty); }
            set { SetValue(LabelWidthProperty, value); }
        }

        /// <summary>
        /// 属性名称水平对齐
        /// </summary>
        public static readonly DependencyProperty HorizontalLabelAlignmentProperty =
            DependencyProperty.Register(nameof(HorizontalLabelAlignment), typeof(HorizontalAlignment), typeof(PropertyGrid), new PropertyMetadata(HorizontalAlignment.Stretch));

        /// <summary>
        /// 属性名称水平对齐
        /// </summary>
        public HorizontalAlignment HorizontalLabelAlignment
        {
            get { return (HorizontalAlignment)GetValue(HorizontalLabelAlignmentProperty); }
            set { SetValue(HorizontalLabelAlignmentProperty, value); }
        }

        /// <summary>
        /// 属性名称垂直对齐
        /// </summary>
        public static readonly DependencyProperty VerticalLabelAlignmentProperty =
            DependencyProperty.Register(nameof(VerticalLabelAlignment), typeof(VerticalAlignment), typeof(PropertyGrid), new PropertyMetadata(VerticalAlignment.Stretch));

        /// <summary>
        /// 属性名称垂直对齐
        /// </summary>
        public VerticalAlignment VerticalLabelAlignment
        {
            get { return (VerticalAlignment)GetValue(VerticalLabelAlignmentProperty); }
            set { SetValue(VerticalLabelAlignmentProperty, value); }
        }

        /// <summary>
        /// 属性过滤文本
        /// </summary>
        public static readonly DependencyProperty PropertyFilterProperty =
            DependencyProperty.Register("PropertyFilter", typeof(string), typeof(PropertyGrid), new PropertyMetadata(string.Empty, OnViewOptionChanged));

        /// <summary>
        /// 属性过滤文本
        /// </summary>
        public string PropertyFilter
        {
            get { return (string)GetValue(PropertyFilterProperty); }
            set { SetValue(PropertyFilterProperty, value); }
        }

        #endregion properties

        /// <summary>
        /// 重新加载属性
        /// </summary>
        public void Refresh()
        {
            ReloadProperties();
        }

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is PropertyGridItem;
        }

        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new PropertyGridItem();
        }

        internal void NotifyItemSelected(PropertyGridItem container, PropertyGridProperty property)
        {
            if (_selectedContainer != null && _selectedContainer != container)
            {
                _selectedContainer.IsSelected = false;
            }

            _selectedContainer = container;
            if (container != null)
            {
                container.IsSelected = true;
            }

            SelectedProperty = property;
        }

        private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyGrid propertyGrid)
            {
                propertyGrid.ReloadProperties();
            }
        }

        private static void OnViewOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyGrid propertyGrid && !propertyGrid._reloading)
            {
                propertyGrid.RebuildEntries();
            }
        }

        private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PropertyGrid propertyGrid)
            {
                foreach (var property in propertyGrid._properties)
                {
                    property.UpdateReadOnly(propertyGrid.IsReadOnly);
                }
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Attach();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Detach();
        }

        private void ReloadProperties()
        {
            if (_reloading)
            {
                return;
            }

            _reloading = true;
            Detach();
            ClearProperties();
            _dictionaryAdapter = null;
            SelectedProperty = null;
            _selectedContainer = null;

            if (SelectedObject != null)
            {
                var miscCategory = GetMiscCategoryName();
                if (PropertyGridDictionaryHelper.TryCreateAdapter(SelectedObject, out var dictionaryAdapter))
                {
                    _dictionaryAdapter = dictionaryAdapter;
                    int order = 0;
                    foreach (var key in dictionaryAdapter.GetKeys())
                    {
                        var keyText = PropertyGridDictionaryHelper.FormatKey(key);
                        var descriptor = new PropertyGridDictionaryEntryPropertyDescriptor(
                            dictionaryAdapter,
                            key,
                            keyText,
                            dictionaryAdapter.ValueType);
                        var property = new PropertyGridProperty(
                            SelectedObject,
                            descriptor,
                            miscCategory,
                            keyText,
                            string.Empty,
                            order++,
                            IsReadOnly);
                        property.ValueChanged += OnPropertyValueChanged;
                        _properties.Add(property);
                    }
                }
                else
                {
                    foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(SelectedObject).Sort())
                    {
                        if (!descriptor.IsBrowsable)
                        {
                            continue;
                        }

                        var display = descriptor.Attributes[typeof(DisplayAttribute)] as DisplayAttribute;
                        if (display != null && display.GetAutoGenerateField() == false)
                        {
                            continue;
                        }

                        try
                        {
                            descriptor.GetValue(SelectedObject);
                        }
                        catch
                        {
                            continue;
                        }

                        var property = new PropertyGridProperty(
                            SelectedObject,
                            descriptor,
                            GetCategory(descriptor, display, miscCategory),
                            GetDisplayName(descriptor, display),
                            GetDescription(descriptor, display),
                            GetOrder(display),
                            IsReadOnly);
                        property.ValueChanged += OnPropertyValueChanged;
                        _properties.Add(property);
                    }
                }
            }

            _reloading = false;
            RebuildEntries();
            Attach();
        }

        private void RebuildEntries()
        {
            var expanded = _categories.ToDictionary(x => x.Key, x => x.Value.IsExpanded);
            foreach (var category in _categories.Values)
            {
                category.PropertyChanged -= OnCategoryPropertyChanged;
            }

            _categories.Clear();
            _entries.Clear();

            IEnumerable<PropertyGridProperty> properties = _properties
                .Where(x => x.Matches(PropertyFilter))
                .OrderBy(x => x.Order)
                .ThenBy(x => x.DisplayName, StringComparer.CurrentCulture);

            if (!ShowCategories || (IsEmbedded && _dictionaryAdapter != null))
            {
                foreach (var property in properties)
                {
                    _entries.Add(property);
                }
            }
            else
            {
                foreach (var group in properties.GroupBy(x => x.Category).OrderBy(x => x.Key == GetMiscCategoryName()).ThenBy(x => x.Key, StringComparer.CurrentCulture))
                {
                    var category = new PropertyGridCategory(group.Key);
                    if (expanded.TryGetValue(group.Key, out var isExpanded))
                    {
                        category.IsExpanded = isExpanded;
                    }

                    category.PropertyChanged += OnCategoryPropertyChanged;
                    _categories[group.Key] = category;
                    _entries.Add(category);
                    if (category.IsExpanded)
                    {
                        foreach (var property in group)
                        {
                            _entries.Add(property);
                        }
                    }
                }
            }

            if (!ReferenceEquals(ItemsSource, _entries))
            {
                ItemsSource = _entries;
            }

            ItemContainerGenerator.StatusChanged -= OnGeneratorStatusChanged;
            ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;
        }

        private void OnGeneratorStatusChanged(object sender, EventArgs e)
        {
            if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated || SelectedProperty == null)
            {
                return;
            }

            for (int i = 0; i < Items.Count; i++)
            {
                if (ReferenceEquals(Items[i], SelectedProperty) && ItemContainerGenerator.ContainerFromIndex(i) is PropertyGridItem item)
                {
                    NotifyItemSelected(item, SelectedProperty);
                    break;
                }
            }
        }

        private void OnCategoryPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PropertyGridCategory.IsExpanded))
            {
                RebuildEntries();
            }
        }

        private void OnPropertyValueChanged(PropertyGridProperty property, object oldValue, object newValue)
        {
            RaiseEvent(new PropertyValueChangedEventArgs(PropertyValueChangedEvent, property, oldValue, newValue));
        }

        private void Attach()
        {
            if (_listening || SelectedObject == null)
            {
                return;
            }

            if (SelectedObject is INotifyPropertyChanged notifyPropertyChanged)
            {
                notifyPropertyChanged.PropertyChanged += OnComponentPropertyChanged;
            }

            if (_dictionaryAdapter != null && SelectedObject is INotifyCollectionChanged notifyCollectionChanged)
            {
                notifyCollectionChanged.CollectionChanged += OnComponentCollectionChanged;
            }

            foreach (var property in _properties)
            {
                property.AttachDependencyListener();
            }

            _listening = true;
        }

        private void Detach()
        {
            if (!_listening)
            {
                return;
            }

            if (SelectedObject is INotifyPropertyChanged notifyPropertyChanged)
            {
                notifyPropertyChanged.PropertyChanged -= OnComponentPropertyChanged;
            }

            if (SelectedObject is INotifyCollectionChanged notifyCollectionChanged)
            {
                notifyCollectionChanged.CollectionChanged -= OnComponentCollectionChanged;
            }

            foreach (var property in _properties)
            {
                property.DetachDependencyListener();
            }

            _listening = false;
        }

        private void OnComponentCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            ReloadProperties();
        }

        private void OnComponentPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_dictionaryAdapter != null)
            {
                if (string.IsNullOrEmpty(e.PropertyName))
                {
                    if (_dictionaryAdapter.Count != _properties.Count)
                    {
                        ReloadProperties();
                        return;
                    }

                    foreach (var property in _properties)
                    {
                        property.RefreshFromTarget();
                    }

                    return;
                }

                var target = _properties.FirstOrDefault(x => x.Name == e.PropertyName || x.DisplayName == e.PropertyName);
                if (_dictionaryAdapter.Count != _properties.Count || target == null)
                {
                    ReloadProperties();
                    return;
                }

                target.RefreshFromTarget();
                return;
            }

            if (string.IsNullOrEmpty(e.PropertyName))
            {
                foreach (var property in _properties)
                {
                    property.RefreshFromTarget();
                }

                return;
            }

            _properties.FirstOrDefault(x => x.Name == e.PropertyName)?.RefreshFromTarget();
        }

        private void ClearProperties()
        {
            foreach (var property in _properties)
            {
                property.ValueChanged -= OnPropertyValueChanged;
                property.DetachDependencyListener();
            }

            foreach (var category in _categories.Values)
            {
                category.PropertyChanged -= OnCategoryPropertyChanged;
            }

            _properties.Clear();
            _categories.Clear();
            _entries.Clear();
        }

        private string GetMiscCategoryName()
        {
            return TryFindResource("I18N_PropertyGrid_Misc") as string ?? "杂项";
        }

        private static string GetCategory(PropertyDescriptor descriptor, DisplayAttribute display, string miscCategory)
        {
            var category = SafeGet(() => display?.GetGroupName());
            if (string.IsNullOrWhiteSpace(category))
            {
                category = descriptor.Category;
            }

            if (string.IsNullOrWhiteSpace(category) || category == CategoryAttribute.Default.Category)
            {
                return miscCategory;
            }

            return category;
        }

        private static string GetDisplayName(PropertyDescriptor descriptor, DisplayAttribute display)
        {
            var name = SafeGet(() => display?.GetName());
            if (string.IsNullOrWhiteSpace(name))
            {
                name = descriptor.DisplayName;
            }

            return string.IsNullOrWhiteSpace(name) ? descriptor.Name : name;
        }

        private static string GetDescription(PropertyDescriptor descriptor, DisplayAttribute display)
        {
            var description = SafeGet(() => display?.GetDescription());
            if (string.IsNullOrWhiteSpace(description))
            {
                description = descriptor.Description;
            }

            return description ?? string.Empty;
        }

        private static int GetOrder(DisplayAttribute display)
        {
            var order = SafeGet(() => display?.GetOrder());
            return order ?? int.MaxValue;
        }

        private static T SafeGet<T>(Func<T> getter)
        {
            try
            {
                return getter();
            }
            catch
            {
                return default;
            }
        }
    }
}
