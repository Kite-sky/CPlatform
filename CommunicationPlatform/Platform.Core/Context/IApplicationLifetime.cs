namespace Platform.Core.Context
{
    /// <summary>
    /// 定义表示应用程序生命周期的事件，包括启动和退出。
    /// </summary>
    public interface IApplicationLifetime
    {
        /// <summary>
        /// Occurs when the application is initializing.
        /// </summary>
        /// <remarks>This event is raised during the startup process of the application.  Subscribers can use this
        /// event to perform any necessary setup or configuration  before the application becomes fully
        /// operational.</remarks>
        event ApplicationInitializingEventHandler? ApplicationInitializing;

        /// <summary>
        /// Occurs when the application has completed its initialization process.
        /// </summary>
        /// <remarks>This event is typically raised after all necessary startup tasks have been completed, and the
        /// application is ready to perform its primary functions. Subscribers can use this event to execute any logic that
        /// depends on the application being fully initialized.</remarks>
        event ApplicationInitializedEventHandler? ApplicationInitialized;

        /// <summary>
        /// Occurs when the application starts up.
        /// </summary>
        /// <remarks>This event is triggered during the application's startup process.  Subscribers can use this
        /// event to perform initialization tasks or  configure application-level settings.</remarks>
        event ApplicationStartupEventHandler? ApplicationStartup;

        /// <summary>
        /// Occurs when the application is exiting.
        /// </summary>
        /// <remarks>This event is raised during the shutdown process of the application, allowing subscribers to
        /// perform  any necessary cleanup or finalization tasks. Handlers for this event should avoid throwing exceptions
        /// to ensure the application exits gracefully.</remarks>
        event ApplicationExitEventHandler? ApplicationExit;
    }

    /// <summary>
    /// Represents the method that will handle an application initializing event.
    /// </summary>
    /// <returns>A <see cref="void"/> that represents the asynchronous operation.</returns>
    public delegate void ApplicationInitializingEventHandler();

    /// <summary>
    /// Represents the method that will handle an event when an application has been initialized.
    /// </summary>
    /// <returns>A <see cref="void"/> that represents the asynchronous operation of handling the event.</returns>
    public delegate void ApplicationInitializedEventHandler();

    /// <summary>
    /// Represents the method that will handle application startup event.
    /// </summary>
    /// <param name="args">An array of command-line arguments passed to the application at startup.</param>
    /// <returns>A <see cref="void"/> that represents the asynchronous operation.</returns>
    public delegate void ApplicationStartupEventHandler();

    /// <summary>
    /// Represents the method that will handle an application exit event.
    /// </summary>
    /// <param name="exitCode">The exit code indicating the reason for the application's termination. A value of 0 typically indicates a successful
    /// exit, while non-zero values indicate an error or specific exit condition.</param>
    /// <returns>A <see cref="void"/> that represents the asynchronous operation.</returns>
    public delegate void ApplicationExitEventHandler();
}
