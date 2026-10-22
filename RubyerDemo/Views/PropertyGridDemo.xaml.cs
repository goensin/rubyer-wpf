using Microsoft.Extensions.DependencyInjection;
using Rubyer;
using RubyerDemo.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace RubyerDemo.Views
{
    /// <summary>
    /// PropertyGridDemo.xaml 的交互逻辑
    /// </summary>
    public partial class PropertyGridDemo : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGridDemo"/> class.
        /// </summary>
        public PropertyGridDemo()
        {
            InitializeComponent();
            DataContext = App.Current.Services.GetService<PropertyGridViewModel>();
        }

        private void PropertyGrid_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            if (DataContext is PropertyGridViewModel viewModel)
            {
                viewModel.LastChange = $"{e.PropertyName}: {e.OldValue} -> {e.NewValue}";
            }
        }
    }
}
