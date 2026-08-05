using System.Net;
using System.Text.RegularExpressions;

namespace NewAuth;

internal sealed class AuthenticatorEntry
{
    private static readonly Regex NameIssuerPattern = new(@"^([^\(]+)\s+\((.*?)\)(.*)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string TypeName { get; init; }
    public required string DefaultIconName { get; init; }
    public string? Skin { get; set; }
    public byte[]? SecretKey { get; init; }
    public int CodeDigits { get; init; } = 6;
    public int PeriodSeconds { get; init; } = 30;
    public long ServerTimeDiffMilliseconds { get; init; }
    public string? Issuer { get; init; }
    public string? Serial { get; init; }
    public string? DeviceId { get; init; }
    public string? SteamData { get; init; }
    public long? Counter { get; init; }
    public bool IsLocked { get; init; }
    public string? Error { get; init; }
    public string IconName => string.IsNullOrWhiteSpace(Skin) ? DefaultIconName : Skin;

    public AuthenticatorVisual GetVisual(long unixTimeMilliseconds)
    {
        if (IsLocked || SecretKey is null)
        {
            return new AuthenticatorVisual(Name, "------", IconName, 1d, IsLocked, Error, Skin);
        }

        long adjustedMilliseconds = unixTimeMilliseconds + ServerTimeDiffMilliseconds;
        long periodMilliseconds = PeriodSeconds * 1000L;
        long counter = Math.DivRem(adjustedMilliseconds, periodMilliseconds, out long elapsed);
        if (elapsed < 0)
        {
            elapsed += periodMilliseconds;
            counter--;
        }

        string code = TotpCalculator.Calculate(SecretKey, counter, CodeDigits);
        double remaining = 1d - (double)elapsed / periodMilliseconds;
        return new AuthenticatorVisual(Name, code, IconName, remaining, false, null, Skin);
    }

    public string ToExportUri()
    {
        if (SecretKey is null)
        {
            throw new InvalidOperationException($"令牌“{Name}”没有可导出的明文密钥。");
        }

        string type = "totp";
        string extraParameters = string.Empty;
        string issuer = Issuer ?? string.Empty;
        string label = Name;

        Match match;
        if (issuer.Length == 0 && (match = NameIssuerPattern.Match(label)).Success)
        {
            issuer = match.Groups[1].Value;
            label = match.Groups[2].Value + match.Groups[3].Value;
        }
        if (issuer.Length != 0)
        {
            string prefix = issuer + " (";
            if (label.StartsWith(prefix, StringComparison.Ordinal))
            {
                int closeParenthesis = label.IndexOf(')', prefix.Length);
                if (closeParenthesis >= prefix.Length)
                {
                    label = label[prefix.Length..closeParenthesis] + label[(closeParenthesis + 1)..];
                }
            }
        }
        if (issuer.Length != 0)
        {
            extraParameters += "&issuer=" + WebUtility.UrlEncode(issuer);
        }

        if (TypeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(Serial))
        {
            extraParameters += "&serial=" + WebUtility.UrlEncode(Serial.Replace("-", string.Empty, StringComparison.Ordinal));
        }
        else if (TypeName.Contains("Steam", StringComparison.OrdinalIgnoreCase))
        {
            extraParameters += "&deviceid=" + WebUtility.UrlEncode(DeviceId ?? string.Empty);
            extraParameters += "&data=" + WebUtility.UrlEncode(SteamData ?? string.Empty);
        }
        else if (TypeName.Contains("HOTP", StringComparison.OrdinalIgnoreCase))
        {
            type = "hotp";
            extraParameters += "&counter=" + (Counter ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrEmpty(Skin))
        {
            string icon = Skin;
            if (Skin.StartsWith("base64:", StringComparison.Ordinal))
            {
                icon = "base64:" + Base32Encoder.Encode(Convert.FromBase64String(Skin[7..]));
            }
            else
            {
                icon = Skin.Replace("Icon.png", string.Empty, StringComparison.Ordinal);
            }
            extraParameters += "&icon=" + WebUtility.UrlEncode(icon);
        }

        string encodedLabel = WebUtility.UrlEncode(label);
        string path = issuer.Length != 0 ? issuer + ":" + encodedLabel : encodedLabel;
        return $"otpauth://{type}/{path}?secret={WebUtility.UrlEncode(Base32Encoder.Encode(SecretKey))}&digits={CodeDigits}{extraParameters}";
    }
}
