Imports System.Drawing
Imports System.Windows.Forms
Imports FluentNotepad.Core

Public Module Program

    <STAThread()>
    Public Function Main(args As String()) As Integer
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        ConfigManager.Load()
        LocalizationManager.Initialize()
        ThemeManager.Initialize()
        IconHelper.Initialize()
        Try
            Application.Run(New BootstrapForm())
        Finally
            ThemeManager.Shutdown()
        End Try
        Return 0
    End Function

End Module

Friend NotInheritable Class BootstrapForm
    Inherits Form

    Private ReadOnly infoLabel As New Label()

    Public Sub New()
        SuspendLayout()
        Text = LocalizationManager.AppDisplayName
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(640, 360)
        MinimumSize = New Size(320, 200)
        Padding = New Padding(32)
        infoLabel.Dock = DockStyle.Fill
        infoLabel.AutoSize = False
        infoLabel.Font = SystemFonts.MessageBoxFont
        infoLabel.Text = LocalizationManager.AppDisplayName & vbCrLf & vbCrLf & ConfigManager.SettingsPath
        Controls.Add(infoLabel)
        ApplyTheme()
        ThemeManager.ApplyWindowChrome(Me)
        IconHelper.Attach(Me)
        AddHandler ThemeManager.ThemeChanged, AddressOf OnThemeChanged
        ResumeLayout(False)
    End Sub

    Private Sub ApplyTheme()
        Dim palette As ThemePalette = ThemeManager.Palette
        BackColor = palette.Editor
        ForeColor = palette.Foreground
        infoLabel.BackColor = palette.Editor
        infoLabel.ForeColor = palette.Foreground
    End Sub

    Private Sub OnThemeChanged(sender As Object, e As EventArgs)
        ApplyTheme()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        RemoveHandler ThemeManager.ThemeChanged, AddressOf OnThemeChanged
        MyBase.OnFormClosed(e)
    End Sub

End Class
