using System.Collections.Generic;

namespace dev.ServerModel;

public class PetEntity
{
    public string PetGameId; // unique in game 
    public string PetTableId; // lookup in table
    public int CurrentStamina;
    public List<string> Abilities;
    //-- used in server
    public string WalletAddress;
    public int MaxStamina;
}