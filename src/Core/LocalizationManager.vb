Imports System.Globalization
Imports System.Threading

Namespace Core

    Public NotInheritable Class LocalizationManager

        Private Shared ReadOnly Table As New Dictionary(Of String, String())(StringComparer.Ordinal)
        Private Shared _language As LanguageChoice = LanguageChoice.English
        Private Shared _culture As CultureInfo = CultureInfo.GetCultureInfo("en-US")
        Private Shared _initialized As Boolean

        Public Shared Event LanguageChanged As EventHandler

        Private Sub New()
        End Sub

        Shared Sub New()
            Populate()
        End Sub

        Public Shared ReadOnly Property ActiveLanguage As LanguageChoice
            Get
                Return _language
            End Get
        End Property

        Public Shared ReadOnly Property Culture As CultureInfo
            Get
                Return _culture
            End Get
        End Property

        Public Shared ReadOnly Property AppDisplayName As String
            Get
                Dim custom As String = ConfigManager.Current.AppName
                If Not String.IsNullOrWhiteSpace(custom) Then
                    Return custom
                End If
                Return Text("app.name")
            End Get
        End Property

        Public Shared Sub Initialize()
            Apply(ConfigManager.Current.Language)
            If Not _initialized Then
                _initialized = True
                AddHandler ConfigManager.Changed, AddressOf OnSettingsChanged
            End If
        End Sub

        Public Shared Sub Apply(choice As LanguageChoice)
            Dim resolved As LanguageChoice = choice
            If resolved = LanguageChoice.Auto Then
                resolved = DetectSystemLanguage()
            End If
            Dim cultureName As String = "en-US"
            If resolved = LanguageChoice.Portuguese Then
                cultureName = "pt-BR"
            ElseIf resolved = LanguageChoice.Spanish Then
                cultureName = "es-ES"
            End If
            Dim didChange As Boolean = resolved <> _language OrElse _culture.Name <> cultureName
            _language = resolved
            _culture = CultureInfo.GetCultureInfo(cultureName)
            CultureInfo.DefaultThreadCurrentCulture = _culture
            CultureInfo.DefaultThreadCurrentUICulture = _culture
            Thread.CurrentThread.CurrentCulture = _culture
            Thread.CurrentThread.CurrentUICulture = _culture
            If didChange Then
                RaiseEvent LanguageChanged(Nothing, EventArgs.Empty)
            End If
        End Sub

        Public Shared Function Text(key As String) As String
            If key Is Nothing Then
                Return String.Empty
            End If
            Dim values As String() = Nothing
            If Not Table.TryGetValue(key, values) Then
                Return key
            End If
            Dim value As String = values(LanguageIndex())
            If String.IsNullOrEmpty(value) Then
                value = values(0)
            End If
            Return value
        End Function

        Public Shared Function Format(key As String, ParamArray args As Object()) As String
            Return String.Format(_culture, Text(key), args)
        End Function

        Private Shared Sub OnSettingsChanged(sender As Object, e As EventArgs)
            Apply(ConfigManager.Current.Language)
        End Sub

        Private Shared Function DetectSystemLanguage() As LanguageChoice
            Select Case CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant()
                Case "pt"
                    Return LanguageChoice.Portuguese
                Case "es"
                    Return LanguageChoice.Spanish
                Case Else
                    Return LanguageChoice.English
            End Select
        End Function

        Private Shared Function LanguageIndex() As Integer
            Select Case _language
                Case LanguageChoice.Portuguese
                    Return 1
                Case LanguageChoice.Spanish
                    Return 2
                Case Else
                    Return 0
            End Select
        End Function

        Private Shared Sub Add(key As String, en As String, pt As String, es As String)
            Table(key) = New String() {en, pt, es}
        End Sub

        Private Shared Sub Populate()
            Add("app.name", "Notepad", "Bloco de Notas", "Bloc de notas")

            Add("menu.file", "File", "Arquivo", "Archivo")
            Add("menu.edit", "Edit", "Editar", "Edición")
            Add("menu.view", "View", "Exibir", "Ver")
            Add("menu.tools", "Tools", "Ferramentas", "Herramientas")
            Add("menu.settings", "Settings", "Configurações", "Configuración")

            Add("file.newtab", "New Tab", "Nova guia", "Nueva pestaña")
            Add("file.newwindow", "New Window", "Nova janela", "Nueva ventana")
            Add("file.open", "Open...", "Abrir...", "Abrir...")
            Add("file.save", "Save", "Salvar", "Guardar")
            Add("file.saveas", "Save As...", "Salvar como...", "Guardar como...")
            Add("file.pagesetup", "Page Setup...", "Configurar página...", "Configurar página...")
            Add("file.print", "Print...", "Imprimir...", "Imprimir...")
            Add("file.closetab", "Close Tab", "Fechar guia", "Cerrar pestaña")
            Add("file.exit", "Exit", "Sair", "Salir")

            Add("edit.undo", "Undo", "Desfazer", "Deshacer")
            Add("edit.redo", "Redo", "Refazer", "Rehacer")
            Add("edit.cut", "Cut", "Recortar", "Cortar")
            Add("edit.copy", "Copy", "Copiar", "Copiar")
            Add("edit.paste", "Paste", "Colar", "Pegar")
            Add("edit.delete", "Delete", "Excluir", "Eliminar")
            Add("edit.find", "Find", "Localizar", "Buscar")
            Add("edit.replace", "Replace", "Substituir", "Reemplazar")
            Add("edit.goto", "Go To...", "Ir para...", "Ir a...")
            Add("edit.selectall", "Select All", "Selecionar tudo", "Seleccionar todo")
            Add("edit.timedate", "Time/Date", "Hora/Data", "Hora y fecha")
            Add("edit.clearformatting", "Clear Formatting", "Limpar formatação", "Borrar formato")
            Add("edit.searchweb", "Search on Web", "Pesquisar na Web", "Buscar en la web")

            Add("view.syntax", "Markdown Syntax View", "Exibição de sintaxe Markdown", "Vista de sintaxis Markdown")
            Add("view.formatted", "Formatted View", "Exibição formatada", "Vista con formato")
            Add("view.wordwrap", "Word Wrap", "Quebra automática de linha", "Ajuste de línea")
            Add("view.linenumbers", "Show Line Numbers", "Mostrar números de linha", "Mostrar números de línea")
            Add("view.activeline", "Show Active Line Highlight", "Destacar linha ativa", "Resaltar línea activa")
            Add("view.statusbar", "Show Status Bar", "Mostrar barra de status", "Mostrar barra de estado")
            Add("view.zoomin", "Zoom In", "Ampliar", "Acercar")
            Add("view.zoomout", "Zoom Out", "Reduzir", "Alejar")
            Add("view.zoomreset", "Reset Zoom", "Restaurar zoom", "Restablecer zoom")

            Add("tools.table", "Table Generator", "Gerador de tabelas", "Generador de tablas")
            Add("tools.formattable", "Format/Align Existing Table", "Formatar/alinhar tabela existente", "Dar formato/alinear tabla existente")
            Add("tools.chart", "Chart Visualizer", "Visualizador de gráficos", "Visor de gráficos")

            Add("md.submenu", "Markdown Formatting", "Formatação Markdown", "Formato Markdown")
            Add("md.bold", "Bold", "Negrito", "Negrita")
            Add("md.italic", "Italic", "Itálico", "Cursiva")
            Add("md.underline", "Underline", "Sublinhado", "Subrayado")
            Add("md.strike", "Strikethrough", "Riscado", "Tachado")
            Add("md.h1", "Heading 1", "Título 1", "Título 1")
            Add("md.h2", "Heading 2", "Título 2", "Título 2")
            Add("md.h3", "Heading 3", "Título 3", "Título 3")
            Add("md.bullet", "Bulleted List", "Lista com marcadores", "Lista con viñetas")
            Add("md.numbered", "Numbered List", "Lista numerada", "Lista numerada")
            Add("md.quote", "Block Quote", "Citação", "Cita")
            Add("md.inlinecode", "Inline Code", "Código embutido", "Código en línea")
            Add("md.codeblock", "Code Block", "Bloco de código", "Bloque de código")
            Add("md.link", "Insert Link", "Inserir link", "Insertar vínculo")
            Add("md.table", "Insert Table", "Inserir tabela", "Insertar tabla")
            Add("md.clear", "Clear Markdown Formatting", "Limpar formatação Markdown", "Borrar formato Markdown")

            Add("status.lncol", "Ln {0}, Col {1}", "Lin {0}, Col {1}", "Lín {0}, Col {1}")
            Add("status.chars", "{0} characters", "{0} caracteres", "{0} caracteres")
            Add("status.charssel", "{0} of {1} characters", "{0} de {1} caracteres", "{0} de {1} caracteres")
            Add("status.plain", "Plain text", "Texto simples", "Texto sin formato")
            Add("status.markdown", "Markdown", "Markdown", "Markdown")
            Add("status.crlf", "Windows (CRLF)", "Windows (CRLF)", "Windows (CRLF)")
            Add("status.lf", "Unix (LF)", "Unix (LF)", "Unix (LF)")
            Add("status.cr", "Mac (CR)", "Mac (CR)", "Mac (CR)")
            Add("status.utf8", "UTF-8", "UTF-8", "UTF-8")
            Add("status.utf8bom", "UTF-8 with BOM", "UTF-8 com BOM", "UTF-8 con BOM")
            Add("status.utf16le", "UTF-16 LE", "UTF-16 LE", "UTF-16 LE")
            Add("status.ansi", "ANSI", "ANSI", "ANSI")
            Add("status.view.syntax", "Syntax", "Sintaxe", "Sintaxis")
            Add("status.view.formatted", "Formatted", "Formatado", "Con formato")

            Add("load.half", "50% loaded — scroll to end to load remaining 50%", "50% carregado — role até o fim para carregar os 50% restantes", "50% cargado: desplázate al final para cargar el 50% restante")
            Add("load.done", "100% loaded", "100% carregado", "100% cargado")
            Add("load.savedisabled", "The file is still loading. Saving is disabled until it is fully loaded.", "O arquivo ainda está sendo carregado. Salvar fica desativado até o carregamento completo.", "El archivo aún se está cargando. Guardar está desactivado hasta que termine la carga.")
            Add("load.largewarning", "This file is larger than {0} MB. Opening it may take a while. Open anyway?", "Este arquivo é maior que {0} MB. Abri-lo pode demorar. Abrir mesmo assim?", "Este archivo es mayor de {0} MB. Abrirlo puede tardar. ¿Abrir de todos modos?")

            Add("dlg.ok", "OK", "OK", "Aceptar")
            Add("dlg.cancel", "Cancel", "Cancelar", "Cancelar")
            Add("dlg.save", "Save", "Salvar", "Guardar")
            Add("dlg.dontsave", "Don't Save", "Não salvar", "No guardar")
            Add("dlg.unsaved", "Do you want to save changes to {0}?", "Deseja salvar as alterações em {0}?", "¿Desea guardar los cambios en {0}?")
            Add("err.open", "The file could not be opened: {0}", "Não foi possível abrir o arquivo: {0}", "No se pudo abrir el archivo: {0}")
            Add("err.save", "The file could not be saved: {0}", "Não foi possível salvar o arquivo: {0}", "No se pudo guardar el archivo: {0}")

            Add("link.title", "Open link", "Abrir link", "Abrir vínculo")
            Add("link.trust", "I trust this link", "Eu confio neste link", "Confío en este vínculo")
            Add("link.open", "Open in Browser", "Abrir no navegador", "Abrir en el navegador")
            Add("link.invalid", "This link cannot be opened because it is not a valid http or https address.", "Este link não pode ser aberto porque não é um endereço http ou https válido.", "Este vínculo no se puede abrir porque no es una dirección http o https válida.")

            Add("set.appearance", "Appearance", "Aparência", "Apariencia")
            Add("set.editor", "Editor", "Editor", "Editor")
            Add("set.markdown", "Markdown & Formatting", "Markdown e formatação", "Markdown y formato")
            Add("set.files", "Files & Behavior", "Arquivos e comportamento", "Archivos y comportamiento")
            Add("set.large", "Large Files & Performance", "Arquivos grandes e desempenho", "Archivos grandes y rendimiento")
            Add("set.links", "Links & Security", "Links e segurança", "Vínculos y seguridad")
            Add("set.language", "Language & Accessibility", "Idioma e acessibilidade", "Idioma y accesibilidad")
            Add("set.identity", "Application Identity", "Identidade do aplicativo", "Identidad de la aplicación")
            Add("set.integration", "System Integration", "Integração com o sistema", "Integración con el sistema")
            Add("set.about", "About", "Sobre", "Acerca de")

            Add("theme.system", "System Default", "Padrão do sistema", "Predeterminado del sistema")
            Add("theme.dark", "Dark", "Escuro", "Oscuro")
            Add("theme.oled", "Pure OLED Black", "Preto OLED puro", "Negro OLED puro")
            Add("theme.light", "Light", "Claro", "Claro")

            Add("accent.blue", "Windows Blue", "Azul do Windows", "Azul de Windows")
            Add("accent.purple", "Purple", "Roxo", "Morado")
            Add("accent.emerald", "Emerald", "Esmeralda", "Esmeralda")
            Add("accent.amber", "Amber", "Âmbar", "Ámbar")
            Add("accent.rose", "Rose", "Rosa", "Rosa")
            Add("accent.sync", "Sync with Windows", "Sincronizar com o Windows", "Sincronizar con Windows")

            Add("lang.auto", "Auto-detect Windows language", "Detectar idioma do Windows", "Detectar idioma de Windows")
            Add("lang.english", "English", "English", "English")
            Add("lang.portuguese", "Português", "Português", "Português")
            Add("lang.spanish", "Español", "Español", "Español")
        End Sub

    End Class

End Namespace
