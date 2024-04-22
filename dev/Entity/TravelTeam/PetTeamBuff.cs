using System.Collections.Generic;
using cfg.Travel;

namespace dev.Entity.TeamBuff;

public class PetTeamBuff
{
    public ETeamBuffType ElementBuffType;
    public float BuffValue;
}

public class ElementBuff : PetTeamBuff
{
    public cfg.Pet.EPetElementType EPetDeBuffType;
}

