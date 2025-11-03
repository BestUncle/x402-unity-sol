using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace X402.Runtime.Networking
{
    public class SolanaRpcClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _rpcUrl;

        public SolanaRpcClient(string rpcUrl)
        {
            _rpcUrl = rpcUrl;
            _httpClient = new HttpClient();
        }

        public async Task<JToken> SendRequestAsync(string method, JToken parameters)
        {
            var requestBody = new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = Guid.NewGuid().ToString(),
                ["method"] = method,
                ["params"] = parameters
            };

            var response = await _httpClient.PostAsync(_rpcUrl, new StringContent(requestBody.ToString(), System.Text.Encoding.UTF8, "application/json"));
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            return JObject.Parse(responseBody)["result"];
        }
    }
}