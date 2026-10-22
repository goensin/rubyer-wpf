using System.ComponentModel;

namespace Rubyer
{
    /// <summary>
    /// 属性网格分类
    /// </summary>
    public class PropertyGridCategory : INotifyPropertyChanged
    {
        private bool _isExpanded = true;

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGridCategory"/> class.
        /// </summary>
        /// <param name="name">分类名称</param>
        internal PropertyGridCategory(string name)
        {
            Name = name;
        }

        /// <summary>
        /// 分类名称
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 是否展开
        /// </summary>
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value)
                {
                    return;
                }

                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
            }
        }

        /// <summary>
        /// 属性改变
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
