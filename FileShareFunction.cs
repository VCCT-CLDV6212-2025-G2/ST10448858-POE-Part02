using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace ABC_Retail.Functions
{
    public class FileShareFunction
    {
        private readonly ShareClient _shareClient;

        public FileShareFunction(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("AzureStorage");
            _shareClient = new ShareClient(connectionString, "myfileshare");
            _shareClient.CreateIfNotExists();
        }

        [Function("ListFiles")]
        public async Task<HttpResponseData> ListFiles([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var directory = _shareClient.GetRootDirectoryClient();
            var files = new List<string>();

            await foreach (ShareFileItem item in directory.GetFilesAndDirectoriesAsync())
            {
                files.Add(item.Name);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(files);
            return response;
        }
    }
}
