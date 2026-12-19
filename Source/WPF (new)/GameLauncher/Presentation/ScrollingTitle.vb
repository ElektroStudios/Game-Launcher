#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Threading

#End Region

#Region " ScrollingTitle "

Namespace Presentation
    ''' <summary>Clips a single-line title and scrolls only its overflowing width.</summary>
    Public NotInheritable Class ScrollingTitle
        Inherits Decorator

        ''' <summary>The UI-thread animation clock.</summary>
        Private ReadOnly clock As New DispatcherTimer(DispatcherPriority.Background)
        ''' <summary>The translation applied without invalidating layout.</summary>
        Private ReadOnly translation As New TranslateTransform()
        ''' <summary>The maximum horizontal offset in device-independent units.</summary>
        Private limit As Double
        ''' <summary>Remembers whether the user paused automatic scrolling.</summary>
        Private paused As Boolean
        ''' <summary>Indicates that a left-button gesture owns mouse capture.</summary>
        Private trackingMouse As Boolean
        ''' <summary>Indicates that the gesture exceeded the drag threshold.</summary>
        Private dragging As Boolean
        ''' <summary>The initial pointer coordinate relative to the stationary viewport.</summary>
        Private pressX As Double
        ''' <summary>The offset at the beginning of the gesture.</summary>
        Private pressOffset As Double
        ''' <summary>Indicates that the gesture is a double click.</summary>
        Private doublePress As Boolean

        ''' <summary>Initializes a new instance of the <see cref="ScrollingTitle"/> class.</summary>
        Public Sub New()
            ClipToBounds = True
            ToolTipService.SetIsEnabled(Me, False)
            AddHandler clock.Tick, AddressOf Advance
            AddHandler Loaded, AddressOf ViewLoaded
            AddHandler Unloaded, AddressOf ViewUnloaded
            AddHandler IsVisibleChanged, AddressOf ViewVisibilityChanged
        End Sub

        ''' <summary>Gets the amount of text hidden to the right at the initial position.</summary>
        Friend ReadOnly Property ScrollLimit As Double
            Get
                Return limit
            End Get
        End Property

        ''' <summary>Gets the current horizontal offset.</summary>
        Friend ReadOnly Property ScrollOffset As Double
            Get
                Return -translation.X
            End Get
        End Property

        ''' <inheritdoc/>
        Protected Overrides Function MeasureOverride(availableSize As Size) As Size
            If Child Is Nothing Then Return New Size()
            Child.Measure(New Size(Double.PositiveInfinity, availableSize.Height))
            Return New Size(Math.Min(availableSize.Width, Child.DesiredSize.Width), Child.DesiredSize.Height)
        End Function

        ''' <inheritdoc/>
        Protected Overrides Function ArrangeOverride(finalSize As Size) As Size
            If Child Is Nothing Then
                CancelGesture()
                limit = 0
                SetOffset(0)
                ResumeAnimation()
                UpdateToolTipAvailability()
                Return finalSize
            End If
            Dim textWidth As Double = Child.DesiredSize.Width
            Child.Arrange(New Rect(0, 0, Math.Max(finalSize.Width, textWidth), finalSize.Height))
            If Child.RenderTransform IsNot translation Then Child.RenderTransform = translation
            Dim newLimit As Double = Math.Max(0, textWidth - finalSize.Width)
            If newLimit <> limit Then
                CancelGesture()
                limit = newLimit
                SetOffset(If(paused, ScrollOffset, 0))
                ResumeAnimation()
            End If
            UpdateToolTipAvailability()
            Return finalSize
        End Function

        ''' <summary>Shows the full title only when its measured width overflows and no drag is active.</summary>
        Private Sub UpdateToolTipAvailability()
            Dim enabled As Boolean = limit > 0 AndAlso Not trackingMouse
            ToolTipService.SetIsEnabled(Me, enabled)
            If Not enabled Then
                Dim popup As ToolTip = TryCast(ToolTip, ToolTip)
                If popup IsNot Nothing AndAlso popup.IsOpen Then popup.IsOpen = False
            End If
        End Sub

        ''' <summary>Clamps the translation to the measured overflow.</summary>
        ''' <param name="value">The requested offset.</param>
        Private Sub SetOffset(value As Double)
            translation.X = -Math.Max(0, Math.Min(limit, value))
        End Sub

        ''' <summary>Starts or resumes animation using the appropriate reading delay.</summary>
        Private Sub ResumeAnimation()
            clock.Stop()
            If paused OrElse trackingMouse OrElse Not IsLoaded OrElse Not IsVisible OrElse limit <= 0 Then Return
            clock.Interval = TimeSpan.FromMilliseconds(If(ScrollOffset >= limit, 1200, If(ScrollOffset = 0, 900, 30)))
            clock.Start()
        End Sub

        ''' <summary>Advances the title by two units, pausing at each end.</summary>
        ''' <param name="sender">The animation clock.</param>
        ''' <param name="e">The event arguments.</param>
        Private Sub Advance(sender As Object, e As EventArgs)
            If paused OrElse trackingMouse OrElse Not IsVisible OrElse limit <= 0 Then
                clock.Stop()
                Return
            End If
            If ScrollOffset >= limit Then
                SetOffset(0)
                clock.Interval = TimeSpan.FromMilliseconds(900)
            Else
                SetOffset(ScrollOffset + 2)
                clock.Interval = TimeSpan.FromMilliseconds(If(ScrollOffset >= limit, 1200, 30))
            End If
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnMouseLeftButtonDown(e As MouseButtonEventArgs)
            MyBase.OnMouseLeftButtonDown(e)
            If limit <= 0 OrElse Not CaptureMouse() Then Return
            trackingMouse = True
            dragging = False
            pressX = e.GetPosition(Me).X
            pressOffset = ScrollOffset
            doublePress = e.ClickCount >= 2
            clock.Stop()
            UpdateToolTipAvailability()
            e.Handled = True
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If trackingMouse Then UpdateDrag(e.GetPosition(Me).X)
        End Sub

        ''' <summary>Moves the title with the mouse once the system drag threshold is reached.</summary>
        ''' <param name="mouseX">The current pointer coordinate.</param>
        Private Sub UpdateDrag(mouseX As Double)
            Dim displacement As Double = mouseX - pressX
            If Not dragging AndAlso Math.Abs(displacement) < Math.Max(1, SystemParameters.MinimumHorizontalDragDistance) Then Return
            dragging = True
            SetOffset(pressOffset - displacement)
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnMouseLeftButtonUp(e As MouseButtonEventArgs)
            MyBase.OnMouseLeftButtonUp(e)
            If Not trackingMouse Then Return
            UpdateDrag(e.GetPosition(Me).X)
            If Not dragging Then
                If doublePress Then
                    SetOffset(0)
                    paused = False
                Else
                    paused = Not paused
                End If
            End If
            CancelGesture()
            ResumeAnimation()
            e.Handled = True
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnLostMouseCapture(e As MouseEventArgs)
            MyBase.OnLostMouseCapture(e)
            If Not trackingMouse Then Return
            trackingMouse = False
            UpdateToolTipAvailability()
            ResumeAnimation()
        End Sub

        ''' <summary>Releases capture without completing a click.</summary>
        Private Sub CancelGesture()
            If Not trackingMouse Then Return
            trackingMouse = False
            UpdateToolTipAvailability()
            If IsMouseCaptured Then ReleaseMouseCapture()
        End Sub

        ''' <summary>Starts animation after the viewport is loaded.</summary>
        ''' <param name="sender">The viewport.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub ViewLoaded(sender As Object, e As RoutedEventArgs)
            ResumeAnimation()
        End Sub

        ''' <summary>Stops animation and releases capture when detached.</summary>
        ''' <param name="sender">The viewport.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub ViewUnloaded(sender As Object, e As RoutedEventArgs)
            StopAnimation()
        End Sub

        ''' <summary>Stops the clock when hidden and restarts it when visible again.</summary>
        ''' <param name="sender">The viewport.</param>
        ''' <param name="e">The visibility change.</param>
        Private Sub ViewVisibilityChanged(sender As Object, e As DependencyPropertyChangedEventArgs)
            If IsVisible Then
                If Not paused Then SetOffset(0)
                ResumeAnimation()
            Else
                StopAnimation()
            End If
        End Sub

        ''' <summary>Stops the clock and releases capture without changing the user's pause setting.</summary>
        Friend Sub StopAnimation()
            CancelGesture()
            clock.Stop()
        End Sub
    End Class
End Namespace

#End Region
