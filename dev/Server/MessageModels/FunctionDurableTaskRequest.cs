using Uholumin.Models;

namespace dev.Server.MessageModels;

public class FunctionDurableTaskRequest : AzfBaseRequest
{
    public string EventId;
    public object FunctionRequest;
    public string FunctionName;
    public long Delay;

    public bool IsValid()
    {
        return !string.IsNullOrEmpty(FunctionName) && !string.IsNullOrEmpty(EventId) && Delay > 0;
    }
}