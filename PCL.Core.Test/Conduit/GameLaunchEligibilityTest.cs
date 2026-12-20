using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PCL.Core.Conduit;
using PCL.Core.Minecraft.Profile.Models;

namespace PCL.Core.Test.Conduit;

[TestClass]
public sealed class GameLaunchEligibilityTest
{
    [TestMethod]
    [DataRow(ProfileType.Microsoft)]
    [DataRow(ProfileType.Offline)]
    public void ValidProfilesPass(ProfileType type) => GameLaunchEligibility.EnsureCanStart(Profile(type));

    [TestMethod]
    public void MicrosoftInvalidatedEmptyAndExpiredProfilesAreRejected()
    {
        var invalidated = Profile(ProfileType.Microsoft); invalidated.AuthenticationInvalidated = true;
        var empty = Profile(ProfileType.Microsoft); empty.AccessToken = "";
        var expired = Profile(ProfileType.Microsoft); expired.ExpiresAt = DateTimeOffset.UtcNow.AddHours(-1);
        AssertReason(invalidated, "认证已失效"); AssertReason(empty, "会话已过期"); AssertReason(expired, "会话已过期");
    }

    [TestMethod]
    [DataRow(ProfileType.Authlib)]
    [DataRow(ProfileType.YggdrasilConnect)]
    public void ThirdPartyProfilesRequireServer(ProfileType type)
    { var profile = Profile(type); profile.Server = null; AssertReason(profile, "第三方认证资料不完整"); }

    private static McProfile Profile(ProfileType type) => new()
    {
        ProfileType = type, ProfileId = "test-account", UserName = "Player", Uuid = "11111111111111111111111111111111",
        AccessToken = "token", Server = type is ProfileType.Authlib or ProfileType.YggdrasilConnect ? ClubCatalog.SkinAuth : null,
        ExpiresAt = DateTimeOffset.UtcNow.AddHours(1)
    };

    private static void AssertReason(McProfile? profile, string reason)
    {
        var exception = Assert.ThrowsException<InvalidOperationException>(() => GameLaunchEligibility.EnsureCanStart(profile));
        StringAssert.Contains(exception.Message, reason);
    }
}
