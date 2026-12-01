using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace System.FrameworkExtensions.Tests
{
    [TestFixture]
    public sealed class TaskSchedulerTests
    {
        public class N1Test
        {
            private volatile int _done = 0;

            public void CreateN1Thread(TaskScheduler taskScheduler, int threadcount, string message)
            {
                _done = 0;
                const int totalworkdone = 256*10;
                var are = new AutoResetEvent(false);

                var threads = new Thread[threadcount];
                for (int i = 0; i < threadcount; ++i)
                    threads[i] = new Thread(o =>
                    {
                        var ts = (TaskScheduler) o;
                        for (int j = 0; j < totalworkdone/threadcount; j++)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                for (int k = 0; k < 1000; ++k)
                                    DoSomethingStupid();
                                var r = new Random().Next()%3;
                                if (r != 0)
                                    Thread.Sleep(r - 1);

                                ++_done;
                                if (_done == totalworkdone)
                                    are.Set();
                            }, CancellationToken.None, TaskCreationOptions.None, ts)
                                .ContinueWith(x => { }, CancellationToken.None,
                                    TaskContinuationOptions.ExecuteSynchronously, ts);
                        }
                    });

                var sw = Stopwatch.StartNew();
                for (int i = 0; i < threadcount; ++i)
                    threads[i].Start(taskScheduler);

                are.WaitOne();
                sw.Stop();
                Console.WriteLine("Time taken to complete {0}-{1}: {2}ms {3}ticks",
                    message, threadcount, sw.ElapsedMilliseconds, sw.ElapsedTicks);
            }
        }

        private delegate void CreateThreadFunc(TaskScheduler taskScheduler, int threadcount, string message);

        private static void CreateNmThread(TaskScheduler taskScheduler, int threadcount, string message)
        {
            int done = 0;
            const int totalworkdone = 256*10;
            var are = new AutoResetEvent(false);

            var threads = new Thread[threadcount];
            for (int i = 0; i < threadcount; ++i)
                threads[i] = new Thread(o =>
                {
                    var ts = (TaskScheduler) o;
                    for (int j = 0; j < totalworkdone/threadcount; j++)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            for (int k = 0; k < 1000; ++k)
                                DoSomethingStupid();
                            var r = new Random().Next()%3;
                            if (r != 0)
                                Thread.Sleep(r - 1);

                            Interlocked.Increment(ref done);
                            if (done == totalworkdone)
                                are.Set();
                        }, CancellationToken.None, TaskCreationOptions.None, ts)
                            .ContinueWith(x => { }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously,
                                ts);
                    }
                });

            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < threadcount; ++i)
                threads[i].Start(taskScheduler);

            are.WaitOne();
            sw.Stop();
            Console.WriteLine("Time taken to complete {0}-{1}: {2}ms {3}ticks",
                message, threadcount, sw.ElapsedMilliseconds, sw.ElapsedTicks);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void DoSomethingStupid()
        {
            var i = 0;
            ++i;
            if (i == 1)
                return;
            return;
        }

        private static void CreateTest(TaskScheduler taskScheduler, CreateThreadFunc func)
        {
            string name = taskScheduler.GetType().Name;

            Console.WriteLine("********************{0}********************", name);
            func(taskScheduler, 2, name);
            func(taskScheduler, 4, name);
            func(taskScheduler, 8, name);
            func(taskScheduler, 16, name);
            func(taskScheduler, 32, name);
            func(taskScheduler, 64, name);
            func(taskScheduler, 128, name);
            func(taskScheduler, 256, name);
            Console.WriteLine("*****************************************************************************");
            Console.WriteLine();
            GC.Collect();
        }

        [Test]
        public void ConcurrentSchedulerValidatesItsWorkerCount()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NmTaskScheduler(1));
        }

        [Test]
        public void ConcurrentSchedulerRunsQueuedTasks()
        {
            var scheduler = new NmTaskScheduler(2);
            var task = Task.Factory.StartNew(() => TaskScheduler.Current, CancellationToken.None,
                TaskCreationOptions.None, scheduler);

            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(5)));
            Assert.AreSame(scheduler, task.Result);
        }

        [Test]
        public void AsyncQueueExecutesAnAction()
        {
            using (var queue = new AsyncQueue())
            {
                int result = 0;
                var task = queue.Enqueue((Action)(() => result = 17));
                Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(5)));
                Assert.AreEqual(17, result);
            }
        }

        [Test, Ignore("Manual scheduler throughput benchmark.")]
        public void N1TaskScheduler()
        {
            var o = new N1TaskScheduler();
            var test = new N1Test();
            CreateTest(o, test.CreateN1Thread);
            GC.KeepAlive(o);
        }

        [Test, Ignore("Manual scheduler throughput benchmark.")]
        public void NmTaskScheduler()
        {
            var o = new NmTaskScheduler(8);
            CreateTest(o, CreateNmThread);
            GC.KeepAlive(o);
        }

        [Test]
        public void AsyncQueueProcessesItemsInOrder()
        {
            using (var queue = new AsyncQueue())
            using (var releaseFirst = new ManualResetEventSlim(false))
            {
                int completed = 0;
                var first = queue.Enqueue(() =>
                {
                    Assert.IsTrue(releaseFirst.Wait(TimeSpan.FromSeconds(5)));
                    return Interlocked.Increment(ref completed);
                });
                var second = queue.Enqueue(() => Interlocked.Increment(ref completed));

                releaseFirst.Set();
                Assert.IsTrue(Task.WaitAll(new Task[] { first, second }, TimeSpan.FromSeconds(5)));
                Assert.AreEqual(1, first.Result);
                Assert.AreEqual(2, second.Result);
            }
        }
    }
}