// <copyright file="ReviewViewModel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The extra files and the programs which block playing. Deleting always asks first.</summary>
public sealed class ReviewViewModel : ObservableObject, IDisposable
{
    private readonly ILauncherWorkflow _workflow;
    private readonly IUiDispatcher _dispatcher;
    private IReadOnlyList<ReviewItem> _items = [];
    private IReadOnlyList<ExtraFileFinding> _pending = [];
    private string _title = Strings.ReviewTitle;
    private string _lead = Strings.ReviewLead;
    private string? _error;
    private bool _busy;

    /// <summary>Initializes a new instance of the <see cref="ReviewViewModel"/> class.</summary>
    /// <param name="workflow">The engine.</param>
    /// <param name="dispatcher">The user interface thread.</param>
    public ReviewViewModel(ILauncherWorkflow workflow, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(dispatcher);
        this._workflow = workflow;
        this._dispatcher = dispatcher;

        this.DeleteCommand = new RelayCommand<ReviewItem>(
            item => this.Ask(item?.Finding is { } finding ? [finding] : []),
            item => item?.Finding is not null && !this._busy);
        this.DeleteAllCommand = new RelayCommand(
            () => this.Ask(this.Deletable()),
            () => this.Deletable().Count > 0 && !this._busy);
        this.ConfirmDeleteCommand = new AsyncRelayCommand(this.DeletePendingAsync);
        this.CancelDeleteCommand = new RelayCommand(() => this.Ask([]));
        this.RecheckCommand = new AsyncRelayCommand(
            () => this.RunAsync(this._workflow.RepairAsync, Strings.ReviewFailed),
            () => this.Deletable().Count == 0 && !this._busy);

        workflow.SnapshotChanged += this.OnSnapshotChanged;
        this.Show(workflow.Current);
    }

    /// <summary>Gets the rows.</summary>
    public IReadOnlyList<ReviewItem> Items
    {
        get
        {
            return this._items;
        }

        private set
        {
            if (this.SetProperty(ref this._items, value))
            {
                this.OnPropertyChanged(nameof(this.IsEmpty));
                this.OnPropertyChanged(nameof(this.ShowEmpty));
                this.NotifyCommands();
            }
        }
    }

    /// <summary>Gets a value indicating whether nothing blocks playing anymore.</summary>
    public bool IsEmpty => this.Items.All(item => item.IsWarning);

    /// <summary>Gets a value indicating whether the note of an empty list is shown.</summary>
    public bool ShowEmpty => this.Items.Count == 0;

    /// <summary>Gets the title of the panel.</summary>
    public string Title
    {
        get => this._title;
        private set => this.SetProperty(ref this._title, value);
    }

    /// <summary>Gets the explanation at the top.</summary>
    public string Lead
    {
        get => this._lead;
        private set => this.SetProperty(ref this._lead, value);
    }

    /// <summary>Gets the last failure, if any.</summary>
    public string? Error
    {
        get => this._error;
        private set => this.SetProperty(ref this._error, value);
    }

    /// <summary>Gets a value indicating whether a deletion waits for the confirmation.</summary>
    public bool IsConfirming => this._pending.Count > 0;

    /// <summary>Gets a value indicating whether the list can be used.</summary>
    public bool IsNotConfirming => !this.IsConfirming;

    /// <summary>Gets the question of the confirmation.</summary>
    public string ConfirmText => this._pending.Count == 1
        ? SpanishFormat.Fill(Strings.ReviewConfirmOne, Display(this._pending[0]))
        : SpanishFormat.Fill(Strings.ReviewConfirmMany, SpanishFormat.Count(this._pending.Count));

    /// <summary>Gets the command which asks to delete one file.</summary>
    public IRelayCommand<ReviewItem> DeleteCommand { get; }

    /// <summary>Gets the command which asks to delete every blocking file.</summary>
    public IRelayCommand DeleteAllCommand { get; }

    /// <summary>Gets the command which deletes after the confirmation.</summary>
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }

    /// <summary>Gets the command which leaves the files as they are.</summary>
    public IRelayCommand CancelDeleteCommand { get; }

    /// <summary>Gets the command which checks the files again.</summary>
    public IAsyncRelayCommand RecheckCommand { get; }

    /// <inheritdoc />
    public void Dispose() => this._workflow.SnapshotChanged -= this.OnSnapshotChanged;

    private static string Display(ExtraFileFinding finding) => Display(finding.RelativePath);

    // The engine names the game folder itself ".".
    private static string Display(string relativePath) => relativePath is "." or ""
        ? Strings.GameFolder
        : SpanishFormat.Fill(Strings.GameFolderPrefix, DisplayText.Clean(relativePath.Replace('/', '\\')));

    // A finding names either a marked folder or one of two names which differ only in case. A twin is
    // recognised by its partner, and the folder to repair is then the one which holds both.
    private static string CaseSensitiveFolder(ExtraFileFinding finding, IReadOnlyList<ExtraFileFinding> all)
    {
        var path = finding.RelativePath.Replace('\\', '/');
        var twin = all.Any(other =>
        {
            var candidate = other.RelativePath.Replace('\\', '/');
            return !string.Equals(candidate, path, StringComparison.Ordinal)
                && string.Equals(candidate, path, StringComparison.OrdinalIgnoreCase);
        });
        if (!twin)
        {
            return Display(path);
        }

        var slash = path.LastIndexOf('/');
        return Display(slash < 0 ? "." : path[..slash]);
    }

    private static bool IsBlocking(ExtraFileFinding finding) =>
        finding.Action is ExtraFileAction.Block or ExtraFileAction.Quarantine;

    private static ReviewItem FileItem(ExtraFileFinding finding, IReadOnlyList<ExtraFileFinding> all)
    {
        var blocking = IsBlocking(finding);

        // The launcher can neither delete nor isolate these; the player repairs the folder.
        var manual = finding.Reason == ExtraFileReason.CaseSensitiveDirectory;
        var tag = finding.Action switch
        {
            ExtraFileAction.Block => Strings.TagBlocking,
            ExtraFileAction.Quarantine => Strings.TagQuarantine,
            _ => Strings.TagWarning,
        };
        var why = finding.Reason switch
        {
            ExtraFileReason.CaseSensitiveDirectory =>
                SpanishFormat.Fill(Strings.ReasonCaseSensitiveDirectory, CaseSensitiveFolder(finding, all)),
            _ when !blocking => Strings.ReasonAllowed,
            ExtraFileReason.BlockedPattern => Strings.ReasonBlockedPattern,
            ExtraFileReason.PortableExecutable => Strings.ReasonPortableExecutable,
            ExtraFileReason.DllRedirection => Strings.ReasonDllRedirection,
            ExtraFileReason.AlternateDataStream => Strings.ReasonAlternateDataStream,
            ExtraFileReason.ReparsePoint => Strings.ReasonReparsePoint,
            ExtraFileReason.UnlistedData => Strings.ReasonUnlistedData,
            _ => Strings.ReasonUnknown,
        };
        var title = Display(finding);
        return new ReviewItem(
            title,
            tag,
            why,
            !blocking,
            blocking && !manual ? finding : null,
            SpanishFormat.Fill(Strings.ReviewDeleteName, title));
    }

    private static ReviewItem ProcessItem(BlockedProcess blocked) =>
        new(DisplayText.Clean(blocked.Process.ImageName), Strings.TagProcess, Strings.ProcessWhy, false, null, string.Empty);

    private List<ExtraFileFinding> Deletable() =>
        this.Items.Where(item => item.Finding is not null).Select(item => item.Finding!).ToList();

    private void Ask(IReadOnlyList<ExtraFileFinding> findings)
    {
        this._pending = findings;
        this.OnPropertyChanged(nameof(this.IsConfirming));
        this.OnPropertyChanged(nameof(this.IsNotConfirming));
        this.OnPropertyChanged(nameof(this.ConfirmText));
    }

    private async Task DeletePendingAsync()
    {
        var findings = this._pending;
        if (findings.Count == 0)
        {
            return;
        }

        this.Ask([]);
        await this.RunAsync(token => this._workflow.DeleteExtraFilesAsync(findings, token), Strings.ReviewDeleteFailed).ConfigureAwait(true);
    }

    [SuppressMessage("Design", "CA1031", Justification = "A failing engine must show an error, not close the window.")]
    private async Task RunAsync(Func<CancellationToken, Task> action, string failureText)
    {
        this.Error = null;
        this.SetBusy(true);
        try
        {
            await action(CancellationToken.None).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // The engine stopped the action; the list shows what is left.
        }
        catch (Exception)
        {
            this.Error = failureText;
        }
        finally
        {
            this.SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        this._busy = busy;
        this.NotifyCommands();
    }

    private void NotifyCommands()
    {
        this.DeleteCommand.NotifyCanExecuteChanged();
        this.DeleteAllCommand.NotifyCanExecuteChanged();
        this.RecheckCommand.NotifyCanExecuteChanged();
    }

    private void OnSnapshotChanged(object? sender, LauncherSnapshot snapshot) =>
        this._dispatcher.Post(() => this.Show(snapshot));

    private void Show(LauncherSnapshot snapshot)
    {
        var onlyProcesses = snapshot.ExtraFiles.Count == 0 && snapshot.BlockedProcesses.Count > 0;
        this.Title = onlyProcesses ? Strings.ReviewProcessesTitle : Strings.ReviewTitle;
        this.Lead = onlyProcesses ? Strings.ReviewProcessLead : Strings.ReviewLead;
        this.Items =
        [
            .. snapshot.ExtraFiles.OrderByDescending(IsBlocking).Select(finding => FileItem(finding, snapshot.ExtraFiles)),
            .. snapshot.BlockedProcesses.Select(ProcessItem),
        ];
    }
}
