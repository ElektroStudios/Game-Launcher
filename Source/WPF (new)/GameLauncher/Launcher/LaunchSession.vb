Option Strict On
Option Explicit On
Option Infer Off

Namespace Launcher
    ''' <summary>Restores missing data and owns launch operations independently of the user interface.</summary>
    Friend NotInheritable Class LaunchSession
        Implements IDisposable
        ''' <summary>The validated INI configuration.</summary>
        Private ReadOnly settings As LauncherSettings
        ''' <summary>The operating-system boundary.</summary>
        Private ReadOnly runtime As ILaunchRuntime
        ''' <summary>Serializes trainer creation, cleanup, and disposal.</summary>
        Private ReadOnly trainerGate As New Object()
        ''' <summary>The trainer started by this launcher, never another process with the same name.</summary>
        Private trainer As ILaunchProcess
        ''' <summary>Indicates whether no more tools may be started.</summary>
        Private disposed As Boolean
        ''' <summary>Prevents concurrent game launches.</summary>
        Private running As Integer
        ''' <summary>Reports a delayed trainer failure without interrupting the game.</summary>
        Friend Event ToolFailed As Action(Of Exception)
        ''' <summary>Reports successful process creation.</summary>
        Friend Event GameStarted As Action

        ''' <summary>Creates a launch session.</summary>
        ''' <param name="configuration">The existing INI values.</param>
        ''' <param name="environment">The filesystem and process operations.</param>
        Friend Sub New(configuration As LauncherSettings, environment As ILaunchRuntime)
            If configuration Is Nothing Then Throw New ArgumentNullException(NameOf(configuration))
            If environment Is Nothing Then Throw New ArgumentNullException(NameOf(environment))
            settings = configuration
            runtime = environment
        End Sub

        ''' <summary>Validates the requested game and tools before any restoration or process creation.</summary>
        ''' <param name="useTrainer">Whether to start the trainer.</param>
        ''' <param name="useXpadder">Whether to start Xpadder.</param>
        Private Sub ValidateLaunch(useTrainer As Boolean, useXpadder As Boolean)
            RequireFile(settings.GameExecutablePath, "Game executable")
            If useTrainer Then RequireFile(settings.TrainerExecutablePath, "Trainer executable")
            If useXpadder Then ValidateXpadder()
        End Sub

        ''' <summary>Requires an existing file.</summary>
        ''' <param name="path">The full path.</param>
        ''' <param name="description">The human-readable file type.</param>
        Private Sub RequireFile(path As String, description As String)
            If String.IsNullOrEmpty(path) OrElse Not runtime.FileExists(path) Then
                Throw New FileNotFoundException($"{description} not found: {path}", path)
            End If
        End Sub

        ''' <summary>Checks Xpadder and its optional profile.</summary>
        Private Sub ValidateXpadder()
            RequireFile(settings.XpadderExecutablePath, "Xpadder executable")
            If settings.XpadderProfilePath.Length > 0 Then RequireFile(settings.XpadderProfilePath, "Xpadder profile")
        End Sub

        ''' <summary>Runs a game using a snapshot of the session-only tool selections.</summary>
        ''' <param name="useTrainer">Whether to include the trainer.</param>
        ''' <param name="useXpadder">Whether to include Xpadder.</param>
        ''' <param name="cancellationToken">Cancels pending tools, never terminates the game.</param>
        ''' <returns>A task that completes when the game exits and trainer cleanup finishes.</returns>
        Friend Function RunAsync(useTrainer As Boolean, useXpadder As Boolean, cancellationToken As CancellationToken) As Task
            Return RunAsync(New LaunchPlan(useTrainer, useXpadder, True, True), cancellationToken)
        End Function

        ''' <summary>Executes exactly the tool and restoration choices captured by the launch plan.</summary>
        ''' <param name="plan">The immutable launch choices.</param>
        ''' <param name="cancellationToken">Cancels pending tools without terminating the game.</param>
        ''' <returns>The running game and cleanup operation.</returns>
        Friend Async Function RunAsync(plan As LaunchPlan, cancellationToken As CancellationToken) As Task
            If plan Is Nothing Then Throw New ArgumentNullException(NameOf(plan))
            Dim useTrainer As Boolean = plan.UseCheats
            Dim useXpadder As Boolean = plan.UseXpadder
            If Interlocked.CompareExchange(running, 1, 0) <> 0 Then Throw New InvalidOperationException("A game launch is already in progress.")
            Dim gameStarted As Boolean = False
            Try
                ThrowIfDisposed()
                cancellationToken.ThrowIfCancellationRequested()
                ValidateLaunch(useTrainer, useXpadder)
                Await Task.Run(Sub()
                                   If plan.RestoreConfiguration Then Restore(settings.GameConfigBackupDirectory, settings.GameConfigDirectory)
                                   If plan.RestoreSavegames Then Restore(settings.GameSaveBackupDirectory, settings.GameSaveDirectory)
                               End Sub, cancellationToken).ConfigureAwait(False)
                cancellationToken.ThrowIfCancellationRequested()
                If useXpadder Then StartXpadder()
                Using pending As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)
                    Dim startedProcess As ILaunchProcess
                    SyncLock trainerGate
                        ThrowIfDisposed()
                        cancellationToken.ThrowIfCancellationRequested()
                        startedProcess = runtime.StartProcess(settings.GameExecutablePath, String.Empty)
                    End SyncLock
                    Using game As ILaunchProcess = startedProcess
                        gameStarted = True
                        Dim trainerTask As Task = Task.CompletedTask
                        Dim waitFailure As Exception = Nothing
                        Try
                            RaiseEvent GameStarted()
                            If useTrainer Then trainerTask = StartDelayedTrainerAsync(game, pending.Token)
                            Await Task.Run(Sub() game.WaitForExit()).ConfigureAwait(False)
                        Catch ex As Exception
                            waitFailure = ex
                        Finally
                            pending.Cancel()
                        End Try
                        ' Drain the canceled delayed start before disposing the game handle, including failure paths.
                        Await trainerTask.ConfigureAwait(False)
                        If waitFailure IsNot Nothing Then System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(waitFailure).Throw()
                    End Using
                End Using
            Finally
                Try
                    If gameStarted Then StopTrainer()
                Finally
                    Interlocked.Exchange(running, 0)
                End Try
            End Try
        End Function

        ''' <summary>Restores absent files only, retaining existing savegames and settings.</summary>
        ''' <param name="source">The backup directory.</param>
        ''' <param name="target">The live data directory.</param>
        Private Sub Restore(source As String, target As String)
            If source.Length > 0 AndAlso target.Length > 0 AndAlso runtime.DirectoryExists(source) Then
                runtime.CopyMissingFiles(source, target)
            End If
        End Sub

        ''' <summary>Starts the delayed trainer only while the game and launcher remain active.</summary>
        ''' <param name="game">The game process.</param>
        ''' <param name="token">The pending-start cancellation token.</param>
        ''' <returns>The delayed operation.</returns>
        Private Async Function StartDelayedTrainerAsync(game As ILaunchProcess, token As CancellationToken) As Task
            Try
                Await Task.Delay(settings.TrainerDelay, token).ConfigureAwait(False)
                SyncLock trainerGate
                    If token.IsCancellationRequested OrElse disposed OrElse game.HasExited Then Return
                    StartTrainerCore()
                End SyncLock
            Catch ex As OperationCanceledException When token.IsCancellationRequested
                ' Closing the launcher or exiting the game cancels the pending start.
            Catch ex As Exception
                RaiseEvent ToolFailed(ex)
            End Try
        End Function

        ''' <summary>Starts the trainer immediately, unless this session already owns a running instance.</summary>
        Friend Sub StartTrainer()
            SyncLock trainerGate
                ThrowIfDisposed()
                StartTrainerCore()
            End SyncLock
        End Sub

        ''' <summary>Starts or reuses the trainer while holding its ownership lock.</summary>
        Private Sub StartTrainerCore()
            If trainer IsNot Nothing AndAlso Not trainer.HasExited Then Return
            RequireFile(settings.TrainerExecutablePath, "Trainer executable")
            If trainer IsNot Nothing Then trainer.Dispose()
            trainer = Nothing
            trainer = runtime.StartProcess(settings.TrainerExecutablePath, String.Empty)
        End Sub

        ''' <summary>Starts Xpadder with a correctly quoted optional profile.</summary>
        Friend Sub StartXpadder()
            SyncLock trainerGate
                ThrowIfDisposed()
                ValidateXpadder()
                Dim arguments As String = If(settings.XpadderProfilePath.Length = 0, String.Empty, $"""{settings.XpadderProfilePath}""")
                Using process As ILaunchProcess = runtime.StartProcess(settings.XpadderExecutablePath, arguments)
                    ' Xpadder intentionally continues running after the game exits.
                End Using
            End SyncLock
        End Sub

        ''' <summary>Stops only the trainer owned by this launcher.</summary>
        Private Sub StopTrainer()
            SyncLock trainerGate
                If trainer Is Nothing Then Return
                Try
                    trainer.Kill()
                Finally
                    trainer.Dispose()
                    trainer = Nothing
                End Try
            End SyncLock
        End Sub

        ''' <summary>Rejects operations after disposal.</summary>
        Private Sub ThrowIfDisposed()
            If disposed Then Throw New ObjectDisposedException(NameOf(LaunchSession))
        End Sub

        ''' <summary>Releases owned handles without terminating the game or tools when the launcher is closed.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            SyncLock trainerGate
                disposed = True
                If trainer IsNot Nothing Then
                    trainer.Dispose()
                    trainer = Nothing
                End If
            End SyncLock
        End Sub
    End Class
End Namespace
