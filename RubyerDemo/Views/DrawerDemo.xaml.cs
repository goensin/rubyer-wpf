using Rubyer;
using System.Windows;
using System.Windows.Controls;

namespace RubyerDemo.Views
{
    /// <summary>
    /// DrawerDemo.xaml 的交互逻辑
    /// </summary>
    public partial class DrawerDemo : UserControl
    {
        public DrawerDemo()
        {
            InitializeComponent();
        }

        private void OpenRight_Click(object sender, RoutedEventArgs e)
        {
            RightDrawer.IsOpen = true;
        }

        private void OpenLeft_Click(object sender, RoutedEventArgs e)
        {
            LeftDrawer.IsOpen = true;
        }

        private void OpenTop_Click(object sender, RoutedEventArgs e)
        {
            TopDrawer.IsOpen = true;
        }

        private void OpenBottom_Click(object sender, RoutedEventArgs e)
        {
            BottomDrawer.IsOpen = true;
        }

        private async void OpenContainer_Click(object sender, RoutedEventArgs e)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = "通过 DrawerContainer.Identifier 打开",
                TextWrapping = TextWrapping.Wrap,
            });
            content.Children.Add(new Button
            {
                Content = "关闭并返回",
                Margin = new Thickness(0, 12, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Command = Drawer.CloseCommand,
                CommandParameter = "container-closed",
            });

            var result = await Drawer.Show("DrawerDemo", content, title: "指定容器", placement: Rubyer.Enums.DrawerPlacement.Right, drawerSize: 240);
            Message.Show($"关闭参数：{result}");
        }

        private async void OpenGlobal_Click(object sender, RoutedEventArgs e)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = "窗口模板中的 DrawerContainer 会承接全局抽屉。",
                TextWrapping = TextWrapping.Wrap,
            });
            content.Children.Add(new Button
            {
                Content = "关闭",
                Margin = new Thickness(0, 12, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Command = Drawer.CloseCommand,
                CommandParameter = "global-closed",
            });

            var result = await Drawer.Show(content,
                title: "全局抽屉",
                drawerSize: 360,
                showCloseButton: true,
                closeOnClickMask: true, 
                showMask: true,
                placement: Rubyer.Enums.DrawerPlacement.Right);
            Message.Show($"关闭参数：{result}");
        }

        private void OnDrawerOpen(object sender, RoutedEventArgs e)
        {
            Message.Show($"打开抽屉");
        }
    }
}
