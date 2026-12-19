Option Strict On
Option Explicit On
Option Infer Off

Imports System.Windows

Namespace Presentation
    ''' <summary>Shows themed, owner-modal messages, retaining the native dialog for unsupported scenarios.</summary>
    Friend NotInheritable Class ThemedMessageBox
        ''' <summary>Prevents instantiation.</summary>
        Private Sub New()
        End Sub

        ''' <summary>Displays a message using standard WPF message box arguments and results.</summary>
        ''' <param name="owner">The owning launcher window.</param>
        ''' <param name="message">The message text.</param>
        ''' <param name="caption">The title bar caption.</param>
        ''' <param name="buttons">The requested buttons.</param>
        ''' <param name="image">The requested icon.</param>
        ''' <returns>The selected standard message box result.</returns>
        Friend Shared Function Show(owner As Window, message As String, caption As String, buttons As MessageBoxButton, image As MessageBoxImage) As MessageBoxResult
            If owner Is Nothing Then Return MessageBox.Show(message, caption, buttons, image)
            If SystemParameters.HighContrast OrElse Not owner.IsVisible OrElse
                (buttons <> MessageBoxButton.OK AndAlso buttons <> MessageBoxButton.YesNo) Then
                Return MessageBox.Show(owner, message, caption, buttons, image)
            End If
            Dim dialog As New ThemedMessageBoxWindow(message, caption, buttons, image)
            dialog.AttachOwner(owner)
            dialog.ShowDialog()
            Return dialog.Result
        End Function
    End Class
End Namespace
