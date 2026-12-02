' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports System.Collections.Generic
Imports System.Xml.Linq

Imports GameLauncher.Tests.Infrastructure

Imports IniFiles
Imports Launcher

#End Region

Namespace ProjectTests

    ''' <summary>
    ''' Static checks over the main project files that catch mistakes the compiler cannot detect.
    ''' </summary>
    Public NotInheritable Class ProjectConsistencyTests

#Region " Explicit compile items "

        ''' <summary>
        ''' Gets the Compile items of the project, normalized to "/" separators.
        ''' </summary>
        Private Shared Function GetCompileItems() As HashSet(Of String)

            Dim vbproj As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("GameLauncher.vbproj"))
            Dim ns As XNamespace = vbproj.Root.Name.Namespace

            Dim items As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each element As XElement In vbproj.Descendants(ns + "Compile")
                items.Add(element.Attribute("Include").Value.Replace("\"c, "/"c))
            Next element
            Return items

        End Function

        <Fact>
        Public Sub Vbproj_IncludesEverySourceFileOnDisk()

            ' The project deliberately disables implicit compile items: a .vb file added to the folder but not to
            ' <Compile Include> is silently ignored by the build.
            Dim projectDir As DirectoryInfo = SolutionFiles.GetProjectDirectory()
            Dim included As HashSet(Of String) = GetCompileItems()

            Dim missing As New List(Of String)
            For Each sourceFile As FileInfo In projectDir.EnumerateFiles("*.vb", SearchOption.AllDirectories)
                Dim relative As String = sourceFile.FullName.Substring(projectDir.FullName.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace("\"c, "/"c)
                If relative.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) OrElse relative.StartsWith("obj/", StringComparison.OrdinalIgnoreCase) Then
                    Continue For
                End If
                If Not included.Contains(relative) Then
                    missing.Add(relative)
                End If
            Next sourceFile

            Assert.True(missing.Count = 0, $"Source files not included in GameLauncher.vbproj: {String.Join(", ", missing)}")

        End Sub

        <Fact>
        Public Sub Vbproj_EveryCompileItemExistsOnDisk()

            Dim projectDir As DirectoryInfo = SolutionFiles.GetProjectDirectory()

            For Each item As String In GetCompileItems()
                Assert.True(File.Exists(Path.Combine(projectDir.FullName, item.Replace("/"c, Path.DirectorySeparatorChar))), $"Compile item not found on disk: {item}")
            Next item

        End Sub

        <Fact>
        Public Sub Vbproj_CopiesTheIniTemplateToTheOutputDirectory()

            Dim vbproj As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("GameLauncher.vbproj"))
            Dim ns As XNamespace = vbproj.Root.Name.Namespace

            Dim iniItem As XElement = vbproj.Descendants(ns + "None").
                                      FirstOrDefault(Function(e As XElement) String.Equals(e.Attribute("Include")?.Value, LauncherSettingsReader.IniFileName, StringComparison.OrdinalIgnoreCase))

            Assert.NotNull(iniItem)
            Assert.Equal("PreserveNewest", iniItem.Element(ns + "CopyToOutputDirectory")?.Value)

        End Sub

#End Region

#Region " Namespace Rename "

        <Fact>
        Public Sub Sources_NoLongerReferenceTheOldSettingsTypesNamespace()

            Dim offenders As New List(Of String)
            For Each sourceFile As FileInfo In SolutionFiles.GetProjectDirectory().EnumerateFiles("*.vb", SearchOption.AllDirectories)
                If File.ReadAllText(sourceFile.FullName).Contains("Settings.Types") Then
                    offenders.Add(sourceFile.Name)
                End If
            Next sourceFile

            Assert.True(offenders.Count = 0, $"Files still referencing ""Settings.Types"": {String.Join(", ", offenders)}")

        End Sub

        <Fact>
        Public Sub IniTypes_AreInTheIniFilesNamespace()

            For Each t As Type In {GetType(IniFile), GetType(IniSection), GetType(IniKey),
                                   GetType(IniSectionCollection), GetType(IniKeyCollection),
                                   GetType(IniParser), GetType(IniFormatException)}
                Assert.Equal("IniFiles", t.Namespace)
            Next t

        End Sub

#End Region

#Region " Shipped INI Template "

        ''' <summary>
        ''' Gets every section/key pair read by <see cref="LauncherSettingsReader"/>.
        ''' </summary>
        Public Shared ReadOnly Property ExpectedTemplateKeys As TheoryData(Of String, String)
            Get
                Return New TheoryData(Of String, String) From {
                    {"GAME", "Title"}, {"GAME", "Portrait"}, {"GAME", "GameExec"}, {"GAME", "Version"}, {"GAME", "Notes"},
                    {"URLS", "SteamUrl"}, {"URLS", "GamefaqsUrl"}, {"URLS", "PCGamingWikiUrl"},
                    {"CONFIG", "GameConfigDir"}, {"CONFIG", "GameConfigBackupDir"},
                    {"SAVEGAME", "GameSaveDir"}, {"SAVEGAME", "GameSaveBackupDir"},
                    {"CHEATS", "TrainerExec"}, {"CHEATS", "TrainerExecDelay"},
                    {"XPADDER", "XpadderExec"}, {"XPADDER", "XpadderProfile"}
                }
            End Get
        End Property

        <Theory>
        <MemberData(NameOf(ExpectedTemplateKeys))>
        Public Sub ShippedTemplate_ContainsEveryKeyTheLauncherReads(sectionName As String, keyName As String)

            Dim sections As IniSectionCollection = IniParser.Parse(File.ReadAllText(SolutionFiles.GetProjectFile(LauncherSettingsReader.IniFileName), Encoding.Default))

            Dim section As IniSection = sections.Find(sectionName)
            Assert.True(section IsNot Nothing, $"Section [{sectionName}] missing in the template.")
            Assert.True(section.Keys.Contains(keyName), $"Key ""{keyName}"" missing in section [{sectionName}] of the template.")

        End Sub

#End Region

#Region " Coding Standard "

        ''' <summary>
        ''' Gets the hand-written source files that must declare the strict compiler options.
        ''' </summary>
        Public Shared ReadOnly Property StrictSourceFiles As TheoryData(Of String)
            Get
                Dim data As New TheoryData(Of String)
                For Each sourceFile As FileInfo In SolutionFiles.GetProjectDirectory().EnumerateFiles("*.vb", SearchOption.AllDirectories)
                    Dim relative As String = sourceFile.FullName.Substring(SolutionFiles.GetProjectDirectory().FullName.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace("\"c, "/"c)
                    If relative.StartsWith("My Project/", StringComparison.OrdinalIgnoreCase) OrElse
                       relative.EndsWith(".Designer.vb", StringComparison.OrdinalIgnoreCase) OrElse
                       relative.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) OrElse
                       relative.StartsWith("obj/", StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    data.Add(relative)
                Next sourceFile
                Return data
            End Get
        End Property

        <Theory>
        <MemberData(NameOf(StrictSourceFiles))>
        Public Sub SourceFile_DeclaresStrictCompilerOptions(relativePath As String)

            Dim code As String = File.ReadAllText(SolutionFiles.GetProjectFile(relativePath))

            Assert.Contains("Option Strict On", code)
            Assert.Contains("Option Explicit On", code)
            Assert.Contains("Option Infer Off", code)

        End Sub

#End Region

    End Class

End Namespace
