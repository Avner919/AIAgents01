using Exchange.Api;

try
{
    await using var app = ApiApplication.Build(args);
    await app.RunAsync();
}
catch (InvalidOperationException ex) when (ex.Message.StartsWith("admin_api_key_required:", StringComparison.Ordinal)
    || ex.Message.StartsWith("utility_deployment_invalid:", StringComparison.Ordinal))
{
    Console.Error.WriteLine(ex.Message);
    Environment.ExitCode = 1;
}
