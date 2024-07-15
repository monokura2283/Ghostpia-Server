using System;

namespace Uholumin.Ghostmon.Travel;

/// <summary>
/// 旅行相关定义
/// </summary>
public static class TravelDefine
{
    /// <summary>
    /// 调试模式
    /// </summary>
    public const bool IsDebugMode = false;

    /// <summary>
    /// 快速完成旅行
    /// </summary>
    public const bool IsQuicklyComplete = true;
    
    /// <summary>
    /// 快速完成旅行的时间
    /// </summary>
    public static readonly TimeSpan QuicklyCompleteTime = TimeSpan.FromSeconds(30);
    
}