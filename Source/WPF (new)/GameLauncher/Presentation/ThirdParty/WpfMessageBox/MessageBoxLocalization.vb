Option Strict On
Option Explicit On
Option Infer Off

Imports System.Runtime.InteropServices
Imports System.Text

Namespace Presentation
    ''' <summary>Reads localized button captions using the WpfMessageBox localization approach (MIT; see LICENSE.txt).</summary>
    Friend NotInheritable Class MessageBoxLocalization
        ''' <summary>Prevents instantiation.</summary>
        Private Sub New()
        End Sub

        <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, ExactSpelling:=True, EntryPoint:="GetModuleHandleW")>
        Private Shared Function GetModuleHandle(moduleName As String) As IntPtr
        End Function

        <DllImport("user32.dll", CharSet:=CharSet.Unicode, ExactSpelling:=True, EntryPoint:="LoadStringW")>
        Private Shared Function LoadString(instance As IntPtr, stringId As UInteger, buffer As StringBuilder, capacity As Integer) As Integer
        End Function

        ''' <summary>Returns a Windows button caption, falling back to English if the resource is unavailable.</summary>
        ''' <param name="stringId">The resource identifier used by WpfMessageBox.</param>
        ''' <param name="fallback">The English caption with a WPF access key.</param>
        ''' <returns>A localized caption with a WPF access key.</returns>
        Friend Shared Function GetCaption(stringId As UInteger, fallback As String) As String
            Dim handle As IntPtr = GetModuleHandle("user32.dll")
            If handle = IntPtr.Zero Then Return fallback
            Dim buffer As New StringBuilder(1024)
            If LoadString(handle, stringId, buffer, buffer.Capacity) <= 0 Then Return fallback
            Dim caption As String = buffer.ToString().Replace("&"c, "_"c)
            If String.IsNullOrWhiteSpace(caption) Then Return fallback
            If caption.IndexOf("_"c) < 0 Then caption = "_" & caption
            Return caption
        End Function
    End Class
End Namespace
