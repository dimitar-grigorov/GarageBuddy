using System.Net;
using GarageBuddy.Infrastructure.Identity.Extensions;
using Microsoft.AspNetCore.Http;

namespace GarageBuddy.UnitTests.Infrastructure.Identity;

public sealed class HttpContextExtensionsTests
{
    // One home has a whole network of IPv6 addresses, and each device changes its own every day.
    [TestCase("2001:db8:1:2:aaaa::1", "2001:db8:1:2:bbbb::2", true)]
    [TestCase("2001:db8:1:2::1", "2001:db8:1:3::1", false)]
    [TestCase("::ffff:203.0.113.7", "203.0.113.7", true)]
    [TestCase("203.0.113.7", "203.0.113.8", false)]
    public void GetClientNetwork_TwoAddresses_IsTheSameOnlyWithinOneHome(string address, string otherAddress, bool isSameHome) =>
        Assert.That(GetClientNetwork(address) == GetClientNetwork(otherAddress), Is.EqualTo(isSameHome));

    private static string GetClientNetwork(string address) =>
        new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(address) } }.GetClientNetwork();
}
