namespace Rubyer
{
    /// <summary>
    /// 单条通知的句柄。
    /// </summary>
    public sealed class NotificationHandle
    {
        private NotificationCard card;

        internal NotificationHandle(NotificationCard card)
        {
            this.card = card;
        }

        /// <summary>
        /// 关闭此通知。请在显示通知的 UI 线程调用，可重复调用。
        /// </summary>
        public void Close()
        {
            if (card is NotificationCard notificationCard)
            {
                notificationCard.Dispatcher.VerifyAccess();
                notificationCard.IsShow = false;
            }
        }

        internal void MarkClosed()
        {
            card = null;
        }
    }
}
