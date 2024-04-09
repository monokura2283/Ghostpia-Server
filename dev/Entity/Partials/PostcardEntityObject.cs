using System;
using System.Collections.Generic;
using dev.Utils;

namespace Uholumin.Models;

public partial class PostcardEntityObject
{
    #region status
    
    public bool CanClaim = false;
    public bool DirectlySend = false;
    public bool IsClaimed = false;

    #endregion

    /// <summary>
    ///  initialize postcard pet data
    /// </summary>
    /// <param name="travelTeamTeamPlayers"></param>
    public void Initialize(List<TravelPlayerEntityObject> travelTeamTeamPlayers)
    {
        // Shuffle the list of players
        travelTeamTeamPlayers.Shuffle();

        for (var i = 0; i < travelTeamTeamPlayers.Count; i++)
        {
            var travelPlayerEntityObject = travelTeamTeamPlayers[i];
            PetShots.Add(new TeamPetShotObject()
            {
                PetDataTableId = travelPlayerEntityObject.PetDataTableId,
                SlotIndex = i
            });
        }
    }

    public bool IsReadyToClaim(DateTime dateTime)
    {
        return !IsClaimed && dateTime >= TakeShotTime;
    }
}