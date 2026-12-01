using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Rubyer.Commons;

namespace Rubyer
{
    /// <summary>
    /// 通知操作类
    /// </summary>
    public class Notification
    {
        /// <summary>
        /// Transition 动画时长
        /// </summary>
        public const int TransitionTime = 300;

        /// <summary>
        /// 所有容器集合
        /// </summary>
        internal static Dictionary<string, NotificationContainer> Containers = new Dictionary<string, NotificationContainer>();

        /// <summary>
        /// 更新容器
        /// </summary>
        /// <param name="container">容器</param>
        /// <param name="identify">标识</param>
        internal static void UpdateContainer(NotificationContainer container, string identify)
        {
            if (Containers.ContainsKey(identify))
            {
                _ = Containers.Remove(identify);
            }

            Containers.Add(identify, container);
        }

        private static NotificationHandle ShowCard(NotificationType type, object content, string title, int millisecondTimeOut, bool isClearable,
            Action onClose, Action<NotificationCard> addCard, Action<NotificationCard> removeCard)
        {
            var notificationCard = new NotificationCard
            {
                Type = type,
                Content = content,
                IsClearable = isClearable,
                IsShow = true,
            };

            if (!string.IsNullOrEmpty(title))
            {
                notificationCard.Title = title;
            }

            var handle = new NotificationHandle(notificationCard);
            DispatcherTimer timer = null;
            if (millisecondTimeOut > 0)
            {
                timer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(Math.Min((long)millisecondTimeOut + TransitionTime, int.MaxValue)),
                };
                timer.Tick += (sender, e) =>
                {
                    timer.Stop();
                    handle.Close();
                };
                notificationCard.MouseEnter += (sender, e) => timer.Stop();
                notificationCard.MouseLeave += (sender, e) =>
                {
                    if (notificationCard.IsShow)
                    {
                        timer.Start();
                    }
                };
            }

            notificationCard.Close += OnCardClosed;
            addCard(notificationCard);
            if (timer != null && notificationCard.IsShow && !notificationCard.IsMouseOver)
            {
                timer.Start();
            }

            return handle;

            void OnCardClosed(object sender, RoutedEventArgs e)
            {
                if (e.OriginalSource != notificationCard)
                {
                    return;
                }

                notificationCard.Close -= OnCardClosed;
                timer?.Stop();
                handle.MarkClosed();
                removeCard(notificationCard);
                onClose?.Invoke();
            }
        }

        #region 全局

        /// <summary>
        /// 全局显示
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle ShowGlobal(NotificationType type, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            NotificationWindow notificationWindow = NotificationWindow.GetInstance();
            notificationWindow.Dispatcher.VerifyAccess();
            notificationWindow.Show();
            return ShowCard(type, content, title, millisecondTimeOut, isClearable, onClose, notificationWindow.Add, notificationWindow.Remove);
        }

        /// <summary>
        /// 全局显示
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle ShowGlobal(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowGlobal(NotificationType.None, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 全局显示信息
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle InfoGlobal(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowGlobal(NotificationType.Info, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 全局显示成功
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle SuccessGlobal(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowGlobal(NotificationType.Success, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 全局显示警告
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle WarningGlobal(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowGlobal(NotificationType.Warning, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 全局显示错误
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle ErrorGlobal(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowGlobal(NotificationType.Error, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 全局清除所有通知
        /// </summary>
        public static void ClearAllGlobal()
        {
            NotificationWindow notificationWindow = NotificationWindow.GetInstance();
            notificationWindow.Dispatcher.VerifyAccess();
            notificationWindow.ClearAll();
        }

        #endregion 全局

        #region 指定容器

        private static NotificationContainer GetRootContainer()
        {
            var activedWindow = WindowHelper.GetCurrentWindow() ?? throw new NullReferenceException("Can't find the actived window");
            NotificationContainer container = activedWindow.TryGetChildFromVisualTree<NotificationContainer>(null) ?? throw new NullReferenceException("Can't Find the NotificationContainer");
            return container;
        }

        private static NotificationHandle ShowInternal(NotificationContainer container, NotificationType type, object content, string title, int millisecondTimeOut, bool isClearable, Action onClose)
        {
            container.Dispatcher.VerifyAccess();
            return ShowCard(type, content, title, millisecondTimeOut, isClearable, onClose, container.AddCard, container.RemoveCard);
        }

        /// <summary>
        /// 容器内显示
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="type">类型</param>
        /// <param name="title">标题</param>
        /// <param name="content">内容</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Show(string containerIdentifier, NotificationType type, object content, string title = "", int millisecondTimeOut = 5000, bool isClearable = true, Action onClose = null)
        {
            if (!Containers.ContainsKey(containerIdentifier))
            {
                throw new NullReferenceException($"The notification container Identifier '{containerIdentifier}' could not be found");
            }

            NotificationContainer container = Containers[containerIdentifier];
            return ShowInternal(container, type, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示
        /// (默认 Actived Window 下顶层 MessageContainer 容器)
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Show(NotificationType type, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return ShowInternal(GetRootContainer(), type, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Show(string containerIdentifier, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(containerIdentifier, NotificationType.None, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Show(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(NotificationType.None, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示信息
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Info(string containerIdentifier, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(containerIdentifier, NotificationType.Info, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示信息
        /// (默认 Actived Window 下顶层 MessageContainer 容器)
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Info(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(NotificationType.Info, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示成功
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Success(string containerIdentifier, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(containerIdentifier, NotificationType.Success, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示成功
        /// (默认 Actived Window 下顶层 MessageContainer 容器)
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Success(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(NotificationType.Success, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示警告
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Warning(string containerIdentifier, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(containerIdentifier, NotificationType.Warning, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示警告
        /// (默认 Actived Window 下顶层 MessageContainer 容器)
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Warning(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(NotificationType.Warning, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示错误
        /// </summary>
        /// <param name="containerIdentifier">容器 ID</param>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Error(string containerIdentifier, object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(containerIdentifier, NotificationType.Error, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 容器内显示错误
        /// (默认 Actived Window 下顶层 MessageContainer 容器)
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="title">标题</param>
        /// <param name="millisecondTimeOut">关闭延时，为 0 时不自动关闭</param>
        /// <param name="isClearable">是否显示关闭按钮</param>
        /// <param name="onClose">关闭时的回调函数</param>
        /// <returns>通知句柄，可用于关闭此通知。</returns>
        public static NotificationHandle Error(object content, string title = "", int millisecondTimeOut = 3000, bool isClearable = true, Action onClose = null)
        {
            return Show(NotificationType.Error, content, title, millisecondTimeOut, isClearable, onClose);
        }

        /// <summary>
        /// 清除所有通知
        /// </summary>
        public static void ClearAll(string containerIdentifier)
        {
            if (!Containers.ContainsKey(containerIdentifier))
            {
                throw new NullReferenceException($"The notification container Identifier '{containerIdentifier}' could not be found");
            }

            Containers[containerIdentifier]?.ClearCards();
        }

        /// <summary>
        /// 清除所有通知
        /// </summary>
        public static void ClearAll()
        {
            GetRootContainer()?.ClearCards();
        }

        #endregion 指定容器
    }

    /// <summary>
    /// 通知类型
    /// </summary>
    public enum NotificationType
    {
        /// <summary>
        /// 无
        /// </summary>
        [Description("无")]
        None = 0,

        /// <summary>
        /// 信息
        /// </summary>
        [Description("信息")]
        Info,

        /// <summary>
        /// 成功
        /// </summary>
        [Description("成功")]
        Success,

        /// <summary>
        /// 警告
        /// </summary>
        [Description("警告")]
        Warning,

        /// <summary>
        /// 错误
        /// </summary>
        [Description("错误")]
        Error
    }
}
