using System;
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

        return new AzfExecuteResult<T>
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
        return new AzfExecuteResult<TWrapResult>
        {
            Error = GameNetworkError.FromPlayFab(pFabError)
        };
    }

    public static dynamic ThrowError<T>(GameNetworkError error) where T : class
    {
        return new AzfExecuteResult<T>()
        {
            Error = error
        };
    }


    /// <summary>
    ///  throw error from game network error
    /// </summary>
    /// <param name="error"></param>
    /// <returns></returns>
    public static AzfErrorResult ThrowError(GameNetworkError error)
    {
        return new AzfErrorResult
        {
            Error = error
        };
    }

    public static dynamic ThrowTableError<T>(Exception error) where T : class
    {
        return new AzfExecuteResult<T>
        {
            Error = new GameNetworkError()
            {
                PFabErrorCode = PlayFabErrorCode.Unknown,
                NetworkErrorCode = NetworkErrorCode.CosmosTableError,
                Message = error.Message
            }
        };
    }


    #region logic error

    public static AzfExecuteResult<TErrorType> TitleDataNotFound<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.TitleDataNotFound);
    }

    public static AzfExecuteResult<TErrorType> InvalidRequest<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.InValidRequestData);
    }

    public static AzfExecuteResult<TErrorType> NoPetInUser<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.NoPetInUser);
    } 
    
    public static AzfExecuteResult<TErrorType> PetNotFound<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.PetNotFound);
    } 
    
    public static AzfExecuteResult<TErrorType> HasFedFood<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.PetNotFound);
    }

    public static AzfExecuteResult<TErrorType> TaskAlreadyRunning<TErrorType>() where TErrorType : class
    {
        return ThrowError<TErrorType>(NetworkErrorCode.TaskAlreadyRunning);
    }

    public static AzfExecuteResult<T> RewardNotFound<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.RewardNotFound);
    }

    public static AzfExecuteResult<T> AlreadyRewarded<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.AlreadyRewarded);
    }

    public static AzfExecuteResult<T> NotificationNotFound<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.NotificationNotFound);
    }

    public static AzfExecuteResult<T> StoreNotFound<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.StoreNotFound);
    }

    public static AzfExecuteResult<T> ItemNotFound<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.ItemNotFound);
    }
    
    public static AzfExecuteResult<T> DataTableNotFound<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.DataTableNotFound);
    }

    public static AzfExecuteResult<T> FoodHubHasReward<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.FoodHubHasRewards);
    }

    public static AzfExecuteResult<T> CanNotClaimFoodRewardYet<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.CanNotClaimFoodRewardYet);
    }

    public static AzfExecuteResult<T> NotEnoughFoodHubReward<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.NotEnoughFoodHubReward);
    }

    public static AzfExecuteResult<T> FoodHubRewardAlreadyClaimed<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.FoodHubRewardAlreadyClaimed);
    }

    public static AzfExecuteResult<T> FoodSpoilage<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.FoodSpoilage);
    }

    #endregion

    public static AzfExecuteResult<T> NoEnoughInHomePet<T>() where T : class
    {
        return ThrowError<T>(NetworkErrorCode.FoodSpoilage);
    }

    public static AzfExecuteResult<TResult> PlayerDataNotFound<TResult>(string key) where TResult : class
    {
        return ThrowError<TResult>(new GameNetworkError()
        {
            NetworkErrorCode = NetworkErrorCode.PlayerDataNotFound,
            Message = key
        });
    }
}