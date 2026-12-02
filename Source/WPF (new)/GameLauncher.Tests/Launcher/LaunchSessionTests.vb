Option Strict On
Option Explicit On
Option Infer Off

Imports System.Collections.Concurrent
Imports System.Threading
Imports System.Threading.Tasks
Imports Launcher

Namespace LauncherTests
    ''' <summary>Regression tests for tool selections, launch ordering, restoration, and trainer lifetime.</summary>
    Public NotInheritable Class LaunchSessionTests
        ''' <summary>Provides every combination of cheats, Xpadder, savegames, and configuration.</summary>
        Public Shared ReadOnly Property LaunchCombinations As TheoryData(Of Boolean, Boolean, Boolean, Boolean)
            Get
                Dim result As New TheoryData(Of Boolean, Boolean, Boolean, Boolean)()
                For flags As Integer = 0 To 15
                    result.Add((flags And 1) <> 0, (flags And 2) <> 0, (flags And 4) <> 0, (flags And 8) <> 0)
                Next
                Return result
            End Get
        End Property

        ''' <summary>Verifies all four switches independently determine actual process and copy operations.</summary>
        <Theory>
        <MemberData(NameOf(LaunchCombinations))>
        Public Async Function LaunchPlan_ExecutesExactlySelectedActions(cheats As Boolean, xpadder As Boolean, savegames As Boolean, configuration As Boolean) As Task
            Dim runtime As New FakeRuntime()
            Dim plan As New LaunchPlan(cheats, xpadder, savegames, configuration)
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(plan, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.Contains("game", runtime.Started)
            Assert.Equal(cheats, runtime.Started.Contains("trainer"))
            Assert.Equal(xpadder, runtime.Started.Contains("xpadder"))
            Assert.Equal(savegames, runtime.Events.Contains("restore:save-backup:saves"))
            Assert.Equal(configuration, runtime.Events.Contains("restore:config-backup:config"))
            Assert.Equal(If(savegames, 1, 0) + If(configuration, 1, 0),
                Enumerable.Count(runtime.Events, Function(value As String) value.StartsWith("restore:", StringComparison.Ordinal)))
        End Function

        ''' <summary>Verifies disabling restoration bypasses an otherwise failing backup operation.</summary>
        <Fact>
        Public Async Function DisabledRestoration_DoesNotTouchBackupFiles() As Task
            Dim runtime As New FakeRuntime() With {.FailCopy = True}
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(New LaunchPlan(False, False, False, False), CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.Single(runtime.Started)
            Assert.DoesNotContain(runtime.Events, Function(value As String) value.StartsWith("restore:", StringComparison.Ordinal))
        End Function

        ''' <summary>Verifies the summary and detailed description explain both enabled and disabled options.</summary>
        <Theory>
        <MemberData(NameOf(LaunchCombinations))>
        Public Sub LaunchPlan_DescriptionsReflectAllOptions(cheats As Boolean, xpadder As Boolean, savegames As Boolean, configuration As Boolean)
            Dim plan As New LaunchPlan(cheats, xpadder, savegames, configuration)
            Dim expectedTools As String
            If cheats AndAlso xpadder Then
                expectedTools = "Launches the game with cheats and Xpadder."
            ElseIf cheats Then
                expectedTools = "Launches the game with cheats."
            ElseIf xpadder Then
                expectedTools = "Launches the game with Xpadder."
            Else
                expectedTools = "Launches the game without cheats or Xpadder."
            End If
            Dim expectedRestore As String
            If savegames AndAlso configuration Then
                expectedRestore = "Restores savegames and configuration files from backup."
            ElseIf savegames Then
                expectedRestore = "Restores savegames from backup."
            ElseIf configuration Then
                expectedRestore = "Restores configuration files from backup."
            Else
                expectedRestore = "Does not restore savegames or configuration files."
            End If
            Assert.Equal(expectedTools & Environment.NewLine & expectedRestore, plan.Summary)
            Assert.Contains("Savegames: " & If(savegames, "restore from backup; keep existing files.", "do not restore."), plan.Description)
            Assert.Contains("Configuration: " & If(configuration, "restore from backup; keep existing files.", "do not restore."), plan.Description)
            Assert.Contains("Cheats: " & If(cheats, "start with the game.", "do not start."), plan.Description)
            Assert.Contains("Xpadder: " & If(xpadder, "start with the game.", "do not start."), plan.Description)
            Assert.DoesNotContain("trainer", plan.Summary)
            Assert.DoesNotContain("Restore missing data", plan.Description)
        End Sub

        ''' <summary>Verifies fresh sessions enable only available tools.</summary>
        <Theory>
        <InlineData(False, False)>
        <InlineData(True, False)>
        <InlineData(False, True)>
        <InlineData(True, True)>
        Public Sub Selections_StartFromAvailability(trainer As Boolean, xpadder As Boolean)
            Dim options As New ToolSelection(trainer, xpadder)
            Assert.Equal(trainer, options.TrainerEnabled)
            Assert.Equal(xpadder, options.XpadderEnabled)
        End Sub

        ''' <summary>Verifies tools cannot be enabled when unavailable.</summary>
        <Fact>
        Public Sub UnavailableTools_CannotBeEnabled()
            Dim options As New ToolSelection(False, False)
            options.TrainerEnabled = True
            options.XpadderEnabled = True
            Assert.False(options.TrainerEnabled)
            Assert.False(options.XpadderEnabled)
        End Sub

        ''' <summary>Verifies toggles are independent and do not leak to a new session.</summary>
        <Fact>
        Public Sub Selections_AreIndependentAndReset()
            Dim first As New ToolSelection(True, True)
            first.TrainerEnabled = False
            Assert.True(first.XpadderEnabled)
            first.XpadderEnabled = False
            Dim second As New ToolSelection(True, True)
            Assert.True(second.TrainerEnabled)
            Assert.True(second.XpadderEnabled)
            Assert.False(first.TrainerEnabled)
            Assert.False(first.XpadderEnabled)
        End Sub

        ''' <summary>Checks all combinations of selected tools and the non-overwriting restoration order.</summary>
        <Theory>
        <InlineData(False, False)>
        <InlineData(True, False)>
        <InlineData(False, True)>
        <InlineData(True, True)>
        Public Async Function Launch_UsesOnlySelectedTools(trainer As Boolean, xpadder As Boolean) As Task
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(trainer, xpadder, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.Contains("game", runtime.Started)
            Assert.Equal(trainer, runtime.Started.Contains("trainer"))
            Assert.Equal(xpadder, runtime.Started.Contains("xpadder"))
            Dim events As String() = runtime.Events.ToArray()
            Assert.Equal("restore:config-backup:config", events(0))
            Assert.Equal("restore:save-backup:saves", events(1))
            If trainer Then Assert.True(runtime.Trainer.Killed)
            Assert.False(runtime.Game.Killed)
            Assert.False(runtime.Xpadder.Killed)
        End Function

        ''' <summary>Verifies invalid selected executables fail before restoration and process creation.</summary>
        <Theory>
        <InlineData("game", False, False)>
        <InlineData("trainer", True, False)>
        <InlineData("xpadder", False, True)>
        <InlineData("profile with spaces", False, True)>
        Public Async Function MissingRequiredFile_HasNoSideEffects(missing As String, trainer As Boolean, xpadder As Boolean) As Task
            Dim runtime As New FakeRuntime()
            runtime.Files.Remove(missing)
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await Assert.ThrowsAsync(Of FileNotFoundException)(Function() session.RunAsync(trainer, xpadder, CancellationToken.None)).ConfigureAwait(False)
            End Using
            Assert.Empty(runtime.Events)
        End Function

        ''' <summary>Verifies disabled tools are not validated or executed.</summary>
        <Fact>
        Public Async Function DisabledMissingTools_DoNotBlockGame() As Task
            Dim runtime As New FakeRuntime()
            runtime.Files.Clear()
            runtime.Files.Add("game")
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(False, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.Single(runtime.Started)
        End Function

        ''' <summary>Verifies an unconfigured profile produces no empty quoted argument.</summary>
        <Theory>
        <InlineData("", "")>
        <InlineData("profile with spaces", """profile with spaces""")>
        Public Sub Xpadder_QuotesOptionalProfile(profile As String, expected As String)
            Dim settings As LauncherSettings = CreateSettings()
            settings.XpadderProfilePath = profile
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(settings, runtime)
                session.StartXpadder()
            End Using
            Assert.Equal(expected, runtime.LastArguments)
            Assert.False(runtime.Xpadder.Killed)
        End Sub

        ''' <summary>Verifies absent source folders do not trigger copy operations.</summary>
        <Fact>
        Public Async Function MissingBackupDirectories_AreSkipped() As Task
            Dim runtime As New FakeRuntime()
            runtime.Directories.Clear()
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(False, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.DoesNotContain(runtime.Events, Function(value As String) value.StartsWith("restore:", StringComparison.Ordinal))
        End Function

        ''' <summary>Verifies undefined live data folders are never passed to the copy operation.</summary>
        <Fact>
        Public Async Function UnconfiguredTargets_AreSkipped() As Task
            Dim settings As LauncherSettings = CreateSettings()
            settings.GameConfigDirectory = String.Empty
            settings.GameSaveDirectory = String.Empty
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(settings, runtime)
                Await session.RunAsync(False, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.DoesNotContain(runtime.Events, Function(value As String) value.StartsWith("restore:", StringComparison.Ordinal))
        End Function

        ''' <summary>Verifies restoration failures do not launch the game with partially restored data.</summary>
        <Fact>
        Public Async Function RestorationFailure_StopsLaunch() As Task
            Dim runtime As New FakeRuntime() With {.FailCopy = True}
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await Assert.ThrowsAsync(Of IOException)(Function() session.RunAsync(True, True, CancellationToken.None)).ConfigureAwait(False)
            End Using
            Assert.Empty(runtime.Started)
        End Function

        ''' <summary>Verifies no trainer starts when the game exits before its configured delay.</summary>
        <Fact>
        Public Async Function EarlyGameExit_CancelsDelayedTrainer() As Task
            Dim settings As LauncherSettings = CreateSettings()
            settings.TrainerDelay = TimeSpan.FromMinutes(1)
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(settings, runtime)
                Dim launch As Task = session.RunAsync(True, False, CancellationToken.None)
                Dim completed As Task = Await Task.WhenAny(launch, Task.Delay(5000)).ConfigureAwait(False)
                Assert.Same(launch, completed)
                Await launch.ConfigureAwait(False)
            End Using
            Assert.DoesNotContain("trainer", runtime.Started)
        End Function

        ''' <summary>Verifies an already exited game cannot start even a zero-delay trainer.</summary>
        <Fact>
        Public Async Function AlreadyExitedGame_DoesNotStartTrainer() As Task
            Dim runtime As New FakeRuntime()
            runtime.Game.Exited = True
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await session.RunAsync(True, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.DoesNotContain("trainer", runtime.Started)
        End Function

        ''' <summary>Verifies a canceled launch does not copy or execute anything.</summary>
        <Fact>
        Public Async Function PreCanceledLaunch_HasNoSideEffects() As Task
            Dim runtime As New FakeRuntime()
            Using token As New CancellationTokenSource(), session As New LaunchSession(CreateSettings(), runtime)
                token.Cancel()
                Await Assert.ThrowsAnyAsync(Of OperationCanceledException)(Function() session.RunAsync(True, True, token.Token)).ConfigureAwait(False)
            End Using
            Assert.Empty(runtime.Events)
        End Function

        ''' <summary>Verifies closing the launcher cancels pending tools without killing the game.</summary>
        <Fact>
        Public Async Function ClosingLauncher_DoesNotKillGameOrStartPendingTrainer() As Task
            Dim runtime As New FakeRuntime()
            runtime.Game.AutoExit = False
            Dim settings As LauncherSettings = CreateSettings()
            settings.TrainerDelay = TimeSpan.FromMinutes(1)
            Using token As New CancellationTokenSource(), session As New LaunchSession(settings, runtime)
                Dim launch As Task = session.RunAsync(True, False, token.Token)
                Try
                    Await WaitStarted(runtime).ConfigureAwait(False)
                    token.Cancel()
                    session.Dispose()
                Finally
                    runtime.Game.Release.Set()
                End Try
                Await launch.ConfigureAwait(False)
            End Using
            Assert.False(runtime.Game.Killed)
            Assert.DoesNotContain("trainer", runtime.Started)
        End Function

        ''' <summary>Verifies repeated launch requests cannot create a second game process.</summary>
        <Fact>
        Public Async Function ConcurrentLaunch_IsRejected() As Task
            Dim runtime As New FakeRuntime()
            runtime.Game.AutoExit = False
            Using session As New LaunchSession(CreateSettings(), runtime)
                Dim launch As Task = session.RunAsync(False, False, CancellationToken.None)
                Try
                    Await WaitStarted(runtime).ConfigureAwait(False)
                    Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() session.RunAsync(False, False, CancellationToken.None)).ConfigureAwait(False)
                Finally
                    runtime.Game.Release.Set()
                End Try
                Await launch.ConfigureAwait(False)
            End Using
            Assert.Single(runtime.Started)
        End Function

        ''' <summary>Verifies a failed game launch releases its guard for a later retry.</summary>
        <Fact>
        Public Async Function FailedGameStart_CanBeRetried() As Task
            Dim runtime As New FakeRuntime() With {.FailGame = True}
            Using session As New LaunchSession(CreateSettings(), runtime)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() session.RunAsync(False, False, CancellationToken.None)).ConfigureAwait(False)
                runtime.FailGame = False
                Await session.RunAsync(False, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.Single(runtime.Started)
        End Function

        ''' <summary>Verifies manual trainer starts do not duplicate the owned running instance.</summary>
        <Fact>
        Public Sub ManualTrainer_IsReusedAndNotKilledOnDispose()
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(CreateSettings(), runtime)
                session.StartTrainer()
                session.StartTrainer()
            End Using
            Assert.Single(runtime.Started)
            Assert.False(runtime.Trainer.Killed)
        End Sub

        ''' <summary>Verifies an asynchronous trainer failure is reported without terminating the game.</summary>
        <Fact>
        Public Async Function TrainerFailure_IsReportedAndGameCompletes() As Task
            Dim runtime As New FakeRuntime() With {.FailTrainer = True}
            Dim failure As Exception = Nothing
            Using session As New LaunchSession(CreateSettings(), runtime)
                AddHandler session.ToolFailed, Sub(value As Exception) failure = value
                Await session.RunAsync(True, False, CancellationToken.None).ConfigureAwait(False)
            End Using
            Assert.IsType(Of InvalidOperationException)(failure)
            Assert.False(runtime.Game.Killed)
        End Function

        ''' <summary>Verifies disposed sessions reject manual tool starts.</summary>
        <Fact>
        Public Sub DisposedSession_RejectsTools()
            Dim runtime As New FakeRuntime()
            Dim session As New LaunchSession(CreateSettings(), runtime)
            session.Dispose()
            Assert.Throws(Of ObjectDisposedException)(Sub() session.StartTrainer())
            Assert.Throws(Of ObjectDisposedException)(Sub() session.StartXpadder())
            Assert.Empty(runtime.Started)
        End Sub

        ''' <summary>Verifies a rejected launch does not stop a manually started trainer.</summary>
        <Fact>
        Public Async Function ValidationFailure_DoesNotKillManualTrainer() As Task
            Dim runtime As New FakeRuntime()
            Using session As New LaunchSession(CreateSettings(), runtime)
                session.StartTrainer()
                runtime.Files.Remove("game")
                Await Assert.ThrowsAsync(Of FileNotFoundException)(Function() session.RunAsync(True, False, CancellationToken.None)).ConfigureAwait(False)
                Assert.False(runtime.Trainer.Killed)
            End Using
        End Function

        ''' <summary>Verifies a process-wait failure cancels pending tools and releases the launch guard.</summary>
        <Fact>
        Public Async Function WaitFailure_CancelsPendingTrainerAndAllowsRetry() As Task
            Dim runtime As New FakeRuntime()
            runtime.Game.FailWait = True
            Dim settings As LauncherSettings = CreateSettings()
            settings.TrainerDelay = TimeSpan.FromMinutes(1)
            Using session As New LaunchSession(settings, runtime)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() session.RunAsync(True, False, CancellationToken.None)).ConfigureAwait(False)
                Assert.DoesNotContain("trainer", runtime.Started)
                runtime.Game.FailWait = False
                Await session.RunAsync(False, False, CancellationToken.None).ConfigureAwait(False)
            End Using
        End Function

        ''' <summary>Waits for the test game to start with a bounded timeout.</summary>
        ''' <param name="runtime">The fake runtime.</param>
        ''' <returns>The wait operation.</returns>
        Private Shared Async Function WaitStarted(runtime As FakeRuntime) As Task
            Dim completed As Task = Await Task.WhenAny(runtime.GameStarted.Task, Task.Delay(5000)).ConfigureAwait(False)
            Assert.Same(runtime.GameStarted.Task, completed)
        End Function

        ''' <summary>Creates a fully configured test launcher.</summary>
        ''' <returns>The test settings.</returns>
        Private Shared Function CreateSettings() As LauncherSettings
            Return New LauncherSettings() With {.GameExecutablePath = "game", .TrainerExecutablePath = "trainer",
                .TrainerDelay = TimeSpan.Zero, .XpadderExecutablePath = "xpadder", .XpadderProfilePath = "profile with spaces",
                .GameConfigDirectory = "config", .GameConfigBackupDirectory = "config-backup",
                .GameSaveDirectory = "saves", .GameSaveBackupDirectory = "save-backup"}
        End Function

        ''' <summary>Records deterministic filesystem and process operations.</summary>
        Private NotInheritable Class FakeRuntime
            Implements ILaunchRuntime
            ''' <summary>Existing test files.</summary>
            Friend ReadOnly Files As New HashSet(Of String) From {"game", "trainer", "xpadder", "profile with spaces"}
            ''' <summary>Existing test directories.</summary>
            Friend ReadOnly Directories As New HashSet(Of String) From {"config-backup", "save-backup"}
            ''' <summary>The ordered operations.</summary>
            Friend ReadOnly Events As New ConcurrentQueue(Of String)()
            ''' <summary>The started executable paths.</summary>
            Friend ReadOnly Started As New ConcurrentQueue(Of String)()
            ''' <summary>The game process.</summary>
            Friend ReadOnly Game As New FakeProcess()
            ''' <summary>The trainer process.</summary>
            Friend ReadOnly Trainer As New FakeProcess()
            ''' <summary>The Xpadder process.</summary>
            Friend ReadOnly Xpadder As New FakeProcess()
            ''' <summary>The game-start notification.</summary>
            Friend ReadOnly GameStarted As New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)
            ''' <summary>Injects a restoration failure.</summary>
            Friend FailCopy As Boolean
            ''' <summary>Injects a game-start failure.</summary>
            Friend FailGame As Boolean
            ''' <summary>Injects a trainer-start failure.</summary>
            Friend FailTrainer As Boolean
            ''' <summary>The last command-line arguments.</summary>
            Friend LastArguments As String
            ''' <inheritdoc/>
            Public Function FileExists(path As String) As Boolean Implements ILaunchRuntime.FileExists
                Return Files.Contains(path)
            End Function
            ''' <inheritdoc/>
            Public Function DirectoryExists(path As String) As Boolean Implements ILaunchRuntime.DirectoryExists
                Return Directories.Contains(path)
            End Function
            ''' <inheritdoc/>
            Public Sub CopyMissingFiles(source As String, target As String) Implements ILaunchRuntime.CopyMissingFiles
                If FailCopy Then Throw New IOException("Test restoration failure.")
                Events.Enqueue($"restore:{source}:{target}")
            End Sub
            ''' <inheritdoc/>
            Public Function StartProcess(path As String, arguments As String) As ILaunchProcess Implements ILaunchRuntime.StartProcess
                If path = "game" AndAlso FailGame Then Throw New InvalidOperationException("Test game failure.")
                If path = "trainer" AndAlso FailTrainer Then Throw New InvalidOperationException("Test trainer failure.")
                Started.Enqueue(path)
                Events.Enqueue("start:" & path)
                LastArguments = arguments
                Select Case path
                    Case "game"
                        GameStarted.TrySetResult(True)
                        Return Game
                    Case "trainer"
                        Return Trainer
                    Case "xpadder"
                        Return Xpadder
                    Case Else
                        Throw New InvalidOperationException("Unexpected executable.")
                End Select
            End Function
        End Class

        ''' <summary>Models process lifetime without starting real executables.</summary>
        Private NotInheritable Class FakeProcess
            Implements ILaunchProcess
            ''' <summary>Allows a blocked game to exit.</summary>
            Friend ReadOnly Release As New ManualResetEventSlim(False)
            ''' <summary>Whether waiting should exit immediately.</summary>
            Friend AutoExit As Boolean = True
            ''' <summary>Whether the fake process has exited.</summary>
            Friend Exited As Boolean
            ''' <summary>Whether the session killed this process.</summary>
            Friend Killed As Boolean
            ''' <summary>Injects a process-wait failure.</summary>
            Friend FailWait As Boolean
            ''' <inheritdoc/>
            Public ReadOnly Property HasExited As Boolean Implements ILaunchProcess.HasExited
                Get
                    Return Exited
                End Get
            End Property
            ''' <inheritdoc/>
            Public Sub WaitForExit() Implements ILaunchProcess.WaitForExit
                If FailWait Then Throw New InvalidOperationException("Test wait failure.")
                If Not AutoExit Then Release.Wait()
                Exited = True
            End Sub
            ''' <inheritdoc/>
            Public Sub Kill() Implements ILaunchProcess.Kill
                Killed = True
                Exited = True
            End Sub
            ''' <inheritdoc/>
            Public Sub Dispose() Implements IDisposable.Dispose
                ' The test owns the synchronization primitive for its entire duration.
            End Sub
        End Class
    End Class
End Namespace
