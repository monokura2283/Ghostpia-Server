using System.Threading.Tasks;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Experience;

public class ExpModule : BaseAzureModule
{
    
    /// <summary>
    ///  get  
    /// </summary>
    /// <param name="eExpType"></param>
    /// <param name="rank"></param>
    /// <returns></returns>
    private static async Task<AzfExecuteResult<>> GetEntityLevel(EExpEntityType eExpType, int rank)
    {
        if (eExpType == EExpEntityType.Player)
        {
            //todo 
        }
        else if (eExpType == EExpEntityType.Pet)
        {
            var bondLevel = ConfigHandler.Tables.TbPetBondLevel;
            
            
        }

        return new AzfExecuteResult<LevelTable>
        {
            Result = levelTable
        };
    }
    
    public class LevelInfo
    {
        public int Rank = 0;
        public int RankValue = 0;
        
    }
}