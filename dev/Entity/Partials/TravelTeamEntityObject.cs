using System.Linq;

namespace Uholumin.Models
{
    public partial class TravelTeamEntityObject
    {
        /// <summary>
        /// https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#QhjedGSrVohbuoxx0h2umhC9sih
        /// </summary>
        /// <returns></returns>
        public float GetTotalStamina()
        {
            // 队伍体力 =（队伍成员的体力总 + 道具增加的体力）x 队伍属性Buff所影响的体力加成倍数
            return (GetPetTotalStamina() + GetTravelItemStamina()) * GetTeamBuffModifier();
        }

        public float GetPetTotalStamina()
        {
            return TeamPlayers.Sum(player => player.PetData?.Stamina ?? 0);
        }

        // todo implement this method
        public float GetTravelItemStamina()
        {
            return 0;
        }


        public float GetTeamBuffModifier()
        {
            return 1;
        }
    }
}