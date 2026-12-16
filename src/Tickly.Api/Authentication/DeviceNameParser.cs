namespace Tickly.Api.Authentication;

// Turns a User-Agent header into a short label like "Chrome on Windows". The order of the checks matters because
// browsers mention each other in their User-Agent: Edge says Chrome, Chrome says Safari, iOS says Mac OS X.
internal static class DeviceNameParser
{
    public const string UnknownDevice = "Unknown device";

    public static string Parse(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return UnknownDevice;
        }

        var browser = GetBrowser(userAgent);
        var operatingSystem = GetOperatingSystem(userAgent);

        if (browser is null && operatingSystem is null)
        {
            return UnknownDevice;
        }

        if (browser is null)
        {
            return operatingSystem!;
        }

        if (operatingSystem is null)
        {
            return browser;
        }

        return $"{browser} on {operatingSystem}";
    }

    private static string? GetBrowser(string userAgent)
    {
        if (Has(userAgent, "Edg/") || Has(userAgent, "EdgA/") || Has(userAgent, "EdgiOS/"))
        {
            return "Edge";
        }

        if (Has(userAgent, "OPR/") || Has(userAgent, "OPiOS/"))
        {
            return "Opera";
        }

        if (Has(userAgent, "SamsungBrowser/"))
        {
            return "Samsung Internet";
        }

        if (Has(userAgent, "Firefox/") || Has(userAgent, "FxiOS/"))
        {
            return "Firefox";
        }

        if (Has(userAgent, "Chrome/") || Has(userAgent, "CriOS/"))
        {
            return "Chrome";
        }

        if (Has(userAgent, "Safari/"))
        {
            return "Safari";
        }

        if (Has(userAgent, "PostmanRuntime"))
        {
            return "Postman";
        }

        if (Has(userAgent, "curl/"))
        {
            return "curl";
        }

        return null;
    }

    private static string? GetOperatingSystem(string userAgent)
    {
        if (Has(userAgent, "iPhone") || Has(userAgent, "iPad") || Has(userAgent, "iPod"))
        {
            return "iOS";
        }

        if (Has(userAgent, "Android"))
        {
            return "Android";
        }

        if (Has(userAgent, "Windows"))
        {
            return "Windows";
        }

        if (Has(userAgent, "Macintosh") || Has(userAgent, "Mac OS X"))
        {
            return "macOS";
        }

        if (Has(userAgent, "CrOS"))
        {
            return "ChromeOS";
        }

        if (Has(userAgent, "Linux") || Has(userAgent, "X11"))
        {
            return "Linux";
        }

        return null;
    }

    private static bool Has(string userAgent, string value) =>
        userAgent.Contains(value, StringComparison.OrdinalIgnoreCase);
}
