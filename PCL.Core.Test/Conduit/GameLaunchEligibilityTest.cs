using System;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PCL.Core.Conduit;
using PCL.Core.Minecraft.Profile.Models;

namespace PCL.Core.Test.Conduit;

[TestClass]
public sealed class GameLaunchEligibilityTest
{
    [TestMethod]
    public void SharedLaunchAndScriptPipelineRetainsEligibilityGuards()
    {
        // Source wiring contract, not an end-to-end UI/game test. The app cannot
        // be loaded in core tests without initializing the desktop runtime.
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LaunchPipelineSource")!;
        using var reader = new StreamReader(stream);
        var source = reader.ReadToEnd().Replace("\r\n", "\n");
        StringAssert.Contains(source, "private static void McLaunchPrecheck()\n    {\n        GameLaunchEligibility.EnsureCanStartPrecheck(ProfileService.Current);");
        StringAssert.Contains(source, "private static void EnsureLaunchAccount(bool authenticated)\n    {\n        var profile = ProfileService.Current;\n        GameLaunchEligibility.EnsureCanStart(profile);");
        StringAssert.Contains(source, "private static void McLaunchCustom(ModLoader.LoaderTask<int, int> loader)\n    {\n        EnsureLaunchAccount(authenticated: true);");
        StringAssert.Contains(source, "private static void McLaunchRun(ModLoader.LoaderTask<int, Process> loader)\n    {\n        EnsureLaunchAccount(authenticated: true);");
        Assert.IsTrue(source.IndexOf("McLaunchPrecheck();", StringComparison.Ordinal) <
                      source.IndexOf("ModDownload.DlClientFix(", StringComparison.Ordinal));
        var custom = source.IndexOf("private static void McLaunchCustom(", StringComparison.Ordinal);
        Assert.IsTrue(custom < source.IndexOf("currentLaunchOptions.SaveBatch", custom, StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(ProfileType.Microsoft)]
    [DataRow(ProfileType.Offline)]
    [DataRow(ProfileType.Authlib)]
    [DataRow(ProfileType.YggdrasilConnect)]
    public void ValidProfilesPass(ProfileType type)
    {
        GameLaunchEligibility.EnsureCanStartPrecheck(Profile(type));
        GameLaunchEligibility.EnsureCanStart(Profile(type));
    }

    [TestMethod]
    public void MicrosoftInvalidatedEmptyAndExpiredProfilesAreRejected()
    {
        var invalidated = Profile(ProfileType.Microsoft);
        invalidated.AuthenticationInvalidated = true;
        var empty = Profile(ProfileType.Microsoft);
        empty.AccessToken = "";
        var expired = Profile(ProfileType.Microsoft);
        expired.ExpiresAt = DateTimeOffset.UtcNow.AddHours(-1);
        AssertReason(invalidated, "认证已失效");
        AssertReason(empty, "会话已过期");
        AssertReason(expired, "会话已过期");
    }

    [TestMethod]
    [DataRow(ProfileType.Authlib)]
    [DataRow(ProfileType.YggdrasilConnect)]
    public void ThirdPartyProfilesRequireServerAndToken(ProfileType type)
    {
        var noServer = Profile(type);
        noServer.Server = null;
        var noToken = Profile(type);
        noToken.AccessToken = "";
        AssertReason(noServer, "第三方认证资料不完整");
        AssertReason(noToken, "第三方认证资料不完整");
    }

    [TestMethod]
    [DataRow(ProfileType.Microsoft)]
    [DataRow(ProfileType.Offline)]
    [DataRow(ProfileType.Authlib)]
    [DataRow(ProfileType.YggdrasilConnect)]
    public void IncompleteIdentityIsRejected(ProfileType type)
    {
        var profile = Profile(type);
        profile.UserName = "";
        AssertReason(profile, "账号资料不完整");
    }

    [TestMethod]
    public void MissingAndUnknownAccountsAreRejectedAtBothStages()
    {
        AssertReason(null, "未选择账号");
        AssertPrecheckReason(null, "未选择账号");
        var unknown = Profile(ProfileType.Offline);
        unknown.ProfileType = (ProfileType)99;
        AssertReason(unknown, "不支持的账号类型");
        AssertPrecheckReason(unknown, "不支持的账号类型");
    }

    [TestMethod]
    public void PrecheckAdmitsExpiredMicrosoftSessionSoLoaderCanRefresh()
    {
        var expired = Profile(ProfileType.Microsoft);
        expired.ExpiresAt = DateTimeOffset.UtcNow.AddHours(-1);
        expired.AccessToken = "";
        GameLaunchEligibility.EnsureCanStartPrecheck(expired);
        AssertReason(expired, "会话已过期");
    }

    [TestMethod]
    public void PrecheckRejectsInvalidatedSession()
    {
        var invalidated = Profile(ProfileType.Microsoft);
        invalidated.AuthenticationInvalidated = true;
        AssertPrecheckReason(invalidated, "认证已失效");
    }

    private static McProfile Profile(ProfileType type) => new()
    {
        ProfileType = type, ProfileId = "test-account", UserName = "Player", Uuid = "11111111111111111111111111111111",
        AccessToken = "token", Server = type is ProfileType.Authlib or ProfileType.YggdrasilConnect ? ClubCatalog.SkinAuth : null,
        ExpiresAt = DateTimeOffset.UtcNow.AddHours(1)
    };

    private static void AssertReason(McProfile? profile, string reason)
    {
        var exception = Assert.ThrowsExactly<InvalidOperationException>(() => GameLaunchEligibility.EnsureCanStart(profile));
        StringAssert.Contains(exception.Message, reason);
    }

    private static void AssertPrecheckReason(McProfile? profile, string reason)
    {
        var exception = Assert.ThrowsExactly<InvalidOperationException>(() => GameLaunchEligibility.EnsureCanStartPrecheck(profile));
        StringAssert.Contains(exception.Message, reason);
    }
}
