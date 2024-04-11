using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace Uholumin.Ghostmon;

public class EconomicSystem : BaseAzureModule
{
   
    private static Dictionary<string, string> _currencyLookupDatabase;
   

    public static Dictionary<string, string> CurrencyLookupDatabase => _currencyLookupDatabase;

    public static bool IsInitialized { get; private set; } = false;

    
}