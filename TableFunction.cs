using ABC_Retail.Models;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text;
using System.Text.Json;


namespace ABC_Retail.Functions
{
    public class TableFunction
    {
        private readonly TableClient _tableClient;
        private const string TableName = "OrdersTable";

        public TableFunction(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("AzureStorage");
            _tableClient = new TableClient(connectionString, TableName);
            _tableClient.CreateIfNotExists();
        }

        [Function("GetOrders")]
        public async Task<HttpResponseData> GetOrders([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var orders = _tableClient.Query<TableEntity>().ToList();
            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(orders);
            return response;
        }

        [Function("AddOrder")]
        public async Task<HttpResponseData> AddOrder([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            var json = await new StreamReader(req.Body).ReadToEndAsync();
            var entity = JsonSerializer.Deserialize<TableEntity>(json);

            if (entity == null)
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Invalid order data.");
                return badResponse;
            }

            entity.PartitionKey ??= "Default";
            entity.RowKey ??= Guid.NewGuid().ToString();

            _tableClient.AddEntity(entity);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Order added successfully.");
            return response;
        }
    }

    public class ProfilesFunction
    {
        private readonly TableClient _tableClient;
        private const string TableName = "ProfilesTable";

        public ProfilesFunction(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("AzureStorage");
            _tableClient = new TableClient(connectionString, TableName);
            _tableClient.CreateIfNotExists();
        }

        [Function("GetProfiles")]
        public async Task<HttpResponseData> GetProfiles([HttpTrigger(AuthorizationLevel.Function, "get", Route = "Profiles")] HttpRequestData req)
        {
            var entities = _tableClient.Query<TableEntity>().ToList();
            var response = req.CreateResponse(HttpStatusCode.OK);
            var profiles = entities.Select(e => new Profiles
            {
                PartitionKey = e.PartitionKey,
                RowKey = e.RowKey,
                ProfileID = e.GetInt32("ProfileID") ?? 0,
                ProfileName = e.GetString("ProfileName"),
                email = e.GetString("email"),
                password = e.GetString("password"),
                Timestamp = e.Timestamp

            }).ToList();
            
            await response.WriteAsJsonAsync(profiles);
            return response;
        }

        [Function("AddProfile")]
        public async Task<HttpResponseData> AddProfile([HttpTrigger(AuthorizationLevel.Function, "post", Route = "profiles")] HttpRequestData req)
        {
            var json = await new StreamReader(req.Body).ReadToEndAsync();
            var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(json);

            if (dict == null)
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Invalid profile data.");
                return badResponse;
            }

            var entity = new TableEntity(dict["PartitionKey"].ToString(), dict["RowKey"].ToString())
{
             { "ProfileID", dict["ProfileID"] },
             { "ProfileName", dict["ProfileName"] },
             { "email", dict["email"] },
             { "password", dict["password"] },
             { "Timestamp", dict.ContainsKey("Timestamp") ? dict["Timestamp"] : DateTimeOffset.UtcNow }
};

            _tableClient.AddEntity(entity);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Profile added successfully.");
            return response;
        }
    }
}
