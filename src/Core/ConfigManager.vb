Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Xml
Imports System.Xml.Linq

Namespace Core

    Public Enum ThemeMode
        SystemDefault
        Dark
        OledBlack
        Light
    End Enum

    Public Enum AccentChoice
        WindowsBlue
        Purple
        Emerald
        Amber
        Rose
        SyncWithWindows
    End Enum

    Public Enum EditorPaddingMode
        Compact
        Normal
        Wide
    End Enum

    Public Enum TableFormat
        Markdown
        Ascii
        Unicode
    End Enum

    Public Enum EncodingChoice
        Utf8
        Utf8Bom
        Utf16Le
        Ansi
    End Enum

    Public Enum LineEndingChoice
        Crlf
        Lf
    End Enum

    Public Enum WebSearchEngine
        Google
        Bing
        DuckDuckGo
    End Enum

    Public Enum LanguageChoice
        Auto
        English
        Portuguese
        Spanish
    End Enum

    Public NotInheritable Class AppSettings

        Public Property Theme As ThemeMode = ThemeMode.SystemDefault
        Public Property Accent As AccentChoice = AccentChoice.WindowsBlue
        Public Property WindowOpacity As Integer = 100

        Public Property EditorFontFamily As String = "Consolas"
        Public Property EditorFontSize As Integer = 11
        Public Property EditorFontBold As Boolean = False
        Public Property EditorFontItalic As Boolean = False
        Public Property WordWrap As Boolean = True
        Public Property ShowLineNumbers As Boolean = True
        Public Property ShowActiveLine As Boolean = True
        Public Property ShowStatusBar As Boolean = True
        Public Property EditorPadding As EditorPaddingMode = EditorPaddingMode.Normal

        Public Property MarkdownEnabled As Boolean = True
        Public Property MarkdownForMdFiles As Boolean = True
        Public Property MarkdownForTxt As Boolean = False
        Public Property DefaultFormattedView As Boolean = False
        Public Property ShowFormattingToolbar As Boolean = True
        Public Property SyntaxHighlight As Boolean = True
        Public Property MarkdownContextMenu As Boolean = True
        Public Property UnderlineExtension As Boolean = True
        Public Property DefaultTableFormat As TableFormat = TableFormat.Markdown

        Public Property OpenInNewTabs As Boolean = True
        Public Property DefaultEncoding As EncodingChoice = EncodingChoice.Utf8
        Public Property DefaultLineEnding As LineEndingChoice = LineEndingChoice.Crlf
        Public Property ConfirmUnsavedChanges As Boolean = True
        Public Property RememberWindow As Boolean = True
        Public Property WindowBounds As String = String.Empty

        Public Property ProgressiveLoading As Boolean = True
        Public Property LargeFileWarningMB As Integer = 20
        Public Property LowMemoryMode As Boolean = False
        Public Property ProgressiveRendering As Boolean = True
        Public Property ShowLoadingIndicator As Boolean = True

        Public Property ClickableLinks As Boolean = False
        Public Property WebSearchProvider As WebSearchEngine = WebSearchEngine.Google

        Public Property Language As LanguageChoice = LanguageChoice.Auto

        Public Property AppName As String = String.Empty
        Public Property CustomIconPath As String = String.Empty

        Public Property PortableMode As Boolean = False
        Public Property SetupCompleted As Boolean = False

        Public Sub Validate()
            WindowOpacity = Clamp(WindowOpacity, 80, 100)
            EditorFontSize = Clamp(EditorFontSize, 8, 48)
            LargeFileWarningMB = Clamp(LargeFileWarningMB, 1, 4096)
            EditorFontFamily = Sanitize(EditorFontFamily, 64)
            If EditorFontFamily.Length = 0 Then
                EditorFontFamily = "Consolas"
            End If
            AppName = Sanitize(AppName, 64)
            CustomIconPath = Sanitize(CustomIconPath, 260)
            WindowBounds = Sanitize(WindowBounds, 64)
            Dim bounds As Rectangle
            If Not TryGetWindowBounds(bounds) Then
                WindowBounds = String.Empty
            End If
        End Sub

        Public Function TryGetWindowBounds(ByRef bounds As Rectangle) As Boolean
            bounds = Rectangle.Empty
            If String.IsNullOrEmpty(WindowBounds) Then
                Return False
            End If
            Dim parts As String() = WindowBounds.Split(","c)
            If parts.Length <> 4 Then
                Return False
            End If
            Dim values(3) As Integer
            For i As Integer = 0 To 3
                If Not Integer.TryParse(parts(i), NumberStyles.Integer, CultureInfo.InvariantCulture, values(i)) Then
                    Return False
                End If
            Next
            If values(2) < 200 OrElse values(2) > 20000 OrElse values(3) < 150 OrElse values(3) > 20000 Then
                Return False
            End If
            If Math.Abs(values(0)) > 32000 OrElse Math.Abs(values(1)) > 32000 Then
                Return False
            End If
            bounds = New Rectangle(values(0), values(1), values(2), values(3))
            Return True
        End Function

        Public Sub StoreWindowBounds(bounds As Rectangle)
            WindowBounds = String.Join(",", bounds.X.ToString(CultureInfo.InvariantCulture), bounds.Y.ToString(CultureInfo.InvariantCulture), bounds.Width.ToString(CultureInfo.InvariantCulture), bounds.Height.ToString(CultureInfo.InvariantCulture))
        End Sub

        Private Shared Function Clamp(value As Integer, minimum As Integer, maximum As Integer) As Integer
            Return Math.Max(minimum, Math.Min(maximum, value))
        End Function

        Private Shared Function Sanitize(value As String, maxLength As Integer) As String
            If value Is Nothing Then
                Return String.Empty
            End If
            Dim cleaned As String = New String(value.Where(Function(c) Not Char.IsControl(c)).ToArray()).Trim()
            If cleaned.Length > maxLength Then
                cleaned = cleaned.Substring(0, maxLength)
            End If
            Return cleaned
        End Function

    End Class

    Public NotInheritable Class ConfigManager

        Private Shared _current As New AppSettings()

        Public Shared Event Changed As EventHandler

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property Current As AppSettings
            Get
                Return _current
            End Get
        End Property

        Public Shared ReadOnly Property SettingsDirectory As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FluentNotepad")
            End Get
        End Property

        Public Shared ReadOnly Property SettingsPath As String
            Get
                Return Path.Combine(SettingsDirectory, "settings.cfg")
            End Get
        End Property

        Public Shared ReadOnly Property InstallDirectory As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FluentNotepad")
            End Get
        End Property

        Public Shared ReadOnly Property InstalledExecutablePath As String
            Get
                Return Path.Combine(InstallDirectory, "notepad.exe")
            End Get
        End Property

        Public Shared ReadOnly Property InstalledIconPath As String
            Get
                Return Path.Combine(InstallDirectory, "app.ico")
            End Get
        End Property

        Public Shared ReadOnly Property CurrentExecutablePath As String
            Get
                Return Assembly.GetExecutingAssembly().Location
            End Get
        End Property

        Public Shared ReadOnly Property IsRunningFromInstallDirectory As Boolean
            Get
                Dim exeDirectory As String = Path.GetDirectoryName(CurrentExecutablePath)
                If String.IsNullOrEmpty(exeDirectory) Then
                    Return False
                End If
                Dim left As String = Path.GetFullPath(exeDirectory).TrimEnd("\"c)
                Dim right As String = Path.GetFullPath(InstallDirectory).TrimEnd("\"c)
                Return String.Equals(left, right, StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public Shared Function Load() As Boolean
            Dim filePath As String = SettingsPath
            If Not File.Exists(filePath) Then
                _current = New AppSettings()
                Return True
            End If
            Try
                Dim document As XDocument = XDocument.Load(filePath)
                Dim root As XElement = document.Root
                If root Is Nothing OrElse root.Name.LocalName <> "settings" Then
                    Throw New InvalidDataException()
                End If
                Dim loaded As New AppSettings()
                ApplyElements(root, loaded)
                loaded.Validate()
                _current = loaded
                Return True
            Catch ex As Exception When TypeOf ex Is XmlException OrElse TypeOf ex Is InvalidDataException
                QuarantineCorruptFile(filePath)
                _current = New AppSettings()
                Return False
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                _current = New AppSettings()
                Return False
            End Try
        End Function

        Public Shared Function Save() As Boolean
            Try
                Directory.CreateDirectory(SettingsDirectory)
                Dim root As New XElement("settings", New XAttribute("version", 1))
                For Each prop As PropertyInfo In SettingProperties()
                    root.Add(New XElement(prop.Name, ToText(prop.GetValue(_current, Nothing))))
                Next
                Dim tempPath As String = SettingsPath & ".tmp"
                Using stream As New FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None)
                    Dim document As New XDocument(New XDeclaration("1.0", "utf-8", "yes"), root)
                    document.Save(stream)
                    stream.Flush(True)
                End Using
                If File.Exists(SettingsPath) Then
                    File.Replace(tempPath, SettingsPath, Nothing)
                Else
                    File.Move(tempPath, SettingsPath)
                End If
                Return True
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return False
            End Try
        End Function

        Public Shared Function Commit() As Boolean
            _current.Validate()
            Dim saved As Boolean = Save()
            RaiseEvent Changed(Nothing, EventArgs.Empty)
            Return saved
        End Function

        Public Shared Sub ResetToDefaults()
            Dim fresh As New AppSettings()
            fresh.PortableMode = _current.PortableMode
            fresh.SetupCompleted = _current.SetupCompleted
            _current = fresh
            Commit()
        End Sub

        Private Shared Function SettingProperties() As IEnumerable(Of PropertyInfo)
            Return GetType(AppSettings).GetProperties(BindingFlags.Public Or BindingFlags.Instance).Where(Function(p) p.CanRead AndAlso p.CanWrite)
        End Function

        Private Shared Sub ApplyElements(root As XElement, target As AppSettings)
            For Each prop As PropertyInfo In SettingProperties()
                Dim element As XElement = root.Element(prop.Name)
                If element Is Nothing Then
                    Continue For
                End If
                Dim parsed As Object = Nothing
                If TryParseValue(prop.PropertyType, element.Value, parsed) Then
                    prop.SetValue(target, parsed, Nothing)
                End If
            Next
        End Sub

        Private Shared Function TryParseValue(valueType As Type, text As String, ByRef result As Object) As Boolean
            result = Nothing
            If valueType.IsEnum Then
                If Array.IndexOf(System.Enum.GetNames(valueType), text) < 0 Then
                    Return False
                End If
                result = System.Enum.Parse(valueType, text)
                Return True
            End If
            If valueType Is GetType(Boolean) Then
                Dim flag As Boolean
                If Boolean.TryParse(text, flag) Then
                    result = flag
                    Return True
                End If
                Return False
            End If
            If valueType Is GetType(Integer) Then
                Dim number As Integer
                If Integer.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, number) Then
                    result = number
                    Return True
                End If
                Return False
            End If
            If valueType Is GetType(String) Then
                result = text
                Return True
            End If
            Return False
        End Function

        Private Shared Function ToText(value As Object) As String
            If value Is Nothing Then
                Return String.Empty
            End If
            Dim formattable As IFormattable = TryCast(value, IFormattable)
            If formattable IsNot Nothing Then
                Return formattable.ToString(Nothing, CultureInfo.InvariantCulture)
            End If
            Return value.ToString()
        End Function

        Private Shared Sub QuarantineCorruptFile(filePath As String)
            Try
                Dim corruptPath As String = filePath & ".corrupt"
                If File.Exists(corruptPath) Then
                    File.Delete(corruptPath)
                End If
                File.Move(filePath, corruptPath)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return
            End Try
        End Sub

    End Class

End Namespace
