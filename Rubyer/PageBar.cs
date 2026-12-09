using Rubyer.Commons;
using Rubyer.Commons.KnownBoxes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Rubyer
{
    /// <summary>
    /// 页码条
    /// </summary>
    [TemplatePart(Name = PageSizeComboBoxPartName, Type = typeof(ComboBox))]
    public class PageBar : Control
    {
        /// <summary>
        /// 每页数量下拉框模板部件名称
        /// </summary>
        public const string PageSizeComboBoxPartName = "PART_PageSizeComboBox";

        private ComboBox pageSizeComboBox;
        private bool isUpdatingPageSizeComboBox;
        private bool isArrowKeyNavigating;

        static PageBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PageBar), new FrameworkPropertyMetadata(typeof(PageBar)));
        }

        #region 命令

        /// <summary>
        /// 每页数量改变命令
        /// </summary>
        public static readonly DependencyProperty PageSizeChangedCommandProperty =
            DependencyProperty.Register("PageSizeChangedCommand", typeof(ICommand), typeof(PageBar), new PropertyMetadata(default(ICommand)));

        /// <summary>
        /// 每页数量改变命令
        /// </summary>
        public ICommand PageSizeChangedCommand
        {
            get { return (ICommand)GetValue(PageSizeChangedCommandProperty); }
            set { SetValue(PageSizeChangedCommandProperty, value); }
        }

        /// <summary>
        /// 当前页改变命令
        /// </summary>
        public static readonly DependencyProperty PageIndexChangedCommandProperty =
            DependencyProperty.Register("PageIndexChangedCommand", typeof(ICommand), typeof(PageBar), new PropertyMetadata(default(ICommand)));

        /// <summary>
        /// 当前页改变命令
        /// </summary>
        public ICommand PageIndexChangedCommand
        {
            get { return (ICommand)GetValue(PageIndexChangedCommandProperty); }
            set { SetValue(PageIndexChangedCommandProperty, value); }
        }

        #endregion 命令

        #region 事件

        /// <summary>
        /// 每页数量改变事件
        /// </summary>
        public static readonly RoutedEvent PageSizeChangedEvent =
            EventManager.RegisterRoutedEvent("PageSizeChanged", RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<int>), typeof(PageBar));

        /// <summary>
        /// 每页数量改变事件
        /// </summary>
        public event RoutedPropertyChangedEventHandler<int> PageSizeChanged
        {
            add { AddHandler(PageSizeChangedEvent, value); }
            remove { RemoveHandler(PageSizeChangedEvent, value); }
        }

        /// <summary>
        /// 当前页改变事件
        /// </summary>
        public static readonly RoutedEvent PageIndexChangedEvent =
            EventManager.RegisterRoutedEvent("PageIndexChanged", RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<int>), typeof(PageBar));

        /// <summary>
        /// 当前页改变事件
        /// </summary>
        public event RoutedPropertyChangedEventHandler<int> PageIndexChanged
        {
            add { AddHandler(PageIndexChangedEvent, value); }
            remove { RemoveHandler(PageIndexChangedEvent, value); }
        }

        #endregion 事件

        #region 依赖属性

        /// <summary>
        /// 未选中颜色
        /// </summary>
        public static readonly DependencyProperty UnselectedBrushProperty =
            DependencyProperty.Register("UnselectedBrush", typeof(Brush), typeof(PageBar), new PropertyMetadata(default(Brush)));

        /// <summary>
        /// 未选中颜色
        /// </summary>
        public Brush UnselectedBrush
        {
            get { return (Brush)GetValue(UnselectedBrushProperty); }
            set { SetValue(UnselectedBrushProperty, value); }
        }

        /// <summary>
        /// 选中颜色
        /// </summary>
        public static readonly DependencyProperty SelectedBrushProperty =
            DependencyProperty.Register("SelectedBrush", typeof(Brush), typeof(PageBar), new PropertyMetadata(default(Brush)));

        /// <summary>
        /// 选中颜色
        /// </summary>
        public Brush SelectedBrush
        {
            get { return (Brush)GetValue(SelectedBrushProperty); }
            set { SetValue(SelectedBrushProperty, value); }
        }

        /// <summary>
        /// 当前前景色
        /// </summary>
        public static readonly DependencyProperty SelectedForegroundProperty =
            DependencyProperty.Register("SelectedForeground", typeof(Brush), typeof(PageBar), new PropertyMetadata(default(Brush)));

        /// <summary>
        /// 当前前景色
        /// </summary>
        public Brush SelectedForeground
        {
            get { return (Brush)GetValue(SelectedForegroundProperty); }
            set { SetValue(SelectedForegroundProperty, value); }
        }

        /// <summary>
        /// 页码信息
        /// </summary>
        internal static readonly DependencyProperty PageItemInfosProperty =
            DependencyProperty.Register("PageItemInfos", typeof(ObservableCollection<PageItemInfo>), typeof(PageBar), new PropertyMetadata(null));

        /// <summary>
        /// 页码信息
        /// </summary>
        internal ObservableCollection<PageItemInfo> PageItemInfos
        {
            get { return (ObservableCollection<PageItemInfo>)GetValue(PageItemInfosProperty); }
            set { SetValue(PageItemInfosProperty, value); }
        }

        /// <summary>
        /// 每页数量
        /// </summary>
        public static readonly DependencyProperty PageSizeProperty =
            DependencyProperty.Register("PageSize", typeof(int), typeof(PageBar), new FrameworkPropertyMetadata(default(int), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnPageSizeChanged)));

        private static void OnPageSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PageBar pageBar = (PageBar)d;
            if (pageBar.IsInitialized && CheckPageSize(pageBar))
            {
                return;
            }

            pageBar.SyncPageSizeComboBox();
            pageBar.PageIndex = 1;
            pageBar.ReFreshPageBar();

            int oldValue = (int)e.OldValue;
            int newValue = (int)e.NewValue;
            RoutedPropertyChangedEventArgs<int> args = new RoutedPropertyChangedEventArgs<int>(oldValue, newValue);
            args.RoutedEvent = PageBar.PageSizeChangedEvent;
            pageBar.RaiseEvent(args);
            pageBar.PageSizeChangedCommand?.Execute(newValue);
        }

        private static bool CheckPageSize(PageBar pageBar)
        {
            if (pageBar == null)
            {
                return false;
            }

            var collection = pageBar.PageSizeCollection;
            if (pageBar.IsPageSizeEditable)
            {
                if (pageBar.PageSize <= 0)
                {
                    int fallback = collection?.FirstOrDefault(x => x > 0) ?? 0;
                    if (fallback > 0 && pageBar.PageSize != fallback)
                    {
                        pageBar.SetCurrentValue(PageSizeProperty, fallback);
                        return true;
                    }
                }

                return false;
            }

            if (collection != null && !collection.Contains(pageBar.PageSize))
            {
                int fallback = collection.FirstOrDefault();
                if (pageBar.PageSize != fallback)
                {
                    pageBar.SetCurrentValue(PageSizeProperty, fallback);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 每页数量
        /// </summary>
        public int PageSize
        {
            get { return (int)GetValue(PageSizeProperty); }
            set { SetValue(PageSizeProperty, value); }
        }

        /// <summary>
        /// 每页数量是否可编辑
        /// </summary>
        public static readonly DependencyProperty IsPageSizeEditableProperty =
            DependencyProperty.Register(nameof(IsPageSizeEditable), typeof(bool), typeof(PageBar), new PropertyMetadata(BooleanBoxes.FalseBox, OnIsPageSizeEditableChanged));

        private static void OnIsPageSizeEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PageBar pageBar = (PageBar)d;
            if (pageBar.IsInitialized)
            {
                CheckPageSize(pageBar);
            }
        }

        /// <summary>
        /// 每页数量是否可编辑
        /// </summary>
        public bool IsPageSizeEditable
        {
            get { return (bool)GetValue(IsPageSizeEditableProperty); }
            set { SetValue(IsPageSizeEditableProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 每页数量集合
        /// </summary>
        public static readonly DependencyProperty PageSizeCollectionProperty = DependencyProperty.Register(
            "PageSizeCollection",
            typeof(IEnumerable<int>),
            typeof(PageBar),
            new FrameworkPropertyMetadata(Enumerable.Range(1, 4).Select(x => x * 5), FrameworkPropertyMetadataOptions.AffectsParentMeasure, OnPageSizeCollectionChanged));

        private static void OnPageSizeCollectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PageBar pageBar = (PageBar)d;
            if (pageBar.IsInitialized)
            {
                CheckPageSize(pageBar);
            }
        }

        /// <summary>
        /// 每页数量集合
        /// </summary>
        [TypeConverter(typeof(PageSizeCollectionConverter))]
        public IEnumerable<int> PageSizeCollection
        {
            get { return (IEnumerable<int>)GetValue(PageSizeCollectionProperty); }
            set { SetValue(PageSizeCollectionProperty, value); }
        }

        /// <summary>
        /// 当前页
        /// </summary>
        public static readonly DependencyProperty PageIndexProperty =
            DependencyProperty.Register("PageIndex", typeof(int), typeof(PageBar), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnPageIndexChanged)));

        private static void OnPageIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PageBar pageBar = (PageBar)d;
            pageBar.ReFreshPageBar();

            int oldValue = (int)e.OldValue;
            int newValue = (int)e.NewValue;
            RoutedPropertyChangedEventArgs<int> args = new RoutedPropertyChangedEventArgs<int>(oldValue, newValue);
            args.RoutedEvent = PageBar.PageIndexChangedEvent;
            pageBar.RaiseEvent(args);
            pageBar.PageIndexChangedCommand?.Execute(newValue);
        }

        /// <summary>
        /// 当前页
        /// </summary>
        public int PageIndex
        {
            get { return (int)GetValue(PageIndexProperty); }
            set { SetValue(PageIndexProperty, value); }
        }

        /// <summary>
        /// 总数量
        /// </summary>
        public static readonly DependencyProperty TotalProperty =
            DependencyProperty.Register("Total", typeof(int), typeof(PageBar), new FrameworkPropertyMetadata(default(int), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnTotalChanged)));

        private static void OnTotalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PageBar pageBar = (PageBar)d;
            pageBar.ReFreshPageBar();
        }

        /// <summary>
        /// 总数量
        /// </summary>
        public int Total
        {
            get { return (int)GetValue(TotalProperty); }
            set { SetValue(TotalProperty, value); }
        }

        /// <summary>
        /// 是否显示总数量
        /// </summary>
        public static readonly DependencyProperty IsShowTotalProperty =
            DependencyProperty.Register("IsShowTotal", typeof(bool), typeof(PageBar), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否显示总数量
        /// </summary>
        public bool IsShowTotal
        {
            get { return (bool)GetValue(IsShowTotalProperty); }
            set { SetValue(IsShowTotalProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否显示每页数量
        /// </summary>
        public static readonly DependencyProperty IsShowPageSizeProperty =
            DependencyProperty.Register("IsShowPageSize", typeof(bool), typeof(PageBar), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否显示每页数量
        /// </summary>
        public bool IsShowPageSize
        {
            get { return (bool)GetValue(IsShowPageSizeProperty); }
            set { SetValue(IsShowPageSizeProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 子项停靠方向
        /// </summary>
        public static readonly DependencyProperty ItemsDockProperty =
            DependencyProperty.Register("ItemsDock", typeof(Dock), typeof(PageBar), new PropertyMetadata(Dock.Right));

        /// <summary>
        /// 子项停靠方向
        /// </summary>
        public Dock ItemsDock
        {
            get { return (Dock)GetValue(ItemsDockProperty); }
            set { SetValue(ItemsDockProperty, value); }
        }

        /// <summary>
        /// 子项内边距
        /// </summary>
        public static readonly DependencyProperty ItemsPaddingProperty =
            DependencyProperty.Register("ItemsPadding", typeof(Thickness), typeof(PageBar), new PropertyMetadata(default(Thickness)));

        /// <summary>
        /// 子项内边距
        /// </summary>
        public Thickness ItemsPadding
        {
            get { return (Thickness)GetValue(ItemsPaddingProperty); }
            set { SetValue(ItemsPaddingProperty, value); }
        }

        /// <summary>
        /// 是否圆角
        /// </summary>
        public static readonly DependencyProperty IsRoundProperty =
            DependencyProperty.Register("IsRound", typeof(bool), typeof(PageBar), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否圆角
        /// </summary>
        public bool IsRound
        {
            get { return (bool)GetValue(IsRoundProperty); }
            set { SetValue(IsRoundProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 页码按钮样式
        /// </summary>
        public static readonly DependencyProperty PageButtonStyleProperty = DependencyProperty.Register(
            nameof(PageButtonStyle), typeof(Style), typeof(PageBar), new PropertyMetadata(null));

        /// <summary>
        /// 页码按钮样式
        /// </summary>
        public Style PageButtonStyle
        {
            get => (Style)this.GetValue(PageButtonStyleProperty);
            set => this.SetValue(PageButtonStyleProperty, value);
        }

        #endregion 依赖属性

        #region 方法

        public PageBar()
        {
            PageItemInfos = [];
        }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);

            if (PageSize != default(int) || ReadLocalValue(PageSizeCollectionProperty) != DependencyProperty.UnsetValue)
            {
                CheckPageSize(this);
            }

            SyncPageSizeComboBox();
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == PageSizeCollectionProperty || e.Property == IsPageSizeEditableProperty)
            {
                SyncPageSizeComboBox();
            }
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));

            if (pageSizeComboBox != null)
            {
                pageSizeComboBox.SelectionChanged -= OnPageSizeComboBoxSelectionChanged;
                pageSizeComboBox.PreviewTextInput -= OnPageSizeComboBoxPreviewTextInput;
                pageSizeComboBox.PreviewKeyDown -= OnPageSizeComboBoxPreviewKeyDown;
                pageSizeComboBox.RemoveHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnPageSizeComboBoxKeyDown));
                pageSizeComboBox.GotKeyboardFocus -= OnPageSizeComboBoxGotKeyboardFocus;
                pageSizeComboBox.LostKeyboardFocus -= OnPageSizeComboBoxLostKeyboardFocus;
                pageSizeComboBox.DropDownClosed -= OnPageSizeComboBoxDropDownClosed;
                pageSizeComboBox.Loaded -= OnPageSizeComboBoxLoaded;
                DataObject.RemovePastingHandler(pageSizeComboBox, OnPageSizeComboBoxPasting);
            }

            pageSizeComboBox = GetTemplateChild(PageSizeComboBoxPartName) as ComboBox;

            if (pageSizeComboBox != null)
            {
                pageSizeComboBox.SelectionChanged += OnPageSizeComboBoxSelectionChanged;
                pageSizeComboBox.PreviewTextInput += OnPageSizeComboBoxPreviewTextInput;
                pageSizeComboBox.PreviewKeyDown += OnPageSizeComboBoxPreviewKeyDown;
                pageSizeComboBox.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnPageSizeComboBoxKeyDown), true);
                pageSizeComboBox.GotKeyboardFocus += OnPageSizeComboBoxGotKeyboardFocus;
                pageSizeComboBox.LostKeyboardFocus += OnPageSizeComboBoxLostKeyboardFocus;
                pageSizeComboBox.DropDownClosed += OnPageSizeComboBoxDropDownClosed;
                pageSizeComboBox.Loaded += OnPageSizeComboBoxLoaded;
                DataObject.AddPastingHandler(pageSizeComboBox, OnPageSizeComboBoxPasting);
            }

            SyncPageSizeComboBox();
        }

        private void SyncPageSizeComboBox()
        {
            if (pageSizeComboBox == null)
            {
                return;
            }

            isUpdatingPageSizeComboBox = true;
            try
            {
                if (PageSizeCollection != null && PageSizeCollection.Contains(PageSize))
                {
                    pageSizeComboBox.SelectedItem = PageSize;
                    if (IsPageSizeEditable)
                    {
                        pageSizeComboBox.Text = PageSize.ToString();
                    }
                }
                else if (IsPageSizeEditable)
                {
                    pageSizeComboBox.SelectedItem = null;
                    pageSizeComboBox.Text = PageSize > 0 ? PageSize.ToString() : string.Empty;
                }
                else
                {
                    pageSizeComboBox.SelectedItem = null;
                }
            }
            finally
            {
                isUpdatingPageSizeComboBox = false;
            }
        }

        private void CommitPageSizeText()
        {
            if (pageSizeComboBox == null || !IsPageSizeEditable)
            {
                return;
            }

            string text = pageSizeComboBox.Text?.Trim();
            if (int.TryParse(text, out int newPageSize) && newPageSize > 0)
            {
                if (PageSize != newPageSize)
                {
                    SetCurrentValue(PageSizeProperty, newPageSize);
                }
                else
                {
                    SyncPageSizeComboBox();
                }
            }
            else
            {
                SyncPageSizeComboBox();
            }
        }

        private void OnPageSizeComboBoxLoaded(object sender, RoutedEventArgs e)
        {
            SyncPageSizeComboBox();
        }

        private void OnPageSizeComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingPageSizeComboBox || pageSizeComboBox == null)
            {
                return;
            }

            if (IsPageSizeEditable && !pageSizeComboBox.IsDropDownOpen && !isArrowKeyNavigating)
            {
                return;
            }

            if (pageSizeComboBox.SelectedItem is int selectedSize && selectedSize > 0)
            {
                if (PageSize != selectedSize)
                {
                    SetCurrentValue(PageSizeProperty, selectedSize);
                }
                else
                {
                    SyncPageSizeComboBox();
                }
            }
        }

        private void OnPageSizeComboBoxPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (!IsPageSizeEditable)
            {
                return;
            }

            e.Handled = string.IsNullOrEmpty(e.Text) || !e.Text.All(c => c >= '0' && c <= '9');
        }

        private void OnPageSizeComboBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!IsPageSizeEditable)
            {
                return;
            }

            if (e.Key == Key.Space)
            {
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Up || e.Key == Key.Down)
            {
                isArrowKeyNavigating = true;
                return;
            }

            if (e.Key == Key.Enter && !pageSizeComboBox.IsDropDownOpen)
            {
                CommitPageSizeText();
                if (e.OriginalSource is TextBox textBox)
                {
                    textBox.SelectAll();
                }

                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape && !pageSizeComboBox.IsDropDownOpen)
            {
                SyncPageSizeComboBox();
                e.Handled = true;
            }
        }

        private void OnPageSizeComboBoxKeyDown(object sender, KeyEventArgs e)
        {
            isArrowKeyNavigating = false;
        }

        private void OnPageSizeComboBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (IsPageSizeEditable && e.NewFocus is TextBox textBox)
            {
                InputMethod.SetIsInputMethodEnabled(textBox, false);
            }
        }

        private void OnPageSizeComboBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (IsPageSizeEditable && pageSizeComboBox != null && !pageSizeComboBox.IsKeyboardFocusWithin && !pageSizeComboBox.IsDropDownOpen)
            {
                CommitPageSizeText();
            }
        }

        private void OnPageSizeComboBoxDropDownClosed(object sender, EventArgs e)
        {
            if (IsPageSizeEditable && pageSizeComboBox != null && !pageSizeComboBox.IsKeyboardFocusWithin)
            {
                CommitPageSizeText();
            }
        }

        private void OnPageSizeComboBoxPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!IsPageSizeEditable)
            {
                return;
            }

            string text = null;
            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                text = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            }
            else if (e.DataObject.GetDataPresent(DataFormats.Text))
            {
                text = e.DataObject.GetData(DataFormats.Text) as string;
            }

            text = text?.Trim();
            if (string.IsNullOrEmpty(text) || !text.All(c => c >= '0' && c <= '9'))
            {
                e.CancelCommand();
            }
        }

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            if (sender.Equals(this) && e.OriginalSource is FrameworkElement element && element.DataContext is PageItemInfo info)
            {
                PageIndex = info.Value;
            }
        }

        // 刷新页码条
        private void ReFreshPageBar()
        {
            PageItemInfos.Clear();

            if (PageSize <= 0 || Total <= 0)
            {
                return;
            }

            int pageCount = (int)Math.Ceiling(Total / (PageSize * 1.0));    // 总共多少页

            PageItemInfos.Add(new PageItemInfo
            {
                Text = "<",
                ToolTip = ResourceManager.TryGetResource("I18N_PageBar_PreviousPage").ToString(),
                Value = PageIndex - 1,
                IsEnabled = PageIndex != 1 && pageCount != 1,
            });

            PageItemInfos.Add(new PageItemInfo
            {
                Text = "1",
                Value = 1,
                IsEnabled = true,
            });

            int begin = PageIndex >= 6 ? PageIndex - 3 : 2;                         // index 大于等于 6 页就从 index-3 开始，否则 2 开始
            int end = PageIndex + 3 >= pageCount ? pageCount - 1 : PageIndex + 3;   // index+3 大于 total 就 total-1 结束，否则 index + 3

            // 补够按键数量
            if (end - begin < 6)
            {
                if (PageIndex - begin < 3)
                {
                    end += 3 - (PageIndex - begin);
                    end = end > pageCount - 1 ? pageCount - 1 : end;
                }
                else if (end - PageIndex < 3)
                {
                    begin -= 3 - (end - PageIndex);
                    begin = begin < 2 ? 2 : begin;
                }
            }

            for (int i = begin; i <= end; i++)
            {
                var model = new PageItemInfo
                {
                    Value = i,
                    Text = i.ToString(),
                    IsEnabled = true,
                };

                if (pageCount > 9)
                {
                    if (i == begin && PageIndex - begin >= 3 && PageIndex > 5)
                    {
                        model.Value = PageIndex - 5;
                        model.Text = "...";
                        model.ToolTip = ResourceManager.TryGetResource("I18N_PageBar_Forward5Pages").ToString();
                    }
                    else if (i == end && end - PageIndex >= 3 && pageCount - PageIndex >= 5)
                    {
                        model.Value = PageIndex + 5;
                        model.Text = "...";
                        model.ToolTip = ResourceManager.TryGetResource("I18N_PageBar_Backwards5Pages").ToString();
                    }
                }

                PageItemInfos.Add(model);
            }

            // 最后一页
            if (pageCount > 1)
            {
                PageItemInfos.Add(new PageItemInfo
                {
                    Text = pageCount.ToString(),
                    Value = pageCount,
                    IsEnabled = true,
                });
            }

            // 下一页
            PageItemInfos.Add(new PageItemInfo
            {
                Text = ">",
                ToolTip = ResourceManager.TryGetResource("I18N_PageBar_NextPage").ToString(),
                Value = PageIndex + 1,
                IsEnabled = PageIndex != pageCount && pageCount != 1,
            });
        }

        #endregion 方法
    }

    /// <summary>
    /// 页码项
    /// </summary>
    public class PageItemInfo
    {
        /// <summary>
        /// 页码值
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// 显示文本
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// 提示
        /// </summary>
        public string ToolTip { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}