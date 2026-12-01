using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace System.FrameworkExtensions.Tests
{
    [TestFixture]
    public sealed class TaskExtensionsTests
    {
        private static readonly TimeSpan TaskDeadline = TimeSpan.FromSeconds(5);

        [Test]
        public void ContinuationsRunWithTheAntecedentResult()
        {
            var antecedent = 10.ReturnAsync();
            var result = antecedent.ThenIfNotCancelled(CancellationToken.None, value => value + 2);
            Assert.IsTrue(result.Wait(TaskDeadline));
            Assert.AreEqual(12, result.Result);

            int observed = 0;
            var action = antecedent.ThenIfNotCancelled(CancellationToken.None,
                (Action<int>)(value => observed = value));
            Assert.IsTrue(action.Wait(TaskDeadline));
            Assert.AreEqual(10, observed);
        }

        [Test]
        public void ContinuationRespectsCancellationAndPropagatesFaults()
        {
            using (var cancellation = new CancellationTokenSource())
            {
                cancellation.Cancel();
                var canceled = 10.ReturnAsync().ThenIfNotCancelled(cancellation.Token, value => value + 2);
                Assert.IsTrue(canceled.ContinueWith(task => Assert.IsTrue(task.IsCanceled)).Wait(TaskDeadline));
            }

            var failure = new InvalidOperationException();
            Func<int, int> continuation = value => { throw failure; };
            var failedAntecedent = failure.ThrowAsync<int>()
                .ThenIfNotCancelled(CancellationToken.None, value => value + 2);
            var failedContinuation = 10.ReturnAsync().ThenIfNotCancelled(CancellationToken.None, continuation);
            AssertFault(failedAntecedent, failure);
            AssertFault(failedContinuation, failure);
        }

        [Test]
        public void GenericRetryRecoversAfterFailureAndStopsAfterFinalFailure()
        {
            var failure = new InvalidOperationException();
            int attempts = 0;
            int errors = 0;
            Func<Task<int>> createTask = () => ++attempts == 1 ? failure.ThrowAsync<int>() : 7.ReturnAsync();
            var retry = createTask.Retry(error => ++errors, new[] { TimeSpan.Zero, TimeSpan.Zero });

            Assert.IsTrue(retry.Wait(TaskDeadline));
            Assert.AreEqual(7, retry.Result);
            Assert.AreEqual(2, attempts);
            Assert.AreEqual(1, errors);

            Func<Task<int>> fail = () => failure.ThrowAsync<int>();
            AssertFault(fail.Retry(error => { }, new[] { TimeSpan.Zero }), failure);
            Assert.IsTrue(createTask.Retry(error => Assert.Fail("Unexpected error"), new TimeSpan[0])
                .Wait(TaskDeadline));
        }

        [Test]
        public void NonGenericRetryRecoversAfterFailureAndStopsAfterFinalFailure()
        {
            var failure = new InvalidOperationException();
            int attempts = 0;
            Func<Task> createTask = () => ++attempts == 1 ? failure.ThrowAsync() : 7.ReturnAsync();
            var retry = createTask.Retry(error => Assert.AreSame(failure, ((AggregateException)error).InnerException),
                new[] { TimeSpan.Zero, TimeSpan.Zero });

            Assert.IsTrue(retry.Wait(TaskDeadline));
            Assert.AreEqual(2, attempts);

            Func<Task> fail = () => failure.ThrowAsync();
            AssertFault(fail.Retry(error => { }, new[] { TimeSpan.Zero }), failure);
            Assert.IsTrue(createTask.Retry(error => Assert.Fail("Unexpected error"), new TimeSpan[0])
                .Wait(TaskDeadline));
        }

        [Test]
        public void NonGenericRetryPropagatesCancellation()
        {
            var attempt = new TaskCompletionSource<int>();
            Func<Task> createTask = () => attempt.Task;
            var retry = createTask.Retry(error => Assert.Fail("A canceled attempt should not be retried."),
                new[] { TimeSpan.Zero });
            attempt.SetCanceled();
            Assert.IsTrue(retry.ContinueWith(task => Assert.IsTrue(task.IsCanceled)).Wait(TaskDeadline));
        }

        [Test]
        public void CompletionSourceProxyAcceptsOnlyMatchingResultTypes()
        {
            var source = new TaskCompletionSource<int>();
            ITaskCompletionSourceProxy proxy = new TaskCompletionSourceProxy<int>(source);
            proxy.SetResult("wrong type");
            Assert.IsFalse(proxy.TrySetResult("wrong type"));
            Assert.IsFalse(source.Task.IsCompleted);
            proxy.SetResult(17);
            Assert.AreEqual(17, source.Task.Result);

            var other = new TaskCompletionSource<int>();
            ITaskCompletionSourceProxy otherProxy = new TaskCompletionSourceProxy<int>(other);
            Assert.IsTrue(otherProxy.TrySetResult(23));
            Assert.AreEqual(23, other.Task.Result);
        }

        [Test]
        public void RefSupportsReadingAndUpdatingItsValue()
        {
            var reference = Ref.Create(17);
            Assert.AreEqual(17, reference.Value);
            reference.Value = 23;
            Assert.AreEqual(23, reference.Value);
        }

        private static void AssertFault(Task task, Exception expected)
        {
            var aggregate = Assert.Throws<AggregateException>(() => task.Wait(TaskDeadline));
            Assert.AreSame(expected, aggregate.Flatten().InnerException);
        }

        [Test]
        public void RetryReturnsCanceledTaskWhenTokenIsCanceledDuringAnAttempt()
        {
            using (var cancellation = new CancellationTokenSource())
            {
                var attempt = new TaskCompletionSource<int>();
                Func<Task<int>> createTask = () => attempt.Task;
                var retry = createTask.Retry(_ => Assert.Fail("A canceled attempt should not be retried."),
                    new[] { TimeSpan.Zero }, cancellation.Token);

                cancellation.Cancel();
                attempt.SetResult(42);

                Assert.IsTrue(retry.ContinueWith(completed => Assert.IsTrue(completed.IsCanceled))
                    .Wait(TimeSpan.FromSeconds(5)));
            }
        }

        [Test]
        public void CheckFinallyCallOrderWhenNoException()
        {
            var i = 0;

            var finallyInvoked = -1;
            var continuationInvoked = -1;

            const int value = 0;
            value.ReturnAsync()
                .Finally(() => finallyInvoked = Interlocked.Increment(ref i))
                .ContinueWith(t => continuationInvoked = Interlocked.Increment(ref i))
                .Wait();

            Assert.AreEqual(1, finallyInvoked);
            Assert.AreEqual(2, continuationInvoked);
        }

        [Test]
        public void CheckFinallyCallOrderWhenException()
        {
            var i = 0;

            var finallyInvoked = -1;
            var continuationInvoked = -1;

            new Exception().ThrowAsync()
                .Finally(() => finallyInvoked = Interlocked.Increment(ref i))
                .ContinueWith(t =>
                {
                    Assert.NotNull(t.Exception);
                    return continuationInvoked = Interlocked.Increment(ref i);
                })
                .Wait();

            Assert.AreEqual(1, finallyInvoked);
            Assert.AreEqual(2, continuationInvoked);
        }

        [Test]
        public void CheckFinallyCallOrderWhenCancelled()
        {
            var i = 0;

            var finallyInvoked = -1;
            var continuationInvoked = -1;

            var tcs = new TaskCompletionSource<object>();
            var task = tcs.Task
                .Finally(() => finallyInvoked = Interlocked.Increment(ref i))
                .ContinueWith(t =>
                {
                    Assert.AreEqual(TaskStatus.Canceled, t.Status);
                    return continuationInvoked = Interlocked.Increment(ref i);
                });

            tcs.SetCanceled();
            task.Wait();

            Assert.AreEqual(1, finallyInvoked);
            Assert.AreEqual(2, continuationInvoked);
        }
    }
}