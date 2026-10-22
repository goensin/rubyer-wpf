using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Rubyer
{
    /// <summary>
    /// 属性网格项容器
    /// </summary>
    public class PropertyGridItem : ContentControl
    {
        static PropertyGridItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertyGridItem), new FrameworkPropertyMetadata(typeof(PropertyGridItem)));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGridItem"/> class.
        /// </summary>
        public PropertyGridItem()
        {
            AddHandler(MouseLeftButtonDownEvent, new MouseButtonEventHandler(OnItemMouseLeftButtonDown), true);
        }

        /// <summary>
        /// 是否选中
        /// </summary>
        public static readonly DependencyProperty IsSelectedProperty =
            DependencyProperty.Register("IsSelected", typeof(bool), typeof(PropertyGridItem), new PropertyMetadata(false));

        /// <summary>
        /// 是否选中
        /// </summary>
        public bool IsSelected
        {
            get { return (bool)GetValue(IsSelectedProperty); }
            set { SetValue(IsSelectedProperty, value); }
        }

        /// <inheritdoc/>
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            SelectProperty();
        }

        private void OnItemMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is PropertyGridCategory category)
            {
                category.IsExpanded = !category.IsExpanded;
                e.Handled = true;
                return;
            }

            SelectProperty();
        }

        private void SelectProperty()
        {
            if (DataContext is PropertyGridProperty property)
            {
                FindPropertyGrid()?.NotifyItemSelected(this, property);
            }
        }

        private PropertyGrid FindPropertyGrid()
        {
            DependencyObject current = this;
            while (current != null)
            {
                if (current is PropertyGrid propertyGrid)
                {
                    return propertyGrid;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }
    }
}
