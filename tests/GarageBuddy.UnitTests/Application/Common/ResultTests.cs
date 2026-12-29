using GarageBuddy.Application.Common.Models;

namespace GarageBuddy.UnitTests.Application.Common;

public sealed class ResultTests
{
    [Test]
    public void Value_FailedResult_Throws()
    {
        Result<int> result = Error.NotFound("vehicle");

        Assert.That(result.Succeeded, Is.False);
        Assert.That(() => result.Value, Throws.InvalidOperationException);
    }

    [Test]
    public void Conversion_NoErrors_ThrowsInsteadOfCountingAsDone()
    {
        List<Error> none = [];

        Assert.That(() => (Result)none, Throws.InstanceOf<ArgumentException>());
        Assert.That(() => (Result<int>)none, Throws.InstanceOf<ArgumentException>());
    }
}
