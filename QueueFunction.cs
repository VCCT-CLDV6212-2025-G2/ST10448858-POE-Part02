using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ABC_Retail.Functions
{
    public class QueueFunction
    {
        private readonly QueueClient _queueClient;

        public QueueFunction(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("AzureStorage");
            _queueClient = new QueueClient(connectionString, "ordersqueue");
            _queueClient.CreateIfNotExists();
        }

        [Function("SendOrderToQueue")]
        public async Task<HttpResponseData> SendOrderToQueue([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var json = await new StreamReader(req.Body).ReadToEndAsync();
            _queueClient.SendMessage(json);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Message sent to queue successfully.");
            return response;
        }
    }
}
