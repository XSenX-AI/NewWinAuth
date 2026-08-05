using System.Globalization;

namespace NewAuth;

internal static class AppText
{
    public static bool Chinese => CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    public static string Rename => Chinese ? "重命名" : "Rename";
    public static string RenameTitle => Chinese ? "重命名令牌" : "Rename Token";
    public static string RenamePrompt => Chinese ? "请输入新的令牌名称：" : "Enter a new token name:";
    public static string CopyCode => Chinese ? "复制动态密码" : "Copy Code";
    public static string DeleteToken => Chinese ? "删除令牌" : "Delete Token";
    public static string DeleteConfirm(string name) => Chinese ? $"确定删除令牌“{name}”吗？" : $"Delete token \"{name}\"?";
    public static string ShowSecret => Chinese ? "显示令牌密钥" : "Show Secret Key";
    public static string SecretKey => Chinese ? "令牌密钥" : "Secret Key";
    public static string Close => Chinese ? "关闭" : "Close";
    public static string Ok => Chinese ? "确定" : "OK";
    public static string Cancel => Chinese ? "取消" : "Cancel";
    public static string TokenUnavailable => Chinese ? "该令牌没有可显示的明文密钥。" : "This token has no readable secret key.";
    public static string SetIcon => Chinese ? "设置图标" : "Icon";
    public static string UseDefaultIcon => Chinese ? "使用默认图标" : "Use Default Icon";
    public static string CustomIcon => Chinese ? "自定义" : "Custom";
    public static string ChooseIcon => Chinese ? "选择图标" : "Choose Icon";
    public static string Export => Chinese ? "导出" : "Export";
    public static string About => Chinese ? "关于" : "About";
    public static string ExportTitle => Chinese ? "导出令牌配置" : "Export Token Configuration";
    public static string Settings => Chinese ? "设置" : "Settings";
    public static string AddToken => Chinese ? "添加令牌" : "Add";
    public static string AddAuthenticator(string provider) => Chinese ? $"添加{provider}令牌" : $"Add {provider} Authenticator";
    public static string AddGenericAuthenticator => Chinese ? "添加通用令牌" : "Add Authenticator";
    public static string TokenName => Chinese ? "令牌名称" : "Name";
    public static string Icon => Chinese ? "图标" : "Icon";
    public static string SecretCodePlaceholder => Chinese ? "密钥" : "Secret Code";
    public static string VerifyToken => Chinese ? "验证令牌" : "Verify Authenticator";
    public static string NameRequired => Chinese ? "请输入令牌名称。" : "Enter a token name.";
    public static string InvalidSecret => Chinese ? "Secret Code 无效。" : "The Secret Code is invalid.";
    public static string VerifyRequired => Chinese ? "请先验证令牌。" : "Verify the authenticator first.";
    public static string Import => Chinese ? "导入" : "Import";
    public static string ImportTitle => Chinese ? "导入令牌" : "Import Authenticators";
    public static string DuplicateToken => Chinese ? "请勿重复添加令牌！" : "Do not add duplicate authenticators!";
    public static string ImportResult(int imported, int duplicates, int invalid) => Chinese
        ? $"已导入 {imported} 个令牌，跳过 {duplicates} 个重复令牌和 {invalid} 个无效或加密令牌。"
        : $"Imported {imported} authenticators; skipped {duplicates} duplicates and {invalid} invalid or encrypted entries.";
}
