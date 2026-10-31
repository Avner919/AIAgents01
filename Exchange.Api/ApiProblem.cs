using Microsoft.AspNetCore.Mvc;

namespace Exchange.Api
{
    public static class ApiProblem
    {
        public static ProblemDetails Create(int status, string code)
        {
            var title = code switch
            {
                "unauthorized" => "Unauthorized",
                "invalid_request" => "Invalid request",
                "unsupported_client_override" => "Client override is not supported",
                "utility_unavailable" => "Utility executable or required deployment asset is unavailable",
                "client_executable_invalid" => "Default client executable or working directory is unavailable",
                "exchange_configuration_invalid" => "Exchange configuration is invalid",
                "utility_start_failed" => "Utility process could not be started",
                _ => "Request could not be completed"
            };
            return new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } };
        }
    }
}