using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using System.Net;
using Microsoft.AspNetCore.Http;   

namespace ABC_Retail.Functions
{
    public class BlobFunction
    {
        private readonly BlobContainerClient _blobContainer;

        public BlobFunction(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("AzureStorage");
            _blobContainer = new BlobContainerClient(connectionString, "orderimages");
            _blobContainer.CreateIfNotExists();
        }

        [Function("UploadBlob")]
        public async Task<HttpResponseData> UploadBlob([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            using var reader = new StreamReader(req.Body);
            var content = await reader.ReadToEndAsync();

            if (string.IsNullOrEmpty(content))
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("No data uploaded.");
                return badResponse;
            }

            // Deserialize JSON
            var data = System.Text.Json.JsonSerializer.Deserialize<UploadDto>(content);

            if (data == null || string.IsNullOrEmpty(data.FileContentBase64))
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Invalid file data.");
                return badResponse;
            }

            var blobClient = _blobContainer.GetBlobClient(data.FileName);

            var fileBytes = Convert.FromBase64String(data.FileContentBase64);
            using var stream = new MemoryStream(fileBytes);
            await blobClient.UploadAsync(stream, overwrite: true);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync(blobClient.Uri.ToString());
            return response;
        }

        public class UploadDto
        {
            public string FileName { get; set; } = "";
            public string FileContentBase64 { get; set; } = "";
        }



        [Function("GetBlobs")]
        public async Task<HttpResponseData> GetBlobs([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
        {
            var blobs = _blobContainer.GetBlobs().Select(b => b.Name).ToList();
            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(blobs);
            return response;
        }
    }
}
