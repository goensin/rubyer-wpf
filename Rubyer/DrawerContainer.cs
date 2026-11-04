using Rubyer.Commons.KnownBoxes;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Rubyer
{
    /// <summary>
    /// 抽屉容器
    /// </summary>
    [TemplatePart(Name = RootGridName, Type = typeof(Grid))]
    public class DrawerContainer : ContentControl
    {
        /// <summary>
        /// 根布局名称
        /// </summary>
        public const string RootGridName = "PART_RootGrid";

        private readonly List<Drawer> pendingDrawers = [];
        private readonly List<FrameworkElement> focusableElements = [];
        private Grid rootGrid;

        static DrawerContainer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DrawerContainer), new FrameworkPropertyMetadata(typeof(DrawerContainer)));
        }

        /// <summary>
        /// 关闭抽屉命令
        /// </summary>
        public static readonly RoutedCommand CloseDrawerCommand = new();

        /// <summary>
        /// 标识
        /// </summary>
        public static readonly DependencyProperty IdentifierProperty =
            DependencyProperty.Register(nameof(Identifier), typeof(string), typeof(DrawerContainer), new PropertyMetadata(null, OnIdentifierChanged));

        /// <summary>
        /// 标识
        /// </summary>
        public string Identifier
        {
            get => (string)GetValue(IdentifierProperty);
            set => SetValue(IdentifierProperty, value);
        }

        /// <summary>
        /// 是否显示
        /// </summary>
        public static readonly DependencyProperty IsShowProperty =
            DependencyProperty.Register(nameof(IsShow), typeof(bool), typeof(DrawerContainer), new PropertyMetadata(BooleanBoxes.FalseBox, OnIsShowChanged));

        /// <summary>
        /// 是否显示
        /// </summary>
        public bool IsShow
        {
            get => (bool)GetValue(IsShowProperty);
            set => SetValue(IsShowProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 打开前事件
        /// </summary>
        public static readonly RoutedEvent BeforeOpenEvent =
            EventManager.RegisterRoutedEvent(nameof(BeforeOpen), RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(DrawerContainer));

        /// <summary>
        /// 打开前事件
        /// </summary>
        public event RoutedEventHandler BeforeOpen
        {
            add => AddHandler(BeforeOpenEvent, value);
            remove => RemoveHandler(BeforeOpenEvent, value);
        }

        /// <summary>
        /// 关闭后事件
        /// </summary>
        public static readonly RoutedEvent AfterCloseEvent =
            EventManager.RegisterRoutedEvent(nameof(AfterClose), RoutingStrategy.Direct, typeof(DrawerResultRoutedEventHandler), typeof(DrawerContainer));

        /// <summary>
        /// 关闭后事件
        /// </summary>
        public event DrawerResultRoutedEventHandler AfterClose
        {
            add => AddHandler(AfterCloseEvent, value);
            remove => RemoveHandler(AfterCloseEvent, value);
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            CommandBindings.Add(new CommandBinding(CloseDrawerCommand, CloseDrawerHandler));
            rootGrid = GetTemplateChild(RootGridName) as Grid;
            foreach (var drawer in pendingDrawers)
            {
                AttachDrawer(drawer);
            }

            pendingDrawers.Clear();
            KeyDown += DrawerContainer_KeyDown;
            Unloaded += DrawerContainer_Unloaded;
        }

        /// <summary>
        /// 添加抽屉
        /// </summary>
        /// <param name="drawer">抽屉</param>
        public void Add(Drawer drawer)
        {
            if (rootGrid == null)
            {
                pendingDrawers.Add(drawer);
                return;
            }

            AttachDrawer(drawer);
        }

        /// <summary>
        /// 关闭最上层抽屉
        /// </summary>
        /// <param name="parameter">关闭参数</param>
        public void Close(object parameter = null)
        {
            GetLastDrawer()?.Close(parameter);
        }

        private void AttachDrawer(Drawer drawer)
        {
            drawer.BeforeOpenHandler += Drawer_BeforeOpen;
            drawer.Closed += Drawer_Closed;
            rootGrid.Children.Add(drawer);
            IsShow = true;
        }

        private void Drawer_BeforeOpen(Drawer drawer)
        {
            drawer.BeforeOpenHandler -= Drawer_BeforeOpen;
            RaiseEvent(new RoutedEventArgs(BeforeOpenEvent, this));
        }

        private void Drawer_Closed(object sender, DrawerResultRoutedEventArgs e)
        {
            var drawer = (Drawer)sender;
            drawer.Closed -= Drawer_Closed;
            rootGrid?.Children.Remove(drawer);
            if (rootGrid == null || rootGrid.Children.Count == 0)
            {
                IsShow = false;
            }

            RaiseEvent(new DrawerResultRoutedEventArgs(AfterCloseEvent, e.Result, drawer));
        }

        private Drawer GetLastDrawer()
        {
            if (rootGrid == null)
            {
                return null;
            }

            for (var i = rootGrid.Children.Count - 1; i >= 0; i--)
            {
                if (rootGrid.Children[i] is Drawer drawer)
                {
                    return drawer;
                }
            }

            return null;
        }

        private void CloseDrawerHandler(object sender, ExecutedRoutedEventArgs e)
        {
            Close(e.Parameter);
        }

        private void DrawerContainer_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape)
            {
                return;
            }

            var drawer = GetLastDrawer();
            if (drawer == null || !drawer.IsEscKeyToClose)
            {
                return;
            }

            e.Handled = true;
            drawer.Close();
        }

        private void DrawerContainer_Unloaded(object sender, RoutedEventArgs e)
        {
            //Drawer.RemoveContainer(this);
        }

        private static void OnIdentifierChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var container = (DrawerContainer)d;
            if (e.OldValue is string oldIdentifier)
            {
                Drawer.RemoveContainer(oldIdentifier, container);
            }

            if (!string.IsNullOrEmpty(container.Identifier))
            {
                Drawer.UpdateContainer(container, container.Identifier);
            }
        }

        private static void OnIsShowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var container = (DrawerContainer)d;
            if (container.IsShow)
            {
                if (container.Content is FrameworkElement content)
                {
                    content.ForEachVisualChild(x =>
                    {
                        if (x is FrameworkElement element && element.Focusable && element is not Drawer)
                        {
                            element.Focusable = false;
                            container.focusableElements.Add(element);
                        }
                    });
                }

                return;
            }

            container.focusableElements.ForEach(x => x.Focusable = true);
            container.focusableElements.Clear();
        }
    }
}
