Option Strict On
Option Explicit On
Option Infer Off

Imports System.Xml.Linq
Imports GameLauncher.Tests.Infrastructure

Namespace ProjectTests
    ''' <summary>Checks layout contracts that previously caused clipped headers and whole-window scrolling.</summary>
    Public NotInheritable Class LayoutRegressionTests
        ''' <summary>The WPF presentation XML namespace.</summary>
        Private Shared ReadOnly PresentationNamespace As XNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        ''' <summary>The XAML language namespace.</summary>
        Private Shared ReadOnly XamlNamespace As XNamespace = "http://schemas.microsoft.com/winfx/2006/xaml"

        ''' <summary>The expected labels of the external website buttons.</summary>
        Private Shared ReadOnly ExpectedCoverLinkLabels As String() = {"Steam", "GameFAQs", "PCGamingWiki"}

        ''' <summary>Initializes a new instance of the <see cref="LayoutRegressionTests"/> class.</summary>
        Public Sub New()
        End Sub

        ''' <summary>Verifies the only scroll host in the window belongs to Notes.</summary>
        <Fact>
        Public Sub MainLayout_HasNoGlobalScrollViewer()
            Dim document As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("Presentation/MainWindow.xaml"))
            Dim hosts As List(Of XElement) = document.Descendants(PresentationNamespace + "ScrollViewer").ToList()
            Assert.Single(hosts)
            Assert.True(hosts(0).Ancestors().Any(
                Function(element As XElement) String.Equals(CStr(element.Attribute(XamlNamespace + "Name")), "NotesText", StringComparison.Ordinal)))
            Assert.Equal("CanMinimize", CStr(document.Root.Attribute("ResizeMode")))
            Assert.Equal("Height", CStr(document.Root.Attribute("SizeToContent")))
        End Sub

        ''' <summary>Verifies links live directly beneath the cover and redundant labels are absent.</summary>
        <Fact>
        Public Sub CoverLinks_ReplaceFooterAndInstructions()
            Dim source As String = File.ReadAllText(SolutionFiles.GetProjectFile("Presentation/MainWindow.xaml"), Encoding.UTF8)
            Dim document As XDocument = XDocument.Parse(source)
            For Each name As String In {"SteamButton", "GameFaqsButton", "WikiButton"}
                Dim button As XElement = document.Descendants(PresentationNamespace + "Button").Single(Function(e As XElement) String.Equals(CStr(e.Attribute(XamlNamespace + "Name")), name, StringComparison.Ordinal))
                Assert.True(button.Ancestors().Any(Function(e As XElement) String.Equals(CStr(e.Attribute(XamlNamespace + "Name")), "CoverPanel", StringComparison.Ordinal)))
            Next
            Assert.DoesNotContain("Click cover to enlarge", source, StringComparison.Ordinal)
            Assert.DoesNotContain("Selections reset when reopened", source, StringComparison.Ordinal)
        End Sub

        ''' <summary>Checks that each website uses a plain label and the shared vector link icon.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub CoverLinks_UseExternalLinkIcons()
            Dim window As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("Presentation/MainWindow.xaml"))
            Dim styles As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("Presentation/Styles.xaml"))
            Dim links As XElement = window.Descendants(PresentationNamespace + "Grid").
                Single(Function(grid As XElement) String.Equals(CStr(grid.Attribute(XamlNamespace + "Name")), "CoverLinks", StringComparison.Ordinal))
            Dim buttons As XElement() = links.Elements(PresentationNamespace + "Button").ToArray()
            AssertEx.SequenceEqual(Of String)(ExpectedCoverLinkLabels,
                         buttons.Select(Function(button As XElement) CStr(button.Attribute("Content"))).ToArray())
            For Each button As XElement In buttons
                Assert.Equal("{StaticResource LinkButton}", CStr(button.Attribute("Style")))
            Next
            Dim style As XElement = styles.Descendants(PresentationNamespace + "Style").
                Single(Function(item As XElement) String.Equals(CStr(item.Attribute(XamlNamespace + "Key")), "LinkButton", StringComparison.Ordinal))
            Dim icon As XElement = Assert.Single(style.Descendants(PresentationNamespace + "Path"))
            Assert.False(String.IsNullOrWhiteSpace(CStr(icon.Attribute("Data"))))
        End Sub

        ''' <summary>Verifies tool actions share the row with their toggle instead of adding another row.</summary>
        <Fact>
        Public Sub ToolActions_AreToTheLeftOfAlignedToggles()
            Dim document As XDocument = XDocument.Load(SolutionFiles.GetProjectFile("Presentation/MainWindow.xaml"))
            For Each tool As String In {"Trainer", "Xpadder"}
                Dim actions As XElement = document.Descendants().Single(Function(e As XElement) String.Equals(CStr(e.Attribute(XamlNamespace + "Name")), $"{tool}Actions", StringComparison.Ordinal))
                Dim toggle As XElement = document.Descendants().Single(Function(e As XElement) String.Equals(CStr(e.Attribute(XamlNamespace + "Name")), $"{tool}Toggle", StringComparison.Ordinal))
                Assert.Same(actions.Parent, toggle.Parent)
                Assert.Null(actions.Attribute("Grid.Row"))
                Assert.True(CInt(actions.Attribute("Grid.Column").Value) < CInt(toggle.Attribute("Grid.Column").Value))
            Next
        End Sub

        ''' <summary>Verifies the header strip avoids TabPanel margin redistribution and custom focus adorners.</summary>
        <Fact>
        Public Sub Styles_UseContentSizedHeadersWithoutFocusBorders()
            Dim source As String = File.ReadAllText(SolutionFiles.GetProjectFile("Presentation/Styles.xaml"), Encoding.UTF8)
            Dim document As XDocument = XDocument.Parse(source)
            Assert.Empty(document.Descendants(PresentationNamespace + "TabPanel"))
            Assert.Contains(document.Descendants(PresentationNamespace + "StackPanel"), Function(e As XElement) String.Equals(CStr(e.Attribute("IsItemsHost")), "True", StringComparison.Ordinal))
            Assert.DoesNotContain("FocusRing", source, StringComparison.Ordinal)
            For Each setter As XElement In document.Descendants(PresentationNamespace + "Setter").Where(Function(e As XElement) String.Equals(CStr(e.Attribute("Property")), "FocusVisualStyle", StringComparison.Ordinal))
                Assert.Equal("{x:Null}", CStr(setter.Attribute("Value")))
            Next
        End Sub

        ''' <summary>Verifies the original viewer remains the cover click implementation.</summary>
        <Fact>
        Public Sub CoverViewer_UsesOriginalDevFloatingPicture()
            Dim source As String = File.ReadAllText(SolutionFiles.GetProjectFile("Presentation/MainWindow.xaml.vb"), Encoding.UTF8)
            Assert.Contains("New DevFloatingPicture(bitmap)", source, StringComparison.Ordinal)
            Assert.Contains("viewer.FitBoundsToWorkingArea = False", source, StringComparison.Ordinal)
            Assert.Contains("viewer.CloseOnEscapeKey = True", source, StringComparison.Ordinal)
            Assert.Contains("viewer.CloseOnLeftMouseClick = True", source, StringComparison.Ordinal)
            Assert.DoesNotContain("New Window()", source, StringComparison.Ordinal)
        End Sub
    End Class
End Namespace
