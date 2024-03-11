using PlayFab;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class ErrorHandler
{
    /// <summary>
    ///  throw error from network error code
    /// </summary>
    /// <param name="code"></param>
    /// <param name="message"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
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

    /// <summary>
    ///  throw error from playfab error
    /// </summary>
    /// <param name="error"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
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