using PlayFab;
using PlayFab.ClientModels;

namespace Uholumin.Models
{
    public class GameError : UlmError
    {
        /// <summary>
        ///  PlayFab error code
        /// </summary>
        public PlayFabErrorCode PFabErrorCode;

        /// <summary>
        ///   Error code
        /// </summary>
        public ClientErrorCode ClientErrorCode;

        /// <summary>
        ///  message
        /// </summary>
        public string Message;

        public bool Exist()
        {
            return !string.IsNullOrEmpty(Message);
        }

        public static GameError FromPlayFab(PlayFabError error)
        {
            return new GameError
            {
                PFabErrorCode = error.Error,
                Message = error.ErrorMessage
            };
        }

        public static GameError FromPlayFab(ScriptExecutionError error)
        {
            return new GameError
            {
                ClientErrorCode = ClientErrorCode.UNKNOWN,
                PFabErrorCode = PlayFabErrorCode.CloudScriptAPIRequestError,
                Message = error.Message
            };
        }

        public static GameError FromPlayFab(PlayFab.CloudScriptModels.FunctionExecutionError error)
        {
            return new GameError
            {
                ClientErrorCode = ClientErrorCode.UNKNOWN,
                PFabErrorCode = PlayFabErrorCode.CloudScriptAPIRequestError,
                Message = error.Message,
            };
        }

        public static GameError CredentialNotFound()
        {
            return new GameError
            {
                ClientErrorCode = ClientErrorCode.UNKNOWN,
                PFabErrorCode = PlayFabErrorCode.InvalidAuthToken,
                Message = "Credential Not Found" //todo : localization use termkey instead of string
            };
        }
    }
}