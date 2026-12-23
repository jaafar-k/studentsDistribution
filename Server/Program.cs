using System.Text.Json.Serialization;

using OfficeOpenXml;

using Serilog;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Resources;
using StudentsDistribution.Server.Services;

// EPPlus throws on open/save without a license context
ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(configuration));

builder.Services.AddControllersWithViews().AddJsonOptions(o =>
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

builder.Services.AddRazorPages();
builder.Services.AddDbContext<AppDbContext>();

builder.Services.AddHostedService<AppInitializer>();
builder.Services.AddScoped<ExceptionMiddleware>();

builder.Services.AddServices();

var app = builder.Build();

// Before ExceptionMiddleware so error messages use the request's UI culture (Accept-Language)
app.UseRequestLocalization(Messages.CreateRequestLocalizationOptions());

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseBlazorFrameworkFiles();

// Asset URLs are not versioned (OverrideHtmlAssetPlaceholders fingerprinting does not survive publish in the
// hosted setup), so make browsers revalidate via ETag instead of heuristically caching stale css/js/index.html
var staticFileOptions = new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
};

app.UseStaticFiles(staticFileOptions);

app.UseSerilogRequestLogging();

app.UseRouting();

app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html", staticFileOptions);

app.Run();
