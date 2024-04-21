using System.Collections.Generic;
using Uholumin.Models;

/// <summary>
///  server house server data
/// </summary>
public class HouseServerDataInfo
{
    public List<HouseFloorEntityObject> Floors;

    public static HouseServerDataInfo CreateDefault()
    {
        return new HouseServerDataInfo()
        {
            Floors = new List<HouseFloorEntityObject>()
            {
                new(), new()
            }
        };
    }
}