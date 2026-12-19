Option Strict On
Option Explicit On
Option Infer Off

Imports System.ComponentModel
Imports System.Media
Imports System.Runtime.InteropServices
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Interop
Imports System.Windows.Media.Imaging

Namespace Presentation
    ''' <summary>Modal WPF message box adapted from WpfMessageBox's WindowMain (MIT; see LICENSE.txt).</summary>
    Public Partial Class ThemedMessageBoxWindow
        Inherits Window

        Private Const SystemCloseCommand As UInteger = &HF060UI
        Private Const GrayedMenuItem As UInteger = &H1UI
        Private ReadOnly buttonSet As MessageBoxButton
        Private ReadOnly messageImage As MessageBoxImage
        Private selectedResult As MessageBoxResult = MessageBoxResult.None

        <DllImport("user32.dll", ExactSpelling:=True)>
        Private Shared Function GetSystemMenu(windowHandle As IntPtr, <MarshalAs(UnmanagedType.Bool)> revert As Boolean) As IntPtr
        End Function

        <DllImport("user32.dll", ExactSpelling:=True)>
        Private Shared Function EnableMenuItem(menuHandle As IntPtr, item As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("user32.dll", ExactSpelling:=True)>
        Private Shared Function DrawMenuBar(windowHandle As IntPtr) As Integer
        End Function

        ''' <summary>Creates the message box for the button sets currently used by Game Launcher.</summary>
        ''' <param name="message">The message text.</param>
        ''' <param name="caption">The window title.</param>
        ''' <param name="buttons">OK or YesNo.</param>
        ''' <param name="image">The standard message icon.</param>
        Friend Sub New(message As String, caption As String, buttons As MessageBoxButton, image As MessageBoxImage)
            If buttons <> MessageBoxButton.OK AndAlso buttons <> MessageBoxButton.YesNo Then Throw New ArgumentOutOfRangeException(NameOf(buttons))
            buttonSet = buttons
            messageImage = image
            InitializeComponent()
            Title = caption
            TextBlockMessage.Text = message
            ScrollViewerMessage.Visibility = If(String.IsNullOrWhiteSpace(message), Visibility.Collapsed, Visibility.Visible)
            DisplayButtons()
            DisplayImage(image)
            ThemeManager.Apply(Me)
        End Sub

        ''' <summary>Gets the result using the standard WPF MessageBoxResult enumeration.</summary>
        Friend ReadOnly Property Result As MessageBoxResult
            Get
                If selectedResult <> MessageBoxResult.None Then Return selectedResult
                Return If(buttonSet = MessageBoxButton.OK, MessageBoxResult.OK, MessageBoxResult.No)
            End Get
        End Property

        ''' <summary>Constrains the dialog to the work area of the owner's monitor in device-independent units.</summary>
        ''' <param name="ownerWindow">The visible launcher window.</param>
        Friend Sub AttachOwner(ownerWindow As Window)
            Owner = ownerWindow
            Dim handle As IntPtr = New WindowInteropHelper(ownerWindow).Handle
            Dim source As HwndSource = HwndSource.FromHwnd(handle)
            If source Is Nothing OrElse source.CompositionTarget Is Nothing Then Return
            Dim work As System.Drawing.Rectangle = System.Windows.Forms.Screen.FromHandle(handle).WorkingArea
            Dim transform As System.Windows.Media.Matrix = source.CompositionTarget.TransformFromDevice
            MaxWidth = Math.Max(MinWidth, Math.Min(MaxWidth, work.Width * transform.M11))
            MaxHeight = Math.Max(MinHeight, work.Height * transform.M22)
        End Sub

        ''' <summary>Configures visibility, access keys, and default/cancel buttons as in the upstream dialog.</summary>
        Private Sub DisplayButtons()
            Dim okOnly As Boolean = buttonSet = MessageBoxButton.OK
            ButtonOk.Content = MessageBoxLocalization.GetCaption(800UI, "_OK")
            ButtonYes.Content = MessageBoxLocalization.GetCaption(805UI, "_Yes")
            ButtonNo.Content = MessageBoxLocalization.GetCaption(806UI, "_No")
            ButtonOk.Visibility = If(okOnly, Visibility.Visible, Visibility.Collapsed)
            ButtonYes.Visibility = If(okOnly, Visibility.Collapsed, Visibility.Visible)
            ButtonNo.Visibility = ButtonYes.Visibility
            ButtonOk.IsDefault = okOnly
            ButtonOk.IsCancel = okOnly
            ButtonYes.IsDefault = Not okOnly
            ' A native Yes/No box cannot be dismissed with Escape or the Close command.
            ButtonNo.IsCancel = False
        End Sub

        ''' <summary>Uses the standard Windows icons instead of the upstream PNG assets.</summary>
        ''' <param name="image">The requested icon.</param>
        Private Sub DisplayImage(image As MessageBoxImage)
            Dim icon As System.Drawing.Icon = Nothing
            Select Case image
                Case MessageBoxImage.Information
                    icon = System.Drawing.SystemIcons.Information
                Case MessageBoxImage.Error
                    icon = System.Drawing.SystemIcons.Error
                Case MessageBoxImage.Warning
                    icon = System.Drawing.SystemIcons.Warning
                Case MessageBoxImage.Question
                    icon = System.Drawing.SystemIcons.Question
            End Select
            If icon Is Nothing Then
                ImageIcon.Visibility = Visibility.Collapsed
                Return
            End If
            Dim bitmap As BitmapSource = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions())
            bitmap.Freeze()
            ImageIcon.Source = bitmap
        End Sub

        ''' <summary>Applies the theme once the native title bar exists and disables Close for Yes/No.</summary>
        ''' <param name="e">Event arguments.</param>
        Protected Overrides Sub OnSourceInitialized(e As EventArgs)
            MyBase.OnSourceInitialized(e)
            ThemeManager.Apply(Me)
            If buttonSet = MessageBoxButton.YesNo Then
                Dim handle As IntPtr = New WindowInteropHelper(Me).Handle
                Dim menu As IntPtr = GetSystemMenu(handle, False)
                If menu <> IntPtr.Zero Then
                    EnableMenuItem(menu, SystemCloseCommand, GrayedMenuItem)
                    DrawMenuBar(handle)
                End If
            End If
        End Sub

        ''' <summary>Refreshes theme colors on activation, matching the launcher.</summary>
        ''' <param name="e">Event arguments.</param>
        Protected Overrides Sub OnActivated(e As EventArgs)
            MyBase.OnActivated(e)
            ThemeManager.Apply(Me)
        End Sub

        ''' <summary>Protects the Yes/No result against implicit dismissal.</summary>
        ''' <param name="e">Event arguments.</param>
        Protected Overrides Sub OnClosing(e As CancelEventArgs)
            MyBase.OnClosing(e)
            If IsVisible AndAlso buttonSet = MessageBoxButton.YesNo AndAlso selectedResult = MessageBoxResult.None Then e.Cancel = True
        End Sub

        ''' <summary>Copies the message using the upstream Ctrl+C behavior.</summary>
        ''' <param name="e">Keyboard event arguments.</param>
        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If e.Handled OrElse e.Key <> Key.C OrElse Keyboard.Modifiers <> ModifierKeys.Control Then Return
            If Not String.IsNullOrEmpty(TextBlockMessage.Text) Then
                Try
                    Clipboard.SetText(TextBlockMessage.Text)
                Catch ex As ExternalException
                    ' The clipboard may temporarily be locked by another process.
                End Try
            End If
            e.Handled = True
        End Sub

        ''' <summary>Focuses the default button and plays the matching system notification sound.</summary>
        ''' <param name="e">Event arguments.</param>
        Protected Overrides Sub OnContentRendered(e As EventArgs)
            MyBase.OnContentRendered(e)
            If buttonSet = MessageBoxButton.OK Then
                ButtonOk.Focus()
            Else
                ButtonYes.Focus()
            End If
            Select Case messageImage
                Case MessageBoxImage.Information
                    SystemSounds.Asterisk.Play()
                Case MessageBoxImage.Error
                    SystemSounds.Hand.Play()
                Case MessageBoxImage.Warning
                    SystemSounds.Exclamation.Play()
                Case MessageBoxImage.Question
                    SystemSounds.Question.Play()
            End Select
        End Sub

        ''' <summary>Returns OK and closes the modal dialog.</summary>
        ''' <param name="sender">The button.</param>
        ''' <param name="e">Event arguments.</param>
        Private Sub ButtonOk_Click(sender As Object, e As RoutedEventArgs)
            selectedResult = MessageBoxResult.OK
            Close()
        End Sub

        ''' <summary>Returns Yes and closes the modal dialog.</summary>
        ''' <param name="sender">The button.</param>
        ''' <param name="e">Event arguments.</param>
        Private Sub ButtonYes_Click(sender As Object, e As RoutedEventArgs)
            selectedResult = MessageBoxResult.Yes
            Close()
        End Sub

        ''' <summary>Returns No and closes the modal dialog.</summary>
        ''' <param name="sender">The button.</param>
        ''' <param name="e">Event arguments.</param>
        Private Sub ButtonNo_Click(sender As Object, e As RoutedEventArgs)
            selectedResult = MessageBoxResult.No
            Close()
        End Sub
    End Class
End Namespace
