Option Strict On
Option Explicit On
Option Infer Off

Imports System.Windows
Imports System.Windows.Interop
Imports System.Windows.Media
Imports Microsoft.Win32

Namespace Presentation
    ''' <summary>Applies Windows' application theme to WPF resources and the native title bar.</summary>
    Friend NotInheritable Class ThemeManager
        ''' <summary>Prevents instantiation.</summary>
        Private Sub New()
        End Sub

        ''' <summary>Changes a native window attribute.</summary>
        ''' <param name="windowHandle">The native window handle.</param>
        ''' <param name="attribute">The DWM attribute identifier.</param>
        ''' <param name="value">The integer attribute value.</param>
        ''' <param name="size">The value size in bytes.</param>
        ''' <returns>An HRESULT describing success or failure.</returns>
        <DllImport("dwmapi.dll", PreserveSig:=True)>
        Private Shared Function DwmSetWindowAttribute(windowHandle As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
        End Function

        ''' <summary>Maps the Windows application-theme value to a dark-theme preference.</summary>
        ''' <param name="appsUseLightTheme">The registry value, or Nothing if unavailable.</param>
        ''' <returns>True only for the explicitly selected dark application theme.</returns>
        Friend Shared Function IsDarkPreference(appsUseLightTheme As Object) As Boolean
            Return TypeOf appsUseLightTheme Is Integer AndAlso CInt(appsUseLightTheme) = 0
        End Function

        ''' <summary>Reads the user preference, defaulting to light if Windows does not expose it.</summary>
        ''' <returns>Whether Windows applications use dark mode.</returns>
        Private Shared Function ReadDarkPreference() As Boolean
            Try
                Return IsDarkPreference(Registry.GetValue("HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", Nothing))
            Catch ex As System.Security.SecurityException
                Return False
            Catch ex As UnauthorizedAccessException
                Return False
            Catch ex As IOException
                Return False
            End Try
        End Function

        ''' <summary>Updates every theme brush and asks DWM to theme the system-owned title bar.</summary>
        ''' <param name="window">The WPF window to update.</param>
        Friend Shared Sub Apply(window As Window)
            Dim dark As Boolean = ReadDarkPreference()
            Dim names As String() = {"MainBackground", "Surface", "Panel", "Line", "PrimaryText", "SecondaryText", "Accent", "AccentText", "Hover", "ToggleTrack", "Success", "Error", "NotesLink"}
            Dim values As String() = If(dark,
                {"#17191F", "#1D2027", "#242831", "#363D49", "#EAEAF0", "#ADB5C5", "#E9BB76", "#211C16", "#333946", "#555F70", "#9AD4B0", "#FFA6A6", "#91C5FF"},
                {"#FAFAFC", "#F0F1F5", "#FFFFFF", "#CFD3DD", "#20232D", "#5F6878", "#E9BB76", "#211C16", "#E6E9F0", "#757F90", "#246640", "#B12535", "#175FA8"})
            For i As Integer = 0 To names.Length - 1
                Dim brush As New SolidColorBrush(CType(ColorConverter.ConvertFromString(values(i)), Color))
                brush.Freeze()
                window.Resources(names(i)) = brush
            Next
            If SystemParameters.HighContrast Then
                For Each name As String In {"MainBackground", "Surface", "Panel", "Hover"}
                    window.Resources(name) = SystemColors.WindowBrush
                Next
                For Each name As String In {"PrimaryText", "SecondaryText", "Line", "ToggleTrack", "Success", "Error"}
                    window.Resources(name) = SystemColors.WindowTextBrush
                Next
                window.Resources("NotesLink") = SystemColors.HotTrackBrush
                window.Resources("Accent") = SystemColors.HighlightBrush
                window.Resources("AccentText") = SystemColors.HighlightTextBrush
                dark = False
            End If
            Dim handle As IntPtr = New WindowInteropHelper(window).Handle
            If handle = IntPtr.Zero Then Return
            Dim value As Integer = If(dark, 1, 0)
            Dim result As Integer = DwmSetWindowAttribute(handle, 20, value, Marshal.SizeOf(GetType(Integer)))
            If result < 0 Then DwmSetWindowAttribute(handle, 19, value, Marshal.SizeOf(GetType(Integer)))
            ' Unsupported attributes fail harmlessly on Windows 10; Windows 11 owns rounding.
            Dim cornerPreference As Integer = 2
            DwmSetWindowAttribute(handle, 33, cornerPreference, Marshal.SizeOf(GetType(Integer)))
        End Sub
    End Class
End Namespace
