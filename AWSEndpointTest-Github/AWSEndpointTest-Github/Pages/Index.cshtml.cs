using Amazon.SageMakerRuntime.Model;
using Amazon.SageMakerRuntime;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text;
using System.Diagnostics;

namespace AWSEndpointTest.Pages
{
    public class IndexModel : PageModel
    {
        private static readonly Dictionary<int, string> Cifar10Labels = new()
        {
            [0] = "airplane",
            [1] = "automobile",
            [2] = "bird",
            [3] = "cat",
            [4] = "deer",
            [5] = "dog",
            [6] = "frog",
            [7] = "horse",
            [8] = "ship",
            [9] = "truck"
        };

        private readonly ILogger<IndexModel> _logger;
        private readonly IAmazonSageMakerRuntime _sageMakerRuntime;
        private readonly string _endpointName;

        public IndexModel(
            ILogger<IndexModel> logger,
            IAmazonSageMakerRuntime sageMakerRuntime,
            IConfiguration configuration)
        {
            _logger = logger;
            _sageMakerRuntime = sageMakerRuntime;
            _endpointName = configuration["SageMaker:EndpointName"]
                ?? throw new InvalidOperationException("Missing SageMaker:EndpointName");
        }

        public int? ClassIndex { get; set; }
        public string? PredictedLabel { get; set; }
        public long? ElapsedMilliseconds { get; set; }
        public string? UploadedImageDataUrl { get; set; }
        public string? ErrorMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(IFormFile? file, CancellationToken cancellationToken)
        {
            if (file is null || file.Length == 0)
            {
                ErrorMessage = "請先選擇一張圖片檔案。";
                return Page();
            }

            try
            {
                await using var ms = new MemoryStream();
                await file.CopyToAsync(ms, cancellationToken);
                var bytes = ms.ToArray();
                var base64String = Convert.ToBase64String(bytes);

                var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType;
                UploadedImageDataUrl = $"data:{contentType};base64,{base64String}";

                var payloadJson = JsonSerializer.Serialize(new { image_base64 = base64String });

                var request = new InvokeEndpointRequest
                {
                    EndpointName = _endpointName,
                    ContentType = "application/json",
                    Accept = "application/json",
                    Body = new MemoryStream(Encoding.UTF8.GetBytes(payloadJson))
                };

                var sw = Stopwatch.StartNew();
                var response = await _sageMakerRuntime.InvokeEndpointAsync(request, cancellationToken);
                sw.Stop();
                ElapsedMilliseconds = sw.ElapsedMilliseconds;

                using var reader = new StreamReader(response.Body, Encoding.UTF8);
                var responseText = await reader.ReadToEndAsync(cancellationToken);

                var smResult = JsonSerializer.Deserialize<SageMakerPredictionResponse>(responseText);
                ClassIndex = smResult?.Prediction?.FirstOrDefault();
                PredictedLabel = ClassIndex.HasValue && Cifar10Labels.TryGetValue(ClassIndex.Value, out var name)
                    ? name
                    : "unknown";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SageMaker inference failed");
                ErrorMessage = $"推論失敗：{ex.Message}";
            }

            return Page();
        }

        private sealed class SageMakerPredictionResponse
        {
            [JsonPropertyName("prediction")]
            public List<int>? Prediction { get; set; }
        }
    }
}
