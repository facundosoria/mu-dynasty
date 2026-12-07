// <copyright file="MainViewModel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The main window. It talks to the engine only through <see cref="ILauncherWorkflow"/>.</summary>
public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly ILauncherWorkflow _workflow;
    private readonly IGameConfigStore _configStore;
    private readonly IUiDispatcher _dispatcher;
    private readonly CancellationTokenSource _lifetime = new();
    private MainState _state;
    private LauncherSnapshot _snapshot;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="MainViewModel"/> class.</summary>
    /// <param name="workflow">The engine.</param>
    /// <param name="configStore">The configuration of the game, for the settings.</param>
    /// <param name="dispatcher">The user interface thread.</param>
    public MainViewModel(ILauncherWorkflow workflow, IGameConfigStore configStore, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(configStore);
        ArgumentNullException.ThrowIfNull(dispatcher);
        this._workflow = workflow;
        this._configStore = configStore;
        this._dispatcher = dispatcher;
        this._snapshot = workflow.Current;
        this._state = MainStateFactory.Create(this._snapshot);

        // The button stays usable while an earlier action runs: "Pause" is pressed during "Install".
        this.PrimaryCommand = new AsyncRelayCommand(
            this.ExecutePrimaryAsync,
            () => this.State.ButtonEnabled,
            AsyncRelayCommandOptions.AllowConcurrentExecutions);
        this.RepairCommand = new AsyncRelayCommand(
            () => this.RunAsync(this._workflow.RepairAsync),
            () => this.State.RepairEnabled);
        this.OpenSettingsCommand = new RelayCommand(() => this.RequestPanel(PanelKind.Settings));
        this.OpenDetailsCommand = new RelayCommand(() => this.RequestPanel(PanelKind.Details));
        workflow.SnapshotChanged += this.OnSnapshotChanged;
    }

    /// <summary>Raised when a panel has to open.</summary>
    public event EventHandler<PanelKind>? PanelRequested;

    /// <summary>Gets what the window shows.</summary>
    public MainState State
    {
        get
        {
            return this._state;
        }

        private set
        {
            if (this.SetProperty(ref this._state, value))
            {
                this.PrimaryCommand.NotifyCanExecuteChanged();
                this.RepairCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets the command of the main button.</summary>
    public IAsyncRelayCommand PrimaryCommand { get; }

    /// <summary>Gets the command of the repair link.</summary>
    public IAsyncRelayCommand RepairCommand { get; }

    /// <summary>Gets the command of the settings link.</summary>
    public IRelayCommand OpenSettingsCommand { get; }

    /// <summary>Gets the command of the details link.</summary>
    public IRelayCommand OpenDetailsCommand { get; }

    /// <summary>Starts the engine.</summary>
    /// <returns>The task.</returns>
    public Task StartAsync() => this.RunAsync(this._workflow.StartAsync);

    /// <summary>Creates the view model of the settings panel.</summary>
    /// <param name="settingsStore">The settings of the launcher.</param>
    /// <returns>The view model.</returns>
    public SettingsViewModel CreateSettings(ILauncherSettingsStore settingsStore) =>
        new(this._workflow, this._configStore, settingsStore);

    /// <summary>Creates the view model of the review panel.</summary>
    /// <returns>The view model.</returns>
    public ReviewViewModel CreateReview() => new(this._workflow, this._dispatcher);

    /// <summary>Creates the view model of the details panel.</summary>
    /// <param name="clock">The clock for the date of the report.</param>
    /// <returns>The view model.</returns>
    public DetailsViewModel CreateDetails(TimeProvider clock) => new(this._snapshot, clock);

    /// <inheritdoc />
    public void Dispose()
    {
        if (this._disposed)
        {
            return;
        }

        this._disposed = true;
        this._workflow.SnapshotChanged -= this.OnSnapshotChanged;
        this._lifetime.Cancel();
        this._lifetime.Dispose();
    }

    private Task ExecutePrimaryAsync()
    {
        // Reviewing happens in a panel of the window; every other action belongs to the engine.
        if (this._snapshot.Action == PrimaryAction.Review)
        {
            this.RequestPanel(PanelKind.Review);
            return Task.CompletedTask;
        }

        return this.RunAsync(this._workflow.ExecutePrimaryActionAsync);
    }

    [SuppressMessage("Design", "CA1031", Justification = "A failing engine must show an error, not close the window.")]
    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        try
        {
            await action(this._lifetime.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // Pausing and closing cancel the running action; there is nothing to report.
        }
        catch (Exception exception)
        {
            this.Show(this._snapshot with
            {
                Phase = LauncherPhase.Error,
                Action = PrimaryAction.Retry,
                ActionEnabled = true,
                Message = new LauncherMessage(LauncherErrorCode.Unexpected, null, exception.GetType().Name),
            });
        }
    }

    private void RequestPanel(PanelKind panel) => this.PanelRequested?.Invoke(this, panel);

    private void OnSnapshotChanged(object? sender, LauncherSnapshot snapshot) =>
        this._dispatcher.Post(() => this.Show(snapshot));

    private void Show(LauncherSnapshot snapshot)
    {
        if (this._disposed)
        {
            return;
        }

        this._snapshot = snapshot;
        this.State = MainStateFactory.Create(snapshot);
    }
}
