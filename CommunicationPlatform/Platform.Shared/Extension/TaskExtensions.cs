using Platform.Shared.Util.App;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Platform.Shared.Extension
{
    /// <summary>
    /// Provides a set of extension methods for working with tasks, task completion sources, and synchronization primitives.
    /// </summary>
    /// <remarks>The <see cref="TaskExtensions"/> class includes utility methods for obtaining awaiters from various
    /// task-related objects, safely handling delays and timeouts, and managing synchronization primitives like <see
    /// cref="SemaphoreSlim"/>. These methods are designed to simplify asynchronous programming scenarios and improve code
    /// readability.</remarks>
    public static class TaskExtensions
    {
        /// <summary>
        /// Returns an awaiter used to await the completion of a delay specified by the given <see cref="TimeSpan"/>.
        /// </summary>
        /// <remarks>This method allows a <see cref="TimeSpan"/> to be awaited directly, enabling syntax such as: <code>
        /// await TimeSpan.FromSeconds(5); </code> The method internally uses <see cref="Task.Delay(TimeSpan)"/> to create the
        /// delay.</remarks>
        /// <param name="tasks">The <see cref="TimeSpan"/> representing the duration of the delay.</param>
        /// <returns>A <see cref="TaskAwaiter"/> that can be used to await the delay.</returns>
        public static TaskAwaiter GetAwaiter(this TimeSpan tasks)
        {
            return Task.Delay(tasks).GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter for the task associated with the specified <see cref="TaskCompletionSource{TResult}"/>.
        /// </summary>
        /// <typeparam name="TResult">The type of the result produced by the task.</typeparam>
        /// <param name="taskCompletionSource">The <see cref="TaskCompletionSource{TResult}"/> whose task's awaiter is to be returned.</param>
        /// <returns>An awaiter for the task associated with the specified <paramref name="taskCompletionSource"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="taskCompletionSource"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter<TResult> GetAwaiter<TResult>(this TaskCompletionSource<TResult> taskCompletionSource)
        {
            return taskCompletionSource is null
                ? throw new ArgumentNullException(nameof(taskCompletionSource)) //直接返回默认的
                : taskCompletionSource.Task.GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter used to await the completion of the task associated with the specified <see
        /// cref="TaskCompletionCancellationSource{TResult}"/>.
        /// </summary>
        /// <typeparam name="TResult">The type of the result produced by the task.</typeparam>
        /// <param name="taskCompletionSource">The <see cref="TaskCompletionCancellationSource{TResult}"/> to retrieve the awaiter from.</param>
        /// <returns>An awaiter for the task associated with the specified <see cref="TaskCompletionCancellationSource{TResult}"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="taskCompletionSource"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter<TResult> GetAwaiter<TResult>(this TaskCompletionCancellationSource<TResult> taskCompletionSource)
        {
            return taskCompletionSource is null
                ? throw new ArgumentNullException(nameof(taskCompletionSource)) //直接返回默认的
                : taskCompletionSource.Task.GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter for an array of results from the tasks associated with the provided <see
        /// cref="TaskCompletionSource{TResult}"/> instances.
        /// </summary>
        /// <remarks>This method filters out any <see langword="null"/> elements in the provided collection before
        /// awaiting the tasks. If no valid tasks are found, an empty array is returned.</remarks>
        /// <typeparam name="TResult">The type of the result produced by the tasks.</typeparam>
        /// <param name="taskCompletionSources">A collection of <see cref="TaskCompletionSource{TResult}"/> instances whose tasks will be awaited.</param>
        /// <returns>An awaiter for an array of <typeparamref name="TResult"/> containing the results of the completed tasks. If the
        /// collection is null, empty, or contains no valid tasks, the returned array will be empty.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="taskCompletionSources"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter<TResult[]> GetAwaiter<TResult>(this IEnumerable<TaskCompletionSource<TResult>> taskCompletionSources)
        {
            _ = taskCompletionSources ?? throw new ArgumentNullException(nameof(taskCompletionSources));

            Task<TResult>[] validTasks = taskCompletionSources.Where(i => i is not null).Select(i => i.Task).ToArray();

            if (validTasks is null || validTasks.Length == 0)
            {
                //返回空数组
                return Task.FromResult(Array.Empty<TResult>()).GetAwaiter();
            }

            return Task.WhenAll(validTasks).GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter for a collection of <see cref="TaskCompletionCancellationSource{TResult}"/> instances,
        /// allowing the caller to asynchronously wait for all associated tasks to complete.
        /// </summary>
        /// <remarks>Tasks associated with <see langword="null"/> elements in the collection are ignored.  If no
        /// valid tasks remain after filtering, the method returns an awaiter for an empty array.</remarks>
        /// <typeparam name="TResult">The type of the result produced by the tasks.</typeparam>
        /// <param name="taskCompletionSources">A collection of <see cref="TaskCompletionCancellationSource{TResult}"/> instances.  Each instance provides a
        /// task to be awaited.</param>
        /// <returns>An awaiter that completes when all valid tasks in the collection have completed.  If the collection is empty or
        /// contains no valid tasks, the awaiter completes immediately with an empty array.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="taskCompletionSources"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter<TResult[]> GetAwaiter<TResult>(this IEnumerable<TaskCompletionCancellationSource<TResult>> taskCompletionSources)
        {
            _ = taskCompletionSources ?? throw new ArgumentNullException(nameof(taskCompletionSources));

            Task<TResult>[] validTasks = taskCompletionSources.Where(i => i is not null).Select(i => i.Task).ToArray();

            if (validTasks is null || validTasks.Length == 0)
            {
                //返回空数组
                return Task.FromResult(Array.Empty<TResult>()).GetAwaiter();
            }

            return Task.WhenAll(validTasks).GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter used to await the completion of all tasks in the specified collection.
        /// </summary>
        /// <remarks>This method aggregates the provided tasks and returns an awaiter for the combined operation. If any
        /// of the tasks in the collection fail, the resulting task will also fail with an <see
        /// cref="AggregateException"/>.</remarks>
        /// <param name="tasks">A collection of tasks to be awaited. Cannot be <see langword="null"/>.</param>
        /// <returns>An awaiter that can be used to await the completion of all tasks in the collection.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="tasks"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter GetAwaiter(this IEnumerable<Task> tasks)
        {
            _ = tasks ?? throw new ArgumentNullException(nameof(tasks));

            return Task.WhenAll(tasks).GetAwaiter();
        }

        /// <summary>
        /// Returns an awaiter used to await the completion of all tasks in the specified collection.
        /// </summary>
        /// <typeparam name="T">The type of the result produced by the tasks.</typeparam>
        /// <param name="tasks">The collection of tasks to await.</param>
        /// <returns>An awaiter that completes when all tasks in the collection have completed.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="tasks"/> is <see langword="null"/>.</exception>
        public static TaskAwaiter<T[]> GetAwaiter<T>(this IEnumerable<Task<T>> tasks)
        {
            _ = tasks ?? throw new ArgumentNullException(nameof(tasks));

            return Task.WhenAll(tasks).GetAwaiter();
        }

        /// <summary>
        /// <para>安全超时</para>
        /// Performs a delay for the specified duration, with support for cancellation.
        /// </summary>
        /// <remarks>This method ensures that the delay respects the provided <paramref
        /// name="cancellationToken"/>. If the token is already canceled  or becomes canceled during the delay, the method
        /// returns <see langword="false"/> without throwing an exception.</remarks>
        /// <param name="delay_ms">The delay duration in milliseconds. Must be a non-negative value.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result is <see langword="true"/> if the delay
        /// completed successfully;  otherwise, <see langword="false"/> if the operation was canceled or an exception
        /// occurred.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="delay_ms"/> is less than 0.</exception>
        public static async Task<bool> SafeDelay(int delay_ms, CancellationToken cancellationToken)
        {
            _ = delay_ms < 0 ? throw new ArgumentOutOfRangeException(nameof(delay_ms)) : 0;

            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }

            if (delay_ms < 1e-3)
            {
                return true;
            }

            try
            {
                await Task.Delay(delay_ms, cancellationToken);

                return true;
            }
            catch
            {
                //ignore
            }

            return false;
        }

        public static ConfiguredTaskAwaitable Yield(this Task task)
        {
            return task.ConfigureAwait(continueOnCapturedContext: false);
        }

        public static ConfiguredTaskAwaitable<T> Yield<T>(this Task<T> task)
        {
            return task.ConfigureAwait(continueOnCapturedContext: false);
        }

        public static async Task Then(this Task task, Func<Task> continuation)
        {
            await task.Yield();

            await continuation().Yield();
        }

        #region loop

        public static void Loop<TParameter>(TParameter parameter, Action<TParameter> loopCallback, Action<TParameter, Exception>? exceptionCallback = null)
        {
            LoopInfo<TParameter> loop = new(parameter, loopCallback, exceptionCallback);
            ThreadPool.QueueUserWorkItem(
                static o =>
                {
                    LoopInfo<TParameter> loop = (LoopInfo<TParameter>)o!;
                    while (true)
                    {
                        try
                        {
                            loop.LoopCallback(loop.Parameter);
                        }
                        catch (Exception ex)
                        {
                            loop.ExceptionCallback?.Invoke(loop.Parameter, ex);
                        }
                    }
                },
                loop
            );
        }

        public static void Loop<TParameter>(TParameter parameter, Func<TParameter, Task> loopCallback, Action<TParameter, Exception>? exceptionCallback = null)
        {
            LoopInfo2<TParameter> loop = new(parameter, loopCallback, exceptionCallback);
            ThreadPool.QueueUserWorkItem(
                static async o =>
                {
                    LoopInfo2<TParameter> loop = (LoopInfo2<TParameter>)o!;
                    while (true)
                    {
                        try
                        {
                            await loop.LoopCallback(loop.Parameter);
                        }
                        catch (Exception ex)
                        {
                            loop.ExceptionCallback?.Invoke(loop.Parameter, ex);
                        }
                    }
                },
                loop
            );
        }

        private record struct LoopInfo<TParameter>(TParameter Parameter, Action<TParameter> LoopCallback, Action<TParameter, Exception>? ExceptionCallback = null) { }

        private record struct LoopInfo2<TParameter>(TParameter Parameter, Func<TParameter, Task> LoopCallback, Action<TParameter, Exception>? ExceptionCallback = null) { }

        #endregion
    }

}
