using System;

namespace dev.Entity;

public class TravelTaskData
{
    public string TravelTaskId { get; set; }
    public string RewardId { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}