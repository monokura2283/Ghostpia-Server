using System;

namespace Uholumin.Models
{
    public enum CredentialType
    {
        NONE = 0,
        DEVICE_ID = 1,
        CUSTOM_ID = 2,
        PASSWORD = 3,
        GOOGLE = 4,
        FACEBOOK = 5,
        STEAM = 6,
        APPLE = 7,
        OPEN_ID = 8,
        PLAYSTATION = 9
    }

    [Serializable]
    public class BaseCredential
    {
        public CredentialType Type;
    }

    [Serializable]
    public class DeviceIDCredential : BaseCredential
    {
        public DeviceIDCredential()
        {
            Type = CredentialType.DEVICE_ID;
        }

        public string DeviceID;
    }
}