using PlayFab;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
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
        if (message.IsNullOrEmpty()) message = code.ToString();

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
    /// <param name="pFabError"></param>
    /// <typeparam name="TWrapResult"></typeparam>
    /// <returns></returns>
    public static dynamic ThrowError<TWrapResult>(PlayFabError pFabError) where TWrapResult : class
    {
        return new AzFExecuteResult<TWrapResult>
        {
            Error = GameNetworkError.FromPlayFab(pFabError)
        };
    }

    /// <summary>
    ///  throw error from game network error
    /// </summary>
    /// <param name="error"></param>
    /// <returns></returns>
    public static AzFErrorResult ThrowError(GameNetworkError error)
    {
        return new AzFErrorResult
        {
            Error = error
        };
    }
}