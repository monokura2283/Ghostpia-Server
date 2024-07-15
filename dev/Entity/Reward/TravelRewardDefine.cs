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
        public const bool IsDebugMode = true;

        /// <summary>
        /// 快速完成旅行
        /// </summary>
        public const bool IsQuicklyComplete = true;
    
        /// <summary>
        /// 快速完成旅行的时间
        /// </summary>
        public static readonly TimeSpan QuicklyCompleteTime = TimeSpan.FromSeconds(30);
    
    }
}