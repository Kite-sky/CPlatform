using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Platform.Shared.Util.App
{
    /// <summary>
    /// 作为延迟操作的统一接口，
    /// 继承 IDisposable 用于取消 / 释放延迟任务，Restart 用于重新开始延迟计时
    /// </summary>
    public interface IDefer : IDisposable
    {
        void Restart();
    }

    /// <summary>
    /// 提供多个重载的静态工厂方法
    /// 同步/异步操作
    /// 带参数的操作
    /// 异常回调
    /// 线程上下文选择
    /// </summary>
    public static class Defer
    {
        public static IDefer Delay(double delay_ms,Action action,bool isCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms>0") : 0;
            _ = action ?? throw new ArgumentNullException("action");
            InnerDefer<object> def = new(delay_ms, action, null!, isCurrentThread);
            return def;
        }

        public static IDefer Delay(double delay_ms, Func<Task> action, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<object> def = new(delay_ms, action, null!, inCurrentThread);

            return def;
        }

        public static IDefer Delay(double delay_ms, Action action, Action<Exception> exceptionCallback, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<object> def = new(delay_ms, action, exceptionCallback, inCurrentThread);

            return def;
        }

        public static IDefer Delay(double delay_ms, Func<Task> action, Action<Exception> exceptionCallback, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<object> def = new(delay_ms, action, exceptionCallback, inCurrentThread);

            return def;
        }

        public static IDefer Delay<T>(double delay_ms, T parameter, Action<T> action, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<T> def = new(delay_ms, action, parameter, null!, inCurrentThread);

            return def;
        }

        public static IDefer Delay<T>(double delay_ms, T parameter, Func<T, Task> action, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<T> def = new(delay_ms, action, parameter, null!, inCurrentThread);

            return def;
        }

        public static IDefer Delay<T>(double delay_ms, T parameter, Action<T> action, Action<Exception> exceptionCallback, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<T> def = new(delay_ms, action, parameter, exceptionCallback, inCurrentThread);

            return def;
        }

        public static IDefer Delay<T>(double delay_ms, T parameter, Func<T, Task> action, Action<Exception> exceptionCallback, bool inCurrentThread = false)
        {
            _ = delay_ms <= 0 ? throw new ArgumentOutOfRangeException("delay_ms > 0") : 0;
            _ = action ?? throw new ArgumentNullException(nameof(action));
            InnerDefer<T> def = new(delay_ms, action, parameter, exceptionCallback, inCurrentThread);

            return def;
        }
    }

    public class InnerDefer<T> : IDefer
    {
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Action? action;
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Func<Task>? func;
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Action<T>? action_T;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Func<T, Task>? func_T;
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private T parameter = default!;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private double delay_Ms;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Action<Exception>? exceptionCallback;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Block<T>? _block;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private SynchronizationContext? context;
        private InnerDefer(double delay_Ms, bool inCurrentThread = false)
        {
            this.delay_Ms = delay_Ms >= 0 ? delay_Ms : throw new ArgumentOutOfRangeException(nameof(delay_Ms));
            context = inCurrentThread ? SynchronizationContext.Current : null;
        }

        public InnerDefer(double delay_ms, Func<Task>? func, Action<Exception> exceptionCallback, bool inCurrentThread = false)
            : this(delay_ms, inCurrentThread)
        {
            this.func = func;
            this.exceptionCallback = exceptionCallback;
            _block = Run();
        }

        public InnerDefer(double delay_ms, Action action, Action<Exception> exceptionCallback, bool inCurrentThread = false)
            : this(delay_ms, inCurrentThread)
        {
            this.action = action;

            this.exceptionCallback = exceptionCallback;
            _block = Run();
        }

        public InnerDefer(double delay_ms, Func<T, Task>? func, T parameter, Action<Exception> exceptionCallback, bool inCurrentThread = false)
            : this(delay_ms, inCurrentThread)
        {
            func_T = func;
            this.exceptionCallback = exceptionCallback;
            this.parameter = parameter;
            _block = Run();
        }

        public InnerDefer(double delay_ms, Action<T> action, T parameter, Action<Exception> exceptionCallback, bool inCurrentThread = false)
            : this(delay_ms, inCurrentThread)
        {
            action_T = action;

            this.exceptionCallback = exceptionCallback;
            this.parameter = parameter;
            _block = Run();
        }

        void IDisposable.Dispose()
        {
            action = null!;
            func = null!;
            action_T = null!;
            func_T = null!;

            exceptionCallback = null;

            parameter = default!;

            delay_Ms = 0;

            _block?.Dispose();
            _block = null;

            context = null!;
        }

        void IDefer.Restart()
        {
            _block?.Dispose();
            _block = Run();
        }

        private Block<T> Run()
        {
            Block<T> block = new()
            {
                Delay_ms = (int)delay_Ms,
                Func = func,
                Action = action,
                Func_T = func_T,
                Action_T = action_T,
                ExceptionCallback = exceptionCallback,
                SyncContext = context,
                Parameter = parameter,
            };
            // 将方法排入队列以便执行。 此方法在有线程池线程变得可用时执行。
            ThreadPool.QueueUserWorkItem(
    static async stateBlock =>
    {
        Block<T> block = (Block<T>)stateBlock!;

        try
        {
            bool result = await Platform.Shared.Extension.TaskExtensions.SafeDelay(block.Delay_ms, block.Token);

            if (result == false || block.isDisposed || block.Token.IsCancellationRequested)
            {
                return;
            }

            if (block.SyncContext is null)
            {
                await block.InvokeAsync();
                return;
            }

            block.SyncContext.Post(
                static async o2 =>
                {
                    await ((Block<T>)o2!).InvokeAsync();
                },
                block
            );
        }
        catch (Exception ex)
        {
            block.ExceptionCallback?.Invoke(ex);
        }
    },
    block
);

            return block;
        }
    }


    /// <summary>
    /// 包装延迟执行的上下文信息：
    ///取消令牌
    ///延迟时间
    ///回调方法
    ///异常处理
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Block<T> : IDisposable
    {
        public CancellationTokenSource TokenSource;
        public CancellationToken Token;
        public int Delay_ms;
        public Action? Action;
        public Func<Task>? Func;
        public Action<T>? Action_T;
        public Func<T, Task>? Func_T;
        public SynchronizationContext? SyncContext;
        public Action<Exception>? ExceptionCallback;
        public T Parameter = default!;
        public bool isDisposed;

        public Block()
        {
            TokenSource = new();
            Token = TokenSource.Token;
        }

        public void Dispose()
        {
            isDisposed = true;
            Action_T = null!;
            Func_T = null!;
            Action = null!;
            Func = null!;
            ExceptionCallback = null;
            if (TokenSource is not null)
            {
                TokenSource.Cancel();
                TokenSource.Dispose();
                TokenSource = null!;
            }
        }

        public async Task InvokeAsync()
        {
            try
            {
                if (Func != null)
                {
                    await Func();
                }

                Action?.Invoke();

                if (Func_T != null)
                {
                    await Func_T(Parameter);
                }

                Action_T?.Invoke(Parameter);
            }
            catch (Exception ex)
            {
                if (ExceptionCallback is not null)
                {
                    ExceptionCallback(ex);
                }
            }
            finally
            {
                Dispose();
            }
        }
    }
}
