' ***********************************************************************
' Modified : 17-December-2015
' ***********************************************************************

#Region " Public Members Summary "

#Region " Constructors "

' New()

#End Region

#Region " Indexers "

' Item(String) As IniSection

#End Region

#Region " Functions "

' Contains(String) As Boolean
' Find(String) As IniSection
' IndexOf(String) As Integer

#End Region

#Region " Methods "

'  Add(IniKey)
'  Add(String, String, Opt: String)
'  AddRange(IniKey())
'  AddRange(String())
'  Remove(IniKey)
'  Remove(String)

#End Region

#End Region

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.ComponentModel
Imports System.Reflection
Imports System.Xml.Serialization

#End Region

#Region " INI Key Collection "

Namespace IniFiles

    ''' <summary>
    ''' Represents a strongly typed list of <see cref="IniKey"/> that can be accessed by an index.
    ''' </summary>
    <Serializable>
    <XmlRoot("Items")>
    <ImmutableObject(True)>
    <DebuggerDisplay("Count = {Count}")>
    <DefaultMember("Item")>
    Public NotInheritable Class IniKeyCollection : Inherits Collection(Of IniKey)

#Region " Constructors "

        ''' <summary>
        ''' Initializes a new instance of the <see cref="IniKeyCollection"/> class.
        ''' </summary>
        Public Sub New()
        End Sub

#End Region

#Region " Indexers "

        ''' <summary>
        ''' Gets or sets the <see cref="IniKey"/> that matches the specified key name.
        ''' </summary>
        ''' <param name="keyName">
        ''' The key name.
        ''' </param>
        ''' <value>
        ''' The <see cref="IniKey"/>.
        ''' </value>
        Default Public Overloads Property Item(ByVal keyName As String) As IniKey
            <DebuggerStepThrough>
            Get
                Return Me.Find(keyName)
            End Get
            <DebuggerStepThrough>
            Set(ByVal value As IniKey)
                Dim index As Integer = Me.IndexOf(keyName)
                If (index = -1) Then
                    Throw New ArgumentException(message:="Key doesn't exists.", paramName:=NameOf(keyName))
                End If
                Me(index) = value
            End Set
        End Property

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Adds a <see cref="IniKey"/> to the end of the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="key">
        ''' The key to add.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Section already exists.;section
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub Add(ByVal key As IniKey)

            If (key Is Nothing) Then
                Throw New ArgumentNullException(paramName:=NameOf(key))

            ElseIf Me.Contains(key.Name) Then
                Throw New ArgumentException(message:="Key already exists.", paramName:="key")

            Else
                MyBase.Add(key)

            End If

        End Sub

        ''' <summary>
        ''' Adds a <see cref="IniKey"/> to the end of the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="name">
        ''' The name of the key to add.
        ''' </param>
        ''' 
        ''' <param name="value">
        ''' The value.
        ''' </param>
        ''' 
        ''' <param name="comment">
        ''' An optional comment-line.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Key already exists.;section
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub Add(ByVal name As String, ByVal value As String, Optional ByVal comment As String = "")

            Me.Add(New IniKey(name, value, comment))

        End Sub

        ''' <summary>
        ''' Adds the specified keys to the end of the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="keys">
        ''' The keys to add.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Key already exists.;section
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub AddRange(ByVal keys As IniKey())

            For Each key As IniKey In keys

                Me.Add(key)

            Next key

        End Sub

        ''' <summary>
        ''' Adds the specified keys to the end of the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="keyNames">
        ''' The names of the keys to add.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Section already exists.;section
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub AddRange(ByVal keyNames As String())

            For Each keyName As String In keyNames

                Me.Add(New IniKey(keyName, String.Empty))

            Next keyName

        End Sub

        ''' <summary>
        ''' Removes a <see cref="IniKey"/> from the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="key">
        ''' The key to remove.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Key doesn't exists.;key
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub Remove(ByVal key As IniKey)

            Dim indexOf As Integer = Me.IndexOf(key)

            If (indexOf = -1) Then
                Throw New ArgumentException(message:="Key doesn't exists.", paramName:="key")

            Else
                MyBase.RemoveAt(indexOf)

            End If

        End Sub

        ''' <summary>
        ''' Removes a <see cref="IniKey"/> from the <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="keyName">
        ''' The key to remove.
        ''' </param>
        ''' <exception cref="ArgumentException">
        ''' Key doesn't exists.;keyName
        ''' </exception>
        <DebuggerStepThrough>
        Public Shadows Sub Remove(ByVal keyName As String)

            Dim indexOf As Integer = Me.IndexOf(keyName)

            If (indexOf = -1) Then
                Throw New ArgumentException(message:="Key doesn't exists.", paramName:="keyName")

            Else
                MyBase.RemoveAt(indexOf)

            End If

        End Sub

        ''' <summary>
        ''' Determines whether the <see cref="IniKeyCollection"/> contains a <see cref="IniKey"/> that 
        ''' matches the specified key name.
        ''' </summary>
        ''' <param name="keyName">
        ''' The key name.
        ''' </param>
        ''' <returns>
        ''' <see langword="True"/> if the <see cref="IniKeyCollection"/> contains the <see cref="IniKey"/>, 
        ''' <see langword="False"/> otherwise.
        ''' </returns>
        <DebuggerStepThrough>
        Public Overloads Function Contains(ByVal keyName As String) As Boolean

            Return (From key As IniKey In Me
                    Where key.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase)).Any

        End Function

        ''' <summary>
        ''' Searches for an <see cref="IniKey"/> that matches the specified key name, 
        ''' and returns the first occurrence within the entire <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="keyName">
        ''' The key name.
        ''' </param>
        ''' <returns>
        ''' <see cref="IniKey"/>.
        ''' </returns>
        <DebuggerStepThrough>
        Public Overloads Function Find(ByVal keyName As String) As IniKey

            Return (From key As IniKey In Me
                    Where key.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase)).
                    DefaultIfEmpty(Nothing).
                    SingleOrDefault

        End Function

        ''' <summary>
        ''' Searches for an <see cref="IniKey"/> that matches the specified key name and 
        ''' returns the zero-based index of the first occurrence within the entire <see cref="IniKeyCollection"/>.
        ''' </summary>
        ''' <param name="keyName">
        ''' The key name.
        ''' </param>
        ''' <returns>
        ''' The zero-based index of the first occurrence of <see cref="IniKey"/> within the entire <see cref="IniKeyCollection"/>, if found; 
        ''' otherwise, <c>–1</c>.
        ''' </returns>
        <DebuggerStepThrough>
        Public Overloads Function IndexOf(ByVal keyName As String) As Integer

            Dim index As Integer = 0
            Dim found As Boolean = False

            For Each key As IniKey In Me

                If key.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase) Then
                    found = True
                    Exit For
                End If

                index += 1

            Next key

            If (found) Then
                Return index

            Else
                Return -1

            End If

        End Function

#End Region

    End Class

End Namespace

#End Region
