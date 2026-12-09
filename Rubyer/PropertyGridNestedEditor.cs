using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Rubyer
{
    /// <summary>
    /// 属性网格嵌套编辑器。展开后才创建子属性网格，避免对象循环引用时立即递归。
    /// </summary>
    public class PropertyGridNestedEditor : Expander
    {
        private PropertyGrid _grid;

        static PropertyGridNestedEditor()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertyGridNestedEditor), new FrameworkPropertyMetadata(typeof(Expander)));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGridNestedEditor"/> class.
        /// </summary>
        public PropertyGridNestedEditor()
        {
            Expanded += OnExpanded;
        }

        /// <summary>
        /// 选中对象
        /// </summary>
        public static readonly DependencyProperty SelectedObjectProperty =
            DependencyProperty.Register("SelectedObject", typeof(object), typeof(PropertyGridNestedEditor), new PropertyMetadata(null));

        /// <summary>
        /// 选中对象
        /// </summary>
        public object SelectedObject
        {
            get { return GetValue(SelectedObjectProperty); }
            set { SetValue(SelectedObjectProperty, value); }
        }

        /// <summary>
        /// 是否只读
        /// </summary>
        public static readonly DependencyProperty IsReadOnlyProperty =
            DependencyProperty.Register("IsReadOnly", typeof(bool), typeof(PropertyGridNestedEditor), new PropertyMetadata(false));

        /// <summary>
        /// 是否只读
        /// </summary>
        public bool IsReadOnly
        {
            get { return (bool)GetValue(IsReadOnlyProperty); }
            set { SetValue(IsReadOnlyProperty, value); }
        }

        /// <summary>
        /// 拥有此嵌套编辑器的属性项
        /// </summary>
        public static readonly DependencyProperty ParentPropertyProperty =
            DependencyProperty.Register("ParentProperty", typeof(PropertyGridProperty), typeof(PropertyGridNestedEditor), new PropertyMetadata(null));

        /// <summary>
        /// 拥有此嵌套编辑器的属性项
        /// </summary>
        public PropertyGridProperty ParentProperty
        {
            get { return (PropertyGridProperty)GetValue(ParentPropertyProperty); }
            set { SetValue(ParentPropertyProperty, value); }
        }

        /// <summary>
        /// 显示分类
        /// </summary>
        public static readonly DependencyProperty ShowCategoriesProperty =
            DependencyProperty.Register("ShowCategories", typeof(bool), typeof(PropertyGridNestedEditor), new PropertyMetadata(true));

        /// <summary>
        /// 显示分类
        /// </summary>
        public bool ShowCategories
        {
            get { return (bool)GetValue(ShowCategoriesProperty); }
            set { SetValue(ShowCategoriesProperty, value); }
        }

        /// <summary>
        /// 标签宽度
        /// </summary>
        public static readonly DependencyProperty LabelWidthProperty =
            DependencyProperty.Register("LabelWidth", typeof(GridLength), typeof(PropertyGridNestedEditor), new PropertyMetadata(new GridLength(160)));

        /// <summary>
        /// 标签宽度
        /// </summary>
        public GridLength LabelWidth
        {
            get { return (GridLength)GetValue(LabelWidthProperty); }
            set { SetValue(LabelWidthProperty, value); }
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (IsExpanded)
            {
                EnsureGrid();
            }
        }

        private void OnExpanded(object sender, RoutedEventArgs e)
        {
            EnsureGrid();
        }

        private void EnsureGrid()
        {
            if (_grid != null)
            {
                return;
            }

            _grid = new PropertyGrid
            {
                IsEmbedded = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Margin = new Thickness(0),
                Padding = new Thickness(0),
            };

            _grid.SetBinding(PropertyGrid.SelectedObjectProperty, new Binding(nameof(SelectedObject)) { Source = this });
            _grid.SetBinding(PropertyGrid.IsReadOnlyProperty, new Binding(nameof(IsReadOnly)) { Source = this });
            _grid.SetBinding(PropertyGrid.ShowCategoriesProperty, new Binding(nameof(ShowCategories)) { Source = this });
            _grid.SetBinding(PropertyGrid.LabelWidthProperty, new Binding(nameof(LabelWidth)) { Source = this });
            _grid.PropertyValueChanged += OnNestedPropertyValueChanged;
            Content = _grid;
        }

        private void OnNestedPropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            if (SelectedObject != null && SelectedObject.GetType().IsValueType)
            {
                ParentProperty?.CommitNestedValue(SelectedObject);
            }
        }
    }
}
