Option Strict On
Option Explicit On
Option Infer Off

Imports System
Imports System.Runtime.InteropServices

Namespace Presentation
    ''' <summary>Centralizes the Windows native API declarations used by the WPF launcher.</summary>
    Friend NotInheritable Class NativeMethods
        ''' <summary>Prevents a default instance of the <see cref="NativeMethods"/> class from being created.</summary>
        Private Sub New()
        End Sub

        ''' <summary>Invokes the Windows Shell to open a file or directory with its registered handler.</summary>
        ''' <param name="windowHandle">The owner window handle, or zero when no owner is required.</param>
        ''' <param name="verb">The Shell verb to execute, normally "open".</param>
        ''' <param name="fileName">The file or directory path to open.</param>
        ''' <param name="parameters">Optional command-line parameters.</param>
        ''' <param name="directory">Optional working directory.</param>
        ''' <param name="showCommand">The window display command.</param>
        ''' <returns>A value greater than 32 on success; otherwise, a Shell error code.</returns>
        <DllImport("shell32.dll", EntryPoint:="ShellExecuteW", CharSet:=CharSet.Unicode, ExactSpelling:=True)>
        Friend Shared Function ShellExecuteW(windowHandle As IntPtr, verb As String, fileName As String,
                                             parameters As String, directory As String, showCommand As Integer) As IntPtr
        End Function

        ''' <summary>Resolves a Unicode file path to an absolute Shell item ID list.</summary>
        ''' <param name="displayName">The Unicode parsing name.</param>
        ''' <param name="bindingContext">The optional COM binding context.</param>
        ''' <param name="itemIdList">Receives the absolute item ID list allocated by the COM task allocator.</param>
        ''' <param name="attributesIn">The mask of Shell attributes to query.</param>
        ''' <param name="attributesOut">Receives the requested Shell attributes.</param>
        ''' <returns>The HRESULT returned by the Shell.</returns>
        <DllImport("shell32.dll", ExactSpelling:=True, CharSet:=CharSet.Unicode)>
        Friend Shared Function SHParseDisplayName(displayName As String, bindingContext As IntPtr, ByRef itemIdList As IntPtr,
                                                   attributesIn As UInteger, ByRef attributesOut As UInteger) As Integer
        End Function

        ''' <summary>Asks Explorer to select a Shell item.</summary>
        ''' <param name="itemIdList">The absolute item ID list of the file when itemCount is zero.</param>
        ''' <param name="itemCount">The number of relative selection items supplied.</param>
        ''' <param name="items">A pointer to the relative item array, or zero for an absolute file item.</param>
        ''' <param name="flags">The selection flags.</param>
        ''' <returns>The HRESULT returned by the native Shell function.</returns>
        <DllImport("shell32.dll", ExactSpelling:=True)>
        Friend Shared Function SHOpenFolderAndSelectItems(itemIdList As IntPtr, itemCount As UInteger,
                                                          items As IntPtr, flags As UInteger) As Integer
        End Function

        ''' <summary>Invokes the Desktop Window Manager API to set a native window attribute.</summary>
        ''' <param name="windowHandle">The native window handle.</param>
        ''' <param name="attribute">The native window attribute identifier to set.</param>
        ''' <param name="value">The native attribute value passed by reference as a four-byte integer.</param>
        ''' <param name="valueSize">The size of the native attribute value in bytes.</param>
        ''' <returns>The HRESULT returned by the Desktop Window Manager.</returns>
        <DllImport("dwmapi.dll", ExactSpelling:=True, PreserveSig:=True)>
        Friend Shared Function DwmSetWindowAttribute(windowHandle As IntPtr, attribute As Integer, ByRef value As Integer, valueSize As Integer) As Integer
        End Function

        ''' <summary>Retrieves the window's system menu.</summary>
        ''' <param name="windowHandle">The native window handle.</param>
        ''' <param name="revert">True to reset the system menu to its default state.</param>
        ''' <returns>The system menu handle, or zero on failure.</returns>
        <DllImport("user32.dll", ExactSpelling:=True)>
        Friend Shared Function GetSystemMenu(windowHandle As IntPtr, <MarshalAs(UnmanagedType.Bool)> revert As Boolean) As IntPtr
        End Function

        ''' <summary>Enables, disables, or grays a menu item.</summary>
        ''' <param name="menuHandle">The menu handle.</param>
        ''' <param name="item">The menu item identifier or position.</param>
        ''' <param name="flags">The menu item operation flags.</param>
        ''' <returns>The previous state of the menu item, or the native failure value.</returns>
        <DllImport("user32.dll", ExactSpelling:=True)>
        Friend Shared Function EnableMenuItem(menuHandle As IntPtr, item As UInteger, flags As UInteger) As UInteger
        End Function

        ''' <summary>Redraws the menu bar of the specified window.</summary>
        ''' <param name="windowHandle">The native window handle.</param>
        ''' <returns>A nonzero value on success; otherwise, zero.</returns>
        <DllImport("user32.dll", ExactSpelling:=True)>
        Friend Shared Function DrawMenuBar(windowHandle As IntPtr) As Integer
        End Function
    End Class
End Namespace
