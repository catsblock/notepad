Imports System.Diagnostics
Imports System.Globalization
Imports System.Text

Namespace Core

    Public NotInheritable Class SafeLinkHandler

        Private Const MaxUrlLength As Integer = 2048
        Private Const MaxSearchLength As Integer = 256

        Private Shared ReadOnly ForbiddenCharacters As Char() = {""""c, "<"c, ">"c, "|"c, "^"c, "`"c, "\"c, "{"c, "}"c}

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property LinksEnabled As Boolean
            Get
                Return ConfigManager.Current.ClickableLinks
            End Get
        End Property

        Public Shared Function TryValidate(rawUrl As String, ByRef validated As Uri) As Boolean
            validated = Nothing
            If String.IsNullOrWhiteSpace(rawUrl) Then
                Return False
            End If
            Dim candidate As String = rawUrl.Trim()
            If candidate.Length > MaxUrlLength Then
                Return False
            End If
            For Each ch As Char In candidate
                If Char.IsControl(ch) OrElse Char.IsWhiteSpace(ch) Then
                    Return False
                End If
                If Char.GetUnicodeCategory(ch) = UnicodeCategory.Format Then
                    Return False
                End If
                If Array.IndexOf(ForbiddenCharacters, ch) >= 0 Then
                    Return False
                End If
            Next
            Dim hasAllowedPrefix As Boolean = candidate.StartsWith("http://", StringComparison.OrdinalIgnoreCase) OrElse candidate.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            If Not hasAllowedPrefix Then
                Return False
            End If
            Dim parsed As Uri = Nothing
            If Not Uri.TryCreate(candidate, UriKind.Absolute, parsed) Then
                Return False
            End If
            If Not parsed.IsAbsoluteUri Then
                Return False
            End If
            If parsed.Scheme <> Uri.UriSchemeHttp AndAlso parsed.Scheme <> Uri.UriSchemeHttps Then
                Return False
            End If
            If String.IsNullOrEmpty(parsed.Host) Then
                Return False
            End If
            If Not String.IsNullOrEmpty(parsed.UserInfo) Then
                Return False
            End If
            If parsed.HostNameType = UriHostNameType.Unknown OrElse parsed.HostNameType = UriHostNameType.Basic Then
                Return False
            End If
            validated = parsed
            Return True
        End Function

        Public Shared Function OpenInBrowser(url As Uri, userConfirmedTrust As Boolean) As Boolean
            If Not userConfirmedTrust OrElse url Is Nothing Then
                Return False
            End If
            Dim checkedUrl As Uri = Nothing
            If Not TryValidate(url.AbsoluteUri, checkedUrl) Then
                Return False
            End If
            Try
                Dim startInfo As New ProcessStartInfo(checkedUrl.AbsoluteUri)
                startInfo.UseShellExecute = True
                Dim started As Process = Process.Start(startInfo)
                If started IsNot Nothing Then
                    started.Dispose()
                End If
                Return True
            Catch ex As Exception When TypeOf ex Is System.ComponentModel.Win32Exception OrElse TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is ObjectDisposedException
                Return False
            End Try
        End Function

        Public Shared Function BuildSearchUri(query As String, engine As WebSearchEngine) As Uri
            If query Is Nothing Then
                Return Nothing
            End If
            Dim builder As New StringBuilder()
            For Each ch As Char In query
                If Char.IsControl(ch) OrElse Char.IsWhiteSpace(ch) Then
                    builder.Append(" "c)
                ElseIf Char.GetUnicodeCategory(ch) <> UnicodeCategory.Format Then
                    builder.Append(ch)
                End If
            Next
            Dim cleaned As String = builder.ToString().Trim()
            If cleaned.Length = 0 Then
                Return Nothing
            End If
            If cleaned.Length > MaxSearchLength Then
                cleaned = cleaned.Substring(0, MaxSearchLength)
            End If
            Dim baseUrl As String
            Select Case engine
                Case WebSearchEngine.Bing
                    baseUrl = "https://www.bing.com/search?q="
                Case WebSearchEngine.DuckDuckGo
                    baseUrl = "https://duckduckgo.com/?q="
                Case Else
                    baseUrl = "https://www.google.com/search?q="
            End Select
            Dim result As Uri = Nothing
            If TryValidate(baseUrl & Uri.EscapeDataString(cleaned), result) Then
                Return result
            End If
            Return Nothing
        End Function

    End Class

End Namespace
