using System.ComponentModel;

using Exchange.Api.Authentication;
using Exchange.Api.Components;
using Exchange.Api.Monitoring;
using Exchange.Api.Options;
using Exchange.Api.Services;
using Exchange.Configuration;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace Exchange.Api
{
    public static class ApiApplication
    {
        public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? customize = null)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ApplicationName = typeof(ApiApplication).Assembly.FullName
            });
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiApplication).Assembly);
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Exchange Admin API", Version = "v1" });
                options.AddSecurityDefinition(ApiKeyAuthenticationHandler.SchemeName, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = "X-Api-Key",
                    Description = "Enter the configured API key."
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(ApiKeyAuthenticationHandler.SchemeName, document)] = []
                });
            });
            builder.Services.Configure<ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = _ =>
                new BadRequestObjectResult(ApiProblem.Create(400, "invalid_request")));
            builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, _ => { });
            builder.Services.AddAuthorization();
            builder.Services.AddApplicationMonitoring();
            builder.Services.AddRazorComponents().AddInteractiveServerComponents(options =>
                options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(30));
            builder.Services.AddHttpClient<AdminApiClient>(client =>
            {
                client.BaseAddress = new Uri("http://127.0.0.1:5080/");
                client.Timeout = TimeSpan.FromSeconds(10);
                client.MaxResponseContentBufferSize = 65536;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false
            }).RedactLoggedHeaders(_ => true);
            builder.Services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>().GetSection("AdminApi").Get<ApiOptions>() ?? new ApiOptions());
            builder.Services.AddSingleton<Func<IReadOnlyDictionary<string, string>>>(_ => ExchangeConfigurationLoader.CaptureEnvironment);
            builder.Services.AddSingleton<UtilityLaunchPreparation>();
            builder.Services.AddSingleton<IUtilityProcessLauncher, UtilityProcessLauncher>();
            customize?.Invoke(builder);
            var app = builder.Build();
            var startupCategory = "admin_api_key_required: AdminApi:ApiKey";
            try
            {
                app.Services.GetRequiredService<ApiOptions>().ValidateKey();
                startupCategory = "utility_deployment_invalid: utility deployment";
                if (app.Services.GetRequiredService<ApiOptions>().EnableExchange)
                {
                    app.Services.GetRequiredService<UtilityLaunchPreparation>().Prepare();
                }
            }
            catch (UtilityLaunchException ex)
            {
                app.DisposeAsync().AsTask().GetAwaiter().GetResult();
                throw new InvalidOperationException("utility_deployment_invalid: " + ex.Code + ": " + ex.Category);
            }
            catch
            {
                app.DisposeAsync().AsTask().GetAwaiter().GetResult();
                throw new InvalidOperationException(startupCategory);
            }
            app.UseApplicationMonitoring();
            app.Use(async (context, next) =>
            {
                try
                {
                    await next(context);
                }
                catch (Exception ex)
                {
                    var code = ex switch
                    {
                        UtilityLaunchException failure => failure.Code,
                        Win32Exception or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException => "utility_start_failed",
                        _ => "internal_error"
                    };
                    var status = code is "exchange_disabled" or "utility_unavailable" or "client_executable_invalid" or "exchange_configuration_invalid" ? 503 : 500;
                    app.Logger.LogWarning("Admin API request failed: {Code}", code);
                    context.Response.Clear();
                    context.Response.StatusCode = status;
                    await context.Response.WriteAsJsonAsync(ApiProblem.Create(status, code), options: null,
                        contentType: "application/problem+json", cancellationToken: context.RequestAborted);
                }
            });
            app.Use(async (context, next) =>
            {
                if (context.Request.Path.StartsWithSegments("/admin"))
                {
                    context.Response.Headers.CacheControl = "no-store";
                }
                await next(context);
            });
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseStaticFiles();
            app.UseAntiforgery();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.RoutePrefix = string.Empty;
                options.SwaggerEndpoint("./swagger/v1/swagger.json", "Exchange Admin API v1");
            });
            app.MapControllers();
            app.MapGet("/admin/session", () => Results.NoContent())
                .RequireAuthorization().ExcludeFromDescription();
            app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
            return app;
        }
    }
}