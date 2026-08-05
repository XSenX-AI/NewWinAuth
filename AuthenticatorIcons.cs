namespace NewAuth;

internal sealed record AuthenticatorIconChoice(string Name, string FileName);
internal sealed record AuthenticatorIconGroup(string Name, string GroupIcon, IReadOnlyList<AuthenticatorIconChoice> Icons);

internal static class AuthenticatorIcons
{
    public static readonly IReadOnlyList<AuthenticatorIconChoice> General =
    [
        new("NewWinAuth", "NewWinAuthIcon.png")
    ];

    public static readonly IReadOnlyList<AuthenticatorIconGroup> Groups =
    [
        new("Google", "GoogleIcon.png",
        [
            new("Google", "GoogleIcon.png"),
            new("Chrome", "ChromeIcon.png"),
            new("Google (Blue)", "Google2Icon.png"),
            new("Authenticator (Alternative)", "GoogleAuthenticator2Icon.png"),
            new("GMail", "GMailIcon.png")
        ]),
        new("Games", "BattleNetAuthenticatorIcon.png",
        [
            new("Battle.Net", "BattleNetAuthenticatorIcon.png"),
            new("World of Warcraft", "WarcraftIcon.png"),
            new("Diablo III", "DiabloIcon.png"),
            new("Steam", "SteamAuthenticatorIcon.png"),
            new("Steam (Circle)", "SteamIcon.png"),
            new("EA", "EAIcon.png"),
            new("EA (White)", "EA2Icon.png"),
            new("EA (Black)", "EA3Icon.png"),
            new("Origin", "OriginIcon.png"),
            new("ArenaNet", "ArenaNetIcon.png"),
            new("Guild Wars 2", "GuildWarsAuthenticatorIcon.png"),
            new("Trion", "TrionAuthenticatorIcon.png"),
            new("Glyph", "GlyphIcon.png"),
            new("ArcheAge", "ArcheAgeIcon.png"),
            new("Rift", "RiftIcon.png"),
            new("Defiance", "DefianceIcon.png"),
            new("WildStar", "WildstarIcon.png"),
            new("Firefall", "FirefallIcon.png"),
            new("RuneScape", "RuneScapeIcon.png"),
            new("SWTOR", "Swtor.png"),
            new("SWTOR (Empire)", "SwtorEmpire.png"),
            new("SWTOR (Republic)", "SwtorRepublic.png")
        ]),
        new("Software", "MicrosoftAuthenticatorIcon.png",
        [
            new("Microsoft", "MicrosoftAuthenticatorIcon.png"),
            new("Windows 8", "Windows8Icon.png"),
            new("Windows 7", "Windows7Icon.png"),
            new("Windows Phone", "WindowsPhoneIcon.png"),
            new("Android", "AndroidIcon.png"),
            new("Apple", "AppleIcon.png"),
            new("Apple (Black)", "AppleWhiteIcon.png"),
            new("Apple (Color)", "AppleColorIcon.png"),
            new("Mac", "MacIcon.png"),
            new("BitBucket", "BitBucketIcon.png"),
            new("DigitalOcean", "DigitalOceanIcon.png"),
            new("Dreamhost", "DreamhostIcon.png"),
            new("DropBox", "DropboxIcon.png"),
            new("DropBox (White)", "DropboxWhiteIcon.png"),
            new("Evernote", "EvernoteIcon.png"),
            new("Git", "GitIcon.png"),
            new("GitHub", "GitHubIcon.png"),
            new("GitHub (White)", "GitHub2Icon.png"),
            new("GitLab", "GitLabIcon.png"),
            new("GitLab (Fox)", "GitLabFox2Icon.png"),
            new("IFTTT", "IFTTTIcon.png"),
            new("Itch.io", "ItchIcon.png"),
            new("KickStarter", "KickStarterIcon.png"),
            new("LastPass", "LastPassIcon.png"),
            new("Name.io", "NameIcon.png"),
            new("Teamviewer", "TeamviewerIcon.png"),
            new("Amazon", "AmazonIcon.png"),
            new("Amazon AWS", "AmazonAWSIcon.png"),
            new("PayPal", "PayPalIcon.png")
        ]),
        new("Crypto", "BitcoinIcon.png",
        [
            new("Bitcoin", "BitcoinIcon.png"),
            new("Bitcoin Gold", "BitcoinGoldIcon.png"),
            new("Bitcoin Euro", "BitcoinEuroIcon.png"),
            new("Litecoin", "LitecoinIcon.png"),
            new("Dogecoin", "DogeIcon.png")
        ]),
        new("Social", "FacebookIcon.png",
        [
            new("eBay", "eBayIcon.png"),
            new("Facebook", "FacebookIcon.png"),
            new("Flickr", "FlickrIcon.png"),
            new("Instagram", "InstagramIcon.png"),
            new("LinkedIn", "LinkedinIcon.png"),
            new("Tumblr", "TumblrIcon.png"),
            new("Tumblr (Flat)", "Tumblr2Icon.png"),
            new("Twitter", "TwitterIcon.png"),
            new("Wordpress", "WordpressIcon.png"),
            new("Wordpress (B&W)", "WordpressWhiteIcon.png"),
            new("Yahoo", "YahooIcon.png")
        ])
    ];
}
