using Rubyer.Commons;
using Rubyer.Commons.KnownBoxes;
using Rubyer.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Rubyer
{
    /// <summary>
    /// 抽屉
    /// </summary>
    [TemplatePart(Name = MaskPartName, Type = typeof(Border))]
    [TemplatePart(Name = PanelPartName, Type = typeof(Border))]
    [TemplatePart(Name = CloseButtonPartName, Type = typeof(Button))]
    [TemplatePart(Name = PanelTransitionPartName, Type = typeof(Transition))]
    public class Drawer : ContentControl
    {
        /// <summary>
        /// 遮罩
        /// </summary>
        public const string MaskPartName = "PART_Mask";

        /// <summary>
        /// 面板
        /// </summary>
        public const string PanelPartName = "PART_Panel";

        /// <summary>
        /// 关闭按钮
        /// </summary>
        public const string CloseButtonPartName = "PART_CloseButton";

        /// <summary>
        /// 面包转换
        /// </summary>
        public const string PanelTransitionPartName = "PART_PanelTransition";

        /// <summary>
        /// 动画时长
        /// </summary>
        public const int TransitionTime = 300;

        private Border mask;
        private Border panel;
        private Transition panelTransition;
        private int playVersion;

        /// <summary>
        /// 打开前回调
        /// </summary>
        internal Action<Drawer> BeforeOpenHandler;

        /// <summary>
        /// 关闭后回调
        /// </summary>
        internal Action<Drawer, object> AfterCloseHandler;

        /// <summary>
        /// 关闭参数
        /// </summary>
        public object CloseParameter { get; private set; }

        /// <summary>
        /// 关闭完成任务
        /// </summary>
        public TaskCompletionSource<object> CloseTaskCompletionSource { get; private set; }

        static Drawer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Drawer), new FrameworkPropertyMetadata(typeof(Drawer)));
            CommandManager.RegisterClassCommandBinding(typeof(Drawer), new CommandBinding(CloseCommand, OnCloseCommand));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Drawer"/> class.
        /// </summary>
        public Drawer()
        {
            CloseTaskCompletionSource = new TaskCompletionSource<object>();
        }

        #region 命令

        /// <summary>
        /// 关闭抽屉命令
        /// </summary>
        public static readonly RoutedCommand CloseCommand = new();

        /// <summary>
        /// 打开后命令
        /// </summary>
        public static readonly DependencyProperty OpenedCommandProperty =
            DependencyProperty.Register(nameof(OpenedCommand), typeof(ICommand), typeof(Drawer));

        /// <summary>
        /// 打开后命令
        /// </summary>
        public ICommand OpenedCommand
        {
            get => (ICommand)GetValue(OpenedCommandProperty);
            set => SetValue(OpenedCommandProperty, value);
        }

        /// <summary>
        /// 关闭后命令
        /// </summary>
        public static readonly DependencyProperty ClosedCommandProperty =
            DependencyProperty.Register(nameof(ClosedCommand), typeof(ICommand), typeof(Drawer));

        /// <summary>
        /// 关闭后命令
        /// </summary>
        public ICommand ClosedCommand
        {
            get => (ICommand)GetValue(ClosedCommandProperty);
            set => SetValue(ClosedCommandProperty, value);
        }

        #endregion

        #region 事件

        /// <summary>
        /// 打开后事件
        /// </summary>
        public static readonly RoutedEvent OpenedEvent =
            EventManager.RegisterRoutedEvent(nameof(Opened), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Drawer));

        /// <summary>
        /// 打开后事件
        /// </summary>
        public event RoutedEventHandler Opened
        {
            add => AddHandler(OpenedEvent, value);
            remove => RemoveHandler(OpenedEvent, value);
        }

        /// <summary>
        /// 关闭中事件
        /// </summary>
        public static readonly RoutedEvent ClosingEvent =
            EventManager.RegisterRoutedEvent(nameof(Closing), RoutingStrategy.Direct, typeof(DrawerClosingRoutedEventHandler), typeof(Drawer));

        /// <summary>
        /// 关闭中事件
        /// </summary>
        public event DrawerClosingRoutedEventHandler Closing
        {
            add => AddHandler(ClosingEvent, value);
            remove => RemoveHandler(ClosingEvent, value);
        }

        /// <summary>
        /// 关闭后事件
        /// </summary>
        public static readonly RoutedEvent ClosedEvent =
            EventManager.RegisterRoutedEvent(nameof(Closed), RoutingStrategy.Bubble, typeof(DrawerResultRoutedEventHandler), typeof(Drawer));

        /// <summary>
        /// 关闭后事件
        /// </summary>
        public event DrawerResultRoutedEventHandler Closed
        {
            add => AddHandler(ClosedEvent, value);
            remove => RemoveHandler(ClosedEvent, value);
        }

        #endregion

        #region 依赖属性

        /// <summary>
        /// 是否打开
        /// </summary>
        public static readonly DependencyProperty IsOpenProperty =
            DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(Drawer), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));


        /// <summary>
        /// 是否打开
        /// </summary>
        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 滑出方向
        /// </summary>
        public static readonly DependencyProperty PlacementProperty =
            DependencyProperty.Register(nameof(Placement), typeof(DrawerPlacement), typeof(Drawer), new PropertyMetadata(DrawerPlacement.Right));

        /// <summary>
        /// 滑出方向
        /// </summary>
        public DrawerPlacement Placement
        {
            get => (DrawerPlacement)GetValue(PlacementProperty);
            set => SetValue(PlacementProperty, value);
        }

        /// <summary>
        /// 标题
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(object), typeof(Drawer), new PropertyMetadata(null));

        /// <summary>
        /// 标题
        /// </summary>
        public object Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>
        /// 抽屉尺寸。左右方向为宽度，上下方向为高度
        /// </summary>
        public static readonly DependencyProperty DrawerSizeProperty =
            DependencyProperty.Register(nameof(DrawerSize), typeof(double), typeof(Drawer), new PropertyMetadata(360d));

        /// <summary>
        /// 抽屉尺寸。左右方向为宽度，上下方向为高度
        /// </summary>
        public double DrawerSize
        {
            get => (double)GetValue(DrawerSizeProperty);
            set => SetValue(DrawerSizeProperty, value);
        }

        /// <summary>
        /// 是否显示关闭按钮
        /// </summary>
        public static readonly DependencyProperty IsShowCloseButtonProperty =
            DependencyProperty.Register(nameof(IsShowCloseButton), typeof(bool), typeof(Drawer), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 是否显示关闭按钮
        /// </summary>
        public bool IsShowCloseButton
        {
            get => (bool)GetValue(IsShowCloseButtonProperty);
            set => SetValue(IsShowCloseButtonProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 是否显示遮罩
        /// </summary>
        public static readonly DependencyProperty IsShowMaskProperty =
            DependencyProperty.Register(nameof(IsShowMask), typeof(bool), typeof(Drawer), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 是否显示遮罩
        /// </summary>
        public bool IsShowMask
        {
            get => (bool)GetValue(IsShowMaskProperty);
            set => SetValue(IsShowMaskProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 点击遮罩是否关闭
        /// </summary>
        public static readonly DependencyProperty CloseOnClickMaskProperty =
            DependencyProperty.Register(nameof(CloseOnClickMask), typeof(bool), typeof(Drawer), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 点击遮罩是否关闭
        /// </summary>
        public bool CloseOnClickMask
        {
            get => (bool)GetValue(CloseOnClickMaskProperty);
            set => SetValue(CloseOnClickMaskProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 是否 Esc 关闭
        /// </summary>
        public static readonly DependencyProperty IsEscKeyToCloseProperty =
            DependencyProperty.Register(nameof(IsEscKeyToClose), typeof(bool), typeof(Drawer), new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// 是否 Esc 关闭
        /// </summary>
        public bool IsEscKeyToClose
        {
            get => (bool)GetValue(IsEscKeyToCloseProperty);
            set => SetValue(IsEscKeyToCloseProperty, BooleanBoxes.Box(value));
        }

        /// <summary>
        /// 遮罩背景
        /// </summary>
        public static readonly DependencyProperty MaskBackgroundProperty =
            DependencyProperty.Register(nameof(MaskBackground), typeof(Brush), typeof(Drawer), new PropertyMetadata(null));

        /// <summary>
        /// 遮罩背景
        /// </summary>
        public Brush MaskBackground
        {
            get => (Brush)GetValue(MaskBackgroundProperty);
            set => SetValue(MaskBackgroundProperty, value);
        }

        /// <summary>
        /// 圆角
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            Border.CornerRadiusProperty.AddOwner(typeof(Drawer), new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>
        /// 圆角
        /// </summary>
        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        #endregion

        /// <summary>
        /// 所有容器
        /// </summary>
        internal static Dictionary<string, DrawerContainer> Containers { get; } = [];

        /// <summary>
        /// 更新容器
        /// </summary>
        internal static void UpdateContainer(DrawerContainer container, string identify)
        {
            Containers.Remove(identify);
            Containers.Add(identify, container);
        }

        /// <summary>
        /// 移除容器
        /// </summary>
        internal static void RemoveContainer(string identify, DrawerContainer container)
        {
            if (Containers.TryGetValue(identify, out var current) && ReferenceEquals(current, container))
            {
                Containers.Remove(identify);
            }
        }

        /// <summary>
        /// 移除容器
        /// </summary>
        internal static void RemoveContainer(DrawerContainer container)
        {
            if (string.IsNullOrEmpty(container.Identifier))
            {
                return;
            }

            RemoveContainer(container.Identifier, container);
        }

        /// <summary>
        /// 显示抽屉
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="placement">方向</param>
        /// <param name="drawerSize">尺寸</param>
        /// <param name="showCloseButton">显示关闭按钮</param>
        /// <param name="showMask">显示遮罩</param>
        /// <param name="closeOnClickMask">点击遮罩关闭</param>
        /// <param name="openHandler">打开前回调</param>
        /// <param name="closeHandler">关闭后回调</param>
        /// <returns>关闭参数</returns>
        public static Task<object> Show(
            object content,
            object title = null,
            DrawerPlacement placement = DrawerPlacement.Right,
            double? drawerSize = null,
            bool? showCloseButton = null,
            bool? showMask = null,
            bool? closeOnClickMask = null,
            Action<Drawer> openHandler = null,
            Action<Drawer, object> closeHandler = null)
        {
            var activedWindow = WindowHelper.GetCurrentWindow() ?? throw new NullReferenceException("Can't find the actived window");
            var container = activedWindow.TryGetChildFromVisualTree<DrawerContainer>(null) ?? throw new NullReferenceException("Can't Find the DrawerContainer");
            return ShowInternal(container, content, title, placement, drawerSize, showCloseButton, showMask, closeOnClickMask, openHandler, closeHandler);
        }

        /// <summary>
        /// 显示抽屉
        /// </summary>
        /// <param name="identifier">容器标识</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="placement">方向</param>
        /// <param name="drawerSize">尺寸</param>
        /// <param name="showCloseButton">显示关闭按钮</param>
        /// <param name="showMask">显示遮罩</param>
        /// <param name="closeOnClickMask">点击遮罩关闭</param>
        /// <param name="openHandler">打开前回调</param>
        /// <param name="closeHandler">关闭后回调</param>
        /// <returns>关闭参数</returns>
        public static Task<object> Show(
            string identifier,
            object content,
            object title = null,
            DrawerPlacement placement = DrawerPlacement.Right,
            double? drawerSize = null,
            bool? showCloseButton = null,
            bool? showMask = null,
            bool? closeOnClickMask = null,
            Action<Drawer> openHandler = null,
            Action<Drawer, object> closeHandler = null)
        {
            if (Containers.TryGetValue(identifier, out var container))
            {
                return ShowInternal(container, content, title, placement, drawerSize, showCloseButton, showMask, closeOnClickMask, openHandler, closeHandler);
            }

            throw new NullReferenceException($"The drawer container Identifier '{identifier}' could not be found");
        }

        /// <summary>
        /// 关闭当前窗口最上层抽屉
        /// </summary>
        /// <param name="parameter">关闭参数</param>
        public static void CloseCurrent(object parameter = null)
        {
            var activedWindow = WindowHelper.GetCurrentWindow() ?? throw new NullReferenceException("Can't find the actived window");
            var container = activedWindow.TryGetChildFromVisualTree<DrawerContainer>(null) ?? throw new NullReferenceException("Can't Find the DrawerContainer");
            Close(container, parameter);
        }

        /// <summary>
        /// 关闭指定容器最上层抽屉
        /// </summary>
        /// <param name="identifier">容器标识</param>
        /// <param name="parameter">关闭参数</param>
        public static void Close(string identifier, object parameter = null)
        {
            if (Containers.TryGetValue(identifier, out var container))
            {
                Close(container, parameter);
                return;
            }

            throw new NullReferenceException($"The drawer container Identifier '{identifier}' could not be found");
        }

        /// <summary>
        /// 关闭指定容器最上层抽屉
        /// </summary>
        /// <param name="container">容器</param>
        /// <param name="parameter">关闭参数</param>
        public static void Close(DrawerContainer container, object parameter = null)
        {
            container.Dispatcher.VerifyAccess();
            container.Close(parameter);
        }

        /// <summary>
        /// 关闭抽屉
        /// </summary>
        /// <param name="parameter">关闭参数</param>
        public void Close(object parameter = null)
        {
            if (!IsOpen)
            {
                return;
            }

            var args = new DrawerClosingRoutedEventArgs(ClosingEvent, parameter, this);
            RaiseEvent(args);
            CloseParameter = args.Parameter;
            IsOpen = false;
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            mask?.PreviewMouseLeftButtonDown -= Mask_PreviewMouseLeftButtonDown;

            base.OnApplyTemplate();

            mask = GetTemplateChild(MaskPartName) as Border;
            panel = GetTemplateChild(PanelPartName) as Border;
            panelTransition = GetTemplateChild(PanelTransitionPartName) as Transition;

            mask?.PreviewMouseLeftButtonDown += Mask_PreviewMouseLeftButtonDown;

            if (GetTemplateChild(CloseButtonPartName) is Button closeButton)
            {
                closeButton.Click += CloseButton_Click;
            }

            panelTransition.Showed += PanelTransition_Showed;
            panelTransition.Closed += PanelTransition_Closed;
        }

        private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var drawer = (Drawer)d;
            var handler = drawer.BeforeOpenHandler;
            drawer.BeforeOpenHandler = null;
            handler?.Invoke(drawer);
            drawer.Focus();
        }

        private void PanelTransition_Showed(object sender, RoutedEventArgs e)
        {
            RaiseEvent(new RoutedEventArgs(OpenedEvent, this));
            OpenedCommand?.Execute(null);
        }

        private void PanelTransition_Closed(object sender, RoutedEventArgs e)
        {
            var closeHandler = AfterCloseHandler;
            AfterCloseHandler = null;
            RaiseEvent(new DrawerResultRoutedEventArgs(ClosedEvent, CloseParameter, this));
            ClosedCommand?.Execute(CloseParameter);
            closeHandler?.Invoke(this, CloseParameter);
            CloseTaskCompletionSource?.TrySetResult(CloseParameter);
        }


        /// <inheritdoc/>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && IsOpen && IsEscKeyToClose)
            {
                e.Handled = true;
                Close();
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        private static void OnCloseCommand(object sender, ExecutedRoutedEventArgs e)
        {
            if (sender is Drawer drawer)
            {
                drawer.Close(e.Parameter);
            }
        }

        private static Task<object> ShowInternal(
            DrawerContainer container,
            object content,
            object title,
            DrawerPlacement placement,
            double? drawerSize,
            bool? showCloseButton,
            bool? showMask,
            bool? closeOnClickMask,
            Action<Drawer> openHandler,
            Action<Drawer, object> closeHandler)
        {
            container.Dispatcher.VerifyAccess();
            var drawer = new Drawer
            {
                Content = content,
                Placement = placement,
                BeforeOpenHandler = openHandler,
                AfterCloseHandler = closeHandler,
            };

            if (title != null)
            {
                drawer.Title = title;
            }

            if (drawerSize != null)
            {
                drawer.DrawerSize = drawerSize.Value;
            }

            if (showCloseButton != null)
            {
                drawer.IsShowCloseButton = showCloseButton.Value;
            }

            if (showMask != null)
            {
                drawer.IsShowMask = showMask.Value;
            }

            if (closeOnClickMask != null)
            {
                drawer.CloseOnClickMask = closeOnClickMask.Value;
            }

            drawer.CloseTaskCompletionSource = new TaskCompletionSource<object>();
            container.Add(drawer);
            drawer.IsOpen = true;
            return drawer.CloseTaskCompletionSource.Task;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Mask_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!CloseOnClickMask || !IsOpen || !ReferenceEquals(e.OriginalSource, mask))
            {
                return;
            }

            e.Handled = true;
            Close();
        }
    }

    /// <summary>
    /// 抽屉结果路由参数
    /// </summary>
    public class DrawerResultRoutedEventArgs(RoutedEvent routedEvent, object result, Drawer drawer) : RoutedEventArgs(routedEvent)
    {
        /// <summary>
        /// 结果
        /// </summary>
        public object Result { get; set; } = result;

        /// <summary>
        /// 抽屉
        /// </summary>
        public Drawer Drawer { get; set; } = drawer;
    }

    /// <summary>
    /// 抽屉关闭中路由参数
    /// </summary>
    public class DrawerClosingRoutedEventArgs(RoutedEvent routedEvent, object parameter, Drawer drawer) : RoutedEventArgs(routedEvent)
    {
        /// <summary>
        /// 关闭参数
        /// </summary>
        public object Parameter { get; set; } = parameter;

        /// <summary>
        /// 抽屉
        /// </summary>
        public Drawer Drawer { get; set; } = drawer;
    }

    /// <summary>
    /// 抽屉结果路由事件处理
    /// </summary>
    /// <param name="sender">发送者</param>
    /// <param name="e">参数</param>
    public delegate void DrawerResultRoutedEventHandler(object sender, DrawerResultRoutedEventArgs e);

    /// <summary>
    /// 抽屉关闭中路由事件处理
    /// </summary>
    /// <param name="sender">发送者</param>
    /// <param name="e">参数</param>
    public delegate void DrawerClosingRoutedEventHandler(object sender, DrawerClosingRoutedEventArgs e);
}
