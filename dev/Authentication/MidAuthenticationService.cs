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

namespace dev.Authentication;

public static class MidAuthenticationService
{
    private static HttpClient _httpClient;
    private static HttpClient HttpClient => _httpClient ??= new HttpClient();
    
    private static MediaTypeHeaderValue _headerValue;
    private static MediaTypeHeaderValue HeaderValue => _headerValue ??= new MediaTypeHeaderValue("application/json");
    
    private static Uri _uri;
    private static Uri Uri => _uri ??= new Uri("https://mid.maneslab.xyz/mid-api/game/login");
    
    [FunctionName("LoginMid")]
    public static async Task<IActionResult> RunLoginMid(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)] HttpRequest req,
        ILogger log)
    {
        log.LogInformation("C# HTTP trigger function run login mid.");

        string email = req.Query["email"];
        string password = req.Query["password"];

        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        dynamic data = JsonConvert.DeserializeObject(requestBody);
        email ??= data?.email;
        password ??= data?.password;

        //log.LogInformation("LoginMID: Test = " + email + " " + password);
        var responseMessage = await SendMidLoginRequest(email, password, log);
        log.LogInformation("LoginMID: ResponseMessage = " + responseMessage);
        return new OkObjectResult(responseMessage);
    }
    
    private static async Task<string> SendMidLoginRequest(string email, string password, ILogger log)
    {
        var request = new HttpRequestMessage
        {
            Method = HttpMethod.Post,
            RequestUri = Uri,
            Content = new StringContent($"{{\"email\": \"{email}\", \"password\": \"{password}\"}}")
            {
                Headers =
                {
                    ContentType = HeaderValue
                }
            }
        };
    
        using var response = await HttpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        return body;
    }
}