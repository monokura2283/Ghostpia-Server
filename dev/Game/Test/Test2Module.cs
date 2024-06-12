using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Test;

public static class Test2Module
{
    [FunctionName(AFunctions.RunTest2Method)]
    public static async Task<dynamic> RunTest2Trigger(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)] HttpRequest req,
        ILogger log)
    {
        log.LogInformation("RunTest2Trigger: C# HTTP trigger function processed a request.");

        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.GetRequest<AzfTestRequest>();

        log.LogInformation("RunTest1Trigger: Name = " + request.Name + " ProfileId = " + request.ProfileId);
        
        var name = request.Name;
        var responseMessage = string.IsNullOrEmpty(name)
            ? "This HTTP triggered function executed successfully. Pass a name in the query string or in the request body for a personalized response."
            : $"Hello, {name}. This HTTP triggered function executed successfully.";

        // Test
        TestConfigUpdated(log);
        await TestMidLoginRequest(log);
        // Test
        
        return new AzfExecuteResult<AzfTestResult>()
        {
            Result = new AzfTestResult()
            {
                ProfileId = request.ProfileId,
                Info = responseMessage
            }
        };
    }

    private static void TestConfigUpdated(ILogger log)
    {
        var postcardConfig = ConfigHandler.Tables.TbPostcard.GetOrDefault("300001");
        if (postcardConfig != null)
        {
            log.LogInformation("RunTest1Trigger: TestConfigUpdated postcardConfig.PostcardInfoCN = " + postcardConfig.PostcardInfoCN);
        }
    }
    
    private static async Task TestMidLoginRequest(ILogger log)
    {
        var client = new HttpClient();
        var request = new HttpRequestMessage
        {
            Method = HttpMethod.Post,
            RequestUri = new Uri("https://mid.maneslab.xyz/mid-api/game/login"),
            Content = new StringContent("{\n  \"email\": \"123@123.com\",\n  \"password\": 1000\n}")
            {
                Headers =
                {
                    ContentType = new MediaTypeHeaderValue("application/json")
                }
            }
        };
        
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        log.LogInformation("RunTest1Trigger: TestMidLoginRequest Body = " + body);
    }
}