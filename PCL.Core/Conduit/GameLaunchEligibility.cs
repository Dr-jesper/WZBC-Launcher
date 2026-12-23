using System;
using PCL.Core.Minecraft.Profile.Models;

namespace PCL.Core.Conduit;

/// <summary>Shared launch gate. Microsoft profiles are admitted only after MicrosoftProvider
/// has completed entitlement and Java-profile checks. Other profile types retain their
/// existing local or third-party admission policies.</summary>
public static class GameLaunchEligibility
{
    // Imported Authlib roles acquire their first token by authenticating for the selected UUID.
    public static void EnsureCanEnterLogin(McProfile? profile)
    {
        if (profile?.ProfileType == ProfileType.Microsoft ||
            (profile?.ProfileType == ProfileType.Authlib && string.IsNullOrWhiteSpace(profile.AccessToken) &&
             !string.IsNullOrWhiteSpace(profile.Server) && !string.IsNullOrWhiteSpace(profile.LoginName) &&
             !string.IsNullOrWhiteSpace(profile.Password)))
            EnsureCanStartPrecheck(profile);
        else
            EnsureCanStart(profile);
    }

    /// <summary>Runs before authentication. Expiry is deliberately not checked here so the
    /// login loader can refresh an expired session; <see cref="EnsureCanStart"/> runs after it.</summary>
    public static void EnsureCanStartPrecheck(McProfile? profile)
    {
        if (profile is null)
            throw new InvalidOperationException("未选择账号，无法启动游戏。");
        if (profile.ProfileType is not (ProfileType.Microsoft or ProfileType.Offline or ProfileType.Authlib or ProfileType.YggdrasilConnect))
            throw new InvalidOperationException("不支持的账号类型，无法启动游戏。");
        if (profile.AuthenticationInvalidated)
            throw new InvalidOperationException("账号认证已失效，请重新登录。");
    }

    public static void EnsureCanStart(McProfile? profile)
    {
        if (profile is null)
            throw new InvalidOperationException("未选择账号，无法启动游戏。");
        if (string.IsNullOrWhiteSpace(profile.ProfileId) || string.IsNullOrWhiteSpace(profile.UserName) ||
            string.IsNullOrWhiteSpace(profile.Uuid))
            throw new InvalidOperationException("账号资料不完整，无法启动游戏。");
        if (profile.AuthenticationInvalidated)
            throw new InvalidOperationException("账号认证已失效，请重新登录。");

        switch (profile.ProfileType)
        {
            case ProfileType.Microsoft:
                // MicrosoftProvider calls CheckLicenseAsync and GetProfileAsync before
                // storing this profile. A usable Minecraft token is the only cached
                // evidence accepted here, and expiration is checked separately.
                if (string.IsNullOrWhiteSpace(profile.AccessToken) || profile.IsExpired)
                    throw new InvalidOperationException("微软正版会话已过期，请重新登录。");
                break;
            case ProfileType.Authlib:
            case ProfileType.YggdrasilConnect:
                if (string.IsNullOrWhiteSpace(profile.AccessToken) || string.IsNullOrWhiteSpace(profile.Server))
                    throw new InvalidOperationException("第三方认证资料不完整，无法启动游戏。");
                break;
            case ProfileType.Offline:
                // Offline is intentionally limited by LaunchAccountPolicy for club
                // destinations. Ordinary local instances retain the upstream path.
                break;
            default:
                throw new InvalidOperationException("不支持的账号类型，无法启动游戏。");
        }
    }
}

