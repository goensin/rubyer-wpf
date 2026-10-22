using System.Windows;
using System.Windows.Controls;

namespace Rubyer
{
    /// <summary>
    /// 属性网格项模板选择器
    /// </summary>
    public class PropertyGridItemTemplateSelector : DataTemplateSelector
    {
        /// <summary>
        /// 分类模板
        /// </summary>
        public DataTemplate CategoryTemplate { get; set; }

        /// <summary>
        /// 属性模板
        /// </summary>
        public DataTemplate PropertyTemplate { get; set; }

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is PropertyGridCategory)
            {
                return CategoryTemplate;
            }

            return PropertyTemplate;
        }
    }
}
