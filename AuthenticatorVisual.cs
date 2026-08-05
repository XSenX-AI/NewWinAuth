namespace NewAuth;

public sealed record AuthenticatorVisual(string Name, string Code, string IconName, double RemainingFraction = 1d, bool IsLocked = false, string? Status = null, string? Skin = null);
