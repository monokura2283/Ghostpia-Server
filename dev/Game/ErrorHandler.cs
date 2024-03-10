using PlayFab;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class ErrorHandler
{
    public static dynamic ThrowError<T>(NetworkErrorCode code, string message = "") where T : class
    {
        return new AzFExecuteResult<T>
        {
            Error = new GameNetworkError()
            {
                PFabErrorCode = PlayFabErrorCode.Unknown,
                NetworkErrorCode = code,
                Message = message
            }
        };
    }

    public static dynamic ThrowError<T>(PlayFabError error) where T : class
    {
        return new AzFExecuteResult<T>
        {
            Error = GameNetworkError.FromPlayFab(error)
        };
    }

    public static AzFErrorResult ThrowError(GameNetworkError error)
    {
        return new AzFErrorResult
        {
            Error = error
        };
    }
}