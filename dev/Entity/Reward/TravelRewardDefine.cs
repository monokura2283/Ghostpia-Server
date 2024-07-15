using System;

namespace dev.Entity.Reward
{
    /// <summary>
    /// 旅行奖励相关定义
    /// </summary>
    public static class TravelRewardDefine
    {
        /// <summary>
        /// 调试模式
        /// </summary>
        public const bool IsDebugMode = false;

        /// <summary>
        /// 快速完成旅行
        /// </summary>
        public const bool IsQuicklyComplete = false;
    
        /// <summary>
        /// 快速完成旅行的时间
        /// </summary>
        public static readonly TimeSpan QuicklyCompleteTime = TimeSpan.FromSeconds(30);
    
    }
}