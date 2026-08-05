using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace NewAuth;

internal sealed record ImportResult(int Imported, int Duplicates, int Invalid);

internal sealed class DuplicateTokenException : InvalidOperationException
{
    public DuplicateTokenException() : base(AppText.DuplicateToken) { }
}

internal static class NewWinAuthXmlLoader
{
    public const string FileName = "NewAuth.xml";

    public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, FileName);

    public static IReadOnlyList<AuthenticatorEntry> Load()
    {
        EnsureConfigExists();

        XmlReaderSettings settings = new()
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true
        };

        using XmlReader reader = XmlReader.Create(ConfigPath, settings);
        XDocument document = XDocument.Load(reader, LoadOptions.None);
        XElement root = document.Root ?? throw new InvalidDataException("NewAuth.xml 没有根节点。");
        if (!NameEquals(root, "WinAuth"))
        {
            throw new InvalidDataException("NewAuth.xml 不是原版 XML 格式：根节点必须是 <WinAuth>。");
        }

        if (HasEncryption(root))
        {
            throw new NotSupportedException("NewAuth.xml 的根节点已加密，当前轻量版本不接入解密。");
        }

        List<AuthenticatorEntry> entries = [];
        foreach (XElement element in root.Descendants().Where(node => NameEquals(node, "WinAuthAuthenticator")))
        {
            if (element.Ancestors().Any(HasEncryption))
            {
                continue;
            }

            entries.Add(ParseAuthenticator(element));
        }

        return entries;
    }

    private static void EnsureConfigExists()
    {
        if (File.Exists(ConfigPath))
        {
            return;
        }

        XmlWriterSettings settings = new()
        {
            Encoding = new System.Text.UTF8Encoding(false),
            Indent = true,
            NewLineChars = Environment.NewLine
        };

        try
        {
            using FileStream stream = new(ConfigPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using XmlWriter writer = XmlWriter.Create(stream, settings);
            writer.WriteStartDocument();
            writer.WriteStartElement("WinAuth");
            writer.WriteAttributeString("version", "3.2");
            writer.WriteElementString("alwaysontop", "true");
            writer.WriteElementString("usetrayicon", "false");
            writer.WriteElementString("autosize", "true");
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }
        catch (IOException) when (File.Exists(ConfigPath))
        {
            // Another instance created the configuration first.
        }
    }

    private static AuthenticatorEntry ParseAuthenticator(XElement element)
    {
        string id = (string?)element.Attribute("id") ?? string.Empty;
        string typeName = (string?)element.Attribute("type") ?? "WinAuth.Authenticator";
        string? name = ChildValue(element, "name")?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            name = DisplayType(typeName);
        }

        XElement? data = element.Elements().FirstOrDefault(node => NameEquals(node, "authenticatordata"));
        if (data is null)
        {
            return LockedEntry(id, name, typeName, ChildValue(element, "skin"), "缺少 <authenticatordata> 节点。", false);
        }

        if (HasEncryption(data))
        {
            return LockedEntry(id, name, typeName, ChildValue(element, "skin"), "认证器数据已加密。", true);
        }

        string? secretData = ChildValue(data, "secretdata");
        if (string.IsNullOrWhiteSpace(secretData))
        {
            return LockedEntry(id, name, typeName, ChildValue(element, "skin"), "缺少 <secretdata>。", false);
        }

        try
        {
            string[] secretParts = secretData.Split('|');
            string baseData = secretParts[0];
            string[] fields = baseData.Split('\t');
            string keyHex = fields[0].Trim();
            string? serial = null;
            byte[] secretKey;
            if (typeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase) && secretParts.Length == 1 && fields.Length == 1 && keyHex.Length > 40)
            {
                secretKey = Convert.FromHexString(keyHex[..40]);
                serial = DecodeUtf8Hex(keyHex[40..]);
            }
            else
            {
                secretKey = Convert.FromHexString(keyHex);
            }
            int digits = fields.Length > 1 && int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedDigits)
                ? parsedDigits
                : 6;
            if (secretKey.Length == 0 || digits is < 1 or > 9)
            {
                throw new FormatException("密钥或验证码位数无效。");
            }

            long.TryParse(ChildValue(data, "servertimediff"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long serverTimeDiff);
            string? deviceId = null;
            string? steamData = null;
            long? counter = null;
            if (typeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase) && secretParts.Length > 1)
            {
                int serialIndex = secretParts.Length == 3 ? 2 : 1;
                serial = DecodeUtf8Hex(secretParts[serialIndex]);
            }
            else if (typeName.Contains("Steam", StringComparison.OrdinalIgnoreCase))
            {
                serial = secretParts.Length > 1 ? DecodeUtf8Hex(secretParts[1]) : null;
                deviceId = secretParts.Length > 2 ? DecodeUtf8Hex(secretParts[2]) : null;
                steamData = secretParts.Length > 3 ? DecodeUtf8Hex(secretParts[3]) : string.Empty;
                if (!string.IsNullOrEmpty(steamData) && steamData[0] != '{')
                {
                    steamData = "{\"revocation_code\":\"" + steamData + "\"}";
                }
            }
            else if (typeName.Contains("HOTP", StringComparison.OrdinalIgnoreCase))
            {
                counter = secretParts.Length > 1 && long.TryParse(secretParts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedCounter)
                    ? parsedCounter
                    : 0;
            }

            return new AuthenticatorEntry
            {
                Id = id,
                Name = name,
                TypeName = typeName,
                DefaultIconName = IconFor(typeName),
                Skin = ChildValue(element, "skin"),
                SecretKey = secretKey,
                CodeDigits = digits,
                ServerTimeDiffMilliseconds = serverTimeDiff,
                Issuer = IssuerFor(typeName),
                Serial = serial,
                DeviceId = deviceId,
                SteamData = steamData,
                Counter = counter
            };
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            return LockedEntry(id, name, typeName, ChildValue(element, "skin"), $"secretdata 格式错误：{exception.Message}", false);
        }
    }

    public static void UpdateSkin(string id, string? skin)
        => UpdateAuthenticatorValue(id, "skin", skin ?? string.Empty);

    public static void UpdateName(string id, string name)
        => UpdateAuthenticatorValue(id, "name", name);

    public static void DeleteAuthenticator(string id)
    {
        XmlDocument document = LoadEditableDocument();
        XmlElement authenticator = FindAuthenticator(document, id);
        authenticator.ParentNode?.RemoveChild(authenticator);
        SaveEditableDocument(document);
    }

    public static string AddAuthenticator(string name, string typeName, string? skin, ReadOnlySpan<byte> secretKey, int digits)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("令牌名称不能为空。", nameof(name));
        if (secretKey.IsEmpty) throw new ArgumentException("令牌密钥不能为空。", nameof(secretKey));
        if (digits is < 1 or > 9) throw new ArgumentOutOfRangeException(nameof(digits));

        XmlDocument document = LoadEditableDocument();
        XmlElement root = document.DocumentElement ?? throw new InvalidDataException("NewAuth.xml 没有根节点。");
        if (!root.Name.Equals("WinAuth", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("NewAuth.xml 不是原版 XML 格式：根节点必须是 <WinAuth>。");
        }
        foreach (byte[] existing in EnumerateSecretKeys(document))
        {
            if (secretKey.SequenceEqual(existing)) throw new DuplicateTokenException();
        }

        string id = Guid.NewGuid().ToString();
        XmlElement authenticator = CreateAuthenticatorElement(document, id, name.Trim(), typeName, skin, BuildSecretData(secretKey, digits));
        root.AppendChild(authenticator);
        SaveEditableDocument(document);
        return id;
    }

    public static ImportResult Import(string sourcePath)
    {
        string content = File.ReadAllText(sourcePath);
        XmlDocument target = LoadEditableDocument();
        XmlElement targetRoot = target.DocumentElement ?? throw new InvalidDataException("NewAuth.xml 没有根节点。");
        if (!targetRoot.Name.Equals("WinAuth", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("NewAuth.xml 不是原版 XML 格式：根节点必须是 <WinAuth>。");

        HashSet<string> knownSecrets = EnumerateSecretKeys(target).Select(Convert.ToHexString).ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> usedIds = target.GetElementsByTagName("WinAuthAuthenticator").OfType<XmlElement>()
            .Select(element => element.GetAttribute("id")).Where(id => id.Length != 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int imported = 0;
        int duplicates = 0;
        int invalid = 0;

        if (content.AsSpan().TrimStart().StartsWith("<", StringComparison.Ordinal))
        {
            XDocument source = LoadDocument(sourcePath);
            XElement root = source.Root ?? throw new InvalidDataException("导入 XML 没有根节点。");
            if (!NameEquals(root, "WinAuth")) throw new InvalidDataException("导入文件不是原版 WinAuth XML 格式。");
            if (HasEncryption(root)) throw new NotSupportedException("不能导入根节点已加密的 XML。");

            foreach (XElement element in root.Descendants().Where(node => NameEquals(node, "WinAuthAuthenticator")))
            {
                if (element.Ancestors().Any(HasEncryption)) { invalid++; continue; }
                AuthenticatorEntry entry = ParseAuthenticator(element);
                if (entry.SecretKey is null || entry.IsLocked) { invalid++; continue; }
                if (!knownSecrets.Add(Convert.ToHexString(entry.SecretKey))) { duplicates++; continue; }

                using XmlReader elementReader = element.CreateReader();
                elementReader.MoveToContent();
                if (target.ReadNode(elementReader) is not XmlElement importedElement) { invalid++; continue; }
                string id = importedElement.GetAttribute("id");
                if (id.Length == 0 || !usedIds.Add(id))
                {
                    id = Guid.NewGuid().ToString();
                    importedElement.SetAttribute("id", id);
                    usedIds.Add(id);
                }
                targetRoot.AppendChild(importedElement);
                imported++;
            }
        }
        else
        {
            foreach (string sourceLine in content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                string line = sourceLine.Trim();
                if (line.Length == 0) continue;
                try
                {
                    ParsedOtpSecret parsed = OtpSecretParser.Parse(line);
                    if (!knownSecrets.Add(Convert.ToHexString(parsed.SecretKey))) { duplicates++; continue; }
                    string typeName = ImportedTypeName(parsed);
                    string label = string.IsNullOrWhiteSpace(parsed.Label) ? "Imported" : parsed.Label;
                    string name = string.IsNullOrWhiteSpace(parsed.Issuer) ? label : $"{parsed.Issuer} ({label})";
                    string id = Guid.NewGuid().ToString();
                    usedIds.Add(id);
                    targetRoot.AppendChild(CreateAuthenticatorElement(target, id, name, typeName, parsed.Skin, BuildImportedSecretData(parsed)));
                    imported++;
                }
                catch (Exception exception) when (exception is FormatException or UriFormatException or ArgumentException)
                {
                    invalid++;
                }
            }
        }

        if (imported != 0) SaveEditableDocument(target);
        return new ImportResult(imported, duplicates, invalid);
    }

    public static void Export(string destinationPath)
    {
        string source = Path.GetFullPath(ConfigPath);
        string destination = Path.GetFullPath(destinationPath);
        if (source.Equals(destination, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("导出文件不能覆盖正在使用的 NewAuth.xml。");
        }

        string[] lines = Load()
            .Where(entry => !entry.IsLocked && entry.SecretKey is not null)
            .Select(entry => entry.ToExportUri())
            .ToArray();
        string content = lines.Length == 0 ? string.Empty : string.Join("\r\n", lines) + "\r\n";
        File.WriteAllText(destination, content, new UTF8Encoding(false));
    }

    private static void UpdateAuthenticatorValue(string id, string elementName, string value)
    {
        XmlDocument document = LoadEditableDocument();
        XmlElement authenticator = FindAuthenticator(document, id);
        XmlElement? valueElement = authenticator.ChildNodes.OfType<XmlElement>()
            .FirstOrDefault(element => element.Name.Equals(elementName, StringComparison.OrdinalIgnoreCase));
        if (valueElement is null)
        {
            valueElement = document.CreateElement(elementName);
            XmlNode? authenticatorData = authenticator.ChildNodes.OfType<XmlElement>()
                .FirstOrDefault(element => element.Name.Equals("authenticatordata", StringComparison.OrdinalIgnoreCase));
            authenticator.InsertBefore(valueElement, authenticatorData);
        }
        valueElement.InnerText = value;
        SaveEditableDocument(document);
    }

    private static void AppendElement(XmlDocument document, XmlElement parent, string name, string value)
    {
        XmlElement element = document.CreateElement(name);
        element.InnerText = value;
        parent.AppendChild(element);
    }

    private static XmlElement CreateAuthenticatorElement(XmlDocument document, string id, string name, string typeName, string? skin, string secretData)
    {
        XmlElement authenticator = document.CreateElement("WinAuthAuthenticator");
        authenticator.SetAttribute("id", id);
        authenticator.SetAttribute("type", typeName);
        AppendElement(document, authenticator, "name", name);
        AppendElement(document, authenticator, "created", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
        AppendElement(document, authenticator, "autorefresh", "true");
        AppendElement(document, authenticator, "allowcopy", "true");
        AppendElement(document, authenticator, "copyoncode", "false");
        AppendElement(document, authenticator, "hideserial", "false");
        AppendElement(document, authenticator, "skin", skin ?? string.Empty);
        XmlElement data = document.CreateElement("authenticatordata");
        AppendElement(document, data, "servertimediff", "0");
        AppendElement(document, data, "lastservertime", "0");
        AppendElement(document, data, "secretdata", secretData);
        authenticator.AppendChild(data);
        return authenticator;
    }

    private static string BuildSecretData(ReadOnlySpan<byte> secretKey, int digits)
        => Convert.ToHexString(secretKey) + "\t" + digits.ToString(CultureInfo.InvariantCulture);

    private static string BuildImportedSecretData(ParsedOtpSecret parsed)
    {
        string data = BuildSecretData(parsed.SecretKey, parsed.CodeDigits);
        string typeName = ImportedTypeName(parsed);
        if (typeName.Contains("Steam", StringComparison.OrdinalIgnoreCase))
            data += "|" + EncodeUtf8Hex(parsed.Serial) + "|" + EncodeUtf8Hex(parsed.DeviceId) + "|" + EncodeUtf8Hex(parsed.Data);
        else if (typeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase))
            data += "|" + EncodeUtf8Hex(parsed.Serial);
        else if (parsed.IsHotp)
            data += "|" + parsed.Counter.ToString(CultureInfo.InvariantCulture);
        return data;
    }

    private static string ImportedTypeName(ParsedOtpSecret parsed)
    {
        if (parsed.IsHotp) return "WinAuth.HOTPAuthenticator";
        if (!string.IsNullOrEmpty(parsed.DeviceId) || !string.IsNullOrEmpty(parsed.Data) || parsed.Issuer?.Equals("Steam", StringComparison.OrdinalIgnoreCase) == true)
            return "WinAuth.SteamAuthenticator";
        if (!string.IsNullOrEmpty(parsed.Serial) || parsed.Issuer?.Equals("BattleNet", StringComparison.OrdinalIgnoreCase) == true)
            return "WinAuth.BattleNetAuthenticator";
        if (parsed.Issuer?.Equals("Trion", StringComparison.OrdinalIgnoreCase) == true) return "WinAuth.TrionAuthenticator";
        if (parsed.Issuer?.Equals("Microsoft", StringComparison.OrdinalIgnoreCase) == true || parsed.Skin?.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) == true)
            return "WinAuth.MicrosoftAuthenticator";
        return "WinAuth.GoogleAuthenticator";
    }

    private static string EncodeUtf8Hex(string? value) => string.IsNullOrEmpty(value) ? string.Empty : Convert.ToHexString(Encoding.UTF8.GetBytes(value));

    private static IEnumerable<byte[]> EnumerateSecretKeys(XmlDocument document)
    {
        foreach (XmlElement authenticator in document.GetElementsByTagName("WinAuthAuthenticator").OfType<XmlElement>())
        {
            XmlElement? data = authenticator.ChildNodes.OfType<XmlElement>()
                .FirstOrDefault(element => element.Name.Equals("authenticatordata", StringComparison.OrdinalIgnoreCase));
            if (data is null || data.HasAttribute("encrypted")) continue;
            string? secretData = data.ChildNodes.OfType<XmlElement>()
                .FirstOrDefault(element => element.Name.Equals("secretdata", StringComparison.OrdinalIgnoreCase))?.InnerText;
            if (string.IsNullOrWhiteSpace(secretData)) continue;
            string keyHex = secretData.Split('|', 2)[0].Split('\t', 2)[0].Trim();
            if (authenticator.GetAttribute("type").Contains("BattleNet", StringComparison.OrdinalIgnoreCase) && keyHex.Length > 40)
                keyHex = keyHex[..40];
            byte[] key;
            try { key = Convert.FromHexString(keyHex); }
            catch (FormatException) { continue; }
            if (key.Length != 0) yield return key;
        }
    }

    private static XDocument LoadDocument(string path)
    {
        XmlReaderSettings settings = new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true, IgnoreWhitespace = true };
        using XmlReader reader = XmlReader.Create(path, settings);
        return XDocument.Load(reader, LoadOptions.None);
    }

    private static XmlDocument LoadEditableDocument()
    {
        XmlDocument document = new() { PreserveWhitespace = true, XmlResolver = null };
        document.Load(ConfigPath);
        return document;
    }

    private static XmlElement FindAuthenticator(XmlDocument document, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidDataException("该令牌没有原版 XML id，无法保存修改。");
        }

        return document.GetElementsByTagName("WinAuthAuthenticator")
            .OfType<XmlElement>()
            .FirstOrDefault(element => element.GetAttribute("id").Equals(id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("NewAuth.xml 中找不到要修改的令牌。");
    }

    private static void SaveEditableDocument(XmlDocument document)
    {
        string temporaryPath = ConfigPath + ".tmp";
        try
        {
            XmlWriterSettings settings = new()
            {
                Encoding = new System.Text.UTF8Encoding(true),
                Indent = false,
                NewLineHandling = NewLineHandling.None
            };
            using (FileStream stream = new(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (XmlWriter writer = XmlWriter.Create(stream, settings))
            {
                document.Save(writer);
            }
            File.Move(temporaryPath, ConfigPath, true);
        }
        catch
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            throw;
        }
    }

    private static AuthenticatorEntry LockedEntry(string id, string name, string typeName, string? skin, string error, bool isLocked) => new()
    {
        Id = id,
        Name = name,
        TypeName = typeName,
        DefaultIconName = IconFor(typeName),
        Skin = skin,
        IsLocked = isLocked,
        Error = error
    };

    private static bool HasEncryption(XElement element) => !string.IsNullOrWhiteSpace((string?)element.Attribute("encrypted"));
    private static bool NameEquals(XElement element, string name) => element.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase);
    private static string? ChildValue(XElement element, string name) => element.Elements().FirstOrDefault(node => NameEquals(node, name))?.Value;
    private static string? DecodeUtf8Hex(string value) => value.Length == 0 ? null : Encoding.UTF8.GetString(Convert.FromHexString(value));

    private static string? IssuerFor(string typeName)
    {
        if (typeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase)) return "BattleNet";
        if (typeName.Contains("Steam", StringComparison.OrdinalIgnoreCase)) return "Steam";
        if (typeName.Contains("Trion", StringComparison.OrdinalIgnoreCase) || typeName.Contains("Glyph", StringComparison.OrdinalIgnoreCase)) return "Trion";
        return null;
    }

    private static string DisplayType(string typeName)
    {
        string name = typeName.Split('.').Last().Replace("Authenticator", string.Empty, StringComparison.OrdinalIgnoreCase);
        return string.IsNullOrWhiteSpace(name) ? "Authenticator" : name;
    }

    private static string IconFor(string typeName)
    {
        if (typeName.Contains("Steam", StringComparison.OrdinalIgnoreCase)) return "SteamAuthenticatorIcon.png";
        if (typeName.Contains("BattleNet", StringComparison.OrdinalIgnoreCase)) return "BattleNetAuthenticatorIcon.png";
        if (typeName.Contains("GuildWars", StringComparison.OrdinalIgnoreCase)) return "GuildWarsAuthenticatorIcon.png";
        if (typeName.Contains("Trion", StringComparison.OrdinalIgnoreCase) || typeName.Contains("Glyph", StringComparison.OrdinalIgnoreCase)) return "GlyphIcon.png";
        if (typeName.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)) return "MicrosoftAuthenticatorIcon.png";
        if (typeName.Contains("Google", StringComparison.OrdinalIgnoreCase)) return "GoogleIcon.png";
        return "NewWinAuthIcon.png";
    }
}
