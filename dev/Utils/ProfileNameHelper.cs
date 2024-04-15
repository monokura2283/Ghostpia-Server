using System;

namespace dev.Utils
{
    public static class ProfileNameHelper
    {
        // generate a nickname for the player
        public static string GenerateNickname()
        {
            // generate a nickname for the player length of 8, based on the current time and convert it to english characters
            return DateTime.Now.ToString("yyyyMMddHHmmss").GetHashCode().ToString("x").Substring(0, 8);
        }

        public static string GenerateNewGuid()
        {
            // generate a unique id by guid
            return Guid.NewGuid().ToString();
        }
    }
}