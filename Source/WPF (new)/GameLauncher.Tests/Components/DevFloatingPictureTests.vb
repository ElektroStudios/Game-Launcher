' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports System.Windows.Forms

Imports UI.Components

#End Region

Namespace ComponentsTests

    ''' <summary>
    ''' Tests for <see cref="DevFloatingPicture.GetImageBounds"/> (the image border rectangle).
    ''' </summary>
    Public NotInheritable Class DevFloatingPictureTests

        <Fact>
        Public Sub GetImageBounds_StretchAndTile_UseTheWholeClientArea()

            Dim client As New Size(800, 600)

            Assert.Equal(New Rectangle(0, 0, 800, 600), DevFloatingPicture.GetImageBounds(ImageLayout.Stretch, New Size(100, 50), client))
            Assert.Equal(New Rectangle(0, 0, 800, 600), DevFloatingPicture.GetImageBounds(ImageLayout.Tile, New Size(100, 50), client))

        End Sub

        <Fact>
        Public Sub GetImageBounds_None_IsTheImageAtTheOrigin()

            Assert.Equal(New Rectangle(0, 0, 100, 50), DevFloatingPicture.GetImageBounds(ImageLayout.None, New Size(100, 50), New Size(800, 600)))

        End Sub

        <Theory>
        <InlineData(100, 50, 800, 600, 350, 275)>
        <InlineData(1000, 1000, 800, 600, -100, -200)>
        Public Sub GetImageBounds_Center_CentersTheImage(imageWidth As Integer, imageHeight As Integer, clientWidth As Integer, clientHeight As Integer, expectedX As Integer, expectedY As Integer)

            Dim bounds As Rectangle = DevFloatingPicture.GetImageBounds(ImageLayout.Center, New Size(imageWidth, imageHeight), New Size(clientWidth, clientHeight))

            Assert.Equal(New Rectangle(expectedX, expectedY, imageWidth, imageHeight), bounds)

        End Sub

        <Theory>
        <InlineData(300, 600, 800, 600, 250, 0, 300, 600)>   ' Portrait cover in a landscape screen: fits the height.
        <InlineData(1600, 400, 800, 600, 0, 200, 800, 200)>  ' Wide image: fits the width.
        <InlineData(400, 300, 800, 600, 0, 0, 800, 600)>     ' Same aspect ratio: fills the client area.
        <InlineData(10, 10, 800, 600, 100, 0, 600, 600)>     ' Small image is scaled up.
        Public Sub GetImageBounds_Zoom_KeepsTheAspectRatioAndCenters(imageWidth As Integer, imageHeight As Integer,
                                                                     clientWidth As Integer, clientHeight As Integer,
                                                                     expectedX As Integer, expectedY As Integer,
                                                                     expectedWidth As Integer, expectedHeight As Integer)

            Dim bounds As Rectangle = DevFloatingPicture.GetImageBounds(ImageLayout.Zoom, New Size(imageWidth, imageHeight), New Size(clientWidth, clientHeight))

            Assert.Equal(New Rectangle(expectedX, expectedY, expectedWidth, expectedHeight), bounds)

        End Sub

        <Fact>
        Public Sub GetImageBounds_Zoom_AlwaysFitsInsideTheClientArea()

            Dim client As New Size(1920, 1040)
            Dim clientRect As New Rectangle(Point.Empty, client)

            For width As Integer = 1 To 4000 Step 97
                For height As Integer = 1 To 4000 Step 89
                    Dim bounds As Rectangle = DevFloatingPicture.GetImageBounds(ImageLayout.Zoom, New Size(width, height), client)
                    Assert.True(clientRect.Contains(bounds), $"Image {width}x{height} -> {bounds} exceeds the client area.")
                    Assert.True(bounds.Width = client.Width OrElse bounds.Height = client.Height, $"Image {width}x{height} -> {bounds} does not touch any client edge.")
                Next height
            Next width

        End Sub

        <Theory>
        <InlineData(0, 10)>
        <InlineData(10, 0)>
        <InlineData(-1, 10)>
        Public Sub GetImageBounds_InvalidImageSize_ThrowsArgumentException(width As Integer, height As Integer)

            Assert.Throws(Of ArgumentException)(Function() DevFloatingPicture.GetImageBounds(ImageLayout.Zoom, New Size(width, height), New Size(100, 100)))

        End Sub

    End Class

End Namespace
