using System;

namespace dev.Server.MessageModels;

public class FunctionStartDurableTaskResult
{
    public string DurableTaskInstanceId;
    public string EventId;
    public DateTime ExecuteDate;
}