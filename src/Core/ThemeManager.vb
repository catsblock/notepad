Imports System.Drawing
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Security
Imports System.Windows.Forms
Imports Microsoft.Win32

Namespace Core

    Public Structure ThemePalette
        Public IsDark As Boolean
        Public Chrome As Color
        Public Editor As Color
        Public Foreground As Color
        Public SecondaryForeground As Color
        Public Border As Color
        Public Hover As Color
        Public Pressed As Color
        Public Selected As Color
        Public Accent As Color
        Public AccentForeground As Color
        Public GutterForeground As Color
        Public ActiveLine As Color
    End Structure

    Public NotInheritable Class ThemeManager

        Private Const PersonalizeKey As String = "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"
        Private Const DwmKey As String = "HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM"
        Private Const DwmUseImmersiveDarkModeBefore20H1 As Integer = 19
        Private Const DwmUseImmersiveDarkMode As Integer = 20
        Private Const DwmWindowCornerPreference As Integer = 33
        Private Const DwmCornerRound As Integer = 2

        Private Shared _palette As ThemePalette
        Private Shared _initialized As Boolean

        Public Shared Event ThemeChanged As EventHandler

        <DllImport("dwmapi.dll", PreserveSig:=True)>
        Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, attribute As Integer, ByRef attributeValue As Integer, attributeSize As Integer) As Integer
        End Function

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property Palette As ThemePalette
            Get
                Return _palette
            End Get
        End Property

        Public Shared ReadOnly Property AccentColor As Color
            Get
                Return _palette.Accent
            End Get
        End Property

        Public Shared Sub Initialize()
            If _initialized Then
                Return
            End If
            _initialized = True
            AddHandler SystemEvents.UserPreferenceChanged, AddressOf OnUserPreferenceChanged
            AddHandler ConfigManager.Changed, AddressOf OnSettingsChanged
            Rebuild(False)
        End Sub

        Public Shared Sub Shutdown()
            If Not _initialized Then
                Return
            End If
            _initialized = False
            RemoveHandler SystemEvents.UserPreferenceChanged, AddressOf OnUserPreferenceChanged
            RemoveHandler ConfigManager.Changed, AddressOf OnSettingsChanged
        End Sub

        Public Shared Sub ApplyWindowChrome(window As Form)
            If window Is Nothing Then
                Return
            End If
            Dim reapply As EventHandler = Sub(sender As Object, e As EventArgs)
                                              If window.IsDisposed Then
                                                  Return
                                              End If
                                              Dim target As Double = ConfigManager.Current.WindowOpacity / 100.0
                                              If Math.Abs(window.Opacity - target) > 0.001 Then
                                                  window.Opacity = target
                                              End If
                                              If window.IsHandleCreated Then
                                                  ApplyDwm(window.Handle)
                                              End If
                                          End Sub
            AddHandler ThemeChanged, reapply
            AddHandler window.HandleCreated, reapply
            AddHandler window.Disposed, Sub(sender As Object, e As EventArgs) RemoveHandler ThemeChanged, reapply
            reapply(window, EventArgs.Empty)
        End Sub

        Private Shared Sub OnUserPreferenceChanged(sender As Object, e As UserPreferenceChangedEventArgs)
            Dim settings As AppSettings = ConfigManager.Current
            If settings.Theme = ThemeMode.SystemDefault OrElse settings.Accent = AccentChoice.SyncWithWindows Then
                Rebuild(True)
            End If
        End Sub

        Private Shared Sub OnSettingsChanged(sender As Object, e As EventArgs)
            Rebuild(True)
        End Sub

        Private Shared Sub Rebuild(raiseChanged As Boolean)
            Dim settings As AppSettings = ConfigManager.Current
            Dim oled As Boolean = settings.Theme = ThemeMode.OledBlack
            Dim dark As Boolean = oled OrElse settings.Theme = ThemeMode.Dark OrElse (settings.Theme = ThemeMode.SystemDefault AndAlso SystemUsesDarkTheme())
            _palette = BuildPalette(dark, oled, ResolveAccent(settings.Accent))
            If raiseChanged Then
                RaiseEvent ThemeChanged(Nothing, EventArgs.Empty)
            End If
        End Sub

        Private Shared Function BuildPalette(dark As Boolean, oled As Boolean, accent As Color) As ThemePalette
            Dim p As New ThemePalette()
            p.IsDark = dark
            p.Accent = accent
            p.AccentForeground = If(Luminance(accent) > 160, Color.Black, Color.White)
            If oled Then
                p.Chrome = Color.FromArgb(0, 0, 0)
                p.Editor = Color.FromArgb(0, 0, 0)
                p.Foreground = Color.FromArgb(255, 255, 255)
                p.SecondaryForeground = Color.FromArgb(160, 160, 160)
                p.Border = Color.FromArgb(40, 40, 40)
                p.Hover = Color.FromArgb(28, 28, 28)
                p.Pressed = Color.FromArgb(40, 40, 40)
                p.Selected = Color.FromArgb(18, 18, 18)
                p.GutterForeground = Color.FromArgb(100, 100, 100)
                p.ActiveLine = Color.FromArgb(18, 18, 18)
            ElseIf dark Then
                p.Chrome = Color.FromArgb(32, 32, 32)
                p.Editor = Color.FromArgb(39, 39, 39)
                p.Foreground = Color.FromArgb(255, 255, 255)
                p.SecondaryForeground = Color.FromArgb(170, 170, 170)
                p.Border = Color.FromArgb(58, 58, 58)
                p.Hover = Color.FromArgb(50, 50, 50)
                p.Pressed = Color.FromArgb(60, 60, 60)
                p.Selected = Color.FromArgb(39, 39, 39)
                p.GutterForeground = Color.FromArgb(120, 120, 120)
                p.ActiveLine = Color.FromArgb(46, 46, 46)
            Else
                p.Chrome = Color.FromArgb(243, 243, 243)
                p.Editor = Color.FromArgb(255, 255, 255)
                p.Foreground = Color.FromArgb(26, 26, 26)
                p.SecondaryForeground = Color.FromArgb(96, 96, 96)
                p.Border = Color.FromArgb(229, 229, 229)
                p.Hover = Color.FromArgb(234, 234, 234)
                p.Pressed = Color.FromArgb(224, 224, 224)
                p.Selected = Color.FromArgb(255, 255, 255)
                p.GutterForeground = Color.FromArgb(140, 140, 140)
                p.ActiveLine = Color.FromArgb(245, 245, 245)
            End If
            Return p
        End Function

        Private Shared Function Luminance(c As Color) As Double
            Return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B
        End Function

        Private Shared Function ResolveAccent(choice As AccentChoice) As Color
            Select Case choice
                Case AccentChoice.Purple
                    Return Color.FromArgb(135, 100, 184)
                Case AccentChoice.Emerald
                    Return Color.FromArgb(16, 137, 62)
                Case AccentChoice.Amber
                    Return Color.FromArgb(255, 185, 0)
                Case AccentChoice.Rose
                    Return Color.FromArgb(227, 0, 140)
                Case AccentChoice.SyncWithWindows
                    Return WindowsAccent()
                Case Else
                    Return Color.FromArgb(0, 120, 212)
            End Select
        End Function

        Private Shared Function WindowsAccent() As Color
            Try
                Dim raw As Object = Registry.GetValue(DwmKey, "AccentColor", Nothing)
                If TypeOf raw Is Integer Then
                    Dim value As Integer = CInt(raw)
                    Return Color.FromArgb(value And &HFF, (value >> 8) And &HFF, (value >> 16) And &HFF)
                End If
            Catch ex As Exception When TypeOf ex Is SecurityException OrElse TypeOf ex Is IOException
                Return SystemColors.Highlight
            End Try
            Return SystemColors.Highlight
        End Function

        Private Shared Function SystemUsesDarkTheme() As Boolean
            Try
                Dim raw As Object = Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", Nothing)
                If TypeOf raw Is Integer Then
                    Return CInt(raw) = 0
                End If
            Catch ex As Exception When TypeOf ex Is SecurityException OrElse TypeOf ex Is IOException
                Return False
            End Try
            Return False
        End Function

        Private Shared Sub ApplyDwm(handle As IntPtr)
            Try
                Dim darkFlag As Integer = If(_palette.IsDark, 1, 0)
                If DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, darkFlag, 4) <> 0 Then
                    DwmSetWindowAttribute(handle, DwmUseImmersiveDarkModeBefore20H1, darkFlag, 4)
                End If
                Dim corner As Integer = DwmCornerRound
                DwmSetWindowAttribute(handle, DwmWindowCornerPreference, corner, 4)
            Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
                Return
            End Try
        End Sub

    End Class

End Namespace
