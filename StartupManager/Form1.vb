Imports System.ComponentModel
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Security
Imports System.Security.Cryptography
Imports System.Security.Principal
Imports System.Text
Imports Microsoft.Win32


Public Class Form1

    'Variabler för Sortering kolumnerna:
    Private sortColumn As Integer = -1
    Private sortOrder As SortOrder = SortOrder.Ascending

    ' Flagga för att hantera uppstart
    Private isInitializing As Boolean = True

    ' Sparar standardbredder, synlighet, logisk ordning och senaste synliga bredd för kolumnerna (dolda kolumner läggs alltid först vid X=0 så de inte stör breddändring)
    Private ReadOnly defaultColumnOrder As Integer() = {0, 1, StatusColumnIndex, 2, 3, 4, 5, 6, 7, 8, 9, DigitalSignatureColumnIndex, NotesColumnIndex}
    Private logicalColumnOrder As New List(Of Integer)()
    Private defaultColumnWidths As Integer()
    Private defaultColumnVisible As Boolean()
    Private lastVisibleColumnWidths As Integer()
    Private columnVisible As Boolean()
    Private isUpdatingColumns As Boolean = False
    Private contextMenuColumns As ContextMenuStrip
    Private listViewHeaderHook As ListViewDividerDoubleClickHook

    'Flagga för hantera kryssrutan så man inte kan ända manuellt
    Private isProgrammaticCheck As Boolean = False

    ' Cache för programikoner så att samma fils ikon bara läses in en gång per Refresh
    Private iconIndexCache As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

    ' Räknare för att ignorera föråldrade bakgrundsresultat om användaren trycker på Refresh under pågående signaturkontroll
    Private signatureLoadGeneration As Integer = 0
    Private Const DigitalSignatureColumnIndex As Integer = 10
    Private Const StatusColumnIndex As Integer = 11
    Private Const NotesColumnIndex As Integer = 12

    ' Tillgängliga val i undermenyn "Set tag" (New sätts bara automatiskt för nyupptäckta poster och kan inte väljas manuellt)
    Private ReadOnly userStatusValues As String() = {"OK", "Required", "System", "Mine", "Keep Disabled", "Bloat", "Look Up", "For Now", "Fishy", "-"}
    Private userNotesCache As New Dictionary(Of String, Tuple(Of String, String))(StringComparer.OrdinalIgnoreCase)

    ' Håller reda på tidigare sedda poster (lagras i %LocalAppData%\StartupManager\seen.cfg) för automatisk "New"-markering
    Private seenItemsCache As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private seenThisSession As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private hasBaselineSeenFile As Boolean = False

    ' Snabbfilter via klickbara etiketter i statusraden ("X new" och "X missing") samt fet font för aktivt filter
    Private filterOnlyNew As Boolean = False
    Private filterOnlyMissing As Boolean = False
    Private statusBoldFont As Font

    ' Win32-anrop för att hämta kolumnrubrikens exakta position i ListView samt sätta hjälptext (CueBanner) i sökrutan
    Private Const LVM_GETHEADER As Integer = &H101F
    Private Const EM_SETCUEBANNER As Integer = &H1501
    Private Const WM_NCLBUTTONDOWN As Integer = &HA1
    Private Const WM_NOTIFY As Integer = &H4E
    Private Const HDN_DIVIDERDBLCLICKA As Integer = -305
    Private Const HDN_DIVIDERDBLCLICKW As Integer = -325

    <StructLayout(LayoutKind.Sequential)>
    Private Structure NMHDR
        Public hwndFrom As IntPtr
        Public idFrom As IntPtr
        Public code As Integer
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure NMHEADER
        Public hdr As NMHDR
        Public iItem As Integer
        Public iButton As Integer
        Public pitem As IntPtr
    End Structure

    ' Fångar dubbelklick på en kolumnavdelare i ListView (HDN_DIVIDERDBLCLICK) för egen, korrekt automatisk breddanpassning
    Private Class ListViewDividerDoubleClickHook
        Inherits NativeWindow

        Private ReadOnly ownerForm As Form1

        Public Sub New(owner As Form1)
            ownerForm = owner
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            If m.Msg = WM_DROPFILES Then
                ownerForm.HandleWmDropFiles(m.WParam)
                Return
            End If
            If m.Msg = WM_NOTIFY AndAlso m.LParam <> IntPtr.Zero Then
                Dim hdr As NMHDR = DirectCast(Marshal.PtrToStructure(m.LParam, GetType(NMHDR)), NMHDR)
                If hdr.code = HDN_DIVIDERDBLCLICKW OrElse hdr.code = HDN_DIVIDERDBLCLICKA Then
                    Dim nmHeader As NMHEADER = DirectCast(Marshal.PtrToStructure(m.LParam, GetType(NMHEADER)), NMHEADER)
                    ownerForm.AutoSizeColumnToContent(nmHeader.iItem)
                    ' Släpp inte vidare till Win32:s standard-autosize som ignorerar rubriker och egenritade ikoner
                    Return
                End If
            End If
            MyBase.WndProc(m)
        End Sub
    End Class

    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As String) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Private Shared Function GetWindowRect(hWnd As IntPtr, ByRef lpRect As RECT) As Boolean
    End Function

    <StructLayout(LayoutKind.Sequential)>
    Private Structure RECT
        Public Left As Integer
        Public Top As Integer
        Public Right As Integer
        Public Bottom As Integer
    End Structure

    ' Win32-anrop för att översätta ms-resource-strängar (t.ex. visningsnamn för Microsoft Store-appar)
    <DllImport("shlwapi.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SHLoadIndirectString(pszSource As String, pszOutBuf As StringBuilder, cchOutBuf As Integer, ppvReserved As IntPtr) As Integer
    End Function

    ' Win32-anrop för att öppna Windows vanliga Egenskaper-ruta för en fil eller mapp ("File properties")
    Private Const SW_SHOW As Integer = 5
    Private Const SEE_MASK_INVOKEIDLIST As UInteger = &HCUI

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure SHELLEXECUTEINFO
        Public cbSize As Integer
        Public fMask As UInteger
        Public hwnd As IntPtr
        <MarshalAs(UnmanagedType.LPWStr)> Public lpVerb As String
        <MarshalAs(UnmanagedType.LPWStr)> Public lpFile As String
        <MarshalAs(UnmanagedType.LPWStr)> Public lpParameters As String
        <MarshalAs(UnmanagedType.LPWStr)> Public lpDirectory As String
        Public nShow As Integer
        Public hInstApp As IntPtr
        Public lpIDList As IntPtr
        <MarshalAs(UnmanagedType.LPWStr)> Public lpClass As String
        Public hkeyClass As IntPtr
        Public dwHotKey As UInteger
        Public hIcon As IntPtr
        Public hProcess As IntPtr
    End Structure

    <DllImport("shell32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function ShellExecuteEx(ByRef lpExecInfo As SHELLEXECUTEINFO) As Boolean
    End Function

    ' Win32-anrop för att stödja Drag & Drop (WM_DROPFILES) även när programmet körs som administratör (UIPI-undantag)
    Private Const WM_DROPFILES As Integer = &H233
    Private Const WM_COPYDATA As Integer = &H4A
    Private Const WM_COPYGLOBALDATA As Integer = &H49
    Private Const MSGFLT_ALLOW As UInteger = 1UI

    <StructLayout(LayoutKind.Sequential)>
    Private Structure CHANGEFILTERSTRUCT
        Public cbSize As UInteger
        Public ExtStatus As UInteger
    End Structure

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function ChangeWindowMessageFilterEx(hWnd As IntPtr, msg As UInteger, action As UInteger, ByRef changeInfo As CHANGEFILTERSTRUCT) As Boolean
    End Function

    <DllImport("shell32.dll")>
    Private Shared Sub DragAcceptFiles(hWnd As IntPtr, fAccept As Boolean)
    End Sub

    <DllImport("shell32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function DragQueryFile(hDrop As IntPtr, iFile As UInteger, lpszFile As StringBuilder, cch As UInteger) As UInteger
    End Function

    <DllImport("shell32.dll")>
    Private Shared Sub DragFinish(hDrop As IntPtr)
    End Sub

    ' Win32-anrop för att byta stora/små bokstäver på en genvägsfil i ett enda steg utan tempfil (så att t.ex. autostart-övervakare inte ser två nya filer)
    <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function MoveFile(lpExistingFileName As String, lpNewFileName As String) As Boolean
    End Function

    'Blue print för "multivariablen" som innehåller allt data som läses in från Autostart objekt:
    Public Class StartupProgram
        Public Property IsEnabled As Boolean        'Om autostart-objektet är Enabled eller Disabled (är det Disabled så ligger de på speciella egna platser)
        Public Property ID As Integer               'Mitt ID-nr som den får i ListView
        Public Property Name As String              'Namn på Program (eller beskrivning om det är i registret, vilken kan vara snarlikt eller samma som namnet beroende på vad man skrivit där)
        Public Property Company As String = ""      'Utgivare/företag som skapat filen/programmet (tomt om det inte går att läsa ut)
        Public Property Description As String = ""  'Filbeskrivning eller uppgiftsbeskrivning från Schemaläggaren (valfri kolumn)
        Public Property FileVersion As String = ""  'Filens versionsnummer (valfri kolumn)
        Public Property FileModified As String = "" 'Filens senaste ändringsdatum i formatet yyyy-MM-dd HH:mm (valfri kolumn)
        Public Property DigitalSignature As String = "" 'Verifierad digital signatur (laddas i bakgrunden när kolumnen är synlig)
        Public Property SignatureChecked As Boolean = False 'True när bakgrundskontrollen har körts för denna post
        Public Property UserStatus As String = "-"      'Användarens egen tagg (OK, Required, System, Mine, Keep Disabled, Bloat, Look Up, For Now, Fishy, -) eller automatisk "New"
        Public Property UserNote As String = ""         'Användarens egen anteckning för posten (sparas lokalt i notes.cfg)
        Public Property ShortcutLocation As String          'Är shortcut platsen, inte den riktiga platsen
        Public Property ShortcutLocationWhenEnabled As String          'Är shortcut platsen när den är Enablad, inte den riktiga platsen
        Public Property ShortcutLocationWhenDisabled As String          'Är shortcut platsen när den är Disablad, inte den riktiga platsen
        Public Property Path As String              'Där filen är, enligt registret, eller filplatsen
        Public Property IsStoredInRegistry As Boolean   ' True om objektet är lagrat i registret, False om det är en mapp
        Public Property ValueKind As RegistryValueKind = RegistryValueKind.String ' Datatyp i registret (t.ex. REG_SZ eller REG_EXPAND_SZ) så att den bevaras vid flytt/spara
        Public Property IconIndex As Integer = -1       ' Index i imageListIcons för programmets ikon (-1 om ingen ikon finns)
        Public Property StartupApprovedPath As String = "" ' Sökväg till Windows StartupApproved-nyckel (tom för RunOnce som saknar StartupApproved)
        Public Property IsLegacyDisabledLocation As Boolean = False ' True om posten låg kvar i gamla "Disabled Run"/"Disabled Startup"-platser från tidigare version
        Public Property IsStoreApp As Boolean = False   ' True om posten är en Microsoft Store/MSIX-app (Edit och Delete inaktiveras för dessa)
        Public Property IsScheduledTask As Boolean = False ' True om posten kommer från Windows Schemaläggare (Edit och Delete inaktiveras för dessa)
        Public Property IsPolicyLocked As Boolean = False ' True om en Store-app är låst av grupppolicy (State 3 eller 4)
        Public Property IsPolicyRun As Boolean = False ' True om posten kommer från Policies\Explorer\Run (kan endast aktiveras/inaktiveras eller raderas, inte redigeras)
        Public Property IsFileMissing As Boolean = False ' True om målfilen (.exe eller genvägsmål) inte längre finns på disken
        Public Property PhysicalLocation As String              'Fysiska platsen i registret eller filplatsen, DEN HÄR KANSKE KAN ERSÄTTAS MED tex Dim currentLocation As String = startupProgram.GetCurrentPhysicalLocation()
        Public Property PhysicalLocationWhenEnabled As String   ' Platsen för objektet när det är aktiverat
        Public Property PhysicalLocationWhenDisabled As String  ' Platsen för objektet när det är inaktiverat
        Public Function GetCurrentPhysicalLocation() As String   ' Metod som returnerar den aktuella fysiska platsen beroende på status
            Return If(IsEnabled, PhysicalLocationWhenEnabled, PhysicalLocationWhenDisabled)
        End Function
    End Class

    'Skapar multivariablen som innehåller allt data som läses in från Autostart objekt:
    Private startupPrograms As New List(Of StartupProgram)

    '----------------
    'REFRESH-KNAPPEN:
    '----------------
    Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        ' Sätt flaggan till True för att signalera att initialisering pågår
        isInitializing = True

        ' Pausa uppdatering och sortering i ListView under inläsningen för att undvika flimmer och onödig omsortering
        lvwStartupItems.BeginUpdate()
        lvwStartupItems.ListViewItemSorter = Nothing

        Try
            ' Töm ListView, multivariabeln och ikoncachen
            lvwStartupItems.Items.Clear()
            startupPrograms.Clear()
            imageListIcons.Images.Clear()
            iconIndexCache.Clear()

            ' Återställ knappar
            btnEdit.Enabled = False
            btnDelete.Enabled = False
            btnAdd.Enabled = True

            ' Generera ID för varje program
            Dim currentID As Integer = 1


        '---------------------------------------------------------------------------------------------------------------------------------------------------------------------

        ' 1. Lägg till registreringsplatser att läsa ifrån, innehåll: [RegistryHive, Run, Run Shortcut, Legacy Disabled, Disabled Shortcut, StartupApproved]
        Dim registryPaths As New List(Of Tuple(Of RegistryHive, String, String, String, String, String)) From {
            Tuple.Create(RegistryHive.CurrentUser, "Software\Microsoft\Windows\CurrentVersion\Run", "Current User\Windows Registry\Run", "Software\Microsoft\Windows\CurrentVersion\Disabled Run", "Current User\Windows Registry\Run - Disabled", "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"),
            Tuple.Create(RegistryHive.CurrentUser, "Software\Microsoft\Windows\CurrentVersion\RunOnce", "Current User\Windows Registry\Run Once", "Software\Microsoft\Windows\CurrentVersion\Disabled RunOnce", "Current User\Windows Registry\Run Once - Disabled", ""),
            Tuple.Create(RegistryHive.LocalMachine, "Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "All Users\Windows Registry\Run (32-bit)", "Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Disabled Run", "All Users\Windows Registry\Run (32-bit) - Disabled", "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32"),
            Tuple.Create(RegistryHive.LocalMachine, "Software\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce", "All Users\Windows Registry\Run Once (32-bit)", "Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Disabled RunOnce", "All Users\Windows Registry\Run Once (32-bit) - Disabled", ""),
            Tuple.Create(RegistryHive.LocalMachine, "Software\Microsoft\Windows\CurrentVersion\Run", "All Users\Windows Registry\Run (64-bit)", "Software\Microsoft\Windows\CurrentVersion\Disabled Run", "All Users\Windows Registry\Run (64-bit) - Disabled", "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"),
            Tuple.Create(RegistryHive.LocalMachine, "Software\Microsoft\Windows\CurrentVersion\RunOnce", "All Users\Windows Registry\Run Once (64-bit)", "Software\Microsoft\Windows\CurrentVersion\Disabled RunOnce", "All Users\Windows Registry\Run Once (64-bit) - Disabled", ""),
            Tuple.Create(RegistryHive.CurrentUser, "Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\Run", "Current User\Windows Registry\Policies\Explorer\Run", "Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\Disabled Run", "Current User\Windows Registry\Policies\Explorer\Run - Disabled", ""),
            Tuple.Create(RegistryHive.LocalMachine, "Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\Run", "All Users\Windows Registry\Policies\Explorer\Run", "Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\Disabled Run", "All Users\Windows Registry\Policies\Explorer\Run - Disabled", "")
        }

        ' 2a. Läs från registreringsnycklar (status för Run hämtas via Windows StartupApproved):
        For Each regPath In registryPaths
            LoadRegistryStartupItems(regPath.Item1, regPath.Item2, regPath.Item3, regPath.Item4, regPath.Item5, regPath.Item6, False, currentID)
        Next

        ' 2b. Läs från äldre Disabled-nycklar (samt Disabled RunOnce) så att inget inaktiverat i tidigare versioner försvinner:
        For Each regPath In registryPaths
            LoadRegistryStartupItems(regPath.Item1, regPath.Item2, regPath.Item3, regPath.Item4, regPath.Item5, regPath.Item6, True, currentID)
        Next

        '---------------------------------------------------------------------------------------------------------------------------------------------------------------------

        ' 3a. Läs från filsystemets startmappar innehåll: [Startup folder, Shortcut, Legacy Disabled folder, Disabled Shortcut, StartupApproved]
        Dim fileFolders As New List(Of Tuple(Of String, String, String, String, String)) From {
            Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Current User\Startup Folder", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Disabled Startup"), "Current User\Startup Folder - Disabled", "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"),
            Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "All Users\Startup Folder", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "StartupManager"), "All Users\Startup Folder - Disabled", "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder")
        }

        ' 3b. Läs in startobjekt från Startup-mapparna (status hämtas via Windows StartupApproved)
        For Each folder In fileFolders
            LoadFolderStartupItems(folder.Item1, folder.Item2, folder.Item3, folder.Item4, folder.Item5, False, currentID)
        Next

        ' 3c. Läs in eventuella gamla inaktiverade startobjekt från äldre Disable-mappar
        For Each folder In fileFolders
            LoadFolderStartupItems(folder.Item1, folder.Item2, folder.Item3, folder.Item4, folder.Item5, True, currentID)
        Next

        '---------------------------------------------------------------------------------------------------------------------------------------------------------------------

        ' 3d. Läs in Microsoft Store / MSIX-appar från AppModel\SystemAppData (status styrs via REG_DWORD "State")
        LoadStoreAppStartupItems(currentID)

        '---------------------------------------------------------------------------------------------------------------------------------------------------------------------

        ' 3e. Läs in schemalagda uppgifter (Vid inloggning & Vid start) endast när "Show scheduled tasks" är ikryssad
        If chkShowWindowsTasks.Checked Then
            LoadScheduledTaskStartupItems(currentID)
        End If

        '---------------------------------------------------------------------------------------------------------------------------------------------------------------------


        ' 3f. Koppla in användarens sparade Tag och Notes (från notes.cfg) och registrera alla visade poster som sedda i denna session
        For Each sp In startupPrograms
            ApplySavedUserNoteAndStatus(sp)
            seenThisSession.Add(GetStartupItemNoteKey(sp))
        Next

        ' 4. Uppdatera ListView med data från "multivariabeln" utifrån valt statusfilter (Show All / Enabled / Disabled)
        PopulateListViewFromFilter()

        Finally
            ' Återställ alltid flaggan, uppdatera statusraden, rita om ListView och starta ev. bakgrundskontroll av signaturer
            isInitializing = False
            lvwStartupItems.EndUpdate()
            UpdateStatusBar()
            StartBackgroundSignatureVerification()
        End Try
    End Sub

    'slut REFRESH-KNAPPEN:

    '---------------------------------------------------------------------------
    'FILTERHANTERING (fyller ListView utifrån Show All / Enabled / Disabled):
    '---------------------------------------------------------------------------
    Private Sub PopulateListViewFromFilter()
        Dim wasInitializing As Boolean = isInitializing
        isInitializing = True

        lvwStartupItems.BeginUpdate()
        lvwStartupItems.ListViewItemSorter = Nothing

        Try
            lvwStartupItems.Items.Clear()
            btnEdit.Enabled = False
            btnDelete.Enabled = False

            Dim searchTerm As String = txtSearch.Text.Trim()

            For Each sp In startupPrograms
                ' Filtrera utifrån vald radioknapp, Hide Microsoft entries, klickfilter i statusraden (new/missing) samt eventuell söktext
                If rdoShowEnabled.Checked AndAlso Not sp.IsEnabled Then Continue For
                If rdoShowDisabled.Checked AndAlso sp.IsEnabled Then Continue For
                If chkHideMicrosoftEntries.Checked AndAlso IsMicrosoftEntry(sp) Then Continue For
                If filterOnlyNew AndAlso Not String.Equals(sp.UserStatus, "New", StringComparison.OrdinalIgnoreCase) Then Continue For
                If filterOnlyMissing AndAlso Not sp.IsFileMissing Then Continue For
                If Not String.IsNullOrEmpty(searchTerm) AndAlso Not MatchesSearchTerm(sp, searchTerm) Then Continue For

                Dim item As New ListViewItem()
                item.Text = "" ' Ingen text här, vi använder en kryssruta istället
                item.Tag = sp  ' Lagra StartupProgram-objektet direkt på raden så vi slipper söka efter ID-kolumnen
                item.BackColor = GetLocationGroupBackColor(sp)
                ' Sätt textfärg (mörkröd för saknad fil, grå för inaktiverad, annars standardfärg)
                item.ForeColor = GetStartupItemForeColor(sp)
                item.SubItems.Add(sp.ID.ToString())
                item.Checked = sp.IsEnabled
                item.SubItems.Add(sp.Name)
                item.SubItems.Add(sp.ShortcutLocation)
                item.SubItems.Add(sp.Path)
                item.SubItems.Add(sp.PhysicalLocation)
                item.SubItems.Add(sp.Company)
                item.SubItems.Add(sp.Description)
                item.SubItems.Add(sp.FileVersion)
                item.SubItems.Add(sp.FileModified)
                item.SubItems.Add(sp.DigitalSignature)
                item.SubItems.Add(sp.UserStatus)
                item.SubItems.Add(sp.UserNote)
                lvwStartupItems.Items.Add(item)
            Next

            ' Återställ eventuell tidigare kolumnsortering nu när alla rader är inlagda
            If sortColumn <> -1 Then
                lvwStartupItems.ListViewItemSorter = New StartupProgramComparer(sortColumn, sortOrder)
                lvwStartupItems.Sort()
            End If
        Finally
            isInitializing = wasInitializing
            lvwStartupItems.EndUpdate()
            UpdateStatusBar()
        End Try
    End Sub

    Private Sub rdoStatusFilter_CheckedChanged(sender As Object, e As EventArgs) Handles rdoShowAll.CheckedChanged, rdoShowEnabled.CheckedChanged, rdoShowDisabled.CheckedChanged
        ' Kör bara filtreringen för den radioknapp som precis blev vald (undviker dubbel uppdatering)
        Dim rdo As RadioButton = TryCast(sender, RadioButton)
        If Not isInitializing AndAlso rdo IsNot Nothing AndAlso rdo.Checked Then
            PopulateListViewFromFilter()
        End If
    End Sub

    ' Avgör om en post tillhör Microsoft (via Publisher eller \Microsoft\-grenen i Schemaläggaren)
    Private Function IsMicrosoftEntry(sp As StartupProgram) As Boolean
        If sp Is Nothing Then Return False

        If Not String.IsNullOrEmpty(sp.Company) AndAlso sp.Company.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0 Then
            Return True
        End If

        If sp.IsScheduledTask AndAlso Not String.IsNullOrEmpty(sp.PhysicalLocation) AndAlso
           sp.PhysicalLocation.StartsWith("\Microsoft\", StringComparison.OrdinalIgnoreCase) Then
            Return True
        End If

        Return False
    End Function

    ' Kontrollerar om söktexten matchar något av textfälten (Name, Location, Command Line, Source, Publisher, Description)
    Private Function MatchesSearchTerm(sp As StartupProgram, searchTerm As String) As Boolean
        If sp Is Nothing OrElse String.IsNullOrEmpty(searchTerm) Then Return True

        Return (Not String.IsNullOrEmpty(sp.Name) AndAlso sp.Name.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.ShortcutLocation) AndAlso sp.ShortcutLocation.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.Path) AndAlso sp.Path.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.PhysicalLocation) AndAlso sp.PhysicalLocation.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.Company) AndAlso sp.Company.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.Description) AndAlso sp.Description.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.DigitalSignature) AndAlso sp.DigitalSignature.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.UserStatus) AndAlso sp.UserStatus.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrEmpty(sp.UserNote) AndAlso sp.UserNote.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0)
    End Function

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        ' Aktivera rensa-knappen (×) när det finns text i sökrutan och filtrera listan i realtid
        btnClearSearch.Enabled = Not String.IsNullOrEmpty(txtSearch.Text)
        If Not isInitializing Then
            PopulateListViewFromFilter()
        End If
    End Sub

    Private Sub btnClearSearch_Click(sender As Object, e As EventArgs) Handles btnClearSearch.Click
        ' Töm sökrutan och ge den fokus igen
        txtSearch.Clear()
        txtSearch.Focus()
    End Sub

    Private Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        ' Esc inne i sökrutan rensar söktexten direkt
        If e.KeyCode = Keys.Escape AndAlso txtSearch.Text.Length > 0 Then
            txtSearch.Clear()
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    ' Släpper fokus från Quick filter-rutan när användaren klickar på tomma ytor (fönsterbakgrund, filterpaneler, statusrad)
    Private Sub ClearSearchFocusOnOutsideClick(sender As Object, e As MouseEventArgs) Handles MyBase.MouseDown, pnlStatusFilter.MouseDown, pnlFilters.MouseDown, statusStripMain.MouseDown
        If txtSearch.Focused Then
            lvwStartupItems.Focus()
        End If
    End Sub

    ' Släpper även fokus från Quick filter-rutan när användaren klickar i fönstrets namnlist/ram (WM_NCLBUTTONDOWN)
    ' samt fångar WM_DROPFILES när programmet körs som administratör
    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = WM_DROPFILES Then
            HandleWmDropFiles(m.WParam)
            Return
        End If
        If m.Msg = WM_NCLBUTTONDOWN AndAlso txtSearch IsNot Nothing AndAlso txtSearch.Focused Then
            lvwStartupItems.Focus()
        End If
        MyBase.WndProc(m)
    End Sub

    'slut FILTERHANTERING:

    '----------------------------------------------------------------------
    'Hjälpmetoder för att läsa in autostart-objekt från register och mappar:
    '----------------------------------------------------------------------
    Private Sub LoadRegistryStartupItems(hive As RegistryHive, enabledSubPath As String, enabledShortcut As String, disabledSubPath As String, disabledShortcut As String, startupApprovedPath As String, readingDisabledLocation As Boolean, ByRef currentID As Integer)
        Dim activeSubPath As String = If(readingDisabledLocation, disabledSubPath, enabledSubPath)

        ' Hoppa över 32-bitars WOW6432Node-nycklar om Windows inte är 64-bitars
        If activeSubPath.IndexOf("WOW6432Node\", StringComparison.OrdinalIgnoreCase) >= 0 AndAlso Not Environment.Is64BitOperatingSystem Then
            Return
        End If

        Try
            Dim registryView As RegistryView = RegistryView.Default
            Dim cleanSubPath As String = ""
            GetRegistryViewAndSubPath(hive, activeSubPath, registryView, cleanSubPath)

            ' Kolla vilken RegistryHive det är för att bygga rätt prefix
            Dim strPrePhysicalLocation As String = ""
            If hive = RegistryHive.CurrentUser Then
                strPrePhysicalLocation = "HKEY_CURRENT_USER\"
            ElseIf hive = RegistryHive.LocalMachine Then
                strPrePhysicalLocation = "HKEY_LOCAL_MACHINE\"
            End If

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, registryView)
                Using subKey As RegistryKey = baseKey.OpenSubKey(cleanSubPath)
                    If subKey IsNot Nothing Then
                        For Each valueName As String In subKey.GetValueNames()
                            ' Läs råvärdet utan att expandera miljövariabler (t.ex. %windir%) och klipp vid första null-tecknet (tar bort ev. skräpdata efteråt)
                            Dim rawValue As Object = subKey.GetValue(valueName, "", RegistryValueOptions.DoNotExpandEnvironmentNames)
                            Dim value As String = SanitizeRegistryString(rawValue)
                            Dim valueKind As RegistryValueKind = subKey.GetValueKind(valueName)

                            ' För vanliga Run-nycklar avgör Windows StartupApproved om posten är aktiv eller inaktiverad
                            Dim effectiveEnabled As Boolean = If(readingDisabledLocation, False, IsApprovedByWindows(startupApprovedPath, valueName))
                            Dim isLegacyDisabled As Boolean = readingDisabledLocation AndAlso Not String.IsNullOrEmpty(startupApprovedPath)
                            Dim activeShortcut As String = If(effectiveEnabled, enabledShortcut, disabledShortcut)

                            ' Läs ut filens metadata (Publisher, Description, File Version, Modified) i ett svep
                            Dim company As String = "", description As String = "", fileVersion As String = "", fileModified As String = ""
                            GetFileMetadata(value, company, description, fileVersion, fileModified)

                            ' Lägg till värden i multivariabeln
                            Dim program As New StartupProgram() With {
                                .ID = currentID,
                                .Name = valueName,
                                .Company = company,
                                .Description = description,
                                .FileVersion = fileVersion,
                                .FileModified = fileModified,
                                .ShortcutLocation = activeShortcut,
                                .ShortcutLocationWhenEnabled = enabledShortcut,
                                .ShortcutLocationWhenDisabled = disabledShortcut,
                                .PhysicalLocation = strPrePhysicalLocation & activeSubPath,
                                .PhysicalLocationWhenEnabled = strPrePhysicalLocation & enabledSubPath,
                                .PhysicalLocationWhenDisabled = strPrePhysicalLocation & disabledSubPath,
                                .Path = value,
                                .ValueKind = valueKind,
                                .IconIndex = GetOrAddProgramIconIndex(value),
                                .StartupApprovedPath = startupApprovedPath,
                                .IsLegacyDisabledLocation = isLegacyDisabled,
                                .IsPolicyRun = enabledSubPath.IndexOf("\Policies\", StringComparison.OrdinalIgnoreCase) >= 0,
                                .IsFileMissing = IsTargetFileMissing(value, False),
                                .IsEnabled = effectiveEnabled,
                                .IsStoredInRegistry = True ' Sätter till True att det är en Registryadress
                            }

                            startupPrograms.Add(program)
                            currentID += 1
                        Next
                    End If
                End Using
            End Using
        Catch ex As Exception
            ' Fortsätt läsa övriga nycklar om en enskild registernyckel inte kan öppnas (t.ex. behörighetsfel)
            MessageBox.Show($"Could not read registry key '{activeSubPath}': {ex.Message}", "Read Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub LoadFolderStartupItems(enabledFolder As String, enabledShortcut As String, disabledFolder As String, disabledShortcut As String, startupApprovedPath As String, readingDisabledLocation As Boolean, ByRef currentID As Integer)
        Dim activeFolder As String = If(readingDisabledLocation, disabledFolder, enabledFolder)

        Try
            If Directory.Exists(activeFolder) Then
                For Each filePath As String In Directory.GetFiles(activeFolder)
                    Dim fileName As String = Path.GetFileName(filePath)

                    ' Hoppa över desktop.ini
                    If String.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase) Then Continue For

                    ' För vanliga Startup-mappen avgör Windows StartupApproved om filen är aktiv eller inaktiverad
                    Dim effectiveEnabled As Boolean = If(readingDisabledLocation, False, IsApprovedByWindows(startupApprovedPath, fileName))
                    Dim isLegacyDisabled As Boolean = readingDisabledLocation AndAlso Not String.IsNullOrEmpty(startupApprovedPath)
                    Dim activeShortcut As String = If(effectiveEnabled, enabledShortcut, disabledShortcut)

                    ' Läs ut filens metadata (Publisher, Description, File Version, Modified) i ett svep
                    Dim company As String = "", description As String = "", fileVersion As String = "", fileModified As String = ""
                    GetFileMetadata(filePath, company, description, fileVersion, fileModified)

                    ' Lägg till i multivariabeln (alla PhysicalLocation-egenskaper innehåller nu hela filsökvägen konsekvent)
                    Dim program As New StartupProgram() With {
                        .ID = currentID,
                        .Name = fileName,
                        .Company = company,
                        .Description = description,
                        .FileVersion = fileVersion,
                        .FileModified = fileModified,
                        .ShortcutLocation = activeShortcut,
                        .ShortcutLocationWhenEnabled = enabledShortcut,
                        .ShortcutLocationWhenDisabled = disabledShortcut,
                        .PhysicalLocation = filePath,
                        .PhysicalLocationWhenEnabled = Path.Combine(enabledFolder, fileName),
                        .PhysicalLocationWhenDisabled = Path.Combine(disabledFolder, fileName),
                        .Path = filePath,
                        .IconIndex = GetOrAddProgramIconIndex(filePath),
                        .StartupApprovedPath = startupApprovedPath,
                        .IsLegacyDisabledLocation = isLegacyDisabled,
                        .IsFileMissing = IsTargetFileMissing(filePath, False),
                        .IsEnabled = effectiveEnabled,
                        .IsStoredInRegistry = False ' Sätter till False att det är INTE en Registryadress (utan en filadress)
                    }

                    startupPrograms.Add(program)
                    currentID += 1
                Next
            End If
        Catch ex As Exception
            ' Fortsätt läsa övriga mappar om en mapp inte kan öppnas
            MessageBox.Show($"Could not read folder '{activeFolder}': {ex.Message}", "Read Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    ' Läser in Microsoft Store / MSIX-appar som har en StartupTask under AppModel\SystemAppData
    Private Sub LoadStoreAppStartupItems(ByRef currentID As Integer)
        Const systemAppDataSubPath As String = "Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData"

        Try
            Using rootKey As RegistryKey = Registry.CurrentUser.OpenSubKey(systemAppDataSubPath)
                If rootKey Is Nothing Then Return

                For Each packageFamilyName As String In rootKey.GetSubKeyNames()
                    Try
                        Using pkgKey As RegistryKey = rootKey.OpenSubKey(packageFamilyName)
                            If pkgKey Is Nothing Then Continue For

                            For Each taskId As String In pkgKey.GetSubKeyNames()
                                Using taskKey As RegistryKey = pkgKey.OpenSubKey(taskId)
                                    If taskKey Is Nothing Then Continue For

                                    Dim stateObj As Object = taskKey.GetValue("State", Nothing)
                                    If stateObj Is Nothing Then Continue For

                                    Dim stateValue As Integer
                                    If Not Integer.TryParse(stateObj.ToString(), stateValue) Then Continue For

                                    ' Windows StartupTaskState: 0=Disabled, 1=DisabledByUser, 2=Enabled, 3=DisabledByPolicy, 4=EnabledByPolicy
                                    Dim isEnabled As Boolean = (stateValue = 2 OrElse stateValue = 4)
                                    Dim isPolicyLocked As Boolean = (stateValue = 3 OrElse stateValue = 4)

                                    Dim displayName As String = ""
                                    Dim company As String = ""
                                    Dim appPath As String = ""
                                    Dim iconIndex As Integer = -1
                                    ResolveStoreAppInfo(packageFamilyName, displayName, company, appPath, iconIndex)

                                    ' Läs ev. kompletterande filmetadata (Description, File Version, Modified) om appPath pekar på en fil/mapp
                                    Dim fileCompany As String = "", description As String = "", fileVersion As String = "", fileModified As String = ""
                                    If Not String.IsNullOrEmpty(appPath) Then
                                        If File.Exists(appPath) Then
                                            GetFileMetadata(appPath, fileCompany, description, fileVersion, fileModified)
                                            If String.IsNullOrEmpty(company) Then company = fileCompany
                                        ElseIf Directory.Exists(appPath) Then
                                            Try
                                                fileModified = Directory.GetLastWriteTime(appPath).ToString("yyyy-MM-dd HH:mm")
                                            Catch
                                            End Try
                                        End If
                                    End If

                                    If String.IsNullOrEmpty(displayName) Then
                                        ' Reservnamn om paketet saknar visningsnamn (tar bort publisher-ID efter sista "_")
                                        Dim underscoreIdx As Integer = packageFamilyName.LastIndexOf("_"c)
                                        displayName = If(underscoreIdx > 0, packageFamilyName.Substring(0, underscoreIdx), packageFamilyName)
                                    End If

                                    Dim enabledShortcut As String = If(isPolicyLocked, "Current User\Microsoft Store App (Policy)", "Current User\Microsoft Store App")
                                    Dim disabledShortcut As String = If(isPolicyLocked, "Current User\Microsoft Store App - Disabled (Policy)", "Current User\Microsoft Store App - Disabled")
                                    Dim fullRegPath As String = $"HKEY_CURRENT_USER\{systemAppDataSubPath}\{packageFamilyName}\{taskId}"

                                    Dim program As New StartupProgram() With {
                                        .ID = currentID,
                                        .Name = displayName,
                                        .Company = company,
                                        .Description = description,
                                        .FileVersion = fileVersion,
                                        .FileModified = fileModified,
                                        .ShortcutLocation = If(isEnabled, enabledShortcut, disabledShortcut),
                                        .ShortcutLocationWhenEnabled = enabledShortcut,
                                        .ShortcutLocationWhenDisabled = disabledShortcut,
                                        .PhysicalLocation = fullRegPath,
                                        .PhysicalLocationWhenEnabled = fullRegPath,
                                        .PhysicalLocationWhenDisabled = fullRegPath,
                                        .Path = appPath,
                                        .IconIndex = iconIndex,
                                        .IsEnabled = isEnabled,
                                        .IsStoredInRegistry = True,
                                        .IsStoreApp = True,
                                        .IsPolicyLocked = isPolicyLocked,
                                        .IsFileMissing = IsTargetFileMissing(appPath, True)
                                    }

                                    startupPrograms.Add(program)
                                    currentID += 1
                                End Using
                            Next
                        End Using
                    Catch
                        ' Hoppa över enskilt app-paket om det inte kan läsas
                    End Try
                Next
            End Using
        Catch ex As Exception
            MessageBox.Show($"Could not read Microsoft Store startup apps: {ex.Message}", "Read Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    '---------------------------------------------------------------
    ' Hjälpmetod för att hämta markerat StartupProgram via item.Tag:
    '---------------------------------------------------------------
    Private Function GetSelectedStartupProgram() As StartupProgram
        If lvwStartupItems.SelectedItems.Count = 0 Then
            Return Nothing
        End If

        Return TryCast(lvwStartupItems.SelectedItems(0).Tag, StartupProgram)
    End Function

    'slut

    '-----------------------
    'SORTERING I KOLUMNERNA:
    '-----------------------
    Private Sub lvwStartupItems_ColumnClick(sender As Object, e As ColumnClickEventArgs) Handles lvwStartupItems.ColumnClick
        ' Ta bort eventuella pilar från alla kolumner
        For i As Integer = 0 To lvwStartupItems.Columns.Count - 1
            Dim colText = lvwStartupItems.Columns(i).Text
            lvwStartupItems.Columns(i).Text = colText.Replace(" ▲", "").Replace(" ▼", "")
        Next

        ' Kontrollera om kolumnen redan är den som sorteras
        If e.Column = sortColumn Then
            ' Växla mellan stigande och fallande sortering
            If sortOrder = SortOrder.Ascending Then
                sortOrder = SortOrder.Descending
            Else
                sortOrder = SortOrder.Ascending
            End If
        Else
            ' Uppdatera sorteringskolumn och ställa in stigande som standard
            sortColumn = e.Column
            sortOrder = SortOrder.Ascending
        End If

        ' Lägg till pil i kolumnrubriken
        Dim sortArrow As String = If(sortOrder = SortOrder.Ascending, " ▲", " ▼")
        lvwStartupItems.Columns(e.Column).Text &= sortArrow

        ' Anropa metoden för att sortera ListView
        lvwStartupItems.ListViewItemSorter = New StartupProgramComparer(sortColumn, sortOrder)
        lvwStartupItems.Sort()
    End Sub

    '...fortsättning Sortering i kolumnerna – jämför två rader i ListView (kryssruta, numeriskt ID eller text):
    Public Class StartupProgramComparer
        Implements IComparer

        Private col As Integer
        Private order As SortOrder

        Public Sub New(ByVal column As Integer, ByVal order As SortOrder)
            col = column
            Me.order = order
        End Sub

        Public Function Compare(x As Object, y As Object) As Integer Implements IComparer.Compare
            Dim listViewX As ListViewItem = DirectCast(x, ListViewItem)
            Dim listViewY As ListViewItem = DirectCast(y, ListViewItem)

            Dim returnVal As Int32

            ' Använd funktionen för att jämföra korrekt baserat på kolumn
            If col = 0 Then
                ' Kolumn 0: jämför kryssrutans status (Enabled/Disabled)
                returnVal = listViewX.Checked.CompareTo(listViewY.Checked)
            ElseIf col = 1 Then
                ' Kolumn 1: jämför ID-kolumnen numeriskt (så att 2 kommer före 10)
                Dim idX As Integer
                Dim idY As Integer
                If Integer.TryParse(listViewX.SubItems(col).Text, idX) AndAlso Integer.TryParse(listViewY.SubItems(col).Text, idY) Then
                    returnVal = idX.CompareTo(idY)
                Else
                    returnVal = String.Compare(listViewX.SubItems(col).Text, listViewY.SubItems(col).Text)
                End If
            Else
                ' Övriga kolumner: jämför som text
                returnVal = String.Compare(listViewX.SubItems(col).Text, listViewY.SubItems(col).Text)
            End If

            ' Returnera värde baserat på sorteringsordning
            If order = SortOrder.Descending Then
                returnVal *= -1
            End If

            Return returnVal
        End Function
    End Class

    'slut SORTERING I KOLUMNERNA:

    '----------------------------------------------------------------------------
    'För att kunna uppdatera listan från Add/Edit formet (FormAddEditStartupItem):
    '-----------------------------------------------------------------------------
    Public Sub RefreshStartupItems()

        btnRefresh_Click(Nothing, Nothing)

    End Sub

    'slut - För att kunna uppdatera listan från Add/Edit formet:


    '----------------------------------------------------------------
    'ADD-KNAPPEN, som öppnar ett annat Form (FormAddEditStartupItem):
    '----------------------------------------------------------------
    Private Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        OpenAddStartupItemDialog()
    End Sub

    ' Öppnar "Add new startup item"-dialogen (med valfria förifyllda värden, t.ex. vid Drag & Drop)
    Private Sub OpenAddStartupItemDialog(Optional prefillName As String = "", Optional prefillCommand As String = "", Optional defaultLocation As String = "")
        ' Varna direkt innan Add-dialogen öppnas om programmet inte körs som administratör,
        ' så att användaren slipper fylla i alla uppgifter förgäves om en omstart som administratör krävs (t.ex. för All Users-poster)
        If Not IsRunningAsAdministrator() Then
            Dim adminPromptResult As DialogResult = MessageBox.Show(
                "Startup Manager is not running as Administrator." & vbCrLf & vbCrLf &
                "Administrator privileges are required to add startup items for 'All Users' (items for 'Current User' can be added without Administrator privileges)." & vbCrLf & vbCrLf &
                "Do you want to restart Startup Manager as Administrator before adding the item?" & vbCrLf &
                "(Note: If you sign in with a different admin account, 'Current User' will show that account's startup items.)" & vbCrLf & vbCrLf &
                "• Yes = Restart as Administrator" & vbCrLf &
                "• No = Continue without Administrator (Current User only)" & vbCrLf &
                "• Cancel = Abort",
                "Administrator Privileges Recommended",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning)

            If adminPromptResult = DialogResult.Yes Then
                RestartAsAdministrator()
                Return
            ElseIf adminPromptResult = DialogResult.Cancel Then
                Return
            End If
        End If

        ' Skapa ett nytt objekt av FormAddEditStartupItem med Using så att det frigörs korrekt efter stängning
        Using addEditForm As New FormAddEditStartupItem()
            addEditForm.Owner = Me  ' Sätt Owner till den aktuella instansen av Form1
            addEditForm.Text = "Add new startup item"

            If Not String.IsNullOrEmpty(prefillName) Then
                addEditForm.txtProgramName.Text = prefillName
            End If
            If Not String.IsNullOrEmpty(prefillCommand) Then
                addEditForm.txtProgramLocation.Text = prefillCommand
            End If
            If Not String.IsNullOrEmpty(defaultLocation) Then
                Dim idx As Integer = addEditForm.cmbSaveLocation.Items.IndexOf(defaultLocation)
                If idx >= 0 Then addEditForm.cmbSaveLocation.SelectedIndex = idx
            End If

            ' Förvälj "-" i Tag-rullgardinen så att användaren kan välja tagg direkt om önskat
            Dim defaultTagIdx As Integer = addEditForm.cmbTag.Items.IndexOf("-")
            If defaultTagIdx >= 0 Then addEditForm.cmbTag.SelectedIndex = defaultTagIdx

            ' Visa formuläret som en modal dialog och spara endast om användaren klickade på Save (DialogResult.OK)
            If addEditForm.ShowDialog() = DialogResult.OK Then
                Dim newName As String = addEditForm.txtProgramName.Text.Trim()
                Dim newLocation As String = addEditForm.txtProgramLocation.Text.Trim()
                Dim selectedShortcutLocation As String = addEditForm.cmbSaveLocation.SelectedItem.ToString()
                Dim selectedTag As String = If(addEditForm.cmbTag.SelectedItem IsNot Nothing, addEditForm.cmbTag.SelectedItem.ToString(), "-")
                Dim enteredNote As String = addEditForm.txtNotes.Text.Trim()

                Dim savedFilePath As String = Nothing
                If SaveStartupItem(newName, newLocation, selectedShortcutLocation, RegistryValueKind.String, savedFilePath) Then
                    ' Spara eventuell vald Tag och/eller Note direkt till notes.cfg för den nyskapade posten
                    Dim hasTag As Boolean = Not String.IsNullOrEmpty(selectedTag) AndAlso Not String.Equals(selectedTag, "-", StringComparison.OrdinalIgnoreCase)
                    If hasTag OrElse Not String.IsNullOrEmpty(enteredNote) Then
                        Dim effectiveName As String = If(String.IsNullOrEmpty(savedFilePath), newName, Path.GetFileName(savedFilePath))
                        Dim baseSource As String = GetEnabledPhysicalLocationForShortcut(selectedShortcutLocation, savedFilePath)
                        If Not String.IsNullOrEmpty(baseSource) Then
                            Dim noteKey As String = baseSource & "|" & effectiveName
                            seenItemsCache.Add(noteKey)
                            userNotesCache(noteKey) = Tuple.Create(If(hasTag, selectedTag, "-"), enteredNote)
                            SaveUserNotes()
                        End If
                    End If

                    RefreshStartupItems()
                    MessageBox.Show($"'{newName}' has been added.", "Action Completed", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Using
    End Sub

    'slut ADD-KNAPPEN:


    '-------------
    'EDIT-KNAPPEN:
    '-------------
    Private Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        ' Kontrollera om ett objekt är valt i ListView
        If lvwStartupItems.SelectedItems.Count > 0 Then
            ' Hämta motsvarande StartupProgram-objekt direkt från radens Tag
            Dim program As StartupProgram = GetSelectedStartupProgram()
            If program Is Nothing Then
                MessageBox.Show("Could not find the selected program data.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Exit Sub
            End If

            ' Kontrollera om posten får redigeras (Store-appar, schemalagda uppgifter och legacy/RunOnce-Disabled redigeras inte)
            If Not CanEditStartupProgram(program) Then Return

            ' Skapa en instans av FormAddEditStartupItem med Using så att det frigörs korrekt efter stängning
            Using editForm As New FormAddEditStartupItem()
                editForm.Owner = Me ' Sätt Owner till den aktuella instansen av Form1
                editForm.Text = "Edit startup item"

                ' Fyll i värden i kontrollerna i formuläret
                editForm.txtProgramName.Text = program.Name
                editForm.txtProgramLocation.Text = program.Path

                ' Förvälj postens befintliga Tag (visa "-" om posten saknar tagg eller endast har automatisk "New") samt befintlig anteckning
                Dim currentTagForEdit As String = If(String.IsNullOrEmpty(program.UserStatus) OrElse String.Equals(program.UserStatus, "New", StringComparison.OrdinalIgnoreCase), "-", program.UserStatus)
                Dim tagIndex As Integer = editForm.cmbTag.Items.IndexOf(currentTagForEdit)
                If tagIndex >= 0 Then
                    editForm.cmbTag.SelectedIndex = tagIndex
                Else
                    Dim dashIndex As Integer = editForm.cmbTag.Items.IndexOf("-")
                    If dashIndex >= 0 Then editForm.cmbTag.SelectedIndex = dashIndex
                End If
                editForm.txtNotes.Text = If(program.UserNote, "")

                ' Matcha dropdownen mot ShortcutLocationWhenEnabled så att även inaktiverade StartupApproved-poster kan redigeras
                Dim locationIndex As Integer = editForm.cmbSaveLocation.Items.IndexOf(program.ShortcutLocationWhenEnabled)
                If locationIndex <> -1 Then
                    editForm.cmbSaveLocation.SelectedIndex = locationIndex
                Else
                    MessageBox.Show($"Could not find the matching save location: {program.ShortcutLocationWhenEnabled}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If

                ' Visa formuläret som en modal dialogruta
                If editForm.ShowDialog() = DialogResult.OK Then
                    Dim newName As String = editForm.txtProgramName.Text.Trim()
                    Dim newLocation As String = editForm.txtProgramLocation.Text.Trim()
                    Dim newShortcutLocation As String = editForm.cmbSaveLocation.SelectedItem.ToString()
                    Dim newTag As String = If(editForm.cmbTag.SelectedItem IsNot Nothing, editForm.cmbTag.SelectedItem.ToString(), "-")
                    Dim newNote As String = editForm.txtNotes.Text.Trim()

                    ' Om en .lnk-genväg flyttas från en autostartmapp till registret, ta bort .lnk-ändelsen ur namnet om användaren inte ändrade det
                    Dim movingToRegistry As Boolean = newShortcutLocation.IndexOf("Windows Registry", StringComparison.OrdinalIgnoreCase) >= 0
                    If Not program.IsStoredInRegistry AndAlso movingToRegistry AndAlso newName.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) Then
                        newName = newName.Substring(0, newName.Length - 4).Trim()
                    End If

                    ' Spara den nya/uppdaterade posten först så att inget går förlorat om något går fel
                    Dim savedFilePath As String = Nothing
                    If SaveStartupItem(newName, newLocation, newShortcutLocation, program.ValueKind, savedFilePath) Then
                        ' Avgör om den gamla posten ska tas bort (undvik att radera samma fil om t.ex. filändelsen .lnk utelämnades)
                        Dim shouldDeleteOld As Boolean
                        If program.IsStoredInRegistry Then
                            Dim nameChanged As Boolean = Not String.Equals(program.Name, newName, StringComparison.OrdinalIgnoreCase)
                            Dim locationChanged As Boolean = Not String.Equals(program.ShortcutLocationWhenEnabled, newShortcutLocation, StringComparison.OrdinalIgnoreCase)
                            shouldDeleteOld = nameChanged OrElse locationChanged
                        Else
                            shouldDeleteOld = String.IsNullOrEmpty(savedFilePath) OrElse Not String.Equals(program.PhysicalLocation, savedFilePath, StringComparison.OrdinalIgnoreCase)
                        End If

                        ' Hantera namnbyte i Startup Folder där enbart stora/små bokstäver ändrats via Win32 MoveFile i ett enda steg (utan tempfil)
                        If Not shouldDeleteOld AndAlso
                           Not program.IsStoredInRegistry AndAlso
                           Not String.IsNullOrEmpty(savedFilePath) AndAlso
                           Not String.Equals(program.PhysicalLocation, savedFilePath, StringComparison.Ordinal) AndAlso
                           File.Exists(program.PhysicalLocation) Then
                            If Not MoveFile(program.PhysicalLocation, savedFilePath) Then
                                Dim win32Err As Integer = Marshal.GetLastWin32Error()
                                If win32Err = 5 Then
                                    ' ERROR_ACCESS_DENIED (t.ex. All Users\Startup Folder utan administratörsrättigheter)
                                    PromptRestartAsAdministrator()
                                Else
                                    Dim errMsg As String = New System.ComponentModel.Win32Exception(win32Err).Message
                                    MessageBox.Show("Could not update filename casing: " & errMsg, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                End If
                            End If
                        End If

                        ' Om posten var Disabled före redigeringen, se till att den förblir Disabled i StartupApproved på det nya namnet/platsen
                        If Not program.IsEnabled Then
                            Dim newApprovedPath As String = GetStartupApprovedPathForLocation(newShortcutLocation)
                            If Not String.IsNullOrEmpty(newApprovedPath) Then
                                Dim effectiveName As String = If(String.IsNullOrEmpty(savedFilePath), newName, Path.GetFileName(savedFilePath))
                                SetStartupApprovedState(newApprovedPath, effectiveName, False)
                            End If
                        End If

                        Dim oldKey As String = GetStartupItemNoteKey(program)
                        Dim newEffectiveName As String = If(String.IsNullOrEmpty(savedFilePath), newName, Path.GetFileName(savedFilePath))
                        Dim newBaseSource As String = GetEnabledPhysicalLocationForShortcut(newShortcutLocation, savedFilePath)
                        Dim newKey As String = If(Not String.IsNullOrEmpty(newBaseSource), newBaseSource & "|" & newEffectiveName, oldKey)

                        If shouldDeleteOld Then
                            ' Flytta med seen-markering och rensa den gamla nyckeln ur cachen innan den gamla posten raderas
                            If seenItemsCache.Contains(oldKey) Then seenItemsCache.Add(newKey)
                            If Not String.Equals(oldKey, newKey, StringComparison.OrdinalIgnoreCase) Then
                                userNotesCache.Remove(oldKey)
                            End If

                            If Not DeleteStartupItem(program) Then
                                MessageBox.Show("The new entry was saved, but the old entry could not be removed automatically.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                            End If
                        End If

                        ' Spara den valda Taggen och anteckningen från Edit-dialogen till notes.cfg
                        Dim isUntagged As Boolean = String.IsNullOrEmpty(newTag) OrElse String.Equals(newTag, "-", StringComparison.OrdinalIgnoreCase)
                        If isUntagged AndAlso String.IsNullOrEmpty(newNote) Then
                            userNotesCache.Remove(newKey)
                        Else
                            seenItemsCache.Add(newKey)
                            userNotesCache(newKey) = Tuple.Create(If(isUntagged, "-", newTag), newNote)
                        End If
                        SaveUserNotes()

                        RefreshStartupItems()
                        MessageBox.Show("Changes saved successfully.", "Edit Completed", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    End If
                End If
            End Using
        Else
            ' Om ingen rad är vald
            MessageBox.Show("Please select an item to edit.", "No Item Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    'slut EDIT-KNAPPEN:


    '---------------
    'DELETE KNAPPEN:
    '---------------
    Private Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click

        ' Kontrollera om ett objekt är valt i ListView
        If lvwStartupItems.SelectedItems.Count > 0 Then
            ' Hämta det motsvarande StartupProgram-objektet direkt från radens Tag
            Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()

            If selectedProgram IsNot Nothing Then
                ' Microsoft Store-appar och schemalagda uppgifter ska inte raderas härifrån
                If selectedProgram.IsStoreApp OrElse selectedProgram.IsScheduledTask Then Return
                ' Visa en bekräftelseruta
                Dim result As DialogResult = MessageBox.Show($"Are you sure you want to delete {selectedProgram.Name}?",
                                                         "Confirm Deletion",
                                                         MessageBoxButtons.YesNo,
                                                         MessageBoxIcon.Question)

                ' Om användaren väljer "Yes"
                If result = DialogResult.Yes Then
                    ' Radera objektet från registret eller autostartmappen och uppdatera UI först när det lyckats
                    If DeleteStartupItem(selectedProgram) Then
                        ' Ta bort objektet från ListView
                        lvwStartupItems.SelectedItems(0).Remove()

                        ' Ta bort objektet från startupPrograms-listan
                        startupPrograms.Remove(selectedProgram)

                        ' Om vi filtrerade på enbart new/missing och sista posten just raderades, återställ listan automatiskt
                        If (filterOnlyMissing AndAlso Enumerable.Count(startupPrograms, Function(p) p.IsFileMissing) = 0) OrElse
                           (filterOnlyNew AndAlso Enumerable.Count(startupPrograms, Function(p) String.Equals(p.UserStatus, "New", StringComparison.OrdinalIgnoreCase)) = 0) Then
                            filterOnlyMissing = False
                            filterOnlyNew = False
                            PopulateListViewFromFilter()
                        Else
                            ' Uppdatera statusraden efter borttagning
                            UpdateStatusBar()
                        End If

                        MessageBox.Show($"{selectedProgram.Name} has been deleted.", "Action Completed", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    End If
                End If
            Else
                ' Om objektet inte hittades i listan startupPrograms
                MessageBox.Show("Could not find the selected program in the data source.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Else
            ' Om inget objekt är valt, visa ett meddelande
            MessageBox.Show("Please select an item to delete.", "No Item Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    ' Metoder för att ta bort en post från register eller autostartmapp
    Private Function DeleteStartupItem(program As StartupProgram) As Boolean
        Dim deleted As Boolean
        If program.IsStoredInRegistry Then
            deleted = RemoveFromRegistry(program.PhysicalLocation, program.Name)
        Else
            deleted = RemoveFromStartupFolder(program.PhysicalLocation)
        End If

        ' Rensa även bort eventuell kvarliggande StartupApproved-flagga så att Aktivitetshanteraren inte behåller skräp
        If deleted AndAlso Not String.IsNullOrEmpty(program.StartupApprovedPath) Then
            RemoveStartupApprovedValue(program.StartupApprovedPath, program.Name)
        End If

        Return deleted
    End Function

    Private Function RemoveFromRegistry(registryPath As String, valueName As String) As Boolean
        Try
            Dim hive As RegistryHive
            Dim view As RegistryView
            Dim subKeyPath As String = ""

            If Not TryParseFullRegistryPath(registryPath, hive, view, subKeyPath) Then
                MessageBox.Show($"Invalid registry path: {registryPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                Using subKey As RegistryKey = baseKey.OpenSubKey(subKeyPath, True)
                    If subKey Is Nothing Then
                        MessageBox.Show($"Registry key not found: {registryPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return False
                    End If

                    subKey.DeleteValue(valueName, False)
                    Return True
                End Using
            End Using
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show($"Could not delete registry entry '{valueName}': {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    Private Function RemoveFromStartupFolder(filePath As String) As Boolean
        Try
            If File.Exists(filePath) Then
                File.Delete(filePath)
            End If
            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show($"Could not delete file '{filePath}': {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function


    'slut DELETE KNAPPEN

    '-------------------------------------------------------------
    'ENABLE/DISABLE (anropas vid klick på kryssrutan eller meny):
    '-------------------------------------------------------------
    Private Sub ToggleStartupItemEnabled(selectedItem As ListViewItem)
        If selectedItem Is Nothing Then
            MessageBox.Show("Please select an item to enable or disable.", "No Item Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        ' Hämta programobjektet direkt från radens Tag
        Dim selectedProgram As StartupProgram = TryCast(selectedItem.Tag, StartupProgram)

        ' Kontrollera om programmet hittades
        If selectedProgram IsNot Nothing Then
            ' Stoppa ändring om en Store-app är låst av grupppolicy
            If selectedProgram.IsPolicyLocked Then
                MessageBox.Show($"'{selectedProgram.Name}' is managed by system policy and cannot be changed.", "Locked by Policy", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim programName As String = selectedProgram.Name

            ' Kontrollera om objektet är aktiverat eller inaktiverat
            Dim isChecked As Boolean = selectedProgram.IsEnabled
            Dim targetEnabled As Boolean = Not isChecked
            Dim action As String = If(isChecked, "Disable", "Enable")

            ' Visa en bekräftelseruta
            Dim result As DialogResult = MessageBox.Show($"Do you want to {action} {programName}?",
                                                 "Confirm Action",
                                                 MessageBoxButtons.YesNo,
                                                 MessageBoxIcon.Question)

            ' Om användaren väljer "Yes", uppdatera status via rätt mekanism (Store-app, StartupApproved eller flytt)
            If result = DialogResult.Yes Then
                Dim actionSucceeded As Boolean = False
                Dim newPhysicalLocation As String = selectedProgram.PhysicalLocation
                Dim movedFromLegacy As Boolean = False

                If selectedProgram.IsStoreApp Then
                    ' Microsoft Store/MSIX-app: uppdatera REG_DWORD "State" (2=Enabled, 1=DisabledByUser)
                    actionSucceeded = SetStoreAppStartupState(selectedProgram.PhysicalLocation, targetEnabled)
                ElseIf selectedProgram.IsScheduledTask Then
                    ' Schemalagd uppgift: ändra Enabled-egenskapen direkt i Windows Schemaläggare
                    actionSucceeded = SetScheduledTaskEnabled(selectedProgram.PhysicalLocation, targetEnabled)
                ElseIf selectedProgram.IsLegacyDisabledLocation AndAlso targetEnabled Then
                    ' Äldre inaktiverad post från tidigare version: flytta tillbaka till rätt plats och aktivera i StartupApproved
                    If selectedProgram.IsStoredInRegistry Then
                        Dim destinationPath As String = selectedProgram.PhysicalLocationWhenEnabled
                        actionSucceeded = MoveRegistryKey(selectedProgram.PhysicalLocation, destinationPath, selectedProgram.Name)
                        newPhysicalLocation = destinationPath
                    Else
                        Dim destinationFile As String = selectedProgram.PhysicalLocationWhenEnabled
                        actionSucceeded = MoveStartupFile(selectedProgram.PhysicalLocation, destinationFile)
                        newPhysicalLocation = destinationFile
                    End If

                    If actionSucceeded AndAlso Not String.IsNullOrEmpty(selectedProgram.StartupApprovedPath) Then
                        SetStartupApprovedState(selectedProgram.StartupApprovedPath, selectedProgram.Name, True)
                    End If
                    movedFromLegacy = actionSucceeded
                ElseIf Not String.IsNullOrEmpty(selectedProgram.StartupApprovedPath) Then
                    ' Modern Windows-metod (synkad med Aktivitetshanteraren): skriv flaggan i StartupApproved
                    actionSucceeded = SetStartupApprovedState(selectedProgram.StartupApprovedPath, selectedProgram.Name, targetEnabled)
                Else
                    ' RunOnce saknar StartupApproved i Windows och flyttas därför mellan RunOnce och Disabled RunOnce
                    Dim sourcePath As String = selectedProgram.GetCurrentPhysicalLocation()
                    Dim destinationPath As String = If(isChecked, selectedProgram.PhysicalLocationWhenDisabled, selectedProgram.PhysicalLocationWhenEnabled)
                    actionSucceeded = MoveRegistryKey(sourcePath, destinationPath, selectedProgram.Name)
                    newPhysicalLocation = destinationPath
                End If

                ' Uppdatera UI och data först när ändringen faktiskt lyckades
                If actionSucceeded Then
                    selectedProgram.IsEnabled = targetEnabled
                    If movedFromLegacy Then
                        selectedProgram.IsLegacyDisabledLocation = False
                    End If
                    selectedProgram.ShortcutLocation = If(selectedProgram.IsEnabled, selectedProgram.ShortcutLocationWhenEnabled, selectedProgram.ShortcutLocationWhenDisabled)
                    selectedProgram.PhysicalLocation = newPhysicalLocation
                    If Not selectedProgram.IsStoredInRegistry AndAlso movedFromLegacy Then
                        selectedProgram.Path = newPhysicalLocation
                    End If

                    ' Markera ändringen som programmatisk så att ItemCheck tillåter den
                    isProgrammaticCheck = True
                    selectedItem.Checked = selectedProgram.IsEnabled
                    isProgrammaticCheck = False

                    ' Uppdatera även textkolumnerna i ListView (Location, Command Line, Source) samt textfärg (grå om inaktiverad)
                    selectedItem.SubItems(3).Text = selectedProgram.ShortcutLocation
                    selectedItem.SubItems(4).Text = selectedProgram.Path
                    selectedItem.SubItems(5).Text = selectedProgram.PhysicalLocation
                    selectedItem.ForeColor = GetStartupItemForeColor(selectedProgram)

                    ' Om aktivt filter (Enabled/Disabled) inte längre matchar radens nya status, ta bort raden ur den filtrerade vyn
                    If (rdoShowEnabled.Checked AndAlso Not selectedProgram.IsEnabled) OrElse
                       (rdoShowDisabled.Checked AndAlso selectedProgram.IsEnabled) Then
                        selectedItem.Remove()
                        btnEdit.Enabled = False
                        btnDelete.Enabled = False
                    ElseIf selectedItem.Selected Then
                        ' Uppdatera status för Edit-knappen om just denna rad är markerad
                        btnEdit.Enabled = CanEditStartupProgram(selectedProgram)
                    End If

                    ' Uppdatera statusraden med nya antal för enabled/disabled
                    UpdateStatusBar()

                    MessageBox.Show($"{programName} has been {action}d.", "Action Completed", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        Else
            ' Om programmet inte hittades, visa ett felmeddelande
            MessageBox.Show("Could not find the program in startupPrograms.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End If
    End Sub

    ' slut ENABLE/DISABLE


    '------------------------------------------------------------------------------------------------------------------------
    'FÖRHINDRAR ANVÄNDAREN ATT ÄNDRA DIREKT PÅ KRYSSRUTAN men tillåter programmatisk uppdatering via knappen Enable/Disable:
    '------------------------------------------------------------------------------------------------------------------------
    Private Sub lvwStartupItems_ItemCheck(sender As Object, e As ItemCheckEventArgs) Handles lvwStartupItems.ItemCheck
        ' Kontrollera om vi är i uppstartsfas
        If isInitializing Then
            ' Tillåt standardbeteendet vid uppstart
            Return
        End If

        ' Om ändringen är programmatisk (via kod), tillåt den
        If isProgrammaticCheck Then
            Return
        End If

        ' Avbryt den automatiska ändringen av kryssrutan
        e.NewValue = e.CurrentValue

    End Sub

    'slut FÖRHINDRAR ANVÄNDAREN ATT ÄNDRA DIREKT PÅ KRYSSRUTAN men tillåter programmatisk uppdatering via knappen Enable/Disable:

    '----------------------------------------------------------------------------------------------------
    'HANTERA MARKERING AV OBJEKT OCH KNAPPARNAS STATUS (Edit är endast aktiv när kryssrutan är Enabled):
    '----------------------------------------------------------------------------------------------------
    Private Sub lvwStartupItems_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvwStartupItems.SelectedIndexChanged

        ' Kontrollera om en rad är vald
        If lvwStartupItems.SelectedItems.Count > 0 Then
            ' Hämta den markerade raden och motsvarande StartupProgram-objekt
            Dim selectedItem As ListViewItem = lvwStartupItems.SelectedItems(0)
            Dim selectedProgram As StartupProgram = TryCast(selectedItem.Tag, StartupProgram)
            Dim isReadOnlyEntry As Boolean = (selectedProgram IsNot Nothing AndAlso (selectedProgram.IsStoreApp OrElse selectedProgram.IsScheduledTask))
            Dim isPolicyLocked As Boolean = (selectedProgram IsNot Nothing AndAlso selectedProgram.IsPolicyLocked)

            ' Store-appar och schemalagda uppgifter ska inte kunna raderas; redigering styrs av CanEditStartupProgram
            btnDelete.Enabled = Not isReadOnlyEntry
            btnEdit.Enabled = CanEditStartupProgram(selectedProgram)
        Else
            ' Om ingen rad är vald, inaktivera alla åtgärdsknappar
            btnEdit.Enabled = False
            btnDelete.Enabled = False
        End If

        ' Uppdatera eventuell förklaringstext i statusraden för markerad rad
        UpdateSelectionStatusHint()

    End Sub

    'slut HANTERA MARKERING AV OBJEKT OCH KNAPPARNAS STATUS:

    '-------------------------------------------------------------------------------------
    'KLICK PÅ KRYSSRUTAN I KOLUMNEN "Enabled" (frågar om man vill aktivera/inaktivera):
    '-------------------------------------------------------------------------------------
    Private Sub lvwStartupItems_MouseClick(sender As Object, e As MouseEventArgs) Handles lvwStartupItems.MouseClick
        ' Endast vänsterklick hanterar kryssrutan
        If e.Button <> MouseButtons.Left Then Return

        Dim hitInfo As ListViewHitTestInfo = lvwStartupItems.HitTest(e.Location)
        If hitInfo.Item Is Nothing Then Return

        ' Kontrollera att klicket skedde i kolumnen "Enabled" (SubItems(0))
        Dim isEnabledColumn As Boolean = (hitInfo.Location = ListViewHitTestLocations.StateImage) OrElse
                                         (hitInfo.SubItem IsNot Nothing AndAlso Object.ReferenceEquals(hitInfo.SubItem, hitInfo.Item.SubItems(0)))
        If Not isEnabledColumn Then Return

        ' Beräkna exakt samma centrerade kryssruteyta som i DrawSubItem (med liten extra klickmarginal)
        Dim cellLeft As Integer = hitInfo.Item.SubItems(0).Bounds.Left
        Dim cellTop As Integer = hitInfo.Item.Bounds.Top
        Dim cellWidth As Integer = CheckBoxEnabled.Width
        Dim cellHeight As Integer = hitInfo.Item.Bounds.Height

        Dim glyphSize As Size
        Using g As Graphics = lvwStartupItems.CreateGraphics()
            glyphSize = CheckBoxRenderer.GetGlyphSize(g, VisualStyles.CheckBoxState.UncheckedNormal)
        End Using

        Dim checkBoxRect As New Rectangle(
            cellLeft + (cellWidth - glyphSize.Width) \ 2,
            cellTop + (cellHeight - glyphSize.Height) \ 2,
            glyphSize.Width,
            glyphSize.Height)
        checkBoxRect.Inflate(3, 3)

        ' Om användaren klickade på den centrerade kryssrutan, fråga och växla Enabled/Disabled
        If checkBoxRect.Contains(e.Location) Then
            ToggleStartupItemEnabled(hitInfo.Item)
        End If
    End Sub

    'slut KLICK PÅ KRYSSRUTAN I KOLUMNEN "Enabled":

    '-------------------------------------------------------------------------------------
    'DUBBELKLICK I ListView (öppnar Add / Edit, men inte i kolumnen "Enabled"):
    '-------------------------------------------------------------------------------------
    Private Sub lvwStartupItems_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles lvwStartupItems.MouseDoubleClick
        ' Endast vänster dubbelklick öppnar redigeringsrutan
        If e.Button <> MouseButtons.Left Then Return

        Dim hitInfo As ListViewHitTestInfo = lvwStartupItems.HitTest(e.Location)
        If hitInfo.Item Is Nothing Then Return

        ' Öppna inte Add / Edit om användaren dubbelklickar på kryssrutan eller någonstans i kolumnen "Enabled" (SubItems(0))
        If hitInfo.Location = ListViewHitTestLocations.StateImage OrElse
           (hitInfo.SubItem IsNot Nothing AndAlso Object.ReferenceEquals(hitInfo.SubItem, hitInfo.Item.SubItems(0))) Then
            Return
        End If

        ' Följ samma regel som Edit-knappen (inkl. inaktiverade StartupApproved-poster)
        If btnEdit.Enabled Then
            btnEdit_Click(sender, EventArgs.Empty)
        End If
    End Sub

    'slut DUBBELKLICK I ListView:

    '-------------------------------------------------------------------------------------
    'EGEN RITNING I ListView (centrerad kryssruta i "Enabled" och ikon i "Program"):
    '-------------------------------------------------------------------------------------
    Private Sub lvwStartupItems_DrawColumnHeader(sender As Object, e As DrawListViewColumnHeaderEventArgs) Handles lvwStartupItems.DrawColumnHeader
        ' Hoppa över dolda kolumner (Width = 0)
        If e.Header.Width <= 0 Then
            e.DrawDefault = False
            Return
        End If

        ' Centrera rubriktexten för kolumn 0 ("Enabled") så den matchar den centrerade kryssrutan under
        If e.ColumnIndex = 0 Then
            e.DrawDefault = False
            e.DrawBackground()
            TextRenderer.DrawText(
                e.Graphics,
                e.Header.Text,
                e.Font,
                e.Bounds,
                SystemColors.ControlText,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine)
        Else
            ' Använd Windows standardritning för övriga kolumnrubriker (inkl. sorteringspilar)
            e.DrawDefault = True
        End If
    End Sub

    Private Sub lvwStartupItems_DrawItem(sender As Object, e As DrawListViewItemEventArgs) Handles lvwStartupItems.DrawItem
        ' I Details-läget sköts all ritning i DrawSubItem nedan
    End Sub

    Private Sub lvwStartupItems_DrawSubItem(sender As Object, e As DrawListViewSubItemEventArgs) Handles lvwStartupItems.DrawSubItem
        ' Hoppa över ritning för dolda kolumner (Width = 0)
        If e.Header.Width <= 0 Then
            e.DrawDefault = False
            Return
        End If

        ' Alla synliga kolumner ritas manuellt här så att radernas bakgrundsfärg ("Color by location") och markering alltid syns över hela raden
        e.DrawDefault = False

        Dim bgColor As Color = If(e.Item.Selected, If(lvwStartupItems.Focused, SystemColors.Highlight, SystemColors.Control), e.Item.BackColor)
        Dim textColor As Color = If(e.Item.Selected AndAlso lvwStartupItems.Focused, SystemColors.HighlightText, e.Item.ForeColor)

        If e.ColumnIndex = 0 Then
            ' Använd kolumnrubrikens bredd så att ytan bara täcker själva "Enabled"-kolumnen
            Dim cellBounds As New Rectangle(e.Bounds.Left, e.Bounds.Top, e.Header.Width, e.Bounds.Height)

            Using bgBrush As New SolidBrush(bgColor)
                e.Graphics.FillRectangle(bgBrush, cellBounds)
            End Using

            ' Beräkna centrerad position för kryssrutan och rita den (gråad om posten är låst av grupppolicy)
            Dim sp0 As StartupProgram = TryCast(e.Item.Tag, StartupProgram)
            Dim isLocked As Boolean = (sp0 IsNot Nothing AndAlso sp0.IsPolicyLocked)
            Dim cbState As VisualStyles.CheckBoxState
            If isLocked Then
                cbState = If(e.Item.Checked, VisualStyles.CheckBoxState.CheckedDisabled, VisualStyles.CheckBoxState.UncheckedDisabled)
            Else
                cbState = If(e.Item.Checked, VisualStyles.CheckBoxState.CheckedNormal, VisualStyles.CheckBoxState.UncheckedNormal)
            End If
            Dim glyphSize As Size = CheckBoxRenderer.GetGlyphSize(e.Graphics, cbState)
            Dim checkBoxLocation As New Point(
                cellBounds.Left + (cellBounds.Width - glyphSize.Width) \ 2,
                cellBounds.Top + (cellBounds.Height - glyphSize.Height) \ 2)

            CheckBoxRenderer.DrawCheckBox(e.Graphics, checkBoxLocation, cbState)
        ElseIf e.ColumnIndex = 2 Then
            ' Rita radens bakgrund (markerad eller gruppfärg/standard)
            Using bgBrush As New SolidBrush(bgColor)
                e.Graphics.FillRectangle(bgBrush, e.Bounds)
            End Using

            ' Rita programmets ikon så stor som möjligt utan att påverka radhöjden (1 px marginal uppe/nere)
            Const leftPadding As Integer = 4
            Const iconTextGap As Integer = 6
            Dim iconSize As Integer = Math.Max(16, e.Bounds.Height - 2)
            Dim iconY As Integer = e.Bounds.Top + (e.Bounds.Height - iconSize) \ 2

            Dim sp As StartupProgram = TryCast(e.Item.Tag, StartupProgram)
            If sp IsNot Nothing AndAlso sp.IconIndex >= 0 AndAlso sp.IconIndex < imageListIcons.Images.Count Then
                Dim iconRect As New Rectangle(e.Bounds.Left + leftPadding, iconY, iconSize, iconSize)
                Dim prevMode As Drawing2D.InterpolationMode = e.Graphics.InterpolationMode
                e.Graphics.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                e.Graphics.DrawImage(imageListIcons.Images(sp.IconIndex), iconRect)
                e.Graphics.InterpolationMode = prevMode
            End If

            ' Rita programnamnet med marginal efter ikonen
            Dim textOffset As Integer = leftPadding + iconSize + iconTextGap
            Dim textBounds As New Rectangle(
                e.Bounds.Left + textOffset,
                e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - textOffset - 2),
                e.Bounds.Height)

            TextRenderer.DrawText(
                e.Graphics,
                e.SubItem.Text,
                e.SubItem.Font,
                textBounds,
                textColor,
                TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine)
        Else
            ' Rita övriga textkolumner med samma bakgrundsfärg och ren textritning
            Using bgBrush As New SolidBrush(bgColor)
                e.Graphics.FillRectangle(bgBrush, e.Bounds)
            End Using

            ' Färglägg taggarna i Tag-kolumnen med hög kontrast mot både vit och pastellbakgrund (när raden inte är markerad/fokuserad)
            Dim cellTextColor As Color = textColor
            If e.ColumnIndex = StatusColumnIndex AndAlso Not (e.Item.Selected AndAlso lvwStartupItems.Focused) Then
                cellTextColor = GetTagTextColor(e.SubItem.Text, textColor)
            End If

            Dim textBounds As New Rectangle(
                e.Bounds.Left + 4,
                e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - 6),
                e.Bounds.Height)

            TextRenderer.DrawText(
                e.Graphics,
                e.SubItem.Text,
                e.SubItem.Font,
                textBounds,
                cellTextColor,
                TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine)
        End If
    End Sub

    'slut EGEN RITNING I ListView:

    '-----------------------
    'NÄR PROGRAMMET STARTAR:
    '-----------------------
    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Migrera eventuella gamla inställningsfiler från AppData\Local till AppData\Roaming innan inställningarna läses in
        MigrateSettingsFromLocalToRoaming()

        ' Sätt svag hjälptext ("Quick filter...") i snabbsökrutan via Win32 EM_SETCUEBANNER
        SendMessage(txtSearch.Handle, EM_SETCUEBANNER, IntPtr.Zero, "Quick filter...")

        ' Sätt förklarande tooltip när man för muspekaren över "Show scheduled tasks"
        toolTipMain.SetToolTip(chkShowWindowsTasks, "Includes Task Scheduler items triggered at Log On or Startup.")

        ' Skala knappikoner och vänsterpadding på skärmar med lägre DPI än 175% (på 4K 175% ändras inget)
        ScaleToolbarButtonsForDpi()

        ' Spara kolumnernas standardbredder och standardsynlighet innan eventuella sparade inställningar läses in
        InitializeDefaultColumnMetadata()

        ' Skapa högerklicksmenyn för kolumnrubrikerna samt koppla krok för eget dubbelklick på kolumnavdelare
        contextMenuColumns = New ContextMenuStrip()
        listViewHeaderHook = New ListViewDividerDoubleClickHook(Me)
        listViewHeaderHook.AssignHandle(lvwStartupItems.Handle)

        ' Försök återställa senaste sparade fönsterstorlek och position (annars används standardvärden centrerat på skärmen)
        If Not TryRestoreWindowSettings() Then
            ' Anpassa standardstorleken så att den aldrig blir större än användarens skärm (t.ex. vid hög DPI eller Full HD)
            Dim workingArea As Rectangle = Screen.FromControl(Me).WorkingArea
            If Me.Width > workingArea.Width OrElse Me.Height > workingArea.Height Then
                Me.Width = Math.Min(Me.Width, workingArea.Width)
                Me.Height = Math.Min(Me.Height, workingArea.Height)
            End If
            Me.CenterToScreen()
        End If

        ' Försök återställa senaste sparade kolumnbredder och kolumnordning (annars behålls standardvärdena)
        If Not TryRestoreColumnSettings() Then
            ResetColumnSettingsToDefault()
        End If

        ' Läs in sparade kryssrutval (Color by location, Show scheduled tasks, Hide Microsoft entries) samt användarens Tag/Notes och tidigare sedda poster
        LoadOptionSettings()
        LoadUserNotes()
        LoadSeenItems()
        InitializeStatusSubMenu()

        ' Visa i fönstertiteln om programmet körs som administratör och aktivera UIPI-undantag för Drag & Drop
        If IsRunningAsAdministrator() Then
            If Not Me.Text.Contains("(Administrator)") Then
                Me.Text &= " (Administrator)"
            End If
            EnableElevatedFileDrop()
        End If

        ' Anropa Refresh-koden för att läsa in alla objekt när programmet startar
        btnRefresh_Click(sender, e)

        ' Sätt flaggan till False när programmet är färdiginitialiserat
        isInitializing = False

    End Sub

    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        ' Spara aktuell fönsterstorlek, position, kolumnbredder/ordning, kryssrutval samt sedda poster inför nästa programstart
        SaveWindowSettings()
        SaveColumnSettings()
        SaveOptionSettings()
        SaveSeenItems()
        If listViewHeaderHook IsNot Nothing Then listViewHeaderHook.ReleaseHandle()
        If statusBoldFont IsNot Nothing Then statusBoldFont.Dispose()
    End Sub

    '-------------------------------------------------------------------------------------
    'DRAG & DROP (dra en .exe eller .lnk in i fönstret för att lägga till i autostart):
    '-------------------------------------------------------------------------------------
    Private Sub StartupDropTarget_DragEnter(sender As Object, e As DragEventArgs) Handles MyBase.DragEnter, lvwStartupItems.DragEnter
        If e.Data IsNot Nothing AndAlso e.Data.GetDataPresent(DataFormats.FileDrop) Then
            Dim files As String() = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
            If files IsNot Nothing AndAlso files.Length > 0 AndAlso File.Exists(files(0)) Then
                e.Effect = DragDropEffects.Copy
                Return
            End If
        End If
        e.Effect = DragDropEffects.None
    End Sub

    Private Sub StartupDropTarget_DragDrop(sender As Object, e As DragEventArgs) Handles MyBase.DragDrop, lvwStartupItems.DragDrop
        If e.Data Is Nothing OrElse Not e.Data.GetDataPresent(DataFormats.FileDrop) Then Return

        Dim files As String() = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
        If files Is Nothing OrElse files.Length = 0 OrElse Not File.Exists(files(0)) Then Return

        HandleDroppedFile(files(0))
    End Sub

    ' Aktiverar Drag & Drop via WM_DROPFILES när programmet körs som administratör (Windows UIPI blockerar annars OLE Drag & Drop från vanlig Utforskare)
    Private Sub EnableElevatedFileDrop()
        ' Stäng av OLE AllowDrop så att Windows Utforskaren faller tillbaka på WM_DROPFILES istället för blockerat IDropTarget
        Me.AllowDrop = False
        lvwStartupItems.AllowDrop = False

        EnableElevatedFileDropForHandle(Me.Handle)
        EnableElevatedFileDropForHandle(lvwStartupItems.Handle)
    End Sub

    ' Tillåter WM_DROPFILES, WM_COPYDATA och WM_COPYGLOBALDATA genom Windows UIPI-filter för angivet fönsterhandtag
    Private Sub EnableElevatedFileDropForHandle(hwnd As IntPtr)
        If hwnd = IntPtr.Zero Then Return

        Dim filterInfo As New CHANGEFILTERSTRUCT() With {
            .cbSize = CUInt(Marshal.SizeOf(GetType(CHANGEFILTERSTRUCT)))
        }
        ChangeWindowMessageFilterEx(hwnd, CUInt(WM_DROPFILES), MSGFLT_ALLOW, filterInfo)
        ChangeWindowMessageFilterEx(hwnd, CUInt(WM_COPYDATA), MSGFLT_ALLOW, filterInfo)
        ChangeWindowMessageFilterEx(hwnd, CUInt(WM_COPYGLOBALDATA), MSGFLT_ALLOW, filterInfo)
        DragAcceptFiles(hwnd, True)
    End Sub

    ' Läser ut första släppta filen från ett WM_DROPFILES-meddelande och öppnar Add-dialogen (används i administratörsläge)
    Friend Sub HandleWmDropFiles(hDrop As IntPtr)
        If hDrop = IntPtr.Zero Then Return

        Dim droppedFile As String = Nothing
        Try
            ' Fråga först hur många filer som släpptes (&HFFFFFFFFUI)
            Dim fileCount As UInteger = DragQueryFile(hDrop, &HFFFFFFFFUI, Nothing, 0UI)
            If fileCount > 0UI Then
                ' Hämta först exakt längd på första filens sökväg (inkl. stöd för långa sökvägar)
                Dim charCount As UInteger = DragQueryFile(hDrop, 0UI, Nothing, 0UI)
                If charCount > 0UI Then
                    Dim sb As New StringBuilder(CInt(charCount) + 1)
                    DragQueryFile(hDrop, 0UI, sb, CUInt(sb.Capacity))
                    droppedFile = sb.ToString()
                End If
            End If
        Finally
            ' Frigör alltid HDROP-minnet så att Utforskaren inte läcker minne eller hänger sig
            DragFinish(hDrop)
        End Try

        If Not String.IsNullOrEmpty(droppedFile) AndAlso File.Exists(droppedFile) Then
            ' Använd BeginInvoke så att WndProc avslutas direkt innan den modala Add-dialogen öppnas
            Me.BeginInvoke(New Action(Sub() HandleDroppedFile(droppedFile)))
        End If
    End Sub

    ' Gemensam hantering av en släppt fil (anropas både från vanlig Drag & Drop och WM_DROPFILES i administratörsläge)
    Private Sub HandleDroppedFile(droppedFile As String)
        If String.IsNullOrEmpty(droppedFile) OrElse Not File.Exists(droppedFile) Then Return

        Dim suggestedName As String = Path.GetFileNameWithoutExtension(droppedFile)
        Dim suggestedCommand As String

        ' Om användaren släpper en .lnk-genväg, lös upp målfil + ev. argument så att det fungerar direkt även i registret
        If droppedFile.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) Then
            Dim resolvedCmd As String = ResolveShortcutCommand(droppedFile)
            suggestedCommand = If(Not String.IsNullOrEmpty(resolvedCmd), resolvedCmd, droppedFile)
        Else
            suggestedCommand = If(droppedFile.Contains(" "), $"""{droppedFile}""", droppedFile)
        End If

        OpenAddStartupItemDialog(suggestedName, suggestedCommand, "Current User\Windows Registry\Run")
    End Sub

    'slut DRAG & DROP:

    '-------------------------------------------------------------------------------------
    'TANGENTBORDSSTÖD (F1, F5, Ins, Ctrl+F/C/I/O/R globalt; Enter/F2, Del, Mellanslag i listan):
    '-------------------------------------------------------------------------------------
    Private Sub Form1_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        ' F1 öppnar Hjälp / Kortkommandon & Om-rutan
        If e.KeyCode = Keys.F1 AndAlso e.Modifiers = Keys.None Then
            ShowHelpAboutDialog()
            e.Handled = True
            e.SuppressKeyPress = True
            Return
        End If

        ' Ctrl+F hoppar direkt till snabbsökrutan och markerar eventuell befintlig text
        If e.Control AndAlso Not e.Alt AndAlso Not e.Shift AndAlso e.KeyCode = Keys.F Then
            txtSearch.Focus()
            txtSearch.SelectAll()
            e.Handled = True
            e.SuppressKeyPress = True
            Return
        End If

        ' F5 laddar om listan oavsett vilken kontroll som har fokus
        If e.KeyCode = Keys.F5 AndAlso e.Modifiers = Keys.None Then
            btnRefresh_Click(sender, EventArgs.Empty)
            e.Handled = True
            e.SuppressKeyPress = True
        ElseIf e.KeyCode = Keys.Insert AndAlso e.Modifiers = Keys.None AndAlso Not txtSearch.Focused Then
            btnAdd_Click(sender, EventArgs.Empty)
            e.Handled = True
            e.SuppressKeyPress = True
        ElseIf e.Alt AndAlso Not e.Control AndAlso Not e.Shift AndAlso Not txtSearch.Focused AndAlso lvwStartupItems.SelectedItems.Count > 0 Then
            ' Alt+1..9 och Alt+0 sätter tagg direkt på markerad rad (motsvarar ordningen i undermenyn Set tag)
            Dim tagIndex As Integer = -1
            Select Case e.KeyCode
                Case Keys.D1 To Keys.D9
                    tagIndex = e.KeyCode - Keys.D1
                Case Keys.NumPad1 To Keys.NumPad9
                    tagIndex = e.KeyCode - Keys.NumPad1
                Case Keys.D0, Keys.NumPad0
                    tagIndex = 9
            End Select

            If tagIndex >= 0 AndAlso tagIndex < userStatusValues.Length Then
                ApplyTagToSelectedItem(userStatusValues(tagIndex))
                e.Handled = True
                e.SuppressKeyPress = True
            End If
        ElseIf e.Control AndAlso Not e.Alt AndAlso Not e.Shift AndAlso lvwStartupItems.SelectedItems.Count > 0 Then
            ' Ctrl-genvägar för markerad rad (låt Ctrl+C fungera normalt inne i sökrutan)
            Select Case e.KeyCode
                Case Keys.C
                    If Not txtSearch.Focused Then
                        btnCopyText_Click(sender, EventArgs.Empty)
                        e.Handled = True
                        e.SuppressKeyPress = True
                    End If
                Case Keys.I
                    FilePropertiesToolStripMenuItem_Click(sender, EventArgs.Empty)
                    e.Handled = True
                    e.SuppressKeyPress = True
                Case Keys.O
                    OpenFilesFolderToolStripMenuItem_Click(sender, EventArgs.Empty)
                    e.Handled = True
                    e.SuppressKeyPress = True
                Case Keys.R
                    LaunchToolStripMenuItem_Click(sender, EventArgs.Empty)
                    e.Handled = True
                    e.SuppressKeyPress = True
            End Select
        End If
    End Sub

    Private Sub lvwStartupItems_KeyDown(sender As Object, e As KeyEventArgs) Handles lvwStartupItems.KeyDown
        If lvwStartupItems.SelectedItems.Count = 0 OrElse e.Modifiers <> Keys.None Then Return

        If e.KeyCode = Keys.Delete AndAlso btnDelete.Enabled Then
            btnDelete_Click(sender, EventArgs.Empty)
            e.Handled = True
        ElseIf (e.KeyCode = Keys.Enter OrElse e.KeyCode = Keys.F2) AndAlso btnEdit.Enabled Then
            btnEdit_Click(sender, EventArgs.Empty)
            e.Handled = True
        ElseIf e.KeyCode = Keys.Space Then
            ' Mellanslag gör samma sak som klick på kryssrutan under kolumnen Enabled (frågar innan ändring)
            ToggleStartupItemEnabled(lvwStartupItems.SelectedItems(0))
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    'slut TANGENTBORDSSTÖD:

    ' slut NÄR PROGRAMMET STARTAR:

    '-------------------------------------
    'HANTERAR HÖGERKLICKSMENYN I ListView:
    '-------------------------------------
    Private Sub contextMenuListView_Opening(sender As Object, e As CancelEventArgs) Handles contextMenuListView.Opening
        Dim screenPoint As Point = Cursor.Position

        ' Visa inte radens högerklicksmeny om användaren högerklickar på kolumnrubrikerna – visa istället kolumnmenyn!
        Dim headerHandle As IntPtr = SendMessage(lvwStartupItems.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero)
        Dim headerRect As RECT
        If headerHandle <> IntPtr.Zero AndAlso GetWindowRect(headerHandle, headerRect) Then
            Dim headerBounds As Rectangle = Rectangle.FromLTRB(headerRect.Left, headerRect.Top, headerRect.Right, headerRect.Bottom)
            If headerBounds.Contains(screenPoint) Then
                e.Cancel = True
                Me.BeginInvoke(New Action(Sub() ShowColumnHeaderMenu(screenPoint)))
                Return
            End If
        End If

        ' Visa inte högerklicksmenyn om användaren klickar ovanför första raden eller på en tom yta (t.ex. under själva listan)
        Dim clientPoint As Point = lvwStartupItems.PointToClient(screenPoint)
        If lvwStartupItems.TopItem IsNot Nothing AndAlso clientPoint.Y < lvwStartupItems.TopItem.Bounds.Top Then
            e.Cancel = True
            Return
        End If

        Dim hitInfo As ListViewHitTestInfo = lvwStartupItems.HitTest(clientPoint)
        If hitInfo.Item Is Nothing Then
            e.Cancel = True
            Return
        End If

        ' Följ samma regler som knapparna (Store-appar och schemalagda uppgifter kan inte redigeras/raderas, policylåsta kan inte ändras)
        Dim sp As StartupProgram = TryCast(hitInfo.Item.Tag, StartupProgram)
        Dim isReadOnlyEntry As Boolean = (sp IsNot Nothing AndAlso (sp.IsStoreApp OrElse sp.IsScheduledTask))
        Dim isPolicyLocked As Boolean = (sp IsNot Nothing AndAlso sp.IsPolicyLocked)

        ' Visa tydlig orsak i högerklicksmenyn när Edit är utgråad
        If isReadOnlyEntry Then
            EditToolStripMenuItem.Enabled = False
            EditToolStripMenuItem.Text = "Edit (not editable)"
            EditToolStripMenuItem.ShortcutKeyDisplayString = ""
        ElseIf Not CanEditStartupProgram(sp) Then
            EditToolStripMenuItem.Enabled = False
            EditToolStripMenuItem.Text = "Edit (enable first)"
            EditToolStripMenuItem.ShortcutKeyDisplayString = ""
        Else
            EditToolStripMenuItem.Enabled = True
            EditToolStripMenuItem.Text = "Edit"
            EditToolStripMenuItem.ShortcutKeyDisplayString = "F2"
        End If

        DeleteToolStripMenuItem.Enabled = Not isReadOnlyEntry
        EnableDisableToolStripMenuItem.Enabled = Not isPolicyLocked

        ' Anpassa texten på käll-menyvalet efter typ av autostartpost (register, startmapp eller schemaläggare)
        If sp Is Nothing Then
            OpenSourceToolStripMenuItem.Enabled = False
            OpenFilesFolderToolStripMenuItem.Enabled = False
            CheckVirusTotalToolStripMenuItem.Enabled = False
            LaunchToolStripMenuItem.Enabled = False
            SetStatusToolStripMenuItem.Enabled = False
            EditNoteToolStripMenuItem.Enabled = False
            BackupToRegToolStripMenuItem.Enabled = False
        Else
            SetStatusToolStripMenuItem.Enabled = True
            EditNoteToolStripMenuItem.Enabled = True
            ' Tillåt säkerhetskopiering till .reg-fil enbart för vanliga registerposter (inte Store-appar, startmappar eller schemalagda uppgifter)
            BackupToRegToolStripMenuItem.Enabled = (sp.IsStoredInRegistry AndAlso Not sp.IsStoreApp)

            ' Markera nuvarande tagg med bock i undermenyn "Set tag" (visar posten "New" markeras "-" i listan)
            Dim menuTagToCheck As String = If(String.Equals(sp.UserStatus, "New", StringComparison.OrdinalIgnoreCase) OrElse String.IsNullOrEmpty(sp.UserStatus), "-", sp.UserStatus)
            For Each subItem As ToolStripItem In SetStatusToolStripMenuItem.DropDownItems
                Dim mi As ToolStripMenuItem = TryCast(subItem, ToolStripMenuItem)
                If mi IsNot Nothing Then
                    mi.Checked = String.Equals(mi.Text, menuTagToCheck, StringComparison.OrdinalIgnoreCase)
                End If
            Next
            If sp.IsStoredInRegistry Then
                OpenSourceToolStripMenuItem.Text = "Open in Registry Editor"
                OpenSourceToolStripMenuItem.Enabled = True
            ElseIf sp.IsScheduledTask Then
                OpenSourceToolStripMenuItem.Text = "Open Task Scheduler"
                OpenSourceToolStripMenuItem.Enabled = True
            Else
                OpenSourceToolStripMenuItem.Text = "Open startup folder"
                Dim srcDir As String = If(Not String.IsNullOrEmpty(sp.PhysicalLocation), Path.GetDirectoryName(sp.PhysicalLocation), "")
                OpenSourceToolStripMenuItem.Enabled = File.Exists(sp.PhysicalLocation) OrElse (Not String.IsNullOrEmpty(srcDir) AndAlso Directory.Exists(srcDir))
            End If

            ' Gråa ut "Open file folder" och "Check on VirusTotal" om målfilen saknas på disken
            OpenFilesFolderToolStripMenuItem.Enabled = Not sp.IsFileMissing
            CheckVirusTotalToolStripMenuItem.Enabled = Not sp.IsFileMissing

            ' Tillåt "Launch" enbart på vanliga Run-poster och Startup Folder där målfilen finns (inte RunOnce, Store-appar eller Schemaläggaren)
            Dim isRunOnce As Boolean = Not String.IsNullOrEmpty(sp.ShortcutLocationWhenEnabled) AndAlso
                                       sp.ShortcutLocationWhenEnabled.IndexOf("Run Once", StringComparison.OrdinalIgnoreCase) >= 0
            LaunchToolStripMenuItem.Enabled = Not sp.IsFileMissing AndAlso Not sp.IsStoreApp AndAlso Not sp.IsScheduledTask AndAlso Not isRunOnce
        End If
    End Sub

    Private Sub EditToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles EditToolStripMenuItem.Click
        btnEdit_Click(sender, e) ' Kör Button Edit-metoden
    End Sub
    Private Sub EnableDisableToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles EnableDisableToolStripMenuItem.Click
        If lvwStartupItems.SelectedItems.Count > 0 Then
            ToggleStartupItemEnabled(lvwStartupItems.SelectedItems(0)) ' Kör Enable/Disable-metoden
        End If
    End Sub

    Private Sub DeleteToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles DeleteToolStripMenuItem.Click
        btnDelete_Click(sender, e)  'Kör Button Delete metoden
    End Sub

    Private Sub LaunchToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles LaunchToolStripMenuItem.Click
        ' Startar markerat autostartprogram en gång direkt (med ev. argument), efter bekräftelse
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim isRunOnce As Boolean = Not String.IsNullOrEmpty(selectedProgram.ShortcutLocationWhenEnabled) AndAlso
                                   selectedProgram.ShortcutLocationWhenEnabled.IndexOf("Run Once", StringComparison.OrdinalIgnoreCase) >= 0
        If selectedProgram.IsStoreApp OrElse selectedProgram.IsScheduledTask OrElse isRunOnce OrElse selectedProgram.IsFileMissing Then
            Return
        End If

        Dim launchFile As String = ""
        Dim launchArgs As String = ""
        Dim checkExePath As String = ""

        If Not selectedProgram.IsStoredInRegistry Then
            ' För Startup Folder kör vi själva .lnk-/skriptfilen så att Windows automatiskt använder genvägens argument och arbetsmapp
            launchFile = selectedProgram.PhysicalLocation
            checkExePath = ResolveShortcutTarget(launchFile)
        Else
            ' För registerposter (Run) delar vi upp kommandoraden i fil + eventuella argument
            If Not SplitCommandLine(selectedProgram.Path, launchFile, launchArgs) Then
                MessageBox.Show($"Could not find the program file for '{selectedProgram.Name}'.", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            checkExePath = launchFile
        End If

        If String.IsNullOrEmpty(launchFile) OrElse Not File.Exists(launchFile) Then
            MessageBox.Show($"Could not find the program file for '{selectedProgram.Name}'.", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        ' Kontrollera om en process med samma filnamn redan verkar köra på datorn
        Dim alreadyRunning As Boolean = False
        Dim exeNameForNotice As String = Path.GetFileName(checkExePath)
        Try
            Dim procName As String = Path.GetFileNameWithoutExtension(checkExePath)
            If Not String.IsNullOrEmpty(procName) Then
                Dim runningProcs As Process() = Process.GetProcessesByName(procName)
                alreadyRunning = (runningProcs.Length > 0)
                For Each p As Process In runningProcs
                    p.Dispose()
                Next
            End If
        Catch
            ' Ignorera om processlistan inte kan läsas
        End Try

        Dim prompt As New StringBuilder()
        prompt.Append($"Do you want to run '{selectedProgram.Name}' now?")
        If alreadyRunning Then
            prompt.AppendLine()
            prompt.AppendLine()
            prompt.Append($"Note: '{exeNameForNotice}' appears to already be running.")
        End If
        If IsRunningAsAdministrator() Then
            prompt.AppendLine()
            prompt.AppendLine()
            prompt.Append("Note: Startup Manager is running as Administrator, so the started program will also run as Administrator.")
        End If

        If MessageBox.Show(prompt.ToString(), "Confirm Run", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Try
            Dim psi As New ProcessStartInfo() With {
                .FileName = launchFile,
                .Arguments = launchArgs,
                .UseShellExecute = True,
                .WorkingDirectory = Path.GetDirectoryName(launchFile)
            }
            Process.Start(psi)
        Catch ex As Exception
            MessageBox.Show($"Could not run '{selectedProgram.Name}': {ex.Message}", "Run Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub CopyTextToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles CopyTextToolStripMenuItem.Click
        btnCopyText_Click(sender, e)
    End Sub

    Private Sub CopyPathToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles CopyPathToolStripMenuItem.Click
        ' Kopierar endast programmets sökväg (Path) till urklipp
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim safePath As String = SanitizeRegistryString(selectedProgram.Path)
        If String.IsNullOrEmpty(safePath) Then
            MessageBox.Show($"No command line available for '{selectedProgram.Name}'.", "Copy Command Line", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Try
            Clipboard.SetText(safePath)
        Catch ex As Exception
            MessageBox.Show($"Could not copy command line to clipboard: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    '-------------------------------------------------------------
    'SÄKERHETSKOPIERAR EN REGISTERPOST TILL EN .REG-FIL (BACKUP):
    '-------------------------------------------------------------
    Private Sub BackupToRegToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BackupToRegToolStripMenuItem.Click
        ' Exporterar vald registerpost som en Windows Registry Editor 5.00 (.reg)-fil så den lätt kan återställas vid behov
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing OrElse Not selectedProgram.IsStoredInRegistry OrElse selectedProgram.IsStoreApp Then Return

        Dim regKeyPath As String = selectedProgram.PhysicalLocation
        If String.IsNullOrWhiteSpace(regKeyPath) Then
            MessageBox.Show("Could not determine the registry key path for this item.", "Backup to .reg", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        ' Skapa ett säkert standardfilnamn utifrån postens namn och dagens datum
        Dim safeFileName As String = selectedProgram.Name
        For Each invalidChar As Char In Path.GetInvalidFileNameChars()
            safeFileName = safeFileName.Replace(invalidChar, "_"c)
        Next
        safeFileName = safeFileName.Trim()
        If String.IsNullOrEmpty(safeFileName) Then safeFileName = "StartupEntry"

        Using sfd As New SaveFileDialog()
            sfd.Title = "Backup Registry Entry"
            sfd.Filter = "Registry Files (*.reg)|*.reg|All Files (*.*)|*.*"
            sfd.DefaultExt = "reg"
            sfd.AddExtension = True
            sfd.FileName = $"Backup_{safeFileName}_{DateTime.Now:yyyy-MM-dd}.reg"

            If sfd.ShowDialog(Me) <> DialogResult.OK Then Return

            Try
                ' Läs helst det faktiska råvärdet och dess datatyp direkt från registret (med fallback till värdet i minnet)
                Dim rawValue As String = SanitizeRegistryString(selectedProgram.Path)
                Dim valueKind As RegistryValueKind = selectedProgram.ValueKind

                Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
                If TryParseFullRegistryPath(regKeyPath, hive, view, subKeyPath) Then
                    Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                        Using subKey As RegistryKey = baseKey.OpenSubKey(subKeyPath, False)
                            If subKey IsNot Nothing Then
                                Dim liveVal As Object = subKey.GetValue(selectedProgram.Name, Nothing, RegistryValueOptions.DoNotExpandEnvironmentNames)
                                If liveVal IsNot Nothing Then
                                    rawValue = SanitizeRegistryString(liveVal.ToString())
                                    valueKind = subKey.GetValueKind(selectedProgram.Name)
                                End If
                            End If
                        End Using
                    End Using
                End If

                ' Bygg innehållet enligt Windows Registry Editor Version 5.00-formatet
                Dim sb As New StringBuilder()
                sb.AppendLine("Windows Registry Editor Version 5.00")
                sb.AppendLine()
                sb.AppendLine($"[{regKeyPath}]")

                Dim formattedName As String = If(String.IsNullOrEmpty(selectedProgram.Name), "@", $"""{EscapeRegFileString(selectedProgram.Name)}""")

                If valueKind = RegistryValueKind.ExpandString Then
                    ' REG_EXPAND_SZ lagras i .reg-filer som hex(2): i UTF-16 LE med avslutande noll-tecken (00,00)
                    Dim bytes As Byte() = Encoding.Unicode.GetBytes(rawValue & vbNullChar)
                    Dim hexParts(bytes.Length - 1) As String
                    For i As Integer = 0 To bytes.Length - 1
                        hexParts(i) = bytes(i).ToString("x2")
                    Next
                    sb.AppendLine($"{formattedName}=hex(2):{String.Join(",", hexParts)}")
                Else
                    ' Standardsträng (REG_SZ)
                    sb.AppendLine($"{formattedName}=""{EscapeRegFileString(rawValue)}""")
                End If
                sb.AppendLine()

                ' Spara som UTF-16 LE med BOM (Regedits standardformat för v5.00 så att å, ä, ö bevaras korrekt)
                File.WriteAllText(sfd.FileName, sb.ToString(), New UnicodeEncoding(False, True))

                MessageBox.Show($"Registry entry '{selectedProgram.Name}' was backed up to:{Environment.NewLine}{sfd.FileName}", "Backup Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show($"Could not save .reg backup file: {ex.Message}", "Backup Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    ' Escapar backslash och citattecken enligt .reg-filsformatet
    Private Function EscapeRegFileString(value As String) As String
        If String.IsNullOrEmpty(value) Then Return ""
        Return value.Replace("\", "\\").Replace("""", "\""")
    End Function

    Private Sub OpenSourceToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles OpenSourceToolStripMenuItem.Click
        ' Öppnar själva källplatsen (Regedit på rätt nyckel, Startup-mappen med genvägen markerad, eller Schemaläggaren)
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Try
            If selectedProgram.IsStoredInRegistry Then
                ' Hämta Regedits exakta språkanpassade rot-namn direkt från regedit.exe (strängresurs 19 = "Dator" på svenska, "Computer" på engelska)
                ' så att vi aldrig fastnar på ett gammalt/felaktigt prefix i LastKey
                Dim rootPrefix As String = GetRegeditRootName()
                Const regeditKeyPath As String = "Software\Microsoft\Windows\CurrentVersion\Applets\Regedit"
                Using regeditKey As RegistryKey = Registry.CurrentUser.CreateSubKey(regeditKeyPath)
                    regeditKey.SetValue("LastKey", rootPrefix & "\" & selectedProgram.PhysicalLocation, RegistryValueKind.String)
                End Using

                Process.Start(New ProcessStartInfo("regedit.exe", "-m") With {.UseShellExecute = True})
            ElseIf selectedProgram.IsScheduledTask Then
                ' Öppna Windows Schemaläggare
                Process.Start(New ProcessStartInfo("taskschd.msc") With {.UseShellExecute = True})
            Else
                ' Öppna Startup-mappen med själva .lnk-/skriptfilen markerad
                Dim sourceFile As String = selectedProgram.PhysicalLocation
                If Not String.IsNullOrEmpty(sourceFile) AndAlso File.Exists(sourceFile) Then
                    Process.Start("explorer.exe", $"/select,""{sourceFile}""")
                Else
                    Dim sourceDir As String = If(Not String.IsNullOrEmpty(sourceFile), Path.GetDirectoryName(sourceFile), "")
                    If Not String.IsNullOrEmpty(sourceDir) AndAlso Directory.Exists(sourceDir) Then
                        Process.Start("explorer.exe", $"""{sourceDir}""")
                    Else
                        MessageBox.Show($"Could not find the startup folder for '{selectedProgram.Name}'.", "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                End If
            End If
        Catch ex As Exception
            MessageBox.Show($"Could not open source location: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OpenFilesFolderToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles OpenFilesFolderToolStripMenuItem.Click
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim resolvedPath As String = ExtractExecutablePath(selectedProgram.Path)

        ' Om det är en Microsoft Store-app vars Path är själva paketmappen, öppna mappen direkt
        If selectedProgram.IsStoreApp AndAlso Not String.IsNullOrEmpty(selectedProgram.Path) AndAlso Directory.Exists(selectedProgram.Path) Then
            Try
                Process.Start("explorer.exe", $"""{selectedProgram.Path}""")
            Catch ex As Exception
                MessageBox.Show($"Could not open folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
            Return
        End If

        ' Följ .lnk-genvägar till målfilen så att "Open file folder" öppnar själva programmets mapp (inte Startup-mappen)
        Dim targetPath As String = If(Not String.IsNullOrEmpty(resolvedPath), ResolveShortcutTarget(resolvedPath), "")

        ' Öppna Utforskaren med filen markerad om den finns, annars öppna mappen om den finns
        If Not String.IsNullOrEmpty(targetPath) AndAlso File.Exists(targetPath) Then
            Try
                Process.Start("explorer.exe", $"/select,""{targetPath}""")
            Catch ex As Exception
                MessageBox.Show($"Could not open folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
            Return
        End If

        Dim folderPath As String = If(Not String.IsNullOrEmpty(targetPath), Path.GetDirectoryName(targetPath), "")
        If Not String.IsNullOrEmpty(folderPath) AndAlso Directory.Exists(folderPath) Then
            Try
                Process.Start("explorer.exe", $"""{folderPath}""")
            Catch ex As Exception
                MessageBox.Show($"Could not open folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        Else
            MessageBox.Show($"Could not find the file or folder for '{selectedProgram.Name}'.", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    Private Sub btnCopyText_Click(sender As Object, e As EventArgs)

        ' Kontrollera om ett objekt är valt i ListView
        If lvwStartupItems.SelectedItems.Count > 0 Then
            ' Hämta det motsvarande StartupProgram-objektet direkt från radens Tag
            Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()

            If selectedProgram IsNot Nothing Then
                ' Klipp vid eventuellt null-tecken (vbNullChar) eftersom Windows urklipp annars klipper av all text efter första null-tecknet
                Dim safePath As String = SanitizeRegistryString(selectedProgram.Path)

                Try
                    ' Lägger in i copy här:
                    Clipboard.SetText("#: " & selectedProgram.ID & vbCrLf &
                                      "Name: " & selectedProgram.Name & vbCrLf &
                                      "Publisher: " & selectedProgram.Company & vbCrLf &
                                      "Location: " & selectedProgram.ShortcutLocation & vbCrLf &
                                      "Location Enabled: " & selectedProgram.ShortcutLocationWhenEnabled & vbCrLf &
                                      "Location Disabled: " & selectedProgram.ShortcutLocationWhenDisabled & vbCrLf &
                                      "Is Enabled: " & selectedProgram.IsEnabled & vbCrLf &
                                      "Is in registry: " & selectedProgram.IsStoredInRegistry & vbCrLf &
                                      "Source: " & selectedProgram.PhysicalLocation & vbCrLf &
                                      "Source Enabled: " & selectedProgram.PhysicalLocationWhenEnabled & vbCrLf &
                                      "Source Disabled: " & selectedProgram.PhysicalLocationWhenDisabled & vbCrLf &
                                      "Command Line: " & safePath & vbCrLf &
                                      "END"
                                      )
                Catch ex As Exception
                    ' Windows urklipp kan ibland vara låst av ett annat program
                    MessageBox.Show($"Could not copy text to clipboard: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End If

    End Sub

    Private Sub RefreshListToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles RefreshListToolStripMenuItem.Click
        btnRefresh_Click(sender, e) ' Kör Button Refresh-metoden
    End Sub

    Private Sub SearchOnlineToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles SearchOnlineToolStripMenuItem.Click
        ' Öppnar en webbsökning på programnamnet + den körbara filens namn (t.ex. "start Starter.exe") i standardwebbläsaren
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim programName As String = If(selectedProgram.Name, "").Trim()
        Dim exeFileName As String = ""

        ' Försök plocka ut filnamnet på själva programfilen (och följ .lnk-genvägar till målfilen)
        Dim resolvedPath As String = ExtractExecutablePath(selectedProgram.Path)
        If Not String.IsNullOrEmpty(resolvedPath) Then
            Dim targetPath As String = ResolveShortcutTarget(resolvedPath)
            Dim candidateName As String = Path.GetFileName(targetPath)
            If Not String.IsNullOrEmpty(candidateName) AndAlso Not Directory.Exists(targetPath) Then
                exeFileName = candidateName
            End If
        End If

        ' Kombinera programnamn och filnamn utan att dubblera om filnamnet redan ingår i programnamnet
        Dim searchText As String
        If String.IsNullOrEmpty(exeFileName) Then
            searchText = programName
        ElseIf String.IsNullOrEmpty(programName) Then
            searchText = exeFileName
        ElseIf programName.IndexOf(exeFileName, StringComparison.OrdinalIgnoreCase) >= 0 Then
            searchText = programName
        Else
            searchText = $"{programName} {exeFileName}"
        End If

        If String.IsNullOrWhiteSpace(searchText) Then Return

        Try
            Dim query As String = Uri.EscapeDataString(searchText)
            Dim searchUrl As String = $"https://www.google.com/search?q={query}"
            Process.Start(New ProcessStartInfo(searchUrl) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show($"Could not open web browser: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub CheckVirusTotalToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles CheckVirusTotalToolStripMenuItem.Click
        ' Beräknar målfilens SHA-256-hash lokalt (utan att ladda upp filen) och öppnar uppslagssidan på VirusTotal
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim resolvedPath As String = ExtractExecutablePath(selectedProgram.Path)
        Dim targetPath As String = If(Not String.IsNullOrEmpty(resolvedPath), ResolveShortcutTarget(resolvedPath), "")

        If String.IsNullOrEmpty(targetPath) OrElse Not File.Exists(targetPath) Then
            MessageBox.Show($"Could not find a file to check for '{selectedProgram.Name}'.", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Try
            Dim sha256Hex As String
            Using sha As SHA256 = SHA256.Create()
                Using fs As FileStream = File.OpenRead(targetPath)
                    Dim hashBytes As Byte() = sha.ComputeHash(fs)
                    sha256Hex = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant()
                End Using
            End Using

            Dim vtUrl As String = $"https://www.virustotal.com/gui/file/{sha256Hex}"
            Process.Start(New ProcessStartInfo(vtUrl) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show($"Could not check file on VirusTotal: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub FilePropertiesToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles FilePropertiesToolStripMenuItem.Click
        ' Öppnar Windows vanliga Egenskaper-ruta för filen (eller mappen om det är en Store-app utan direkt exe)
        Dim selectedProgram As StartupProgram = GetSelectedStartupProgram()
        If selectedProgram Is Nothing Then Return

        Dim targetPath As String = ExtractExecutablePath(selectedProgram.Path)
        If String.IsNullOrEmpty(targetPath) OrElse Not File.Exists(targetPath) Then
            If Not String.IsNullOrEmpty(selectedProgram.Path) AndAlso Directory.Exists(selectedProgram.Path) Then
                targetPath = selectedProgram.Path
            Else
                MessageBox.Show($"Could not find the file for '{selectedProgram.Name}'.", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        End If

        Try
            Dim info As New SHELLEXECUTEINFO() With {
                .cbSize = Marshal.SizeOf(GetType(SHELLEXECUTEINFO)),
                .fMask = SEE_MASK_INVOKEIDLIST,
                .hwnd = Me.Handle,
                .lpVerb = "properties",
                .lpFile = targetPath,
                .nShow = SW_SHOW
            }
            If Not ShellExecuteEx(info) Then
                MessageBox.Show($"Could not open file properties for '{targetPath}'.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            MessageBox.Show($"Could not open file properties: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    'slut HANTERAR HÖGERKLICKSMENYN I ListView:





    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR REGISTER OCH AUTOSTARTMAPPAR (SPARA, FLYTTA OCH TOLKA):
    '--------------------------------------------------------------------------

    ' Klipper en registersträng vid första null-tecknet (vbNullChar).
    ' I Windows-registret avslutas REG_SZ/REG_EXPAND_SZ av ett null-tecken; eventuella byte efter
    ' det är skräpdata från programmet som skapade nyckeln och syns som konstiga tecken om man bara gör Replace.
    Private Function SanitizeRegistryString(rawValue As Object) As String
        Dim text As String = If(rawValue?.ToString(), "")
        Dim nullIndex As Integer = text.IndexOf(vbNullChar)
        If nullIndex >= 0 Then
            text = text.Substring(0, nullIndex)
        End If
        Return text
    End Function

    ' Bestämmer rätt RegistryView (32/64-bit) och tar bort WOW6432Node\ ur undersökvägen när Registry32 används
    Private Sub GetRegistryViewAndSubPath(hive As RegistryHive, subPath As String, ByRef view As RegistryView, ByRef cleanSubPath As String)
        If hive = RegistryHive.CurrentUser Then
            view = RegistryView.Default
            cleanSubPath = subPath
            Return
        End If

        Dim wowIndex As Integer = subPath.IndexOf("WOW6432Node\", StringComparison.OrdinalIgnoreCase)
        If wowIndex >= 0 Then
            view = RegistryView.Registry32
            cleanSubPath = subPath.Remove(wowIndex, "WOW6432Node\".Length)
        Else
            view = If(Environment.Is64BitOperatingSystem, RegistryView.Registry64, RegistryView.Registry32)
            cleanSubPath = subPath
        End If
    End Sub

    ' Delar upp en fullständig registersökväg (t.ex. HKEY_LOCAL_MACHINE\Software\...) i hive, view och undersökväg
    Private Function TryParseFullRegistryPath(fullPath As String, ByRef hive As RegistryHive, ByRef view As RegistryView, ByRef subKeyPath As String) As Boolean
        If String.IsNullOrWhiteSpace(fullPath) Then Return False

        Const hkcuPrefix As String = "HKEY_CURRENT_USER\"
        Const hklmPrefix As String = "HKEY_LOCAL_MACHINE\"
        Dim rawSubPath As String

        If fullPath.StartsWith(hkcuPrefix, StringComparison.OrdinalIgnoreCase) Then
            hive = RegistryHive.CurrentUser
            rawSubPath = fullPath.Substring(hkcuPrefix.Length)
        ElseIf fullPath.StartsWith(hklmPrefix, StringComparison.OrdinalIgnoreCase) Then
            hive = RegistryHive.LocalMachine
            rawSubPath = fullPath.Substring(hklmPrefix.Length)
        Else
            Return False
        End If

        GetRegistryViewAndSubPath(hive, rawSubPath, view, subKeyPath)
        Return True
    End Function

    ' Flyttar ett enskilt registervärde mellan två nycklar (skriver till destinationen först och raderar källan sist)
    Private Function MoveRegistryKey(sourcePath As String, destinationPath As String, valueName As String) As Boolean
        Try
            Dim srcHive As RegistryHive, srcView As RegistryView, srcSubPath As String = ""
            Dim dstHive As RegistryHive, dstView As RegistryView, dstSubPath As String = ""

            If Not TryParseFullRegistryPath(sourcePath, srcHive, srcView, srcSubPath) Then
                MessageBox.Show($"Invalid source registry path: {sourcePath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            If Not TryParseFullRegistryPath(destinationPath, dstHive, dstView, dstSubPath) Then
                MessageBox.Show($"Invalid destination registry path: {destinationPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            Dim rawValue As Object = Nothing
            Dim valueKind As RegistryValueKind = RegistryValueKind.String

            ' 1. Läs råvärde och datatyp (t.ex. REG_EXPAND_SZ) från källnyckeln utan att expandera miljövariabler
            Using srcBase As RegistryKey = RegistryKey.OpenBaseKey(srcHive, srcView)
                Using srcKey As RegistryKey = srcBase.OpenSubKey(srcSubPath, False)
                    If srcKey Is Nothing Then
                        MessageBox.Show($"Source registry key not found: {sourcePath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return False
                    End If

                    rawValue = srcKey.GetValue(valueName, Nothing, RegistryValueOptions.DoNotExpandEnvironmentNames)
                    If rawValue Is Nothing Then
                        MessageBox.Show($"Registry value '{valueName}' not found in '{sourcePath}'.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return False
                    End If

                    valueKind = srcKey.GetValueKind(valueName)
                End Using
            End Using

            ' 2. Skriv värdet till destinationsnyckeln först (skapa nyckeln om den inte finns)
            Using dstBase As RegistryKey = RegistryKey.OpenBaseKey(dstHive, dstView)
                Using dstKey As RegistryKey = dstBase.CreateSubKey(dstSubPath)
                    dstKey.SetValue(valueName, rawValue, valueKind)
                End Using
            End Using

            ' 3. Ta bort själva värdet (inte undernyckeln) från källnyckeln först när skrivningen lyckats
            Using srcBaseWrite As RegistryKey = RegistryKey.OpenBaseKey(srcHive, srcView)
                Using srcKeyWrite As RegistryKey = srcBaseWrite.OpenSubKey(srcSubPath, True)
                    srcKeyWrite.DeleteValue(valueName, False)
                End Using
            End Using

            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            ' Hantera eventuella fel
            MessageBox.Show("An error occurred while moving the registry value: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' Flyttar en fil mellan aktiv och inaktiverad autostartmapp
    Private Function MoveStartupFile(sourceFile As String, destinationFile As String) As Boolean
        Try
            If Not File.Exists(sourceFile) Then
                MessageBox.Show($"Source file not found: {sourceFile}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            Dim destinationFolder As String = Path.GetDirectoryName(destinationFile)
            ' Skapa målmappen om den inte redan finns
            If Not String.IsNullOrEmpty(destinationFolder) AndAlso Not Directory.Exists(destinationFolder) Then
                Directory.CreateDirectory(destinationFolder)
            End If

            Dim fileName As String = Path.GetFileName(destinationFile)
            ' Skriv inte över en befintlig fil i tysthet
            If File.Exists(destinationFile) Then
                MessageBox.Show($"A file named '{fileName}' already exists in '{destinationFolder}'.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return False
            End If

            File.Move(sourceFile, destinationFile)
            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show("An error occurred while moving the startup file: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' Sparar ett nytt eller redigerat autostart-objekt till vald registerplats eller autostartmapp
    Private Function SaveStartupItem(programName As String, programLocation As String, shortcutLocation As String, valueKind As RegistryValueKind, Optional ByRef savedFilePath As String = Nothing) As Boolean
        Try
            Dim targetRegistryPath As String = Nothing
            Dim targetFolderPath As String = Nothing

            Select Case shortcutLocation
                Case "Current User\Windows Registry\Run"
                    targetRegistryPath = "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run"
                Case "Current User\Windows Registry\Run Once"
                    targetRegistryPath = "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\RunOnce"
                Case "All Users\Windows Registry\Run (32-bit)"
                    targetRegistryPath = "HKEY_LOCAL_MACHINE\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"
                Case "All Users\Windows Registry\Run Once (32-bit)"
                    targetRegistryPath = "HKEY_LOCAL_MACHINE\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce"
                Case "All Users\Windows Registry\Run (64-bit)"
                    targetRegistryPath = "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run"
                Case "All Users\Windows Registry\Run Once (64-bit)"
                    targetRegistryPath = "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\RunOnce"
                Case "Current User\Startup Folder"
                    targetFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup)
                Case "All Users\Startup Folder"
                    targetFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)
                Case Else
                    MessageBox.Show($"Unknown save location: {shortcutLocation}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return False
            End Select

            ' Spara i Windows-registret
            If targetRegistryPath IsNot Nothing Then
                Dim valueToSave As String = programLocation
                Dim nameToSave As String = programName

                ' Om användaren sparar en .lnk-genväg i registret (t.ex. vid flytt från Startup Folder),
                ' lös upp den till målfilen (och ev. argument) så att registret pekar på själva programmet istället för genvägen
                If programLocation.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(programLocation) Then
                    Dim resolvedCommand As String = ResolveShortcutCommand(programLocation)
                    If String.IsNullOrEmpty(resolvedCommand) Then
                        MessageBox.Show($"Could not resolve the target program for shortcut '{programLocation}'. Please select the executable file manually.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return False
                    End If

                    valueToSave = resolvedCommand
                    If nameToSave.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) Then
                        nameToSave = nameToSave.Substring(0, nameToSave.Length - 4).Trim()
                    End If
                End If

                Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
                If Not TryParseFullRegistryPath(targetRegistryPath, hive, view, subKeyPath) Then
                    MessageBox.Show($"Invalid registry path: {targetRegistryPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return False
                End If

                Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                    Using subKey As RegistryKey = baseKey.CreateSubKey(subKeyPath)
                        subKey.SetValue(nameToSave, valueToSave, valueKind)
                    End Using
                End Using

                Return True
            End If

            ' Spara i en autostartmapp (skapar en .lnk-genväg eller kopierar befintlig genväg/skriptfil)
            If Not Directory.Exists(targetFolderPath) Then
                Directory.CreateDirectory(targetFolderPath)
            End If

            ' Dela upp eventuell kommandorad från registret (t.ex. "C:\Program Files\App\app.exe" --arg) i ren filsökväg utan citattecken och separata argument
            Dim targetExecutablePath As String = ""
            Dim targetArguments As String = ""
            If Not SplitCommandLine(programLocation, targetExecutablePath, targetArguments) Then
                ' Fallback om målfilen inte finns på disken ännu: skala av citattecken runt sökvägen och behåll eventuella argument efteråt
                Dim trimmedCmd As String = programLocation.Trim()
                If trimmedCmd.StartsWith("""", StringComparison.Ordinal) Then
                    Dim closingQuote As Integer = trimmedCmd.IndexOf(""""c, 1)
                    If closingQuote > 1 Then
                        targetExecutablePath = trimmedCmd.Substring(1, closingQuote - 1).Trim()
                        targetArguments = If(closingQuote + 1 < trimmedCmd.Length, trimmedCmd.Substring(closingQuote + 1).Trim(), "")
                    Else
                        targetExecutablePath = trimmedCmd.Trim(""""c).Trim()
                    End If
                Else
                    targetExecutablePath = trimmedCmd.Trim(""""c).Trim()
                End If
            End If

            ' Ersätt tecken som inte är tillåtna i Windows-filnamn (kan förekomma i registernamn men inte i .lnk-filnamn)
            Dim safeFileName As String = programName
            For Each invalidChar As Char In Path.GetInvalidFileNameChars()
                safeFileName = safeFileName.Replace(invalidChar, "_"c)
            Next
            safeFileName = safeFileName.Trim()
            If String.IsNullOrEmpty(safeFileName) Then safeFileName = "StartupItem"

            ' Hämta filändelse säkert utan att kasta undantag om sökvägen innehåller oväntade tecken
            Dim ext As String = ""
            If Not String.IsNullOrEmpty(targetExecutablePath) AndAlso targetExecutablePath.IndexOfAny(Path.GetInvalidPathChars()) = -1 Then
                ext = Path.GetExtension(targetExecutablePath).ToLowerInvariant()
            End If

            If String.IsNullOrEmpty(targetArguments) AndAlso File.Exists(targetExecutablePath) AndAlso (ext = ".lnk" OrElse ext = ".bat" OrElse ext = ".cmd" OrElse ext = ".vbs" OrElse ext = ".ps1") Then
                Dim targetFileName As String = If(safeFileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase), safeFileName, safeFileName & ext)
                Dim targetFile As String = Path.Combine(targetFolderPath, targetFileName)

                If Not String.Equals(targetExecutablePath, targetFile, StringComparison.OrdinalIgnoreCase) Then
                    File.Copy(targetExecutablePath, targetFile, True)
                End If
                savedFilePath = targetFile
                Return True
            Else
                Dim shortcutFileName As String = If(safeFileName.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase), safeFileName, safeFileName & ".lnk")
                Dim shortcutFile As String = Path.Combine(targetFolderPath, shortcutFileName)

                ' Skapa genvägen via WScript.Shell och CallByName så att koden fungerar med Option Strict On utan extra COM-referens
                Dim shellType As Type = Type.GetTypeFromProgID("WScript.Shell")
                Dim shell As Object = Nothing
                Dim shortcut As Object = Nothing
                Try
                    shell = Activator.CreateInstance(shellType)
                    shortcut = CallByName(shell, "CreateShortcut", CallType.Method, shortcutFile)
                    ' Använd CallType.Let (DISPATCH_PROPERTYPUT) för strängegenskaper på COM-objekt; CallType.Set ger DISP_E_MEMBERNOTFOUND
                    CallByName(shortcut, "TargetPath", CallType.Let, targetExecutablePath)
                    If Not String.IsNullOrEmpty(targetArguments) Then
                        CallByName(shortcut, "Arguments", CallType.Let, targetArguments)
                    End If
                    If File.Exists(targetExecutablePath) Then
                        CallByName(shortcut, "WorkingDirectory", CallType.Let, Path.GetDirectoryName(targetExecutablePath))
                    End If
                    CallByName(shortcut, "Save", CallType.Method)
                Finally
                    If shortcut IsNot Nothing Then Marshal.FinalReleaseComObject(shortcut)
                    If shell IsNot Nothing Then Marshal.FinalReleaseComObject(shell)
                End Try

                savedFilePath = shortcutFile
                Return True
            End If
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show("An error occurred while saving the startup item: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function


    ' Skalar om knappikonerna och vänsterpaddingen proportionerligt på skärmar med lägre DPI (t.ex. 100-150%)
    ' På 4K med 175% skalning (där knapparna är ca 96 px höga) görs ingen ändring alls
    Private Sub ScaleToolbarButtonsForDpi()
        Const designButtonHeight As Double = 96.0
        If btnAdd.Height >= 90 Then Return

        Dim scale As Double = btnAdd.Height / designButtonHeight
        Dim scaledLeftPadding As Integer = Math.Max(6, CInt(Math.Round(18.0 * scale)))
        Dim toolbarButtons As Button() = {btnAdd, btnEdit, btnDelete, btnRefresh}

        For Each btn As Button In toolbarButtons
            btn.Padding = New Padding(scaledLeftPadding, 0, 0, 0)

            If btn.Image IsNot Nothing Then
                Dim orig As Image = btn.Image
                Dim newW As Integer = Math.Max(16, CInt(Math.Round(orig.Width * scale)))
                Dim newH As Integer = Math.Max(16, CInt(Math.Round(orig.Height * scale)))

                Dim scaledBmp As New Bitmap(newW, newH)
                Using g As Graphics = Graphics.FromImage(scaledBmp)
                    g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                    g.SmoothingMode = Drawing2D.SmoothingMode.HighQuality
                    g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                    g.DrawImage(orig, 0, 0, newW, newH)
                End Using

                btn.Image = scaledBmp
            End If
        Next
    End Sub

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR ATT SPARA OCH ÅTERSTÄLLA FÖNSTERSTORLEK OCH POSITION:
    '--------------------------------------------------------------------------

    ' Returnerar mappen för programmets inställningsfiler i användarens AppData\Roaming (bevaras även vid versionsuppdateringar)
    Private Function GetSettingsDirectory() As String
        Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StartupManager")
    End Function

    ' Flyttar automatiskt eventuella befintliga inställningsfiler från gamla AppData\Local\StartupManager till AppData\Roaming\StartupManager
    Private Sub MigrateSettingsFromLocalToRoaming()
        Try
            Dim localDir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StartupManager")
            If Not Directory.Exists(localDir) Then Return

            Dim roamingDir As String = GetSettingsDirectory()
            Dim configFiles As String() = {"window.cfg", "columns.cfg", "options.cfg", "notes.cfg", "seen.cfg"}

            For Each fileName As String In configFiles
                Dim oldFile As String = Path.Combine(localDir, fileName)
                Dim newFile As String = Path.Combine(roamingDir, fileName)

                ' Flytta endast om filen finns i Local och inte redan finns i Roaming (skriver aldrig över nyare Roaming-filer)
                If File.Exists(oldFile) AndAlso Not File.Exists(newFile) Then
                    Try
                        If Not Directory.Exists(roamingDir) Then
                            Directory.CreateDirectory(roamingDir)
                        End If
                        File.Move(oldFile, newFile)
                    Catch
                        ' Ignorera enskilda filfel så att programmet alltid kan starta
                    End Try
                End If
            Next

            ' Ta bort den gamla Local-mappen om den nu är helt tom
            If Directory.GetFileSystemEntries(localDir).Length = 0 Then
                Directory.Delete(localDir)
            End If
        Catch
            ' Ignorera migreringsfel så att uppstarten aldrig avbryts
        End Try
    End Sub

    ' Returnerar sökvägen till inställningsfilen i användarens AppData\Roaming (bevaras även vid versionsuppdateringar)
    Private Function GetWindowSettingsFilePath() As String
        Return Path.Combine(GetSettingsDirectory(), "window.cfg")
    End Function

    ' Sparar fönstrets storlek, position och fönsterläge (Normal/Maximized)
    Private Sub SaveWindowSettings()
        Try
            Dim settingsPath As String = GetWindowSettingsFilePath()
            Dim settingsDir As String = Path.GetDirectoryName(settingsPath)
            If Not Directory.Exists(settingsDir) Then
                Directory.CreateDirectory(settingsDir)
            End If

            ' Använd RestoreBounds om fönstret är maximerat eller minimerat så att normalläget sparas
            Dim boundsToSave As Rectangle = If(Me.WindowState = FormWindowState.Normal, Me.Bounds, Me.RestoreBounds)
            ' Spara aldrig som minimerat (öppna i så fall som Normal nästa gång)
            Dim stateToSave As FormWindowState = If(Me.WindowState = FormWindowState.Maximized, FormWindowState.Maximized, FormWindowState.Normal)

            Dim lines As String() = {
                $"X={boundsToSave.X}",
                $"Y={boundsToSave.Y}",
                $"Width={boundsToSave.Width}",
                $"Height={boundsToSave.Height}",
                $"State={CInt(stateToSave)}"
            }
            File.WriteAllLines(settingsPath, lines)
        Catch
            ' Ignorera fel vid sparning av fönsterinställningar så att programmet alltid kan stängas
        End Try
    End Sub

    ' Läser in och validerar sparad fönsterstorlek/position; returnerar False om värdena är ogiltiga eller utanför alla skärmar
    Private Function TryRestoreWindowSettings() As Boolean
        Try
            Dim settingsPath As String = GetWindowSettingsFilePath()
            If Not File.Exists(settingsPath) Then Return False

            Dim x As Integer = 0, y As Integer = 0, w As Integer = 0, h As Integer = 0, stateInt As Integer = 0
            Dim hasX As Boolean = False, hasY As Boolean = False, hasW As Boolean = False, hasH As Boolean = False, hasState As Boolean = False

            For Each line As String In File.ReadAllLines(settingsPath)
                Dim parts As String() = line.Split(New Char() {"="c}, 2)
                If parts.Length <> 2 Then Continue For

                Dim key As String = parts(0).Trim()
                Dim val As String = parts(1).Trim()
                Select Case key
                    Case "X" : hasX = Integer.TryParse(val, x)
                    Case "Y" : hasY = Integer.TryParse(val, y)
                    Case "Width" : hasW = Integer.TryParse(val, w)
                    Case "Height" : hasH = Integer.TryParse(val, h)
                    Case "State" : hasState = Integer.TryParse(val, stateInt)
                End Select
            Next

            If Not (hasX AndAlso hasY AndAlso hasW AndAlso hasH AndAlso hasState) Then Return False

            ' Kontrollera rimlig minimistorlek och att fönsterläget är Normal eller Maximized
            Const minWidth As Integer = 400
            Const minHeight As Integer = 300
            If w < minWidth OrElse h < minHeight Then Return False

            Dim savedState As FormWindowState = CType(stateInt, FormWindowState)
            If savedState <> FormWindowState.Normal AndAlso savedState <> FormWindowState.Maximized Then
                Return False
            End If

            Dim savedBounds As New Rectangle(x, y, w, h)

            ' Kontrollera att fönstret (inkl. namnlisten) är synligt på minst en ansluten skärm
            Dim isVisibleOnAnyScreen As Boolean = False
            For Each scr As Screen In Screen.AllScreens
                Dim wa As Rectangle = scr.WorkingArea
                Dim overlap As Rectangle = Rectangle.Intersect(wa, savedBounds)
                Dim titleBarVisible As Boolean = savedBounds.Top >= wa.Top - 10 AndAlso savedBounds.Top <= wa.Bottom - 40
                If overlap.Width >= 100 AndAlso overlap.Height >= 50 AndAlso titleBarVisible Then
                    isVisibleOnAnyScreen = True
                    Exit For
                End If
            Next

            If Not isVisibleOnAnyScreen Then Return False

            Me.StartPosition = FormStartPosition.Manual
            Me.Bounds = savedBounds
            Me.WindowState = savedState
            Return True
        Catch
            Return False
        End Try
    End Function

    ' Initierar standardbredder och standardsynlighet för alla kolumner (de 3 extra kolumnerna är dolda som standard)
    Private Sub InitializeDefaultColumnMetadata()
        Dim colCount As Integer = lvwStartupItems.Columns.Count
        defaultColumnWidths = New Integer(colCount - 1) {}
        defaultColumnVisible = New Boolean(colCount - 1) {}
        lastVisibleColumnWidths = New Integer(colCount - 1) {}
        columnVisible = New Boolean(colCount - 1) {}

        ' Standardbredder när en kolumn är synlig (för dolda kolumner som har Width = 0 i designern)
        Dim fallbackWidths As New Dictionary(Of Integer, Integer) From {
            {7, 260},  ' Description
            {8, 140},  ' File Version
            {9, 150},  ' Modified
            {10, 220}, ' Digital Signature
            {11, 95},  ' Status
            {12, 240}  ' Notes
        }

        For i As Integer = 0 To colCount - 1
            Dim w As Integer = lvwStartupItems.Columns(i).Width
            If w > 0 Then
                defaultColumnWidths(i) = w
                defaultColumnVisible(i) = True
                lastVisibleColumnWidths(i) = w
                columnVisible(i) = True
            Else
                Dim defW As Integer = If(fallbackWidths.ContainsKey(i), fallbackWidths(i), 160)
                defaultColumnWidths(i) = defW
                defaultColumnVisible(i) = False
                lastVisibleColumnWidths(i) = defW
                columnVisible(i) = False
            End If
        Next

        ' Initiera logisk kolumnordning enligt standardordningen
        logicalColumnOrder = New List(Of Integer)(defaultColumnOrder)
    End Sub

    ' Applicerar DisplayIndex så att alla dolda kolumner (Width=0) alltid ligger FÖRST (X=0) och aldrig stör högerkanterna mellan synliga kolumner
    Private Sub ApplyColumnDisplayOrder()
        If logicalColumnOrder Is Nothing OrElse logicalColumnOrder.Count <> lvwStartupItems.Columns.Count Then Return

        Dim physicalOrder As New List(Of Integer)(lvwStartupItems.Columns.Count)
        ' 1. Alla dolda kolumner först (X = 0, har ingen synlig kolumn till vänster om sig)
        For Each colIdx As Integer In logicalColumnOrder
            If Not columnVisible(colIdx) Then physicalOrder.Add(colIdx)
        Next
        ' 2. Alla synliga kolumner därefter i användarens logiska ordning
        For Each colIdx As Integer In logicalColumnOrder
            If columnVisible(colIdx) Then physicalOrder.Add(colIdx)
        Next

        isUpdatingColumns = True
        lvwStartupItems.BeginUpdate()
        Try
            For pos As Integer = 0 To physicalOrder.Count - 1
                lvwStartupItems.Columns(physicalOrder(pos)).DisplayIndex = pos
            Next
        Finally
            lvwStartupItems.EndUpdate()
            isUpdatingColumns = False
        End Try
    End Sub

    ' Bygger och visar högerklicksmenyn för kolumnrubrikerna (välj synliga kolumner + Reset columns)
    Private Sub ShowColumnHeaderMenu(screenPoint As Point)
        If contextMenuColumns Is Nothing OrElse columnVisible Is Nothing Then Return

        contextMenuColumns.Items.Clear()

        ' Visa kolumnerna i användarens logiska ordning (så att dolda kolumner inte hoppar upp överst i menyn)
        For Each colIndex As Integer In logicalColumnOrder
            ' Ta bort ev. sorteringspil ur rubriktexten så menyn alltid visar rena kolumnnamn
            Dim cleanText As String = lvwStartupItems.Columns(colIndex).Text.Replace(" ▲", "").Replace(" ▼", "")
            Dim menuItem As New ToolStripMenuItem(cleanText) With {
                .Checked = columnVisible(colIndex),
                .Tag = colIndex
            }

            ' Lås Enabled (0) och Name (2) så att användaren inte av misstag kan gömma hela listan
            If colIndex = 0 OrElse colIndex = 2 Then
                menuItem.Enabled = False
            Else
                AddHandler menuItem.Click, AddressOf ColumnToggleMenuItem_Click
            End If

            contextMenuColumns.Items.Add(menuItem)
        Next

        contextMenuColumns.Items.Add(New ToolStripSeparator())

        Dim resetItem As New ToolStripMenuItem("Reset columns")
        AddHandler resetItem.Click, AddressOf ResetColumnsMenuItem_Click
        contextMenuColumns.Items.Add(resetItem)

        contextMenuColumns.Show(screenPoint)
    End Sub

    ' Växlar synlighet för vald kolumn i kolumnmenyn (sparar bredden och håller dolda kolumner längst till vänster)
    Private Sub ColumnToggleMenuItem_Click(sender As Object, e As EventArgs)
        Dim menuItem As ToolStripMenuItem = TryCast(sender, ToolStripMenuItem)
        If menuItem Is Nothing OrElse menuItem.Tag Is Nothing Then Return

        Dim colIndex As Integer = CInt(menuItem.Tag)
        If colIndex < 0 OrElse colIndex >= lvwStartupItems.Columns.Count Then Return
        If colIndex = 0 OrElse colIndex = 2 Then Return

        isUpdatingColumns = True
        Try
            If columnVisible(colIndex) Then
                Dim curWidth As Integer = lvwStartupItems.Columns(colIndex).Width
                If curWidth >= 20 Then lastVisibleColumnWidths(colIndex) = curWidth
                columnVisible(colIndex) = False
                lvwStartupItems.Columns(colIndex).Width = 0
            Else
                columnVisible(colIndex) = True
                lvwStartupItems.Columns(colIndex).Width = Math.Max(20, lastVisibleColumnWidths(colIndex))
            End If
        Finally
            isUpdatingColumns = False
        End Try

        ' Uppdatera DisplayIndex så att dolda kolumner alltid ligger först och synliga hamnar på sin logiska plats
        ApplyColumnDisplayOrder()
        lvwStartupItems.Invalidate()

        ' Om användaren precis slog på kolumnen "Digital Signature", starta bakgrundsverifieringen direkt
        If colIndex = DigitalSignatureColumnIndex AndAlso columnVisible(DigitalSignatureColumnIndex) Then
            StartBackgroundSignatureVerification()
        End If
    End Sub

    ' Återställer alla kolumner till standardbredd, standardordning och standardsynlighet
    Private Sub ResetColumnsMenuItem_Click(sender As Object, e As EventArgs)
        ResetColumnSettingsToDefault()
    End Sub

    ' Anpassar bredden på en kolumn vid dubbelklick på dess avdelare: max(rubrik + pil, bredaste text + ev. ikon) + marginal
    Friend Sub AutoSizeColumnToContent(colIndex As Integer)
        If colIndex < 0 OrElse colIndex >= lvwStartupItems.Columns.Count Then Return
        If columnVisible IsNot Nothing AndAlso Not columnVisible(colIndex) Then Return

        Dim col As ColumnHeader = lvwStartupItems.Columns(colIndex)
        Dim cleanHeader As String = col.Text.Replace(" ▲", "").Replace(" ▼", "")

        Dim bestWidth As Integer
        Using g As Graphics = lvwStartupItems.CreateGraphics()
            ' Mät kolumnrubriken inkl. plats för eventuell sorteringspil och marginal
            Dim headerWidth As Integer = TextRenderer.MeasureText(g, cleanHeader & " ▲", lvwStartupItems.Font).Width + 18
            bestWidth = headerWidth

            If colIndex = 0 Then
                ' Kolumn 0 ("Enabled") har bara centrerad kryssruta
                Dim glyphWidth As Integer = CheckBoxRenderer.GetGlyphSize(g, VisualStyles.CheckBoxState.CheckedNormal).Width + 20
                bestWidth = Math.Max(bestWidth, glyphWidth)
            Else
                ' För kolumn 2 ("Name") räknar vi med vänsterpadding + ikonbredd + avstånd innan texten
                Dim extraLeftWidth As Integer = 0
                If colIndex = 2 Then
                    Dim rowHeight As Integer = If(lvwStartupItems.Items.Count > 0, lvwStartupItems.Items(0).Bounds.Height, 22)
                    Dim iconSize As Integer = Math.Max(16, rowHeight - 2)
                    extraLeftWidth = 4 + iconSize + 6
                End If

                For Each item As ListViewItem In lvwStartupItems.Items
                    If item.SubItems.Count <= colIndex Then Continue For
                    Dim cellText As String = item.SubItems(colIndex).Text
                    If String.IsNullOrEmpty(cellText) Then Continue For

                    Dim cellWidth As Integer = TextRenderer.MeasureText(g, cellText, item.SubItems(colIndex).Font).Width + extraLeftWidth + 14
                    If cellWidth > bestWidth Then bestWidth = cellWidth
                Next
            End If
        End Using

        ' Begränsa bredden till rimligt intervall så att en extremt lång kommandorad inte spränger fönstret
        Dim maxAllowed As Integer = Math.Max(600, lvwStartupItems.ClientSize.Width - 40)
        bestWidth = Math.Max(36, Math.Min(bestWidth, maxAllowed))

        isUpdatingColumns = True
        Try
            col.Width = bestWidth
            If lastVisibleColumnWidths IsNot Nothing AndAlso colIndex < lastVisibleColumnWidths.Length Then
                lastVisibleColumnWidths(colIndex) = bestWidth
            End If
        Finally
            isUpdatingColumns = False
            lvwStartupItems.Invalidate()
        End Try
    End Sub

    ' Förhindrar att användaren råkar dra upp en dold kolumn (Width = 0) med musen
    Private Sub lvwStartupItems_ColumnWidthChanging(sender As Object, e As ColumnWidthChangingEventArgs) Handles lvwStartupItems.ColumnWidthChanging
        If Not isUpdatingColumns AndAlso columnVisible IsNot Nothing AndAlso e.ColumnIndex >= 0 AndAlso e.ColumnIndex < columnVisible.Length Then
            If Not columnVisible(e.ColumnIndex) Then
                e.NewWidth = 0
                e.Cancel = True
            End If
        End If
    End Sub

    ' Hindrar synliga kolumner från att släppas framför de dolda kolumnerna och synkar logicalColumnOrder efter kolumnflytt
    Private Sub lvwStartupItems_ColumnReordered(sender As Object, e As ColumnReorderedEventArgs) Handles lvwStartupItems.ColumnReordered
        If isUpdatingColumns OrElse columnVisible Is Nothing Then Return

        Dim colIdx As Integer = e.Header.Index
        If Not columnVisible(colIdx) Then
            e.Cancel = True
            Return
        End If

        Dim hiddenCount As Integer = Enumerable.Count(columnVisible, Function(v) Not v)
        If e.NewDisplayIndex < hiddenCount Then
            ' Släppte användaren allra längst till vänster, placera kolumnen som första synliga kolumn (efter de dolda)
            e.Cancel = True
            Me.BeginInvoke(New Action(Sub()
                                          logicalColumnOrder.Remove(colIdx)
                                          logicalColumnOrder.Insert(0, colIdx)
                                          ApplyColumnDisplayOrder()
                                      End Sub))
            Return
        End If

        ' Synka logicalColumnOrder med den nya ordningen bland synliga kolumner när WinForms avslutat flytten
        Me.BeginInvoke(New Action(Sub()
                                      SyncLogicalOrderFromVisibleColumns()
                                  End Sub))
    End Sub

    ' Uppdaterar ordningen på synliga kolumner i logicalColumnOrder utifrån deras aktuella DisplayIndex (behåller dolda på sin plats)
    Private Sub SyncLogicalOrderFromVisibleColumns()
        Dim visibleInDisplayOrder As List(Of Integer) = Enumerable.Range(0, lvwStartupItems.Columns.Count) _
            .Where(Function(idx) columnVisible(idx)) _
            .OrderBy(Function(idx) lvwStartupItems.Columns(idx).DisplayIndex) _
            .ToList()

        Dim visPos As Integer = 0
        For i As Integer = 0 To logicalColumnOrder.Count - 1
            If columnVisible(logicalColumnOrder(i)) AndAlso visPos < visibleInDisplayOrder.Count Then
                logicalColumnOrder(i) = visibleInDisplayOrder(visPos)
                visPos += 1
            End If
        Next
    End Sub

    ' Returnerar sökvägen till filen för kolumninställningar i användarens AppData\Roaming
    Private Function GetColumnSettingsFilePath() As String
        Return Path.Combine(GetSettingsDirectory(), "columns.cfg")
    End Function

    ' Sparar bredd, logisk visningsordning och synlighet för varje kolumn i ListView
    Private Sub SaveColumnSettings()
        Try
            If columnVisible Is Nothing OrElse lastVisibleColumnWidths Is Nothing OrElse logicalColumnOrder Is Nothing Then Return

            Dim settingsPath As String = GetColumnSettingsFilePath()
            Dim settingsDir As String = Path.GetDirectoryName(settingsPath)
            If Not Directory.Exists(settingsDir) Then
                Directory.CreateDirectory(settingsDir)
            End If

            Dim lines As New List(Of String)()
            For i As Integer = 0 To lvwStartupItems.Columns.Count - 1
                Dim col As ColumnHeader = lvwStartupItems.Columns(i)
                Dim widthToSave As Integer = If(columnVisible(i) AndAlso col.Width >= 20, col.Width, lastVisibleColumnWidths(i))
                Dim logicalPos As Integer = logicalColumnOrder.IndexOf(i)
                If logicalPos < 0 Then logicalPos = i
                lines.Add($"Col_{i}={widthToSave},{logicalPos},{columnVisible(i)}")
            Next

            File.WriteAllLines(settingsPath, lines)
        Catch
            ' Ignorera fel vid sparning av kolumninställningar så att programmet alltid kan stängas
        End Try
    End Sub

    ' Läser in och validerar sparade kolumnbredder, logisk ordning och synlighet; returnerar False om något värde är ogiltigt
    Private Function TryRestoreColumnSettings() As Boolean
        Try
            Dim settingsPath As String = GetColumnSettingsFilePath()
            If Not File.Exists(settingsPath) Then Return False

            Dim colCount As Integer = lvwStartupItems.Columns.Count
            Dim widths(colCount - 1) As Integer
            Dim logicalPositions(colCount - 1) As Integer
            Dim visibles(colCount - 1) As Boolean
            Dim hasCol(colCount - 1) As Boolean
            Dim usedPositions As New HashSet(Of Integer)()

            ' Rimliga gränser för kolumnbredd (förhindrar dolda eller trasiga extremvärden)
            Const minColWidth As Integer = 20
            Const maxColWidth As Integer = 3000

            For Each line As String In File.ReadAllLines(settingsPath)
                Dim parts As String() = line.Split(New Char() {"="c}, 2)
                If parts.Length <> 2 Then Continue For

                Dim key As String = parts(0).Trim()
                If Not key.StartsWith("Col_", StringComparison.Ordinal) Then Continue For

                Dim colIndex As Integer
                If Not Integer.TryParse(key.Substring(4), colIndex) Then Continue For
                If colIndex < 0 OrElse colIndex >= colCount Then Return False

                Dim values As String() = parts(1).Split(","c)
                If values.Length <> 3 Then Return False

                Dim width As Integer
                Dim logicalPos As Integer
                Dim isVis As Boolean
                If Not Integer.TryParse(values(0).Trim(), width) OrElse
                   Not Integer.TryParse(values(1).Trim(), logicalPos) OrElse
                   Not Boolean.TryParse(values(2).Trim(), isVis) Then
                    Return False
                End If

                If width < minColWidth OrElse width > maxColWidth Then Return False
                If logicalPos < 0 OrElse logicalPos >= colCount Then Return False
                If hasCol(colIndex) OrElse Not usedPositions.Add(logicalPos) Then Return False

                ' Säkerställ att Enabled (0) och Name (2) alltid förblir synliga
                If colIndex = 0 OrElse colIndex = 2 Then isVis = True

                widths(colIndex) = width
                logicalPositions(colIndex) = logicalPos
                visibles(colIndex) = isVis
                hasCol(colIndex) = True
            Next

            ' Alla kolumner måste finnas med i filen (t.ex. om nya kolumner lagts till återgår vi till default)
            For i As Integer = 0 To colCount - 1
                If Not hasCol(i) Then Return False
            Next

            ' Bygg logicalColumnOrder utifrån sparade positioner
            Dim newLogicalOrder(colCount - 1) As Integer
            For i As Integer = 0 To colCount - 1
                newLogicalOrder(logicalPositions(i)) = i
            Next
            logicalColumnOrder = New List(Of Integer)(newLogicalOrder)

            isUpdatingColumns = True
            lvwStartupItems.BeginUpdate()
            Try
                For i As Integer = 0 To colCount - 1
                    lastVisibleColumnWidths(i) = widths(i)
                    columnVisible(i) = visibles(i)
                    lvwStartupItems.Columns(i).Width = If(visibles(i), widths(i), 0)
                Next
            Finally
                lvwStartupItems.EndUpdate()
                isUpdatingColumns = False
            End Try

            ' Placera alla dolda kolumner först (X=0) och synliga i sin sparade ordning
            ApplyColumnDisplayOrder()
            Return True
        Catch
            Return False
        End Try
    End Function

    ' Återställer alla kolumner till sin ursprungliga bredd, ordning (med Tag mellan # och Name, Notes sist, och dolda först vid X=0) och synlighet
    Private Sub ResetColumnSettingsToDefault()
        If defaultColumnWidths Is Nothing OrElse defaultColumnWidths.Length <> lvwStartupItems.Columns.Count Then Return

        logicalColumnOrder = New List(Of Integer)(defaultColumnOrder)

        isUpdatingColumns = True
        lvwStartupItems.BeginUpdate()
        Try
            For i As Integer = 0 To lvwStartupItems.Columns.Count - 1
                columnVisible(i) = defaultColumnVisible(i)
                lastVisibleColumnWidths(i) = defaultColumnWidths(i)
                lvwStartupItems.Columns(i).Width = If(defaultColumnVisible(i), defaultColumnWidths(i), 0)
            Next
        Finally
            lvwStartupItems.EndUpdate()
            isUpdatingColumns = False
        End Try

        ApplyColumnDisplayOrder()
        lvwStartupItems.Invalidate()
    End Sub

    ' Returnerar sökvägen till filen för sparade kryssrutval i användarens AppData\Roaming
    Private Function GetOptionSettingsFilePath() As String
        Return Path.Combine(GetSettingsDirectory(), "options.cfg")
    End Function

    ' Sparar användarens val för kryssrutorna Color by location och Show Windows tasks (radioknapparna startar alltid på Show All)
    Private Sub SaveOptionSettings()
        Try
            Dim settingsPath As String = GetOptionSettingsFilePath()
            Dim settingsDir As String = Path.GetDirectoryName(settingsPath)
            If Not Directory.Exists(settingsDir) Then
                Directory.CreateDirectory(settingsDir)
            End If

            Dim lines As String() = {
                $"ColorByLocation={chkColorByLocation.Checked}",
                $"ShowWindowsTasks={chkShowWindowsTasks.Checked}",
                $"HideMicrosoftEntries={chkHideMicrosoftEntries.Checked}"
            }
            File.WriteAllLines(settingsPath, lines)
        Catch
            ' Ignorera fel vid sparning av kryssrutval så att programmet alltid kan stängas
        End Try
    End Sub

    ' Läser in sparade kryssrutval vid start (faller tillbaka på False om filen saknas eller innehåller ogiltiga värden)
    Private Sub LoadOptionSettings()
        Try
            Dim settingsPath As String = GetOptionSettingsFilePath()
            If Not File.Exists(settingsPath) Then Return

            For Each line As String In File.ReadAllLines(settingsPath)
                Dim parts As String() = line.Split(New Char() {"="c}, 2)
                If parts.Length <> 2 Then Continue For

                Dim key As String = parts(0).Trim()
                Dim val As Boolean
                If Not Boolean.TryParse(parts(1).Trim(), val) Then Continue For

                If key = "ColorByLocation" Then
                    chkColorByLocation.Checked = val
                ElseIf key = "ShowWindowsTasks" Then
                    chkShowWindowsTasks.Checked = val
                ElseIf key = "HideMicrosoftEntries" Then
                    chkHideMicrosoftEntries.Checked = val
                End If
            Next
        Catch
            ' Behåll standardvärdena (urkryssade) om filen inte kan läsas
        End Try
    End Sub

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR PROGRAMIKONER:
    '--------------------------------------------------------------------------

    ' Hämtar eller lägger till programmets ikon i imageListIcons och returnerar dess index
    Private Function GetOrAddProgramIconIndex(rawCommand As String) As Integer
        Dim resolvedPath As String = ExtractExecutablePath(rawCommand)
        Dim cacheKey As String = If(String.IsNullOrEmpty(resolvedPath), "__default__", resolvedPath)

        Dim existingIndex As Integer
        If iconIndexCache.TryGetValue(cacheKey, existingIndex) Then
            Return existingIndex
        End If

        Dim iconToAdd As Icon = Nothing
        Try
            If Not String.IsNullOrEmpty(resolvedPath) AndAlso File.Exists(resolvedPath) Then
                iconToAdd = Icon.ExtractAssociatedIcon(resolvedPath)
            End If

            ' Använd Windows standardikon för program om filen saknas eller inte har någon ikon
            If iconToAdd Is Nothing Then
                If iconIndexCache.TryGetValue("__default__", existingIndex) Then
                    iconIndexCache(cacheKey) = existingIndex
                    Return existingIndex
                End If
                imageListIcons.Images.Add(SystemIcons.Application)
                Dim defaultIdx As Integer = imageListIcons.Images.Count - 1
                iconIndexCache("__default__") = defaultIdx
                iconIndexCache(cacheKey) = defaultIdx
                Return defaultIdx
            End If

            imageListIcons.Images.Add(iconToAdd)
            Dim newIndex As Integer = imageListIcons.Images.Count - 1
            iconIndexCache(cacheKey) = newIndex
            Return newIndex
        Catch
            Return -1
        Finally
            If iconToAdd IsNot Nothing Then iconToAdd.Dispose()
        End Try
    End Function

    ' Plockar ut den faktiska filsökvägen ur ett startkommando (hanterar citattecken, miljövariabler och argument)
    Private Function ExtractExecutablePath(rawCommand As String) As String
        If String.IsNullOrWhiteSpace(rawCommand) Then Return ""

        Dim expanded As String = Environment.ExpandEnvironmentVariables(rawCommand.Trim())

        ' Om sökvägen börjar med citattecken, ta texten fram till nästa citattecken
        If expanded.StartsWith("""", StringComparison.Ordinal) Then
            Dim endQuote As Integer = expanded.IndexOf(""""c, 1)
            If endQuote > 1 Then
                Return expanded.Substring(1, endQuote - 1).Trim()
            End If
        End If

        ' Om hela strängen redan är en befintlig fil (t.ex. en .lnk-genväg eller .exe utan argument)
        If File.Exists(expanded) Then
            Return expanded
        End If

        ' Testa gradvis längre delar vid mellanslag (hanterar sökvägar med mellanslag + argument utan citattecken)
        Dim parts As String() = expanded.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
        Dim candidate As String = ""
        For Each part As String In parts
            candidate = If(candidate = "", part, candidate & " " & part)
            If File.Exists(candidate) Then
                Return candidate
            End If
        Next

        ' Om det bara är ett filnamn utan mapp (t.ex. rundll32.exe eller cmd), leta i System32 och Windows-mappen
        If parts.Length > 0 Then
            Dim firstToken As String = parts(0).Trim(""""c)
            Dim winDir As String = Environment.GetFolderPath(Environment.SpecialFolder.Windows)
            Dim tokenVariants As New List(Of String) From {firstToken}
            If Not Path.HasExtension(firstToken) Then
                tokenVariants.Add(firstToken & ".exe")
            End If

            For Each variantName As String In tokenVariants
                Dim sys32Path As String = Path.Combine(Environment.SystemDirectory, variantName)
                If File.Exists(sys32Path) Then Return sys32Path

                Dim winPath As String = Path.Combine(winDir, variantName)
                If File.Exists(winPath) Then Return winPath
            Next
        End If

        Return ""
    End Function

    ' Delar upp en kommandorad (t.ex. "C:\Program Files\App\app.exe" --minimized) i filnamn och argument för Launch
    Private Function SplitCommandLine(rawCommand As String, ByRef filePath As String, ByRef arguments As String) As Boolean
        filePath = ""
        arguments = ""
        If String.IsNullOrWhiteSpace(rawCommand) Then Return False

        Dim expanded As String = Environment.ExpandEnvironmentVariables(rawCommand.Trim())

        ' Fall 1: Citerad sökväg i början, t.ex. "C:\Program Files\App\app.exe" --arg
        If expanded.StartsWith("""", StringComparison.Ordinal) Then
            Dim endQuote As Integer = expanded.IndexOf(""""c, 1)
            If endQuote > 1 Then
                Dim candidate As String = expanded.Substring(1, endQuote - 1).Trim()
                If File.Exists(candidate) Then
                    filePath = candidate
                    arguments = If(endQuote + 1 < expanded.Length, expanded.Substring(endQuote + 1).Trim(), "")
                    Return True
                End If
            End If
        End If

        ' Fall 2: Hela strängen är redan en befintlig fil utan argument
        If File.Exists(expanded) Then
            filePath = expanded
            arguments = ""
            Return True
        End If

        ' Fall 3: Ociterad sökväg med eventuella mellanslag och argument efteråt
        Dim searchPos As Integer = 0
        While searchPos < expanded.Length
            Dim spaceIdx As Integer = expanded.IndexOf(" "c, searchPos)
            Dim candidate As String = If(spaceIdx > 0, expanded.Substring(0, spaceIdx), expanded)
            If File.Exists(candidate) Then
                filePath = candidate
                arguments = If(spaceIdx > 0 AndAlso spaceIdx + 1 < expanded.Length, expanded.Substring(spaceIdx + 1).Trim(), "")
                Return True
            End If
            If spaceIdx < 0 Then Exit While
            searchPos = spaceIdx + 1
        End While

        ' Fall 4: Bara filnamn (t.ex. rundll32.exe eller cmd) i System32 eller Windows-mappen
        Dim firstSpace As Integer = expanded.IndexOf(" "c)
        Dim firstToken As String = If(firstSpace > 0, expanded.Substring(0, firstSpace), expanded).Trim(""""c)
        Dim restArgs As String = If(firstSpace > 0 AndAlso firstSpace + 1 < expanded.Length, expanded.Substring(firstSpace + 1).Trim(), "")
        Dim winDir As String = Environment.GetFolderPath(Environment.SpecialFolder.Windows)
        Dim tokenVariants As New List(Of String) From {firstToken}
        If Not Path.HasExtension(firstToken) Then tokenVariants.Add(firstToken & ".exe")

        For Each variantName As String In tokenVariants
            Dim sys32Path As String = Path.Combine(Environment.SystemDirectory, variantName)
            If File.Exists(sys32Path) Then
                filePath = sys32Path
                arguments = restArgs
                Return True
            End If

            Dim winPath As String = Path.Combine(winDir, variantName)
            If File.Exists(winPath) Then
                filePath = winPath
                arguments = restArgs
                Return True
            End If
        Next

        Return False
    End Function

    ' Kontrollerar om målfilen för en autostartpost saknas på disken (följer även .lnk-genvägar till deras målfil)
    Private Function IsTargetFileMissing(rawCommand As String, isStoreApp As Boolean) As Boolean
        If isStoreApp Then
            ' För Store-appar flaggas bara saknad fil om en konkret sökväg lästes ut som inte längre finns
            If String.IsNullOrWhiteSpace(rawCommand) Then Return False
            Return Not (File.Exists(rawCommand) OrElse Directory.Exists(rawCommand))
        End If

        If String.IsNullOrWhiteSpace(rawCommand) Then Return True

        Dim resolvedPath As String = ExtractExecutablePath(rawCommand)
        If String.IsNullOrEmpty(resolvedPath) OrElse Not File.Exists(resolvedPath) Then
            Return True
        End If

        ' Om posten är en .lnk-genväg, kontrollera även att själva målfilen som genvägen pekar på finns kvar
        If resolvedPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) Then
            Dim targetPath As String = GetRawShortcutTargetPath(resolvedPath)
            If Not String.IsNullOrEmpty(targetPath) Then
                Dim expandedTarget As String = Environment.ExpandEnvironmentVariables(targetPath)
                If Not File.Exists(expandedTarget) AndAlso Not Directory.Exists(expandedTarget) Then
                    Return True
                End If
            End If
        End If

        Return False
    End Function

    ' Läser rå TargetPath från en .lnk-genväg (tom sträng om den saknas eller inte kan läsas)
    Private Function GetRawShortcutTargetPath(filePath As String) As String
        Dim shell As Object = Nothing
        Dim shortcut As Object = Nothing
        Try
            Dim shellType As Type = Type.GetTypeFromProgID("WScript.Shell")
            shell = Activator.CreateInstance(shellType)
            shortcut = CallByName(shell, "CreateShortcut", CallType.Method, filePath)
            Dim targetObj As Object = CallByName(shortcut, "TargetPath", CallType.Get)
            Return If(targetObj?.ToString(), "").Trim()
        Catch
            Return ""
        Finally
            If shortcut IsNot Nothing Then Marshal.FinalReleaseComObject(shortcut)
            If shell IsNot Nothing Then Marshal.FinalReleaseComObject(shell)
        End Try
    End Function

    ' Hämtar utgivare, beskrivning, filversion och ändringsdatum från filen i ett svep (följer .lnk-genvägar till målfilen)
    Private Sub GetFileMetadata(rawCommand As String, ByRef company As String, ByRef description As String, ByRef fileVersion As String, ByRef fileModified As String)
        company = ""
        description = ""
        fileVersion = ""
        fileModified = ""

        Try
            Dim resolvedPath As String = ExtractExecutablePath(rawCommand)
            If String.IsNullOrEmpty(resolvedPath) OrElse Not File.Exists(resolvedPath) Then
                Return
            End If

            ' Om filen är en .lnk-genväg, läs metadata från själva målfilen
            Dim targetPath As String = ResolveShortcutTarget(resolvedPath)
            If Not File.Exists(targetPath) Then
                Return
            End If

            Dim versionInfo As FileVersionInfo = FileVersionInfo.GetVersionInfo(targetPath)
            company = If(versionInfo.CompanyName, "").Trim()
            description = If(versionInfo.FileDescription, "").Trim()
            fileVersion = If(versionInfo.FileVersion, "").Trim()
            fileModified = File.GetLastWriteTime(targetPath).ToString("yyyy-MM-dd HH:mm")
        Catch
            ' Lämna fält som inte kunde läsas tomma
        End Try
    End Sub

    ' Returnerar målfilen för en .lnk-genväg (annars returneras den ursprungliga sökvägen)
    Private Function ResolveShortcutTarget(filePath As String) As String
        If Not filePath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) Then
            Return filePath
        End If

        Dim shell As Object = Nothing
        Dim shortcut As Object = Nothing
        Try
            Dim shellType As Type = Type.GetTypeFromProgID("WScript.Shell")
            shell = Activator.CreateInstance(shellType)
            shortcut = CallByName(shell, "CreateShortcut", CallType.Method, filePath)
            Dim targetObj As Object = CallByName(shortcut, "TargetPath", CallType.Get)
            Dim target As String = If(targetObj?.ToString(), "").Trim()
            If Not String.IsNullOrEmpty(target) AndAlso File.Exists(target) Then
                Return target
            End If
        Catch
            ' Lämna tomt/ursprunglig sökväg om genvägen inte kan tolkas
        Finally
            If shortcut IsNot Nothing Then Marshal.FinalReleaseComObject(shortcut)
            If shell IsNot Nothing Then Marshal.FinalReleaseComObject(shell)
        End Try

        Return filePath
    End Function

    ' Läser ut målfil och eventuella argument från en .lnk-genväg som en färdig kommandorad för registret
    Private Function ResolveShortcutCommand(filePath As String) As String
        Dim shell As Object = Nothing
        Dim shortcut As Object = Nothing
        Try
            Dim shellType As Type = Type.GetTypeFromProgID("WScript.Shell")
            shell = Activator.CreateInstance(shellType)
            shortcut = CallByName(shell, "CreateShortcut", CallType.Method, filePath)

            Dim targetObj As Object = CallByName(shortcut, "TargetPath", CallType.Get)
            Dim argsObj As Object = CallByName(shortcut, "Arguments", CallType.Get)
            Dim target As String = If(targetObj?.ToString(), "").Trim()
            Dim args As String = If(argsObj?.ToString(), "").Trim()

            If String.IsNullOrEmpty(target) Then Return ""

            ' Lägg citattecken runt sökvägen om den innehåller mellanslag
            Dim formattedTarget As String = If(target.Contains(" "), $"""{target}""", target)
            Return If(String.IsNullOrEmpty(args), formattedTarget, formattedTarget & " " & args)
        Catch
            Return ""
        Finally
            If shortcut IsNot Nothing Then Marshal.FinalReleaseComObject(shortcut)
            If shell IsNot Nothing Then Marshal.FinalReleaseComObject(shell)
        End Try
    End Function

    Private Sub chkColorByLocation_CheckedChanged(sender As Object, e As EventArgs) Handles chkColorByLocation.CheckedChanged
        ' Uppdatera radernas bakgrundsfärger direkt utan att behöva läsa om registret/mapparna
        If isInitializing Then Return

        lvwStartupItems.BeginUpdate()
        Try
            For Each item As ListViewItem In lvwStartupItems.Items
                Dim sp As StartupProgram = TryCast(item.Tag, StartupProgram)
                item.BackColor = GetLocationGroupBackColor(sp)
            Next
        Finally
            lvwStartupItems.EndUpdate()
            lvwStartupItems.Invalidate()
        End Try
    End Sub

    ' Returnerar textfärg för en rad i ListView (grå för inaktiverade, röd för saknade filer, annars standardfärg)
    Private Function GetStartupItemForeColor(sp As StartupProgram) As Color
        If sp Is Nothing Then Return lvwStartupItems.ForeColor

        If sp.IsFileMissing AndAlso Not sp.IsEnabled Then
            Return Color.FromArgb(180, 105, 105) ' Dämpad rödgrå för inaktiverad + saknad fil
        ElseIf sp.IsFileMissing Then
            Return Color.Firebrick ' Mörkröd för aktiv post med saknad fil
        ElseIf Not sp.IsEnabled Then
            Return Color.Gray ' Grå text för inaktiverade poster
        End If

        Return lvwStartupItems.ForeColor
    End Function

    ' Returnerar en diskret bakgrundsfärg utifrån vilken Shortcut Location-grupp objektet tillhör
    Private Function GetLocationGroupBackColor(sp As StartupProgram) As Color
        If Not chkColorByLocation.Checked OrElse sp Is Nothing Then
            Return lvwStartupItems.BackColor
        End If

        Dim loc As String = If(sp.ShortcutLocationWhenEnabled, "")

        If loc.StartsWith("Current User\Windows Registry\", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(228, 240, 255) ' Diskret isblå (Current User Registry)
        ElseIf loc.StartsWith("All Users\Windows Registry\", StringComparison.OrdinalIgnoreCase) AndAlso loc.IndexOf("32-bit", StringComparison.OrdinalIgnoreCase) >= 0 Then
            Return Color.FromArgb(224, 245, 245) ' Diskret turkos/mint (All Users Registry 32-bit)
        ElseIf loc.StartsWith("All Users\Windows Registry\", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(228, 246, 232) ' Diskret ljusgrön (All Users Registry 64-bit)
        ElseIf loc.StartsWith("Current User\Startup Folder", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(255, 246, 218) ' Diskret varm gul/kräm (Current User Startup Folder)
        ElseIf loc.StartsWith("All Users\Startup Folder", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(255, 236, 222) ' Diskret persika (All Users Startup Folder)
        ElseIf loc.StartsWith("Current User\Microsoft Store App", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(238, 230, 255) ' Diskret lavendel (Microsoft Store App)
        ElseIf loc.StartsWith("Task Scheduler\", StringComparison.OrdinalIgnoreCase) Then
            Return Color.FromArgb(252, 232, 240) ' Diskret puderrosa (Task Scheduler)
        End If

        Return lvwStartupItems.BackColor
    End Function

    Private Sub chkShowWindowsTasks_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowWindowsTasks.CheckedChanged
        ' Ladda om listan när användaren växlar visning av Windows-interna schemalagda uppgifter
        If Not isInitializing Then
            btnRefresh_Click(sender, e)
        End If
    End Sub

    Private Sub chkHideMicrosoftEntries_CheckedChanged(sender As Object, e As EventArgs) Handles chkHideMicrosoftEntries.CheckedChanged
        ' Filtrera listan direkt i minnet när användaren växlar "Hide Microsoft entries"
        If Not isInitializing Then
            PopulateListViewFromFilter()
        End If
    End Sub

    '--------------------------------------------------------------------------
    'KNAPPAR FÖR WINDOWS-VERKTYG OCH EXPORT (Services, Processes, Export):
    '--------------------------------------------------------------------------

    Private Sub btnServices_Click(sender As Object, e As EventArgs) Handles btnServices.Click
        ' Öppnar Windows Tjänster (services.msc)
        Try
            Process.Start(New ProcessStartInfo("services.msc") With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show($"Could not open Services: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub btnProcesses_Click(sender As Object, e As EventArgs) Handles btnProcesses.Click
        ' Öppnar Windows Aktivitetshanterare (taskmgr.exe)
        Try
            Process.Start(New ProcessStartInfo("taskmgr.exe") With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show($"Could not open Task Manager: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub btnExport_Click(sender As Object, e As EventArgs) Handles btnExport.Click
        ' Exporterar den aktuella listan i ListView (inkl. filter och sortering) till .txt eller .csv
        Using sfd As New SaveFileDialog()
            sfd.Title = "Export Startup List"
            sfd.Filter = "Text Files (*.txt)|*.txt|CSV Files (*.csv)|*.csv|All Files (*.*)|*.*"
            sfd.DefaultExt = "txt"
            sfd.FileName = $"StartupManager_{DateTime.Now:yyyy-MM-dd}.txt"

            If sfd.ShowDialog(Me) <> DialogResult.OK Then Return

            Try
                Dim isCsv As Boolean = (sfd.FilterIndex = 2) OrElse sfd.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                Dim sb As New StringBuilder()

                If isCsv Then
                    ' Skriv RFC 4180 CSV-rubrik och alla synliga rader (med UTF-8 BOM så att Excel visar åäö korrekt)
                    sb.AppendLine("#,Enabled,Tag,Name,Location,Command Line,Source,Publisher,Description,File Version,Modified,Digital Signature,Notes")
                    For Each item As ListViewItem In lvwStartupItems.Items
                        Dim sp As StartupProgram = TryCast(item.Tag, StartupProgram)
                        If sp Is Nothing Then Continue For

                        Dim statusText As String = If(sp.IsEnabled, "Enabled", "Disabled")
                        If sp.IsFileMissing Then statusText &= " [MISSING FILE]"

                        sb.AppendLine(String.Join(",", {
                            EscapeCsvField(sp.ID.ToString()),
                            EscapeCsvField(statusText),
                            EscapeCsvField(sp.UserStatus),
                            EscapeCsvField(sp.Name),
                            EscapeCsvField(sp.ShortcutLocation),
                            EscapeCsvField(SanitizeRegistryString(sp.Path)),
                            EscapeCsvField(sp.PhysicalLocation),
                            EscapeCsvField(sp.Company),
                            EscapeCsvField(sp.Description),
                            EscapeCsvField(sp.FileVersion),
                            EscapeCsvField(sp.FileModified),
                            EscapeCsvField(sp.DigitalSignature),
                            EscapeCsvField(sp.UserNote)
                        }))
                    Next
                Else
                    Dim filterText As String = If(rdoShowAll.Checked, "Show All", If(rdoShowEnabled.Checked, "Enabled", "Disabled"))
                    Dim searchSuffix As String = If(String.IsNullOrWhiteSpace(txtSearch.Text), "", $" | Search: ""{txtSearch.Text.Trim()}""")

                    sb.AppendLine($"=== {Me.Text} - Exported {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===")
                    sb.AppendLine($"Filter: {filterText}{searchSuffix} | Show scheduled tasks: {chkShowWindowsTasks.Checked} | Hide Microsoft: {chkHideMicrosoftEntries.Checked} | Items: {lvwStartupItems.Items.Count}")
                    sb.AppendLine(New String("-"c, 80))
                    sb.AppendLine()

                    For Each item As ListViewItem In lvwStartupItems.Items
                        Dim sp As StartupProgram = TryCast(item.Tag, StartupProgram)
                        If sp Is Nothing Then Continue For

                        Dim statusText As String = If(sp.IsEnabled, "Enabled", "Disabled")
                        If sp.IsFileMissing Then statusText &= " [MISSING FILE]"

                        sb.AppendLine($"#:            {sp.ID}")
                        sb.AppendLine($"Status:       {statusText}")
                        sb.AppendLine($"Name:         {sp.Name}")
                        sb.AppendLine($"Location:     {sp.ShortcutLocation}")
                        sb.AppendLine($"Command Line: {SanitizeRegistryString(sp.Path)}")
                        sb.AppendLine($"Source:       {sp.PhysicalLocation}")
                        sb.AppendLine($"Publisher:    {sp.Company}")
                        If Not String.IsNullOrEmpty(sp.Description) Then sb.AppendLine($"Description:  {sp.Description}")
                        If Not String.IsNullOrEmpty(sp.FileVersion) Then sb.AppendLine($"File Version: {sp.FileVersion}")
                        If Not String.IsNullOrEmpty(sp.FileModified) Then sb.AppendLine($"Modified:     {sp.FileModified}")
                        If Not String.IsNullOrEmpty(sp.DigitalSignature) Then sb.AppendLine($"Signature:    {sp.DigitalSignature}")
                        If Not String.IsNullOrEmpty(sp.UserStatus) AndAlso Not String.Equals(sp.UserStatus, "-", StringComparison.OrdinalIgnoreCase) Then sb.AppendLine($"Tag:          {sp.UserStatus}")
                        If Not String.IsNullOrEmpty(sp.UserNote) Then sb.AppendLine($"Notes:        {sp.UserNote}")
                        sb.AppendLine(New String("-"c, 80))
                    Next
                End If

                ' Använd UTF-8 med BOM så att både Anteckningar och Excel öppnar svenska tecken (åäö) korrekt
                File.WriteAllText(sfd.FileName, sb.ToString(), New UTF8Encoding(True))
                MessageBox.Show($"Exported {lvwStartupItems.Items.Count} items to:{vbCrLf}{sfd.FileName}", "Export Completed", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show($"Could not export list: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    ' Formaterar ett fält säkert för CSV (citattecken runt fältet och dubbla citattecken inuti)
    Private Function EscapeCsvField(value As String) As String
        Dim safe As String = If(value, "").Replace(vbCrLf, " ").Replace(vbLf, " ").Replace(vbCr, " ")
        Return """" & safe.Replace("""", """""") & """"
    End Function

    'slut KNAPPAR FÖR WINDOWS-VERKTYG OCH EXPORT:

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR WINDOWS SCHEMALÄGGARE (TASK SCHEDULER):
    '--------------------------------------------------------------------------

    ' Läser in schemalagda uppgifter som körs vid inloggning (LogonTrigger) eller datorstart (BootTrigger)
    Private Sub LoadScheduledTaskStartupItems(ByRef currentID As Integer)
        Dim service As Object = Nothing
        Dim rootFolder As Object = Nothing

        Try
            Dim serviceType As Type = Type.GetTypeFromProgID("Schedule.Service")
            If serviceType Is Nothing Then Return

            service = Activator.CreateInstance(serviceType)
            CallByName(service, "Connect", CallType.Method)
            rootFolder = CallByName(service, "GetFolder", CallType.Method, "\")
            EnumerateScheduledTaskFolder(rootFolder, currentID)
        Catch ex As Exception
            MessageBox.Show($"Could not read scheduled tasks: {ex.Message}", "Read Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            If rootFolder IsNot Nothing Then Marshal.FinalReleaseComObject(rootFolder)
            If service IsNot Nothing Then Marshal.FinalReleaseComObject(service)
        End Try
    End Sub

    ' Går rekursivt igenom en mapp i Schemaläggaren och lägger till synliga Logon/Boot-uppgifter som startar ett program (ExecAction)
    Private Sub EnumerateScheduledTaskFolder(folder As Object, ByRef currentID As Integer)
        Const TASK_TRIGGER_BOOT As Integer = 8
        Const TASK_TRIGGER_LOGON As Integer = 9
        Const TASK_ACTION_EXEC As Integer = 0

        Dim tasks As Object = Nothing
        Dim subFolders As Object = Nothing

        Try
            ' Läs in synliga uppgifter (0 = ej dolda systemuppgifter)
            tasks = CallByName(folder, "GetTasks", CallType.Method, 0)

            For Each task As Object In DirectCast(tasks, IEnumerable)
                Dim definition As Object = Nothing
                Dim triggers As Object = Nothing
                Dim actions As Object = Nothing
                Try
                    definition = CallByName(task, "Definition", CallType.Get)
                    triggers = CallByName(definition, "Triggers", CallType.Get)

                    Dim hasLogon As Boolean = False
                    Dim hasBoot As Boolean = False
                    For Each trigger As Object In DirectCast(triggers, IEnumerable)
                        Try
                            Dim triggerType As Integer = CInt(CallByName(trigger, "Type", CallType.Get))
                            If triggerType = TASK_TRIGGER_LOGON Then hasLogon = True
                            If triggerType = TASK_TRIGGER_BOOT Then hasBoot = True
                        Finally
                            Marshal.FinalReleaseComObject(trigger)
                        End Try
                    Next

                    If Not (hasLogon OrElse hasBoot) Then Continue For

                    ' Hämta första ExecAction (uppgifter som bara kör COM-hanterare hoppas över)
                    actions = CallByName(definition, "Actions", CallType.Get)
                    Dim exePath As String = ""
                    Dim arguments As String = ""
                    For Each act As Object In DirectCast(actions, IEnumerable)
                        Try
                            If CInt(CallByName(act, "Type", CallType.Get)) = TASK_ACTION_EXEC Then
                                Dim pathObj As Object = CallByName(act, "Path", CallType.Get)
                                Dim argsObj As Object = CallByName(act, "Arguments", CallType.Get)
                                exePath = If(pathObj?.ToString(), "").Trim()
                                arguments = If(argsObj?.ToString(), "").Trim()
                                Exit For
                            End If
                        Finally
                            Marshal.FinalReleaseComObject(act)
                        End Try
                    Next

                    If String.IsNullOrEmpty(exePath) Then Continue For

                    Dim taskName As String = CStr(CallByName(task, "Name", CallType.Get))
                    Dim taskPath As String = CStr(CallByName(task, "Path", CallType.Get))
                    Dim isEnabled As Boolean = CBool(CallByName(task, "Enabled", CallType.Get))

                    Dim formattedExe As String = If(exePath.Contains(" ") AndAlso Not exePath.StartsWith("""", StringComparison.Ordinal), $"""{exePath}""", exePath)
                    Dim fullCommand As String = If(String.IsNullOrEmpty(arguments), formattedExe, formattedExe & " " & arguments)

                    Dim triggerLabel As String
                    If hasLogon AndAlso hasBoot Then
                        triggerLabel = "At Log On / Startup"
                    ElseIf hasLogon Then
                        triggerLabel = "At Log On"
                    Else
                        triggerLabel = "At Startup"
                    End If

                    Dim enabledShortcut As String = $"Task Scheduler\{triggerLabel}"
                    Dim disabledShortcut As String = $"Task Scheduler\{triggerLabel} - Disabled"

                    ' Läs ut filens metadata (använd uppgiftens egen beskrivning från Schemaläggaren om filen saknar FileDescription)
                    Dim company As String = "", description As String = "", fileVersion As String = "", fileModified As String = ""
                    GetFileMetadata(fullCommand, company, description, fileVersion, fileModified)
                    If String.IsNullOrEmpty(description) Then
                        Dim regInfo As Object = Nothing
                        Try
                            regInfo = CallByName(definition, "RegistrationInfo", CallType.Get)
                            Dim descObj As Object = CallByName(regInfo, "Description", CallType.Get)
                            description = If(descObj?.ToString(), "").Replace(vbCrLf, " ").Replace(vbLf, " ").Trim()
                        Catch
                        Finally
                            If regInfo IsNot Nothing Then Marshal.FinalReleaseComObject(regInfo)
                        End Try
                    End If

                    Dim program As New StartupProgram() With {
                        .ID = currentID,
                        .Name = taskName,
                        .Company = company,
                        .Description = description,
                        .FileVersion = fileVersion,
                        .FileModified = fileModified,
                        .ShortcutLocation = If(isEnabled, enabledShortcut, disabledShortcut),
                        .ShortcutLocationWhenEnabled = enabledShortcut,
                        .ShortcutLocationWhenDisabled = disabledShortcut,
                        .PhysicalLocation = taskPath,
                        .PhysicalLocationWhenEnabled = taskPath,
                        .PhysicalLocationWhenDisabled = taskPath,
                        .Path = fullCommand,
                        .IconIndex = GetOrAddProgramIconIndex(fullCommand),
                        .IsEnabled = isEnabled,
                        .IsStoredInRegistry = False,
                        .IsScheduledTask = True,
                        .IsFileMissing = IsTargetFileMissing(fullCommand, False)
                    }

                    startupPrograms.Add(program)
                    currentID += 1
                Catch
                    ' Hoppa över enskild uppgift om den inte kan läsas
                Finally
                    If actions IsNot Nothing Then Marshal.FinalReleaseComObject(actions)
                    If triggers IsNot Nothing Then Marshal.FinalReleaseComObject(triggers)
                    If definition IsNot Nothing Then Marshal.FinalReleaseComObject(definition)
                    Marshal.FinalReleaseComObject(task)
                End Try
            Next

            ' Gå vidare in i alla undermappar
            subFolders = CallByName(folder, "GetFolders", CallType.Method, 0)
            For Each subFolder As Object In DirectCast(subFolders, IEnumerable)
                Try
                    EnumerateScheduledTaskFolder(subFolder, currentID)
                Finally
                    Marshal.FinalReleaseComObject(subFolder)
                End Try
            Next
        Catch
            ' Hoppa över enskild mapp vid t.ex. nekad åtkomst
        Finally
            If subFolders IsNot Nothing Then Marshal.FinalReleaseComObject(subFolders)
            If tasks IsNot Nothing Then Marshal.FinalReleaseComObject(tasks)
        End Try
    End Sub

    ' Aktiverar eller inaktiverar en schemalagd uppgift i Windows Schemaläggare
    Private Function SetScheduledTaskEnabled(taskPath As String, enable As Boolean) As Boolean
        Dim service As Object = Nothing
        Dim folder As Object = Nothing
        Dim task As Object = Nothing

        Try
            Dim lastSlash As Integer = taskPath.LastIndexOf("\"c)
            Dim folderPath As String = If(lastSlash > 0, taskPath.Substring(0, lastSlash), "\")
            Dim taskName As String = If(lastSlash >= 0, taskPath.Substring(lastSlash + 1), taskPath)

            Dim serviceType As Type = Type.GetTypeFromProgID("Schedule.Service")
            service = Activator.CreateInstance(serviceType)
            CallByName(service, "Connect", CallType.Method)
            folder = CallByName(service, "GetFolder", CallType.Method, folderPath)
            task = CallByName(folder, "GetTask", CallType.Method, taskName)

            ' Använd CallType.Let för värdeegenskapen Enabled på COM-objektet IRegisteredTask
            CallByName(task, "Enabled", CallType.Let, enable)
            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As COMException When ex.ErrorCode = &H80070005
            ' E_ACCESSDENIED från Schemaläggaren -> erbjud omstart som administratör
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show($"Could not update scheduled task '{taskPath}': {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        Finally
            If task IsNot Nothing Then Marshal.FinalReleaseComObject(task)
            If folder IsNot Nothing Then Marshal.FinalReleaseComObject(folder)
            If service IsNot Nothing Then Marshal.FinalReleaseComObject(service)
        End Try
    End Function

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR WINDOWS STARTUPAPPROVED OCH MICROSOFT STORE-APPAR:
    '--------------------------------------------------------------------------

    ' Avgör om en autostartpost får redigeras (tillåter även inaktiverade Run/Startup Folder-poster som använder StartupApproved)
    Private Function CanEditStartupProgram(sp As StartupProgram) As Boolean
        If sp Is Nothing Then Return False
        If sp.IsStoreApp OrElse sp.IsScheduledTask OrElse sp.IsPolicyRun Then Return False
        If sp.IsEnabled Then Return True
        Return Not String.IsNullOrEmpty(sp.StartupApprovedPath) AndAlso Not sp.IsLegacyDisabledLocation
    End Function

    ' Returnerar tillhörande Windows StartupApproved-nyckel för en given Location-sträng (tom sträng för RunOnce)
    Private Function GetStartupApprovedPathForLocation(shortcutLocation As String) As String
        Select Case shortcutLocation
            Case "Current User\Windows Registry\Run"
                Return "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"
            Case "All Users\Windows Registry\Run (32-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32"
            Case "All Users\Windows Registry\Run (64-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"
            Case "Current User\Startup Folder"
                Return "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"
            Case "All Users\Startup Folder"
                Return "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"
            Case Else
                Return ""
        End Select
    End Function

    ' Läser status för en post i Windows StartupApproved (saknas värdet eller är första byten jämn = Enabled, udda = Disabled)
    Private Function IsApprovedByWindows(startupApprovedFullPath As String, valueName As String) As Boolean
        If String.IsNullOrEmpty(startupApprovedFullPath) Then Return True

        Try
            Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
            If Not TryParseFullRegistryPath(startupApprovedFullPath, hive, view, subKeyPath) Then Return True

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                Using subKey As RegistryKey = baseKey.OpenSubKey(subKeyPath, False)
                    If subKey Is Nothing Then Return True

                    Dim raw As Object = subKey.GetValue(valueName, Nothing)
                    If TypeOf raw Is Byte() Then
                        Dim bytes As Byte() = DirectCast(raw, Byte())
                        If bytes.Length >= 1 Then
                            ' Jämn första byte (t.ex. 0x02, 0x06) = Enabled; udda (t.ex. 0x03, 0x07) = Disabled
                            Return (bytes(0) And 1) = 0
                        End If
                    End If
                End Using
            End Using
        Catch
            ' Vid läsfel antar vi Enabled så att inget döljs som felaktigt inaktiverat
        End Try

        Return True
    End Function

    ' Skriver 12-byte REG_BINARY-status till Windows StartupApproved (samma format som Aktivitetshanteraren)
    Private Function SetStartupApprovedState(startupApprovedFullPath As String, valueName As String, enable As Boolean) As Boolean
        Try
            Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
            If Not TryParseFullRegistryPath(startupApprovedFullPath, hive, view, subKeyPath) Then
                MessageBox.Show($"Invalid StartupApproved path: {startupApprovedFullPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            Dim data(11) As Byte
            If enable Then
                ' 0x02 följt av nollor = aktiverad i Aktivitetshanteraren
                data(0) = &H2
            Else
                ' 0x03 + 3 nollor + 8-byte UTC FILETIME-tidsstämpel = inaktiverad i Aktivitetshanteraren
                data(0) = &H3
                Dim timeBytes As Byte() = BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc())
                Array.Copy(timeBytes, 0, data, 4, 8)
            End If

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                Using subKey As RegistryKey = baseKey.CreateSubKey(subKeyPath)
                    subKey.SetValue(valueName, data, RegistryValueKind.Binary)
                End Using
            End Using

            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show($"Could not update StartupApproved for '{valueName}': {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' Tar tyst bort ett eventuellt kvarliggande StartupApproved-värde när en autostartpost raderas
    Private Sub RemoveStartupApprovedValue(startupApprovedFullPath As String, valueName As String)
        Try
            Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
            If Not TryParseFullRegistryPath(startupApprovedFullPath, hive, view, subKeyPath) Then Return

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                Using subKey As RegistryKey = baseKey.OpenSubKey(subKeyPath, True)
                    If subKey IsNot Nothing Then
                        subKey.DeleteValue(valueName, False)
                    End If
                End Using
            End Using
        Catch
            ' Ignorera om nyckeln/värdet saknas eller inte går att ta bort
        End Try
    End Sub

    ' Uppdaterar REG_DWORD "State" för en Microsoft Store / MSIX-app (2 = Enabled, 1 = DisabledByUser)
    Private Function SetStoreAppStartupState(taskFullRegistryPath As String, enable As Boolean) As Boolean
        Try
            Dim hive As RegistryHive, view As RegistryView, subKeyPath As String = ""
            If Not TryParseFullRegistryPath(taskFullRegistryPath, hive, view, subKeyPath) Then
                MessageBox.Show($"Invalid Store app registry path: {taskFullRegistryPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(hive, view)
                Using subKey As RegistryKey = baseKey.OpenSubKey(subKeyPath, True)
                    If subKey Is Nothing Then
                        MessageBox.Show($"Store app registry key not found: {taskFullRegistryPath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return False
                    End If

                    subKey.SetValue("State", If(enable, 2, 1), RegistryValueKind.DWord)
                    If enable Then
                        subKey.SetValue("UserEnabledStartupOnce", 1, RegistryValueKind.DWord)
                    End If
                End Using
            End Using

            Return True
        Catch ex As UnauthorizedAccessException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As SecurityException
            PromptRestartAsAdministrator()
            Return False
        Catch ex As Exception
            MessageBox.Show($"Could not update Store app startup state: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' Hämtar Regedits språkanpassade rotnodsnamn (t.ex. "Dator" eller "Computer") direkt från regedit.exe
    Private Function GetRegeditRootName() As String
        Dim sb As New StringBuilder(128)
        If SHLoadIndirectString("@%SystemRoot%\regedit.exe,-19", sb, sb.Capacity, IntPtr.Zero) = 0 Then
            Dim localizedName As String = sb.ToString().Trim()
            If Not String.IsNullOrEmpty(localizedName) Then Return localizedName
        End If
        Return "Computer"
    End Function

    ' Översätter en Windows ms-resource-sträng via SHLoadIndirectString
    Private Function ResolveIndirectString(source As String) As String
        If String.IsNullOrWhiteSpace(source) Then Return ""
        If Not source.StartsWith("@{", StringComparison.Ordinal) Then Return source

        Dim sb As New StringBuilder(512)
        If SHLoadIndirectString(source, sb, sb.Capacity, IntPtr.Zero) = 0 Then
            Return sb.ToString().Trim()
        End If
        Return ""
    End Function

    ' Hämtar visningsnamn, företag, sökväg och ikon för en Microsoft Store / MSIX-app via Repository\Packages och AppxManifest.xml
    Private Sub ResolveStoreAppInfo(packageFamilyName As String, ByRef displayName As String, ByRef company As String, ByRef appPath As String, ByRef iconIndex As Integer)
        Const repoSubPath As String = "Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"
        Dim underscoreIdx As Integer = packageFamilyName.LastIndexOf("_"c)
        If underscoreIdx <= 0 Then Return

        Dim prefix As String = packageFamilyName.Substring(0, underscoreIdx + 1)
        Dim suffix As String = packageFamilyName.Substring(underscoreIdx)

        Try
            Using repoKey As RegistryKey = Registry.CurrentUser.OpenSubKey(repoSubPath)
                If repoKey Is Nothing Then Return

                For Each packageFullName As String In repoKey.GetSubKeyNames()
                    If Not (packageFullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) AndAlso packageFullName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) Then
                        Continue For
                    End If

                    Using pkgKey As RegistryKey = repoKey.OpenSubKey(packageFullName)
                        If pkgKey Is Nothing Then Exit For

                        Dim rawDisplay As String = If(pkgKey.GetValue("DisplayName", "")?.ToString(), "")
                        displayName = ResolveIndirectString(rawDisplay)

                        Dim rootFolder As String = If(pkgKey.GetValue("PackageRootFolder", "")?.ToString(), "")
                        appPath = rootFolder

                        If Not String.IsNullOrEmpty(rootFolder) AndAlso Directory.Exists(rootFolder) Then
                            Dim manifestPath As String = Path.Combine(rootFolder, "AppxManifest.xml")
                            If File.Exists(manifestPath) Then
                                Try
                                    Dim doc As XDocument = XDocument.Load(manifestPath)

                                    ' Läs PublisherDisplayName som Company
                                    Dim pubElem As XElement = doc.Descendants().FirstOrDefault(Function(el) el.Name.LocalName = "PublisherDisplayName")
                                    If pubElem IsNot Nothing Then
                                        Dim rawPub As String = pubElem.Value.Trim()
                                        If rawPub.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase) Then
                                            company = ResolveIndirectString($"@{{{packageFullName}?{rawPub}}}")
                                        Else
                                            company = rawPub
                                        End If
                                    End If

                                    ' Läs Executable-attributet om det finns så att Path pekar på själva .exe-filen
                                    Dim appElem As XElement = doc.Descendants().FirstOrDefault(Function(el) el.Name.LocalName = "Application" AndAlso el.Attribute("Executable") IsNot Nothing)
                                    If appElem IsNot Nothing Then
                                        Dim exeRel As String = appElem.Attribute("Executable").Value.Trim()
                                        Dim exeFull As String = Path.Combine(rootFolder, exeRel)
                                        If File.Exists(exeFull) Then
                                            appPath = exeFull
                                            iconIndex = GetOrAddProgramIconIndex(exeFull)
                                        End If
                                    End If

                                    ' Om ingen ikon hittades från .exe, försök läsa paketets logotyp-PNG från manifestet
                                    If iconIndex = -1 Then
                                        Dim logoElem As XElement = doc.Descendants().FirstOrDefault(Function(el) el.Name.LocalName = "Logo")
                                        If logoElem IsNot Nothing Then
                                            iconIndex = GetOrAddStoreLogoIconIndex(rootFolder, logoElem.Value.Trim())
                                        End If
                                    End If
                                Catch
                                    ' Ignorera om AppxManifest.xml inte kan läsas
                                End Try
                            End If
                        End If
                    End Using

                    Exit For
                Next
            End Using
        Catch
            ' Lämna eventuella saknade fält tomma
        End Try

        If iconIndex = -1 Then
            iconIndex = GetOrAddProgramIconIndex("")
        End If
    End Sub

    ' Laddar en Store-apps PNG-logotyp (inkl. vanliga scale/targetsize-varianter) till imageListIcons
    Private Function GetOrAddStoreLogoIconIndex(rootFolder As String, relativeLogoPath As String) As Integer
        If String.IsNullOrEmpty(relativeLogoPath) Then Return -1

        Dim fullLogo As String = Path.Combine(rootFolder, relativeLogoPath)
        Dim candidates As New List(Of String) From {fullLogo}
        Dim dir As String = Path.GetDirectoryName(fullLogo)
        Dim baseName As String = Path.GetFileNameWithoutExtension(fullLogo)
        Dim ext As String = Path.GetExtension(fullLogo)

        If Not String.IsNullOrEmpty(dir) AndAlso Directory.Exists(dir) Then
            candidates.Add(Path.Combine(dir, $"{baseName}.scale-100{ext}"))
            candidates.Add(Path.Combine(dir, $"{baseName}.scale-125{ext}"))
            candidates.Add(Path.Combine(dir, $"{baseName}.scale-150{ext}"))
            candidates.Add(Path.Combine(dir, $"{baseName}.scale-200{ext}"))
            candidates.Add(Path.Combine(dir, $"{baseName}.targetsize-32{ext}"))
            candidates.Add(Path.Combine(dir, $"{baseName}.targetsize-48{ext}"))
        End If

        For Each candidate As String In candidates
            If File.Exists(candidate) Then
                Dim existingIdx As Integer
                If iconIndexCache.TryGetValue(candidate, existingIdx) Then Return existingIdx

                Try
                    Using img As Image = Image.FromFile(candidate)
                        imageListIcons.Images.Add(New Bitmap(img, imageListIcons.ImageSize))
                    End Using
                    Dim newIdx As Integer = imageListIcons.Images.Count - 1
                    iconIndexCache(candidate) = newIdx
                    Return newIdx
                Catch
                    Return -1
                End Try
            End If
        Next

        Return -1
    End Function

    '--------------------------------------------------------------------------
    'BAKGRUNDSKONTROLL AV DIGITALA SIGNATURER (körs bara när kolumnen är synlig):
    '--------------------------------------------------------------------------
    Private Sub StartBackgroundSignatureVerification()
        ' Gör inget alls om kolumnen "Digital Signature" är dold (0 ms extra kostnad vid start/Refresh)
        If columnVisible Is Nothing OrElse columnVisible.Length <= DigitalSignatureColumnIndex OrElse Not columnVisible(DigitalSignatureColumnIndex) Then
            Return
        End If

        ' Samla alla poster som ännu inte kontrollerats (och deras upplösta målfil) på UI-tråden
        Dim pendingWork As New List(Of Tuple(Of StartupProgram, String))()
        For Each sp As StartupProgram In startupPrograms
            If sp.SignatureChecked Then Continue For

            Dim targetPath As String = ""
            If Not sp.IsFileMissing AndAlso Not String.IsNullOrEmpty(sp.Path) Then
                Dim resolved As String = ExtractExecutablePath(sp.Path)
                If Not String.IsNullOrEmpty(resolved) Then
                    targetPath = ResolveShortcutTarget(resolved)
                End If
            End If
            pendingWork.Add(Tuple.Create(sp, targetPath))
        Next

        If pendingWork.Count = 0 Then Return

        ' Visa diskret "Checking..." medan bakgrundskontrollen körs
        For Each item As ListViewItem In lvwStartupItems.Items
            Dim sp As StartupProgram = TryCast(item.Tag, StartupProgram)
            If sp IsNot Nothing AndAlso Not sp.SignatureChecked AndAlso item.SubItems.Count > DigitalSignatureColumnIndex Then
                item.SubItems(DigitalSignatureColumnIndex).Text = "Checking..."
            End If
        Next

        signatureLoadGeneration += 1
        Dim currentGen As Integer = signatureLoadGeneration

        Task.Run(Sub()
                     Dim cache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                     Dim results As New List(Of Tuple(Of StartupProgram, String))(pendingWork.Count)

                     For Each workItem In pendingWork
                         If currentGen <> signatureLoadGeneration Then Return

                         Dim sp As StartupProgram = workItem.Item1
                         Dim filePath As String = workItem.Item2
                         Dim sigResult As String = ""

                         If Not String.IsNullOrEmpty(filePath) AndAlso File.Exists(filePath) Then
                             If Not cache.TryGetValue(filePath, sigResult) Then
                                 sigResult = SignatureVerifier.VerifyFileSignature(filePath)
                                 cache(filePath) = sigResult
                             End If
                         End If

                         results.Add(Tuple.Create(sp, sigResult))
                     Next

                     ' Uppdatera UI-tråden i ett svep utan flimmer om ingen ny Refresh hann starta
                     If Not Me.IsDisposed AndAlso Me.IsHandleCreated Then
                         Try
                             Me.BeginInvoke(New Action(Sub()
                                                           If Me.IsDisposed OrElse currentGen <> signatureLoadGeneration Then Return

                                                           For Each res In results
                                                               res.Item1.DigitalSignature = res.Item2
                                                               res.Item1.SignatureChecked = True
                                                           Next

                                                           lvwStartupItems.BeginUpdate()
                                                           Try
                                                               For Each item As ListViewItem In lvwStartupItems.Items
                                                                   Dim sp As StartupProgram = TryCast(item.Tag, StartupProgram)
                                                                   If sp IsNot Nothing AndAlso item.SubItems.Count > DigitalSignatureColumnIndex Then
                                                                       item.SubItems(DigitalSignatureColumnIndex).Text = sp.DigitalSignature
                                                                   End If
                                                               Next
                                                           Finally
                                                               lvwStartupItems.EndUpdate()
                                                           End Try
                                                       End Sub))
                         Catch
                             ' Ignorera om fönstret höll på att stängas
                         End Try
                     End If
                 End Sub)
    End Sub

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR STATUSRADEN:
    '--------------------------------------------------------------------------

    ' Uppdaterar statusraden längst ner med antal objekt (aktiva/inaktiva), klickbara "new"/"missing"-etiketter samt användarroll
    Private Sub UpdateStatusBar()
        Dim totalCount As Integer = startupPrograms.Count
        Dim shownCount As Integer = lvwStartupItems.Items.Count
        Dim enabledCount As Integer = Enumerable.Count(startupPrograms, Function(p) p.IsEnabled)
        Dim disabledCount As Integer = totalCount - enabledCount
        Dim newCount As Integer = Enumerable.Count(startupPrograms, Function(p) String.Equals(p.UserStatus, "New", StringComparison.OrdinalIgnoreCase))
        Dim missingCount As Integer = Enumerable.Count(startupPrograms, Function(p) p.IsFileMissing)
        Dim itemWord As String = If(totalCount = 1, "item", "items")

        ' Stäng av snabbfilter automatiskt om det inte längre finns några matchande poster kvar
        If filterOnlyNew AndAlso newCount = 0 Then filterOnlyNew = False
        If filterOnlyMissing AndAlso missingCount = 0 Then filterOnlyMissing = False

        Dim isFiltered As Boolean = (Not rdoShowAll.Checked) OrElse (Not String.IsNullOrWhiteSpace(txtSearch.Text)) OrElse chkHideMicrosoftEntries.Checked OrElse filterOnlyNew OrElse filterOnlyMissing
        If Not isFiltered Then
            lblStatusCount.Text = $"{totalCount} {itemWord} ({enabledCount} enabled, {disabledCount} disabled)"
        Else
            lblStatusCount.Text = $"Showing {shownCount} of {totalCount} {itemWord} ({enabledCount} enabled, {disabledCount} disabled)"
        End If

        If statusBoldFont Is Nothing Then
            statusBoldFont = New Font(statusStripMain.Font, FontStyle.Bold)
        End If

        ' Visa klickbar "X new"-etikett endast när nya poster finns (fet stil när filtret är aktivt)
        lblStatusNew.Text = $"{newCount} new"
        lblStatusNew.Visible = (newCount > 0)
        lblStatusNew.Font = If(filterOnlyNew, statusBoldFont, statusStripMain.Font)

        ' Visa klickbar "X missing"-etikett endast när trasiga poster finns (fet stil när filtret är aktivt)
        lblStatusMissing.Text = $"{missingCount} missing"
        lblStatusMissing.Visible = (missingCount > 0)
        lblStatusMissing.Font = If(filterOnlyMissing, statusBoldFont, statusStripMain.Font)

        Dim isAdmin As Boolean = IsRunningAsAdministrator()
        lblStatusUserRole.Text = If(isAdmin, "Administrator", "Standard user")
        ' Gör "Standard user" klickbar som en länk för att enkelt starta om som administratör
        lblStatusUserRole.IsLink = Not isAdmin
        lblStatusUserRole.ToolTipText = If(isAdmin, "Running with Administrator privileges", "Click to restart as Administrator")
        UpdateSelectionStatusHint()
    End Sub

    Private Sub lblStatusNew_Click(sender As Object, e As EventArgs) Handles lblStatusNew.Click
        ' Växla snabbfilter för att enbart visa nya ("New") poster
        filterOnlyNew = Not filterOnlyNew
        If filterOnlyNew Then filterOnlyMissing = False
        PopulateListViewFromFilter()
    End Sub

    Private Sub lblStatusMissing_Click(sender As Object, e As EventArgs) Handles lblStatusMissing.Click
        ' Växla snabbfilter för att enbart visa trasiga poster (saknad målfil)
        filterOnlyMissing = Not filterOnlyMissing
        If filterOnlyMissing Then filterOnlyNew = False
        PopulateListViewFromFilter()
    End Sub

    Private Sub lblStatusUserRole_Click(sender As Object, e As EventArgs) Handles lblStatusUserRole.Click
        ' Starta om som administratör när användaren klickar på "Standard user" i statusraden
        If Not IsRunningAsAdministrator() Then
            PromptRestartAsAdministrator()
        End If
    End Sub

    Private Sub lblStatusHelp_Click(sender As Object, e As EventArgs) Handles lblStatusHelp.Click
        ' Öppna Hjälp / Kortkommandon & Om-rutan via länken i statusraden
        ShowHelpAboutDialog()
    End Sub

    '--------------------------------------------------------------------------
    'ANVÄNDARENS EGNA STATUS-TAGGAR OCH ANTECKNINGAR (Status & Notes):
    '--------------------------------------------------------------------------

    ' Fyller undermenyn "Set tag" i högerklicksmenyn med alla tillgängliga taggval och deras Alt-genvägar (Alt+1..9, Alt+0)
    Private Sub InitializeStatusSubMenu()
        SetStatusToolStripMenuItem.DropDownItems.Clear()
        For i As Integer = 0 To userStatusValues.Length - 1
            Dim keyHint As String = If(i = 9, "Alt+0", $"Alt+{i + 1}")
            Dim item As New ToolStripMenuItem(userStatusValues(i)) With {
                .ShortcutKeyDisplayString = keyHint
            }
            AddHandler item.Click, AddressOf StatusSubMenuItem_Click
            SetStatusToolStripMenuItem.DropDownItems.Add(item)
        Next
    End Sub

    Private Sub StatusSubMenuItem_Click(sender As Object, e As EventArgs)
        ' Sätter vald tagg på markerad rad och sparar lokalt i notes.cfg
        Dim mi As ToolStripMenuItem = TryCast(sender, ToolStripMenuItem)
        If mi Is Nothing Then Return
        ApplyTagToSelectedItem(mi.Text)
    End Sub

    ' Applicerar en vald tagg på den markerade raden i ListView och sparar till notes.cfg
    Private Sub ApplyTagToSelectedItem(tagValue As String)
        If lvwStartupItems.SelectedItems.Count = 0 Then Return
        Dim selectedItem As ListViewItem = lvwStartupItems.SelectedItems(0)
        Dim sp As StartupProgram = TryCast(selectedItem.Tag, StartupProgram)
        If sp Is Nothing Then Return

        sp.UserStatus = tagValue
        UpdateUserNoteCacheAndSave(sp)

        If filterOnlyNew AndAlso Not String.Equals(sp.UserStatus, "New", StringComparison.OrdinalIgnoreCase) Then
            ' Om "X new"-filtret är aktivt och posten just taggats bort från New, uppdatera den filtrerade vyn
            Dim remainingNew As Integer = Enumerable.Count(startupPrograms, Function(p) String.Equals(p.UserStatus, "New", StringComparison.OrdinalIgnoreCase))
            If remainingNew = 0 Then filterOnlyNew = False
            PopulateListViewFromFilter()
        Else
            If selectedItem.SubItems.Count > StatusColumnIndex Then
                selectedItem.SubItems(StatusColumnIndex).Text = sp.UserStatus
                lvwStartupItems.Invalidate(selectedItem.Bounds)
            End If
            UpdateStatusBar()
        End If
    End Sub

    Private Sub EditNoteToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles EditNoteToolStripMenuItem.Click
        ' Öppnar en enkel dialogruta för att skriva eller ändra egen anteckning på markerad rad
        If lvwStartupItems.SelectedItems.Count = 0 Then Return
        Dim selectedItem As ListViewItem = lvwStartupItems.SelectedItems(0)
        Dim sp As StartupProgram = TryCast(selectedItem.Tag, StartupProgram)
        If sp Is Nothing Then Return

        Dim updatedNote As String = sp.UserNote
        If ShowEditNoteDialog(sp.Name, updatedNote) Then
            sp.UserNote = updatedNote
            UpdateUserNoteCacheAndSave(sp)

            If selectedItem.SubItems.Count > NotesColumnIndex Then
                selectedItem.SubItems(NotesColumnIndex).Text = sp.UserNote
                lvwStartupItems.Invalidate(selectedItem.Bounds)
            End If
        End If
    End Sub

    ' Visar en DPI-skalad dialogruta för att redigera anteckning för en autostartpost
    Private Function ShowEditNoteDialog(itemName As String, ByRef noteText As String) As Boolean
        Dim dpiScale As Single = Me.DeviceDpi / 96.0F
        Dim S As Func(Of Integer, Integer) = Function(px As Integer) CInt(Math.Round(px * dpiScale))

        Using dlg As New Form()
            dlg.Text = "Edit note"
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False
            dlg.ShowInTaskbar = False
            dlg.BackColor = Color.White
            dlg.Font = New Font("Segoe UI", 9.5F)
            dlg.ClientSize = New Size(S(460), S(165))

            Dim lblPrompt As New Label() With {
                .Text = $"Note for '{itemName}':",
                .Location = New Point(S(16), S(16)),
                .Size = New Size(S(428), S(24)),
                .AutoEllipsis = True
            }

            Dim txtNote As New TextBox() With {
                .Text = If(noteText, ""),
                .Location = New Point(S(16), S(48)),
                .Size = New Size(S(428), S(30)),
                .MaxLength = 500
            }

            Dim btnClear As New Button() With {
                .Text = "Clear",
                .Location = New Point(S(16), S(104)),
                .Size = New Size(S(90), S(36)),
                .UseVisualStyleBackColor = True
            }
            AddHandler btnClear.Click, Sub()
                                           txtNote.Clear()
                                           txtNote.Focus()
                                       End Sub

            Dim btnSave As New Button() With {
                .Text = "Save",
                .DialogResult = DialogResult.OK,
                .Location = New Point(S(244), S(104)),
                .Size = New Size(S(95), S(36)),
                .UseVisualStyleBackColor = True
            }

            Dim btnCancel As New Button() With {
                .Text = "Cancel",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(S(349), S(104)),
                .Size = New Size(S(95), S(36)),
                .UseVisualStyleBackColor = True
            }

            dlg.Controls.AddRange({lblPrompt, txtNote, btnClear, btnSave, btnCancel})
            dlg.AcceptButton = btnSave
            dlg.CancelButton = btnCancel

            If dlg.ShowDialog(Me) = DialogResult.OK Then
                noteText = txtNote.Text.Replace(vbTab, " ").Replace(vbCrLf, " ").Replace(vbLf, " ").Replace(vbCr, " ").Trim()
                Return True
            End If
            Return False
        End Using
    End Function

    ' Returnerar sökvägen till filen för Status & Notes i användarens AppData\Roaming (följer ej med vid kopiering av exe-mappen)
    Private Function GetUserNotesFilePath() As String
        Return Path.Combine(GetSettingsDirectory(), "notes.cfg")
    End Function

    ' Bygger en stabil nyckel (Source|Name) så att Status & Notes alltid matchar rätt post oavsett ID eller sortering
    Private Function GetStartupItemNoteKey(sp As StartupProgram) As String
        Dim baseSource As String = If(Not String.IsNullOrEmpty(sp.PhysicalLocationWhenEnabled), sp.PhysicalLocationWhenEnabled, sp.PhysicalLocation)
        Return If(baseSource, "") & "|" & If(sp.Name, "")
    End Function

    ' Returnerar fysisk Enabled-sökväg för en Location-sträng (används för att flytta med Status/Notes vid namn-/platsbyte i Edit)
    Private Function GetEnabledPhysicalLocationForShortcut(shortcutLocation As String, savedFilePath As String) As String
        Select Case shortcutLocation
            Case "Current User\Windows Registry\Run"
                Return "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run"
            Case "Current User\Windows Registry\Run Once"
                Return "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\RunOnce"
            Case "All Users\Windows Registry\Run (32-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"
            Case "All Users\Windows Registry\Run Once (32-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce"
            Case "All Users\Windows Registry\Run (64-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run"
            Case "All Users\Windows Registry\Run Once (64-bit)"
                Return "HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\RunOnce"
            Case "Current User\Startup Folder", "All Users\Startup Folder"
                Return If(savedFilePath, "")
            Case Else
                Return ""
        End Select
    End Function

    ' Returnerar textfärg för respektive tagg i Tag-kolumnen (mörka, tydliga toner med hög kontrast mot både vitt och pastell)
    Private Function GetTagTextColor(tagText As String, defaultColor As Color) As Color
        Select Case If(tagText, "").Trim()
            Case "OK"
                Return Color.FromArgb(0, 135, 45)    ' Mörkgrön (godkänd)
            Case "Required", "System", "Mine"
                Return Color.FromArgb(30, 90, 168)   ' Mörkblå (behåll / egen / system)
            Case "Look Up", "For Now"
                Return Color.FromArgb(111, 66, 193)  ' Mörklila (kolla upp / tillfälligt)
            Case "Fishy"
                Return Color.FromArgb(200, 90, 0)    ' Mörk orange (misstänkt)
            Case "New"
                Return Color.FromArgb(154, 107, 0)   ' Mörk guld/ockra (ny sedan förra starten)
            Case Else
                Return defaultColor                  ' Keep Disabled, Bloat och "-" följer radens vanliga färg
        End Select
    End Function

    ' Läser in användarens sparade Tag & Notes från notes.cfg
    Private Sub LoadUserNotes()
        userNotesCache.Clear()
        Try
            Dim filePath As String = GetUserNotesFilePath()
            If Not File.Exists(filePath) Then Return

            For Each line As String In File.ReadAllLines(filePath, Encoding.UTF8)
                If String.IsNullOrWhiteSpace(line) Then Continue For
                Dim parts As String() = line.Split(New Char() {CChar(vbTab)}, 3)
                If parts.Length < 2 Then Continue For

                Dim key As String = parts(0)
                Dim statusVal As String = parts(1).Trim()
                Dim noteVal As String = If(parts.Length >= 3, parts(2).Trim(), "")
                ' Behandla gammalt "New" eller tomt värde som otaggat ("-"), samt översätt ev. gammal "Fishy?" till "Fishy"
                If String.IsNullOrEmpty(statusVal) OrElse String.Equals(statusVal, "New", StringComparison.OrdinalIgnoreCase) Then
                    statusVal = "-"
                ElseIf String.Equals(statusVal, "Fishy?", StringComparison.OrdinalIgnoreCase) Then
                    statusVal = "Fishy"
                End If

                userNotesCache(key) = Tuple.Create(statusVal, noteVal)
            Next
        Catch
            ' Ignorera om filen inte kan läsas
        End Try
    End Sub

    ' Sparar alla Tag & Notes till notes.cfg i %LocalAppData%\StartupManager
    Private Sub SaveUserNotes()
        Try
            Dim filePath As String = GetUserNotesFilePath()
            Dim dir As String = Path.GetDirectoryName(filePath)
            If Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If

            Dim lines As New List(Of String)()
            For Each kvp In userNotesCache
                Dim statusVal As String = If(String.IsNullOrEmpty(kvp.Value.Item1) OrElse String.Equals(kvp.Value.Item1, "New", StringComparison.OrdinalIgnoreCase), "-", kvp.Value.Item1)
                Dim noteVal As String = If(kvp.Value.Item2, "").Replace(vbTab, " ").Replace(vbCrLf, " ").Replace(vbLf, " ").Replace(vbCr, " ")
                If Not String.Equals(statusVal, "-", StringComparison.OrdinalIgnoreCase) OrElse Not String.IsNullOrEmpty(noteVal) Then
                    lines.Add(kvp.Key & vbTab & statusVal & vbTab & noteVal)
                End If
            Next

            File.WriteAllLines(filePath, lines, New UTF8Encoding(True))
        Catch
            ' Ignorera skrivfel så att UI inte kraschar
        End Try
    End Sub

    ' Uppdaterar cachen och sparar notes.cfg när användaren ändrar Tag eller Note på en rad
    Private Sub UpdateUserNoteCacheAndSave(sp As StartupProgram)
        Dim key As String = GetStartupItemNoteKey(sp)
        ' När användaren aktivt sätter en tagg (inkl. "-") räknas posten som sedd under sessionen
        seenItemsCache.Add(key)

        Dim isUntagged As Boolean = String.IsNullOrEmpty(sp.UserStatus) OrElse
                                    String.Equals(sp.UserStatus, "-", StringComparison.OrdinalIgnoreCase) OrElse
                                    String.Equals(sp.UserStatus, "New", StringComparison.OrdinalIgnoreCase)
        If isUntagged AndAlso String.IsNullOrEmpty(sp.UserNote) Then
            userNotesCache.Remove(key)
        Else
            Dim tagToStore As String = If(isUntagged, "-", sp.UserStatus)
            userNotesCache(key) = Tuple.Create(tagToStore, sp.UserNote)
        End If
        SaveUserNotes()
    End Sub

    ' Applicerar eventuell sparad Tag och Note på ett nyinladdat StartupProgram-objekt (nyupptäckta otaggade poster får automatiskt "New")
    Private Sub ApplySavedUserNoteAndStatus(sp As StartupProgram)
        Dim key As String = GetStartupItemNoteKey(sp)
        Dim saved As Tuple(Of String, String) = Nothing
        Dim savedTag As String = "-"
        Dim savedNote As String = ""

        If userNotesCache.TryGetValue(key, saved) Then
            savedTag = If(String.IsNullOrEmpty(saved.Item1), "-", saved.Item1)
            savedNote = If(saved.Item2, "")
        End If

        sp.UserNote = savedNote

        If Not String.Equals(savedTag, "-", StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.Equals(savedTag, "New", StringComparison.OrdinalIgnoreCase) Then
            sp.UserStatus = savedTag
        ElseIf hasBaselineSeenFile AndAlso Not seenItemsCache.Contains(key) Then
            ' Posten fanns inte vid förra programkörningen -> markera automatiskt som "New" under denna session
            sp.UserStatus = "New"
        Else
            sp.UserStatus = "-"
        End If
    End Sub

    ' Returnerar sökvägen till filen för tidigare sedda autostartposter (används för automatisk "New"-detektion)
    Private Function GetSeenItemsFilePath() As String
        Return Path.Combine(GetSettingsDirectory(), "seen.cfg")
    End Function

    ' Läser in tidigare sedda poster från seen.cfg vid start (första gången skapas ingen "New"-flod på befintliga poster)
    Private Sub LoadSeenItems()
        seenItemsCache.Clear()
        hasBaselineSeenFile = False
        Try
            Dim filePath As String = GetSeenItemsFilePath()
            If Not File.Exists(filePath) Then Return

            hasBaselineSeenFile = True
            For Each line As String In File.ReadAllLines(filePath, Encoding.UTF8)
                If Not String.IsNullOrWhiteSpace(line) Then
                    seenItemsCache.Add(line.Trim())
                End If
            Next
        Catch
            hasBaselineSeenFile = False
        End Try
    End Sub

    ' Sparar alla aktuella och under sessionen visade poster (inkl. t.ex. Show scheduled tasks som sedan kryssats ur) som sedda vid stängning
    Private Sub SaveSeenItems()
        Try
            For Each key As String In seenThisSession
                seenItemsCache.Add(key)
            Next
            For Each sp As StartupProgram In startupPrograms
                seenItemsCache.Add(GetStartupItemNoteKey(sp))
            Next

            Dim filePath As String = GetSeenItemsFilePath()
            Dim dir As String = Path.GetDirectoryName(filePath)
            If Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If

            File.WriteAllLines(filePath, seenItemsCache, New UTF8Encoding(True))
        Catch
            ' Ignorera skrivfel vid stängning
        End Try
    End Sub

    '--------------------------------------------------------------------------
    'HJÄLP / KORTKOMMANDON & OM-RUTA (F1):
    '--------------------------------------------------------------------------
    Private Sub ShowHelpAboutDialog()
        ' Skala alla mått utifrån skärmens DPI så att text och knappar aldrig överlappar på t.ex. 4K med 175% skalning
        Dim dpiScale As Single = Me.DeviceDpi / 96.0F
        Dim S As Func(Of Integer, Integer) = Function(px As Integer) CInt(Math.Round(px * dpiScale))

        Using dlg As New Form()
            dlg.Text = "Help & About - " & Me.Text.Replace(" (Administrator)", "")
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False
            dlg.ShowInTaskbar = False
            dlg.BackColor = Color.White
            dlg.Font = New Font("Segoe UI", 9.5F)
            dlg.ClientSize = New Size(S(528), S(590))

            ' Rubrikdel med programmets ikon, namn och beskrivning (med god marginal mellan titel och underrubrik)
            Dim picIcon As New PictureBox() With {
                .Location = New Point(S(20), S(18)),
                .Size = New Size(S(48), S(48)),
                .SizeMode = PictureBoxSizeMode.StretchImage,
                .Image = If(Me.Icon IsNot Nothing, Me.Icon.ToBitmap(), Nothing)
            }

            Dim lblTitle As New Label() With {
                .Text = Me.Text.Replace(" (Administrator)", ""),
                .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold),
                .AutoSize = True,
                .Location = New Point(S(80), S(16))
            }

            Dim lblSubtitle As New Label() With {
                .Text = "Manage Windows 10 / 11 startup items (Registry, Startup Folders, Microsoft Store apps & Task Scheduler).",
                .ForeColor = Color.DimGray,
                .Location = New Point(S(80), S(52)),
                .Size = New Size(S(428), S(46))
            }

            ' Textblock med alla kortkommandon och tips
            Dim txtInfo As New TextBox() With {
                .Multiline = True,
                .ReadOnly = True,
                .BorderStyle = BorderStyle.FixedSingle,
                .BackColor = Color.FromArgb(250, 250, 250),
                .Font = New Font("Consolas", 9.5F),
                .Location = New Point(S(20), S(108)),
                .Size = New Size(S(488), S(412)),
                .ScrollBars = ScrollBars.Vertical,
                .TabStop = False
            }

            Dim sb As New StringBuilder()
            sb.AppendLine("KEYBOARD SHORTCUTS")
            sb.AppendLine("--------------------------------------------------------")
            sb.AppendLine("  F1            Help & About")
            sb.AppendLine("  F5            Refresh list")
            sb.AppendLine("  Insert        Add new startup item")
            sb.AppendLine("  Enter / F2    Edit selected item")
            sb.AppendLine("  Space         Enable / Disable selected item")
            sb.AppendLine("  Delete        Delete selected item")
            sb.AppendLine("  Ctrl+R        Run selected item now")
            sb.AppendLine("  Ctrl+F        Focus Quick filter (Esc to clear)")
            sb.AppendLine("  Ctrl+C        Copy selected item as text")
            sb.AppendLine("  Ctrl+O        Open file folder in Explorer")
            sb.AppendLine("  Ctrl+I        Open Windows File properties")
            sb.AppendLine("  Alt+1..9 / 0  Set tag on row (Alt+1=OK, Alt+0=-)")
            sb.AppendLine()
            sb.AppendLine("TIPS & COLORS")
            sb.AppendLine("--------------------------------------------------------")
            sb.AppendLine("  * Drag & Drop any .exe or .lnk file onto the window")
            sb.AppendLine("    to quickly add it as a new startup item.")
            sb.AppendLine("  * Right-click any column header to show/hide extra")
            sb.AppendLine("    columns (Description, File Version, Modified,")
            sb.AppendLine("    Digital Signature, Notes) or reset columns.")
            sb.AppendLine("  * Tag & Notes: right-click a row or press Alt+1..9/0")
            sb.AppendLine("    to tag it (OK, Required, System, Mine,")
            sb.AppendLine("    Keep Disabled, Bloat, Look Up, For Now, Fishy, -)")
            sb.AppendLine("    or add a note. New items show 'New' automatically")
            sb.AppendLine("    until tagged or next restart (saved in AppData\Roaming).")
            sb.AppendLine("  * Tag colors  = Green (OK), Blue (Required/System/")
            sb.AppendLine("                  Mine), Purple (Look Up/For Now),")
            sb.AppendLine("                  Orange (Fishy), Gold (New)")
            sb.AppendLine("  * Gray text   = Disabled item")
            sb.AppendLine("  * Red text    = Target file missing (broken entry)")
            sb.AppendLine("  * Pastel rows = Grouped by location")
            sb.AppendLine("  * Click 'Standard user' in the status bar to")
            sb.AppendLine("    restart as Administrator when needed.")
            txtInfo.Text = sb.ToString()

            ' Upphovsrättstext längst ner till vänster på samma rad som Close-knappen
            Dim lblCopyright As New Label() With {
                .Text = "Freeware by Nicce Inc. 2026-2027",
                .ForeColor = Color.DimGray,
                .AutoSize = True,
                .Location = New Point(S(20), S(543))
            }

            Dim btnOk As New Button() With {
                .Text = "Close",
                .DialogResult = DialogResult.Cancel,
                .TextAlign = ContentAlignment.MiddleCenter,
                .Size = New Size(S(115), S(38)),
                .Location = New Point(S(393), S(534)),
                .UseVisualStyleBackColor = True
            }

            dlg.Controls.AddRange({picIcon, lblTitle, lblSubtitle, txtInfo, lblCopyright, btnOk})
            dlg.CancelButton = btnOk
            dlg.AcceptButton = btnOk
            dlg.ShowDialog(Me)
        End Using
    End Sub

    ' Visar en diskret förklaring i statusraden när markerad rad saknar målfil eller inte kan redigeras/raderas
    Private Sub UpdateSelectionStatusHint()
        Dim hint As String = ""

        If lvwStartupItems.SelectedItems.Count > 0 Then
            Dim sp As StartupProgram = TryCast(lvwStartupItems.SelectedItems(0).Tag, StartupProgram)
            If sp IsNot Nothing Then
                If sp.IsFileMissing Then
                    hint = "Target file not found (broken entry)"
                ElseIf sp.IsStoreApp AndAlso sp.IsPolicyLocked Then
                    hint = "Store app is locked by system policy"
                ElseIf sp.IsStoreApp Then
                    hint = "Store apps cannot be edited or deleted"
                ElseIf sp.IsScheduledTask Then
                    hint = "Scheduled tasks must be edited/deleted in Task Scheduler"
                ElseIf sp.IsPolicyRun Then
                    hint = "Policy entries can only be enabled, disabled, or deleted"
                ElseIf Not CanEditStartupProgram(sp) Then
                    hint = "Enable this item to edit it"
                End If
            End If
        End If

        lblStatusHint.Text = hint
        lblStatusHint.Visible = Not String.IsNullOrEmpty(hint)
    End Sub

    '--------------------------------------------------------------------------
    'HJÄLPMETODER FÖR UAC / ADMINISTRATÖRSRÄTTIGHETER:
    '--------------------------------------------------------------------------

    ' Kontrollerar om programmet körs med administratörsrättigheter
    Private Function IsRunningAsAdministrator() As Boolean
        Using identity As WindowsIdentity = WindowsIdentity.GetCurrent()
            Dim principal As New WindowsPrincipal(identity)
            Return principal.IsInRole(WindowsBuiltInRole.Administrator)
        End Using
    End Function

    ' Frågar användaren om programmet ska startas om som administratör vid åtkomst nekad (t.ex. för All Users-poster)
    Private Sub PromptRestartAsAdministrator()
        If IsRunningAsAdministrator() Then
            MessageBox.Show("Access was denied even when running as Administrator.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        Dim result As DialogResult = MessageBox.Show(
            "Administrator privileges are required to modify this item (e.g. All Users entries)." & vbCrLf & vbCrLf &
            "Do you want to restart Startup Manager as Administrator?" & vbCrLf &
            "(Note: If you sign in with a different admin account, 'Current User' will show that account's startup items.)",
            "Administrator Privileges Required",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning)

        If result = DialogResult.Yes Then
            RestartAsAdministrator()
        End If
    End Sub

    ' Startar om programmet med administratörsrättigheter via UAC ("runas")
    Private Sub RestartAsAdministrator()
        ' Släpp single-instance-mutexen tillfälligt så att den nya administratörsinstansen kan starta utan att blockeras
        My.Application.ReleaseSingleInstanceMutex()
        Try
            Dim startInfo As New ProcessStartInfo() With {
                .FileName = Application.ExecutablePath,
                .Arguments = "--restarting",
                .UseShellExecute = True,
                .Verb = "runas"
            }
            Process.Start(startInfo)
            Application.Exit()
        Catch ex As Exception
            ' Användaren avbröt UAC-dialogen eller så kunde processen inte startas – återta mutexen för nuvarande instans
            My.Application.TryAcquireSingleInstanceMutex(0)
            MessageBox.Show($"Could not restart as Administrator: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

End Class
