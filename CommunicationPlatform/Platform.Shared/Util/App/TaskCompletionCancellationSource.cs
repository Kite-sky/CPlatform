using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Platform.Shared.Util.App
{
    /// <summary>
    /// Holds the task for a cancellation token, as well as the token registration. The registration is disposed when this instance is disposed.
    /// </summary>
    public sealed class TaskCompletionCancellationSource<TResult> : IDisposable
    {
        /// <summary>
        /// The cancellation token registration, if any. This is <c>null</c> if the registration was not necessary.
        /// </summary>

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly CancellationTokenRegistration? registration;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly TaskCompletionSource<TResult> taskCompletionSource;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly CancellationTokenSource? cancellationTokenSource;

        public TaskCompletionCancellationSource(CancellationToken cancellationToken, TaskCreationOptions taskCreationOptions)
        {
            taskCompletionSource = new(taskCreationOptions);

            if (cancellationToken.IsCancellationRequested)
            {
                Task = System.Threading.Tasks.Task.FromCanceled<TResult>(cancellationToken);

                return;
            }

            cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, new CancellationToken(false));

            registration = cancellationTokenSource.Token.Register(
                () =>
                {
                    taskCompletionSource.TrySetCanceled(cancellationToken);
                },
                useSynchronizationContext: false
            );

            Task = taskCompletionSource.Task;
        }

        public TaskCompletionCancellationSource(CancellationToken cancellationToken)
            : this(cancellationToken, TaskCreationOptions.None) { }

        /// <summary>
        /// Gets the task for the source cancellation token.
        /// </summary>
        public Task<TResult> Task { get; }

        /// <summary>
        /// Disposes the cancellation token registration, if any. Note that this may cause <see cref="Task"/> to never complete.
        /// </summary>
        public void Dispose()
        {
            registration?.Dispose();
        }

        public void SetCanceled()
        {
            taskCompletionSource.SetCanceled();
        }

        public void SetException(Exception exception)
        {
            taskCompletionSource.SetException(exception);
        }

        public void SetException(IEnumerable<Exception> exceptions)
        {
            taskCompletionSource.SetException(exceptions);
        }

        public void SetResult(TResult result)
        {
            taskCompletionSource.SetResult(result);
        }

        public bool TrySetCanceled()
        {
            return taskCompletionSource.TrySetCanceled();
        }

        public bool TrySetCanceled(CancellationToken cancellationToken)
        {
            return taskCompletionSource.TrySetCanceled(cancellationToken);
        }

        public bool TrySetException(Exception exception)
        {
            return taskCompletionSource.TrySetException(exception);
        }

        public bool TrySetException(IEnumerable<Exception> exceptions)
        {
            return taskCompletionSource.TrySetException(exceptions);
        }

        public bool TrySetResult(TResult result)
        {
            return taskCompletionSource.TrySetResult(result);
        }
    }
}
