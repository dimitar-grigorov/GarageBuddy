namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Somebody who is logged in, for the tests without a request.</summary>
internal sealed class FakeCurrentUser(Guid id) : ICurrentUser
{
    public Guid? Id => id;
}
