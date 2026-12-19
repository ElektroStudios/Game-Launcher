Option Strict On
Option Explicit On
Option Infer Off

Namespace Presentation
    ''' <summary>Provides the English message box captions and standard Windows access keys.</summary>
    Friend NotInheritable Class MessageBoxLocalization
        ''' <summary>Prevents instantiation.</summary>
        Private Sub New()
        End Sub

        ' Microsoft Windows UX guidelines: OK uses Enter (and Escape for an OK-only message box);
        ' Yes and No use Y and N. WPF denotes access keys with an underscore.
        ' https://learn.microsoft.com/windows/win32/uxguide/inter-keyboard
        ' https://learn.microsoft.com/windows/win32/uxguide/win-dialog-box
        ''' <summary>The standard OK caption without an additional mnemonic.</summary>
        Friend Const OkCaption As String = "OK"
        ''' <summary>The standard Yes caption with the Y access key.</summary>
        Friend Const YesCaption As String = "_Yes"
        ''' <summary>The standard No caption with the N access key.</summary>
        Friend Const NoCaption As String = "_No"
    End Class
End Namespace
