namespace Exchange.Api.Options
{
    public sealed class ApiOptions
    {
        public string ApiKey { get; set; } = "";
        public string UtilityPath { get; set; } = "";
        public bool EnableExchange { get; set; } = true;

        public void ValidateKey()
        {
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                throw new InvalidOperationException("admin_api_key_required: AdminApi:ApiKey is required.");
            }
        }
    }
}