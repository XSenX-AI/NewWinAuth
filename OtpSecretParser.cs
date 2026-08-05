using System.Net;

namespace NewAuth;

internal sealed record ParsedOtpSecret(
    byte[] SecretKey,
    int CodeDigits,
    bool IsHotp,
    long Counter,
    string? Label,
    string? Issuer,
    string? Serial,
    string? DeviceId,
    string? Data,
    string? Skin);

internal static class OtpSecretParser
{
    public static ParsedOtpSecret Parse(string input)
    {
        string value = input.Trim();
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || !uri.Scheme.Equals("otpauth", StringComparison.OrdinalIgnoreCase))
        {
            return new ParsedOtpSecret(Base32Encoder.Decode(value), 6, false, 0, null, null, null, null, null, null);
        }

        bool isHotp = uri.Host.Equals("hotp", StringComparison.OrdinalIgnoreCase);
        if (!isHotp && !uri.Host.Equals("totp", StringComparison.OrdinalIgnoreCase)) throw new FormatException();

        Dictionary<string, string> query = ParseQuery(uri.Query);
        if (!query.TryGetValue("secret", out string? secret) || string.IsNullOrWhiteSpace(secret)) throw new FormatException();
        int digits = 6;
        if (query.TryGetValue("digits", out string? digitText) && (!int.TryParse(digitText, out digits) || digits is < 1 or > 9))
        {
            throw new FormatException();
        }
        long counter = 0;
        if (isHotp && query.TryGetValue("counter", out string? counterText) && !long.TryParse(counterText, out counter))
        {
            throw new FormatException();
        }

        string label = WebUtility.UrlDecode(uri.AbsolutePath.TrimStart('/'));
        query.TryGetValue("issuer", out string? issuer);
        if (!string.IsNullOrEmpty(issuer) && label.StartsWith(issuer + ":", StringComparison.OrdinalIgnoreCase))
        {
            label = label[(issuer.Length + 1)..];
        }
        else if (string.IsNullOrEmpty(issuer))
        {
            int separator = label.IndexOf(':');
            if (separator > 0)
            {
                issuer = label[..separator];
                label = label[(separator + 1)..];
            }
        }

        string? skin = null;
        if (query.TryGetValue("icon", out string? icon) && !string.IsNullOrWhiteSpace(icon))
        {
            skin = icon.StartsWith("base64:", StringComparison.OrdinalIgnoreCase)
                ? "base64:" + Convert.ToBase64String(Base32Encoder.Decode(icon[7..]))
                : icon + "Icon.png";
        }

        query.TryGetValue("serial", out string? serial);
        query.TryGetValue("deviceid", out string? deviceId);
        query.TryGetValue("data", out string? data);
        return new ParsedOtpSecret(Base32Encoder.Decode(secret), digits, isHotp, counter, label, issuer, serial, deviceId, data, skin);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);
        foreach (string pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = pair.IndexOf('=');
            string key = separator >= 0 ? pair[..separator] : pair;
            string value = separator >= 0 ? pair[(separator + 1)..] : string.Empty;
            values[WebUtility.UrlDecode(key)] = WebUtility.UrlDecode(value);
        }
        return values;
    }
}
