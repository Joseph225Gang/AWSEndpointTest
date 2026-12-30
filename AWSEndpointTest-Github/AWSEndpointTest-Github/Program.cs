using Amazon.Runtime;
using Amazon.SageMakerRuntime;
using Amazon;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

builder.Services.AddSingleton<IAmazonSageMakerRuntime>(_ =>
{
    var configSection = builder.Configuration.GetSection("SageMaker");
    var regionName = configSection["Region"] ?? "us-east-1";
    var timeoutSeconds = configSection.GetValue<int?>("TimeoutSeconds") ?? 60;

    var clientConfig = new AmazonSageMakerRuntimeConfig
    {
        RegionEndpoint = RegionEndpoint.GetBySystemName(regionName),
        Timeout = TimeSpan.FromSeconds(timeoutSeconds)
    };

    // Elastic Beanstalk EC2 實例掛載 IAM Instance Profile 時，走預設憑證鏈自動取得臨時憑證
    return new AmazonSageMakerRuntimeClient(clientConfig);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Cifar10}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
