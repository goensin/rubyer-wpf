using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Rubyer
{
    /// <summary>
    /// Panel 帮助类
    /// </summary>
    public class PanelHelper
    {
        /// <summary>
        /// 间距
        /// </summary>
        public static readonly DependencyProperty SpacingProperty = DependencyProperty.RegisterAttached(
            "Spacing", typeof(double), typeof(PanelHelper), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnSpacingChanged));

        private static readonly DependencyProperty SpacingControllerProperty = DependencyProperty.RegisterAttached(
            "SpacingController", typeof(SpacingController), typeof(PanelHelper), new PropertyMetadata(null));

        /// <summary>
        /// 获取间距
        /// </summary>
        public static double GetSpacing(DependencyObject obj)
        {
            return (double)obj.GetValue(SpacingProperty);
        }

        /// <summary>
        /// 设置间距
        /// </summary>
        public static void SetSpacing(DependencyObject obj, double value)
        {
            obj.SetValue(SpacingProperty, value);
        }

        private static bool IsSupportedPanel(Panel panel)
        {
            return panel is StackPanel or Grid or DockPanel or WrapPanel or UniformGrid;
        }

        private static double GetEffectiveSpacing(Panel panel)
        {
            double value = GetSpacing(panel);
            return double.IsNaN(value) || double.IsInfinity(value) ? 0d : value;
        }

        private static void OnSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Panel panel || !IsSupportedPanel(panel))
            {
                return;
            }

            double newValue = (double)e.NewValue;
            bool isInactive = double.IsNaN(newValue) || double.IsInfinity(newValue) || newValue == 0d;
            SpacingController controller = (SpacingController)panel.GetValue(SpacingControllerProperty);

            if (isInactive)
            {
                if (controller != null)
                {
                    if (panel.IsLoaded)
                    {
                        controller.ClearSpacing();
                    }

                    controller.Detach();
                    panel.ClearValue(SpacingControllerProperty);
                }

                return;
            }

            if (controller == null)
            {
                controller = new SpacingController(panel);
                panel.SetValue(SpacingControllerProperty, controller);
            }

            controller.OnSpacingChanged();
        }

        private static bool SetPanelChildrenSpacing(Panel panel, double spacing, ref List<ElementPoint> uniformGridBuffer)
        {
            switch (panel)
            {
                case StackPanel stackPanel:
                    return SetStackPanelSpacing(stackPanel, spacing);

                case Grid grid:
                    return SetGridSpacing(grid, spacing);

                case DockPanel dockPanel:
                    return SetDockPanelSpacing(dockPanel, spacing);

                case WrapPanel wrapPanel:
                    return SetWrapPanelSpacing(wrapPanel, spacing);

                case UniformGrid uniformGrid:
                    return SetUniformGridSpacing(uniformGrid, spacing, ref uniformGridBuffer);

                default:
                    return false;
            }
        }

        private static bool SetMarginIfChanged(FrameworkElement element, Thickness target)
        {
            if (element.Margin != target)
            {
                element.Margin = target;
                return true;
            }

            return false;
        }

        private static Thickness CreateSpacingThickness(SpacingType horizontalType, SpacingType verticalType, double spacing, bool isHalf = true)
        {
            double margin = isHalf ? spacing / 2 : spacing;

            double left = horizontalType is SpacingType.Start or SpacingType.All ? margin : 0d;
            double right = horizontalType is SpacingType.End or SpacingType.All ? margin : 0d;
            double top = verticalType is SpacingType.Start or SpacingType.All ? margin : 0d;
            double bottom = verticalType is SpacingType.End or SpacingType.All ? margin : 0d;

            return new Thickness(left, top, right, bottom);
        }

        // StackPanel
        private static bool SetStackPanelSpacing(StackPanel stackPanel, double spacing)
        {
            UIElementCollection children = stackPanel.Children;
            int count = children.Count;
            int firstVisible = -1;
            int lastVisible = -1;

            for (int i = 0; i < count; i++)
            {
                if (children[i] is FrameworkElement fe && fe.Visibility != Visibility.Collapsed)
                {
                    if (firstVisible < 0)
                    {
                        firstVisible = i;
                    }

                    lastVisible = i;
                }
            }

            if (firstVisible < 0)
            {
                return false;
            }

            bool isHorizontal = stackPanel.Orientation == Orientation.Horizontal;
            bool changed = false;

            for (int i = firstVisible; i <= lastVisible; i++)
            {
                if (children[i] is not FrameworkElement element || element.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                SpacingType type;
                if (firstVisible == lastVisible)
                {
                    type = SpacingType.No;
                }
                else if (i == firstVisible)
                {
                    type = SpacingType.End;
                }
                else if (i == lastVisible)
                {
                    type = SpacingType.Start;
                }
                else
                {
                    type = SpacingType.All;
                }

                Thickness target = isHorizontal
                    ? CreateSpacingThickness(type, SpacingType.No, spacing)
                    : CreateSpacingThickness(SpacingType.No, type, spacing);

                changed |= SetMarginIfChanged(element, target);
            }

            return changed;
        }

        // Grid
        private static bool SetGridSpacing(Grid grid, double spacing)
        {
            UIElementCollection children = grid.Children;
            int count = children.Count;
            int gridColumns = grid.ColumnDefinitions.Count;
            int gridRows = grid.RowDefinitions.Count;
            bool changed = false;

            for (int i = 0; i < count; i++)
            {
                if (children[i] is not FrameworkElement element || element.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                // 水平间距
                int column = Grid.GetColumn(element);
                int columnSpan = Grid.GetColumnSpan(element);
                SpacingType horizontalType;
                if (gridColumns == 0 || (column == 0 && column + columnSpan >= gridColumns))
                {
                    horizontalType = SpacingType.No;
                }
                else if (column == 0)
                {
                    horizontalType = SpacingType.End;
                }
                else if (column + columnSpan >= gridColumns)
                {
                    horizontalType = SpacingType.Start;
                }
                else
                {
                    horizontalType = SpacingType.All;
                }

                // 垂直间距
                int row = Grid.GetRow(element);
                int rowSpan = Grid.GetRowSpan(element);
                SpacingType verticalType;
                if (gridRows == 0 || (row == 0 && row + rowSpan >= gridRows))
                {
                    verticalType = SpacingType.No;
                }
                else if (row == 0)
                {
                    verticalType = SpacingType.End;
                }
                else if (row + rowSpan >= gridRows)
                {
                    verticalType = SpacingType.Start;
                }
                else
                {
                    verticalType = SpacingType.All;
                }

                Thickness target = CreateSpacingThickness(horizontalType, verticalType, spacing);
                changed |= SetMarginIfChanged(element, target);
            }

            return changed;
        }

        // DockPanel
        private static bool SetDockPanelSpacing(DockPanel dockPanel, double spacing)
        {
            UIElementCollection children = dockPanel.Children;
            int count = children.Count;
            int lastVisible = -1;

            for (int i = count - 1; i >= 0; i--)
            {
                if (children[i] is FrameworkElement fe && fe.Visibility != Visibility.Collapsed)
                {
                    lastVisible = i;
                    break;
                }
            }

            if (lastVisible < 0)
            {
                return false;
            }

            bool changed = false;

            for (int i = 0; i <= lastVisible; i++)
            {
                if (children[i] is not FrameworkElement element || element.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                Thickness target;
                if (i == lastVisible)
                {
                    target = new Thickness(0);
                }
                else
                {
                    Dock dock = DockPanel.GetDock(element);
                    target = dock switch
                    {
                        Dock.Left => new Thickness(0, 0, spacing, 0),
                        Dock.Right => new Thickness(spacing, 0, 0, 0),
                        Dock.Top => new Thickness(0, 0, 0, spacing),
                        Dock.Bottom => new Thickness(0, spacing, 0, 0),
                        _ => new Thickness(0, 0, spacing, 0),
                    };
                }

                changed |= SetMarginIfChanged(element, target);
            }

            return changed;
        }

        // WrapPanel
        private static bool SetWrapPanelSpacing(WrapPanel wrapPanel, double spacing)
        {
            if (wrapPanel.ActualWidth <= 0 || wrapPanel.ActualHeight <= 0)
            {
                return false;
            }

            UIElementCollection children = wrapPanel.Children;
            int count = children.Count;
            bool changed = false;

            for (int i = 0; i < count; i++)
            {
                if (children[i] is not FrameworkElement element
                    || element.Visibility == Visibility.Collapsed
                    || (element.ActualWidth <= 0 && element.ActualHeight <= 0)
                    || !wrapPanel.IsAncestorOf(element))
                {
                    continue;
                }

                Point point = element.TranslatePoint(new Point(), wrapPanel);

                bool isLeft = point.X < element.ActualWidth;
                bool isRight = wrapPanel.ActualWidth - (point.X + element.ActualWidth) < element.ActualWidth;
                SpacingType horizontalType = (isLeft && isRight)
                    ? SpacingType.No
                    : isLeft
                        ? SpacingType.End
                        : isRight
                            ? SpacingType.Start
                            : SpacingType.All;

                bool isTop = point.Y < element.ActualHeight;
                bool isBottom = wrapPanel.ActualHeight - (point.Y + element.ActualHeight) < element.ActualHeight;
                SpacingType verticalType = (isTop && isBottom)
                    ? SpacingType.No
                    : isTop
                        ? SpacingType.End
                        : isBottom
                            ? SpacingType.Start
                            : SpacingType.All;

                Thickness target = CreateSpacingThickness(horizontalType, verticalType, spacing);
                changed |= SetMarginIfChanged(element, target);
            }

            return changed;
        }

        // UniformGrid
        private static bool SetUniformGridSpacing(UniformGrid uniformGrid, double spacing, ref List<ElementPoint> buffer)
        {
            if (buffer == null)
            {
                buffer = new List<ElementPoint>();
            }
            else
            {
                buffer.Clear();
            }

            UIElementCollection children = uniformGrid.Children;
            int count = children.Count;
            double minX = double.PositiveInfinity;
            double maxX = double.NegativeInfinity;
            double minY = double.PositiveInfinity;
            double maxY = double.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                if (children[i] is not FrameworkElement element
                    || element.Visibility == Visibility.Collapsed
                    || !uniformGrid.IsAncestorOf(element))
                {
                    continue;
                }

                Point point = element.TranslatePoint(new Point(), uniformGrid);
                buffer.Add(new ElementPoint(element, point));

                if (point.X < minX) minX = point.X;
                if (point.X > maxX) maxX = point.X;
                if (point.Y < minY) minY = point.Y;
                if (point.Y > maxY) maxY = point.Y;
            }

            if (buffer.Count == 0)
            {
                return false;
            }

            const double Epsilon = 0.01;
            bool changed = false;

            for (int i = 0; i < buffer.Count; i++)
            {
                ElementPoint item = buffer[i];
                Point point = item.Position;

                bool hasLeft = point.X > minX + Epsilon;
                bool hasRight = point.X < maxX - Epsilon;
                SpacingType horizontalType = (hasLeft && hasRight)
                    ? SpacingType.All
                    : hasLeft
                        ? SpacingType.Start
                        : hasRight
                            ? SpacingType.End
                            : SpacingType.No;

                bool hasTop = point.Y > minY + Epsilon;
                bool hasBottom = point.Y < maxY - Epsilon;
                SpacingType verticalType = (hasTop && hasBottom)
                    ? SpacingType.All
                    : hasTop
                        ? SpacingType.Start
                        : hasBottom
                            ? SpacingType.End
                            : SpacingType.No;

                Thickness target = CreateSpacingThickness(horizontalType, verticalType, spacing);
                changed |= SetMarginIfChanged(item.Element, target);
            }

            buffer.Clear();
            return changed;
        }

        private readonly struct ElementPoint
        {
            public ElementPoint(FrameworkElement element, Point position)
            {
                Element = element;
                Position = position;
            }

            public FrameworkElement Element { get; }

            public Point Position { get; }
        }

        private readonly struct LayoutSignature : IEquatable<LayoutSignature>
        {
            public LayoutSignature(int hash, int visibleCount, double spacing, double primaryExtent, double secondaryExtent)
            {
                Hash = hash;
                VisibleCount = visibleCount;
                Spacing = spacing;
                PrimaryExtent = primaryExtent;
                SecondaryExtent = secondaryExtent;
            }

            public int Hash { get; }

            public int VisibleCount { get; }

            public double Spacing { get; }

            public double PrimaryExtent { get; }

            public double SecondaryExtent { get; }

            public bool Equals(LayoutSignature other)
            {
                return Hash == other.Hash
                    && VisibleCount == other.VisibleCount
                    && Spacing.Equals(other.Spacing)
                    && PrimaryExtent.Equals(other.PrimaryExtent)
                    && SecondaryExtent.Equals(other.SecondaryExtent);
            }

            public override bool Equals(object obj)
            {
                return obj is LayoutSignature other && Equals(other);
            }

            public override int GetHashCode()
            {
                return Hash;
            }
        }

        private sealed class SpacingController
        {
            private const int MaxLayoutAdjustments = 4;

            private readonly Panel _panel;
            private bool _isLayoutUpdatedSubscribed;
            private bool _isUpdating;
            private bool _settled;
            private int _adjustmentCount;
            private LayoutSignature _lastFullSignature;
            private LayoutSignature _lastStableSignature;
            private List<ElementPoint> _uniformGridBuffer;

            public SpacingController(Panel panel)
            {
                _panel = panel;
                _panel.Loaded += OnPanelLoaded;
                _panel.Unloaded += OnPanelUnloaded;
                _panel.SizeChanged += OnPanelSizeChanged;

                if (_panel.IsLoaded)
                {
                    AttachLayoutUpdated();
                }
            }

            public void OnSpacingChanged()
            {
                _settled = false;
                _adjustmentCount = 0;

                if (_panel.IsLoaded)
                {
                    AttachLayoutUpdated();
                    UpdateSpacing(force: true);
                }
            }

            public void ClearSpacing()
            {
                if (_isUpdating)
                {
                    return;
                }

                _isUpdating = true;
                try
                {
                    SetPanelChildrenSpacing(_panel, 0d, ref _uniformGridBuffer);
                }
                finally
                {
                    _isUpdating = false;
                }
            }

            public void Detach()
            {
                _panel.Loaded -= OnPanelLoaded;
                _panel.Unloaded -= OnPanelUnloaded;
                _panel.SizeChanged -= OnPanelSizeChanged;
                DetachLayoutUpdated();
                _uniformGridBuffer?.Clear();
            }

            private void AttachLayoutUpdated()
            {
                if (!_isLayoutUpdatedSubscribed)
                {
                    _panel.LayoutUpdated += OnLayoutUpdated;
                    _isLayoutUpdatedSubscribed = true;
                }
            }

            private void DetachLayoutUpdated()
            {
                if (_isLayoutUpdatedSubscribed)
                {
                    _panel.LayoutUpdated -= OnLayoutUpdated;
                    _isLayoutUpdatedSubscribed = false;
                }
            }

            private void OnPanelLoaded(object sender, RoutedEventArgs e)
            {
                AttachLayoutUpdated();
                _settled = false;
                _adjustmentCount = 0;
                UpdateSpacing(force: true);
            }

            private void OnPanelUnloaded(object sender, RoutedEventArgs e)
            {
                DetachLayoutUpdated();
                _settled = false;
                _adjustmentCount = 0;
                _uniformGridBuffer?.Clear();
            }

            private void OnPanelSizeChanged(object sender, SizeChangedEventArgs e)
            {
                if (!_isLayoutUpdatedSubscribed)
                {
                    UpdateSpacing(force: true);
                }
            }

            private void OnLayoutUpdated(object sender, EventArgs e)
            {
                if (!_panel.IsLoaded)
                {
                    DetachLayoutUpdated();
                    return;
                }

                if (!_panel.IsVisible)
                {
                    return;
                }

                UpdateSpacing(force: false);
            }

            private void UpdateSpacing(bool force)
            {
                if (_isUpdating)
                {
                    return;
                }

                _isUpdating = true;
                try
                {
                    double spacing = GetEffectiveSpacing(_panel);

                    if (_panel is WrapPanel || _panel is UniformGrid)
                    {
                        ComputeLayoutSignature(_panel, spacing, out LayoutSignature fullSignature, out LayoutSignature stableSignature);

                        if (!force)
                        {
                            if (_settled)
                            {
                                if (fullSignature.Equals(_lastFullSignature))
                                {
                                    return;
                                }

                                _settled = false;
                                _adjustmentCount = 0;
                            }
                            else
                            {
                                if (!stableSignature.Equals(_lastStableSignature))
                                {
                                    _adjustmentCount = 0;
                                }
                                else if (_adjustmentCount >= MaxLayoutAdjustments)
                                {
                                    return;
                                }
                            }
                        }
                        else
                        {
                            _settled = false;
                            _adjustmentCount = 0;
                        }

                        _lastFullSignature = fullSignature;
                        _lastStableSignature = stableSignature;

                        bool changed = SetPanelChildrenSpacing(_panel, spacing, ref _uniformGridBuffer);
                        if (changed)
                        {
                            _adjustmentCount++;
                            _settled = false;
                        }
                        else
                        {
                            _settled = true;
                            _adjustmentCount = 0;
                        }
                    }
                    else
                    {
                        SetPanelChildrenSpacing(_panel, spacing, ref _uniformGridBuffer);
                    }
                }
                finally
                {
                    _isUpdating = false;
                }
            }

            private static void ComputeLayoutSignature(Panel panel, double spacing, out LayoutSignature fullSignature, out LayoutSignature stableSignature)
            {
                int visibleCount = 0;
                int stableHash = 17;

                unchecked
                {
                    stableHash = (stableHash * 397) ^ spacing.GetHashCode();

                    if (panel is WrapPanel wrapPanel)
                    {
                        Orientation orientation = wrapPanel.Orientation;
                        double primaryExtent = orientation == Orientation.Horizontal ? wrapPanel.ActualWidth : wrapPanel.ActualHeight;
                        double secondaryExtent = orientation == Orientation.Horizontal ? wrapPanel.ActualHeight : wrapPanel.ActualWidth;

                        stableHash = (stableHash * 397) ^ (int)orientation;
                        stableHash = (stableHash * 397) ^ primaryExtent.GetHashCode();

                        UIElementCollection children = wrapPanel.Children;
                        int count = children.Count;
                        for (int i = 0; i < count; i++)
                        {
                            UIElement child = children[i];
                            Visibility visibility = child.Visibility;
                            stableHash = (stableHash * 397) ^ RuntimeHelpers.GetHashCode(child);
                            stableHash = (stableHash * 397) ^ (int)visibility;

                            if (child is FrameworkElement fe && visibility != Visibility.Collapsed)
                            {
                                visibleCount++;
                                stableHash = (stableHash * 397) ^ fe.ActualWidth.GetHashCode();
                                stableHash = (stableHash * 397) ^ fe.ActualHeight.GetHashCode();
                            }
                        }

                        int fullHash = (stableHash * 397) ^ secondaryExtent.GetHashCode();
                        stableSignature = new LayoutSignature(stableHash, visibleCount, spacing, primaryExtent, 0d);
                        fullSignature = new LayoutSignature(fullHash, visibleCount, spacing, primaryExtent, secondaryExtent);
                    }
                    else
                    {
                        UniformGrid uniformGrid = (UniformGrid)panel;
                        double primaryExtent = uniformGrid.ActualWidth;
                        double secondaryExtent = uniformGrid.ActualHeight;

                        stableHash = (stableHash * 397) ^ uniformGrid.Rows;
                        stableHash = (stableHash * 397) ^ uniformGrid.Columns;
                        stableHash = (stableHash * 397) ^ uniformGrid.FirstColumn;
                        stableHash = (stableHash * 397) ^ primaryExtent.GetHashCode();
                        stableHash = (stableHash * 397) ^ secondaryExtent.GetHashCode();

                        UIElementCollection children = uniformGrid.Children;
                        int count = children.Count;
                        for (int i = 0; i < count; i++)
                        {
                            UIElement child = children[i];
                            Visibility visibility = child.Visibility;
                            stableHash = (stableHash * 397) ^ RuntimeHelpers.GetHashCode(child);
                            stableHash = (stableHash * 397) ^ (int)visibility;

                            if (child is FrameworkElement && visibility != Visibility.Collapsed)
                            {
                                visibleCount++;
                            }
                        }

                        stableSignature = new LayoutSignature(stableHash, visibleCount, spacing, primaryExtent, secondaryExtent);
                        fullSignature = stableSignature;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 间隔类型
    /// </summary>
    internal enum SpacingType
    {
        /// <summary>
        /// 无间隔
        /// </summary>
        No = 0,

        /// <summary>
        /// 前面间隔
        /// </summary>
        Start,

        /// <summary>
        /// 后面间隔
        /// </summary>
        End,

        /// <summary>
        /// 前后间隔
        /// </summary>
        All,
    }
}
