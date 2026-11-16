using Rubyer.Commons.KnownBoxes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Rubyer
{
    /// <summary>
    /// 消息框容器
    /// </summary>
    [TemplatePart(Name = TransitionPartName, Type = typeof(Transition))]
    [TemplatePart(Name = RootGridName, Type = typeof(Grid))]
    [TemplatePart(Name = ContentPresenterName, Type = typeof(ContentPresenter))]
    public class MessageBoxContainer : ContentControl
    {
        const string TransitionPartName = "Path_Transition";
        const string RootGridName = "PART_RootGrid";
        private const string ContentPresenterName = "PART_ContentPresenter";

        private Grid rootGrid;
        private ContentPresenter contentPresenter;

        static MessageBoxContainer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(MessageBoxContainer), new FrameworkPropertyMetadata(typeof(MessageBoxContainer)));
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            if (contentPresenter != null)
            {
                contentPresenter.PreviewGotKeyboardFocus -= ContentPresenter_PreviewGotKeyboardFocus;
            }

            base.OnApplyTemplate();

            if (GetTemplateChild(TransitionPartName) is Transition transition)
            {
                transition.Showed += (sender, e) => IsClosed = false;
                transition.Closed += (sender, e) => IsClosed = true;
            }

            rootGrid = (Grid)GetTemplateChild(RootGridName);
            contentPresenter = GetTemplateChild(ContentPresenterName) as ContentPresenter;
            if (contentPresenter != null)
            {
                contentPresenter.PreviewGotKeyboardFocus += ContentPresenter_PreviewGotKeyboardFocus;
            }
        }

        /// <summary>
        /// 标识
        /// </summary>
        public static readonly DependencyProperty IdentifierProperty =
            DependencyProperty.Register("Identifier", typeof(string), typeof(MessageBoxContainer), new PropertyMetadata(default(string), OnIdentifierChanged));

        /// <summary>
        /// 标识
        /// </summary>
        public string Identifier
        {
            get { return (string)GetValue(IdentifierProperty); }
            set { SetValue(IdentifierProperty, value); }
        }

        private void ContentPresenter_PreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (IsShow)
            {
                e.Handled = true;
            }
        }

        private static void OnIdentifierChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MessageBoxContainer container)
            {
                string identify = e.NewValue.ToString();
                MessageBoxR.UpdateContainer(container, identify);
            }
        }

        /// <summary>
        /// 遮罩背景色
        /// </summary>
        public static readonly DependencyProperty MaskBackgroundProperty = DependencyProperty.Register(
            "MaskBackground", typeof(Brush), typeof(MessageBoxContainer), new PropertyMetadata(default(Brush)));

        /// <summary>
        ///  遮罩背景色
        /// </summary>
        public Brush MaskBackground
        {
            get { return (Brush)GetValue(MaskBackgroundProperty); }
            set { SetValue(MaskBackgroundProperty, value); }
        }

        /// <summary>
        /// 是否显示
        /// </summary>
        public static readonly DependencyProperty IsShowProperty =
           DependencyProperty.Register("IsShow", typeof(bool), typeof(MessageBoxContainer), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否显示
        /// </summary>
        public bool IsShow
        {
            get { return (bool)GetValue(IsShowProperty); }
            set { SetValue(IsShowProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 是否关闭后
        /// </summary>
        public static readonly DependencyProperty IsClosedProperty =
           DependencyProperty.Register("IsClosed", typeof(bool), typeof(MessageBoxContainer), new PropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// 是否关闭后
        /// </summary>
        public bool IsClosed
        {
            get { return (bool)GetValue(IsClosedProperty); }
            set { SetValue(IsClosedProperty, BooleanBoxes.Box(value)); }
        }

        /// <summary>
        /// 添加消息框卡片
        /// </summary>
        /// <param name="card">消息框卡片</param>
        public void AddCard(MessageBoxCard card)
        {
            card.Loaded += Card_Loaded;
            card.Closed += Card_Closed;
            rootGrid.Children.Add(card);
            IsShow = true;
        }

        private void Card_Loaded(object sender, RoutedEventArgs e)
        {
            var card = (MessageBoxCard)sender;
            card.Loaded -= Card_Loaded;
            if (GetTopCard() == card)
            {
                card.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }
        }

        private void Card_Closed(object sender, RoutedEventArgs e)
        {
            var card = (MessageBoxCard)sender;
            var wasTopCard = GetTopCard() == card;
            card.Loaded -= Card_Loaded;
            card.Closed -= Card_Closed;
            rootGrid.Children.Remove(card);
            if (rootGrid.Children.Count == 0)
            {
                IsShow = false;
            }
            else if (wasTopCard)
            {
                GetTopCard()?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }
        }

        private MessageBoxCard GetTopCard()
        {
            var count = rootGrid.Children.Count;
            return count == 0 ? null : rootGrid.Children[count - 1] as MessageBoxCard;
        }
    }
}
