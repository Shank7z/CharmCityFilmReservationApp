using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

public class RepositoryOperationTests
{
    private static Task<int> Run(string operation, Func<Task<int>> action)
    {
        Type repository = Type.GetType("SupabaseReservationRepository, Assembly-CSharp", true);
        MethodInfo run = repository.GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic);
        return (Task<int>)run.MakeGenericMethod(typeof(int)).Invoke(null, new object[] { operation, action });
    }

    [Test]
    public void SuccessfulOperationReturnsValue()
    {
        Assert.That(Run("test", () => Task.FromResult(7)).GetAwaiter().GetResult(), Is.EqualTo(7));
    }

    [Test]
    public void FailureKeepsOriginalExceptionAndOperation()
    {
        Exception error = Assert.Catch(() => Run("test operation",
            () => Task.FromException<int>(new InvalidOperationException("sample"))).GetAwaiter().GetResult());
        Assert.That(error.GetType().Name, Is.EqualTo("ReservationDataException"));
        Assert.That(error.Message, Does.Contain("test operation"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void CancellationRemainsCancellation()
    {
        Assert.Catch<OperationCanceledException>(() => Run("test",
            () => Task.FromCanceled<int>(new CancellationToken(true))).GetAwaiter().GetResult());
    }
}
