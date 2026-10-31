namespace Exchange.Api.Services
{
    // Retain only safe categories: raw OS/configuration exceptions must not cross this boundary.
    public sealed class UtilityLaunchException(string code, string category) : Exception(code + ": " + category)
    {
        public string Code { get; } = code;
        public string Category { get; } = category;
    }
}