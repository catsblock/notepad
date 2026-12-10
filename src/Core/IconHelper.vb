Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Reflection
Imports System.Security
Imports System.Windows.Forms

Namespace Core

    Public NotInheritable Class IconHelper

        Private Const EmbeddedIconName As String = "Windows_Notepad_icon.ico"
        Private Const MaxIconFileBytes As Integer = 16 * 1024 * 1024
        Private Const MaxImageDimension As Integer = 8192

        Private Shared ReadOnly IconSizes As Integer() = {16, 24, 32, 48, 64, 128, 256}
        Private Shared ReadOnly PngSignature As Byte() = {&H89, &H50, &H4E, &H47, &HD, &HA, &H1A, &HA}

        Private Shared _embeddedBytes As Byte()
        Private Shared _appIcon As Icon

        Public Shared Event IconChanged As EventHandler

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property AppIcon As Icon
            Get
                If _appIcon Is Nothing Then
                    ReloadAppIcon()
                End If
                Return _appIcon
            End Get
        End Property

        Public Shared Sub Initialize()
            ReloadAppIcon()
        End Sub

        Public Shared Sub ReloadAppIcon()
            Dim loaded As Icon = Nothing
            Dim customPath As String = ConfigManager.Current.CustomIconPath
            If Not String.IsNullOrWhiteSpace(customPath) Then
                Dim customBytes As Byte() = Nothing
                If TryReadIconBytes(customPath, customBytes) Then
                    loaded = TryCreateIcon(customBytes)
                End If
            End If
            If loaded Is Nothing Then
                loaded = TryCreateIcon(GetEmbeddedIconBytes())
            End If
            _appIcon = loaded
            RaiseEvent IconChanged(Nothing, EventArgs.Empty)
        End Sub

        Public Shared Sub Attach(window As Form)
            If window Is Nothing Then
                Return
            End If
            Dim refresh As EventHandler = Sub(sender As Object, e As EventArgs)
                                              If Not window.IsDisposed AndAlso AppIcon IsNot Nothing Then
                                                  window.Icon = AppIcon
                                              End If
                                          End Sub
            AddHandler IconChanged, refresh
            AddHandler window.Disposed, Sub(sender As Object, e As EventArgs) RemoveHandler IconChanged, refresh
            refresh(window, EventArgs.Empty)
        End Sub

        Public Shared Function GetEmbeddedIconBytes() As Byte()
            If _embeddedBytes IsNot Nothing Then
                Return _embeddedBytes
            End If
            Using stream As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedIconName)
                If stream Is Nothing Then
                    Throw New FileNotFoundException(EmbeddedIconName)
                End If
                Using buffer As New MemoryStream()
                    stream.CopyTo(buffer)
                    Dim data As Byte() = buffer.ToArray()
                    If Not IsValidIcoData(data) Then
                        Throw New InvalidDataException(EmbeddedIconName)
                    End If
                    _embeddedBytes = data
                End Using
            End Using
            Return _embeddedBytes
        End Function

        Public Shared Function GetEffectiveIconBytes() As Byte()
            Dim customPath As String = ConfigManager.Current.CustomIconPath
            If Not String.IsNullOrWhiteSpace(customPath) Then
                Dim customBytes As Byte() = Nothing
                If TryReadIconBytes(customPath, customBytes) Then
                    Return customBytes
                End If
            End If
            Return GetEmbeddedIconBytes()
        End Function

        Public Shared Function SaveEffectiveIconTo(destinationPath As String) As Boolean
            Return WriteFileAtomically(destinationPath, GetEffectiveIconBytes())
        End Function

        Public Shared Function ValidateCustomIcon(path As String) As Boolean
            Dim bytes As Byte() = Nothing
            Return TryReadIconBytes(path, bytes)
        End Function

        Public Shared Function IsValidIcoData(data As Byte()) As Boolean
            If data Is Nothing OrElse data.Length < 22 Then
                Return False
            End If
            If BitConverter.ToUInt16(data, 0) <> 0 OrElse BitConverter.ToUInt16(data, 2) <> 1 Then
                Return False
            End If
            Dim count As Integer = BitConverter.ToUInt16(data, 4)
            If count < 1 OrElse count > 256 Then
                Return False
            End If
            Dim directoryEnd As Long = 6L + count * 16L
            If data.Length < directoryEnd Then
                Return False
            End If
            For i As Integer = 0 To count - 1
                Dim entry As Integer = 6 + i * 16
                Dim size As Long = BitConverter.ToUInt32(data, entry + 8)
                Dim offset As Long = BitConverter.ToUInt32(data, entry + 12)
                If size = 0 OrElse offset < directoryEnd OrElse offset + size > data.Length Then
                    Return False
                End If
            Next
            Return True
        End Function

        Public Shared Function TryReadIconBytes(path As String, ByRef iconBytes As Byte()) As Boolean
            iconBytes = Nothing
            If String.IsNullOrWhiteSpace(path) Then
                Return False
            End If
            Try
                Dim info As New FileInfo(path)
                If Not info.Exists OrElse info.Length = 0 OrElse info.Length > MaxIconFileBytes Then
                    Return False
                End If
                Dim data As Byte() = File.ReadAllBytes(info.FullName)
                Dim extension As String = info.Extension.ToLowerInvariant()
                If extension = ".ico" Then
                    If Not IsValidIcoData(data) Then
                        Return False
                    End If
                    iconBytes = data
                    Return True
                End If
                If extension = ".png" Then
                    iconBytes = ConvertPngToIcoBytes(data)
                    Return iconBytes IsNot Nothing
                End If
                Return False
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException OrElse TypeOf ex Is SecurityException
                Return False
            End Try
        End Function

        Public Shared Function ConvertPngToIcoBytes(pngData As Byte()) As Byte()
            If pngData Is Nothing OrElse pngData.Length < PngSignature.Length Then
                Return Nothing
            End If
            For i As Integer = 0 To PngSignature.Length - 1
                If pngData(i) <> PngSignature(i) Then
                    Return Nothing
                End If
            Next
            Try
                Using source As New MemoryStream(pngData)
                    Using image As Image = Image.FromStream(source, False, True)
                        If image.Width < 1 OrElse image.Height < 1 OrElse image.Width > MaxImageDimension OrElse image.Height > MaxImageDimension Then
                            Return Nothing
                        End If
                        Return BuildIcoBytes(image)
                    End Using
                End Using
            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is OutOfMemoryException OrElse TypeOf ex Is System.Runtime.InteropServices.ExternalException
                Return Nothing
            End Try
        End Function

        Private Shared Function BuildIcoBytes(source As Image) As Byte()
            Dim frames As New List(Of Byte())()
            For Each pixelSize As Integer In IconSizes
                Using bitmap As New Bitmap(pixelSize, pixelSize, PixelFormat.Format32bppArgb)
                    Using g As Graphics = Graphics.FromImage(bitmap)
                        g.Clear(Color.Transparent)
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic
                        g.SmoothingMode = SmoothingMode.HighQuality
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality
                        g.CompositingQuality = CompositingQuality.HighQuality
                        Dim scale As Single = Math.Min(CSng(pixelSize) / source.Width, CSng(pixelSize) / source.Height)
                        Dim drawWidth As Single = source.Width * scale
                        Dim drawHeight As Single = source.Height * scale
                        g.DrawImage(source, (pixelSize - drawWidth) / 2.0F, (pixelSize - drawHeight) / 2.0F, drawWidth, drawHeight)
                    End Using
                    Using frame As New MemoryStream()
                        bitmap.Save(frame, ImageFormat.Png)
                        frames.Add(frame.ToArray())
                    End Using
                End Using
            Next
            Using output As New MemoryStream()
                Using writer As New BinaryWriter(output)
                    writer.Write(CUShort(0))
                    writer.Write(CUShort(1))
                    writer.Write(CUShort(frames.Count))
                    Dim offset As Integer = 6 + 16 * frames.Count
                    For i As Integer = 0 To frames.Count - 1
                        Dim pixelSize As Integer = IconSizes(i)
                        Dim dimensionByte As Byte = CByte(If(pixelSize >= 256, 0, pixelSize))
                        writer.Write(dimensionByte)
                        writer.Write(dimensionByte)
                        writer.Write(CByte(0))
                        writer.Write(CByte(0))
                        writer.Write(CUShort(1))
                        writer.Write(CUShort(32))
                        writer.Write(frames(i).Length)
                        writer.Write(offset)
                        offset += frames(i).Length
                    Next
                    For Each frame As Byte() In frames
                        writer.Write(frame)
                    Next
                    writer.Flush()
                End Using
                Return output.ToArray()
            End Using
        End Function

        Private Shared Function TryCreateIcon(data As Byte()) As Icon
            If data Is Nothing Then
                Return Nothing
            End If
            Try
                Using stream As New MemoryStream(data)
                    Return New Icon(stream)
                End Using
            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is System.ComponentModel.Win32Exception OrElse TypeOf ex Is OutOfMemoryException
                Return Nothing
            End Try
        End Function

        Private Shared Function WriteFileAtomically(destinationPath As String, data As Byte()) As Boolean
            Try
                Dim directoryPath As String = Path.GetDirectoryName(destinationPath)
                If Not String.IsNullOrEmpty(directoryPath) Then
                    Directory.CreateDirectory(directoryPath)
                End If
                Dim tempPath As String = destinationPath & ".tmp"
                Using stream As New FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None)
                    stream.Write(data, 0, data.Length)
                    stream.Flush(True)
                End Using
                If File.Exists(destinationPath) Then
                    File.Replace(tempPath, destinationPath, Nothing)
                Else
                    File.Move(tempPath, destinationPath)
                End If
                Return True
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException
                Return False
            End Try
        End Function

    End Class

End Namespace
