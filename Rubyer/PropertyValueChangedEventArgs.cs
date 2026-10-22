using System.Windows;

namespace Rubyer
{
    /// <summary>
    /// 属性值改变事件参数
    /// </summary>
    public class PropertyValueChangedEventArgs : RoutedEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyValueChangedEventArgs"/> class.
        /// </summary>
        /// <param name="routedEvent">路由事件</param>
        /// <param name="property">属性项</param>
        /// <param name="oldValue">旧值</param>
        /// <param name="newValue">新值</param>
        public PropertyValueChangedEventArgs(RoutedEvent routedEvent, PropertyGridProperty property, object oldValue, object newValue)
            : base(routedEvent)
        {
            Property = property;
            PropertyName = property?.Name;
            OldValue = oldValue;
            NewValue = newValue;
        }

        /// <summary>
        /// 属性项
        /// </summary>
        public PropertyGridProperty Property { get; }

        /// <summary>
        /// 属性名称
        /// </summary>
        public string PropertyName { get; }

        /// <summary>
        /// 旧值
        /// </summary>
        public object OldValue { get; }

        /// <summary>
        /// 新值
        /// </summary>
        public object NewValue { get; }
    }
}
