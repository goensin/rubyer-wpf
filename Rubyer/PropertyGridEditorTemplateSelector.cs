using System.Windows;
using System.Windows.Controls;

namespace Rubyer
{
    /// <summary>
    /// 属性网格编辑器模板选择器
    /// </summary>
    public class PropertyGridEditorTemplateSelector : DataTemplateSelector
    {
        /// <summary>
        /// 文本编辑器模板
        /// </summary>
        public DataTemplate TextTemplate { get; set; }

        /// <summary>
        /// 布尔编辑器模板
        /// </summary>
        public DataTemplate BooleanTemplate { get; set; }

        /// <summary>
        /// 枚举编辑器模板
        /// </summary>
        public DataTemplate EnumTemplate { get; set; }

        /// <summary>
        /// 数值编辑器模板
        /// </summary>
        public DataTemplate NumericTemplate { get; set; }

        /// <summary>
        /// 日期时间编辑器模板
        /// </summary>
        public DataTemplate DateTimeTemplate { get; set; }

        /// <summary>
        /// 颜色编辑器模板
        /// </summary>
        public DataTemplate ColorTemplate { get; set; }

        /// <summary>
        /// 画刷编辑器模板
        /// </summary>
        public DataTemplate BrushTemplate { get; set; }

        /// <summary>
        /// 复杂对象编辑器模板
        /// </summary>
        public DataTemplate ExpandableTemplate { get; set; }

        /// <summary>
        /// 数组编辑器模板
        /// </summary>
        public DataTemplate ArrayTemplate { get; set; }

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is PropertyGridProperty property)
            {
                return property.EditorKind switch
                {
                    PropertyGridEditorKind.Text => TextTemplate,
                    PropertyGridEditorKind.Boolean => BooleanTemplate,
                    PropertyGridEditorKind.Enum => EnumTemplate,
                    PropertyGridEditorKind.Numeric => NumericTemplate,
                    PropertyGridEditorKind.DateTime => DateTimeTemplate,
                    PropertyGridEditorKind.Color => ColorTemplate,
                    PropertyGridEditorKind.Brush => BrushTemplate,
                    PropertyGridEditorKind.Expandable => ExpandableTemplate,
                    PropertyGridEditorKind.Array => ArrayTemplate,
                    _ => TextTemplate,
                };
            }

            return base.SelectTemplate(item, container);
        }
    }
}
