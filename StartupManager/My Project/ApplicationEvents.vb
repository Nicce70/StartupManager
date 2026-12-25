Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Security.AccessControl
Imports System.Security.Principal
Imports System.Threading
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.ApplicationServices

Namespace My

    ' Hanterar single-instance-kontroll vid uppstart så att endast en instans av Startup Manager kan köras åt gången
    Partial Friend Class MyApplication

        ' Namngiven mutex i aktuell Windows-session (delas mellan vanlig användare och administratör i samma skrivbordssession)
        Private Const SingleInstanceMutexName As String = "Local\StartupManager_SingleInstance_555246d9-97bf-4c44-bcdd-d811978e766c"
        Private Shared singleInstanceMutex As Mutex = Nothing

        Private Const SW_RESTORE As Integer = 9

        <DllImport("user32.dll")>
        Private Shared Function IsIconic(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function ShowWindow(hWnd As IntPtr, nCmdShow As Integer) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
        End Function

        ' Kontrollerar vid uppstart om en annan instans redan körs; varnar och avbryter i så fall starten
        Private Sub MyApplication_Startup(sender As Object, e As StartupEventArgs) Handles Me.Startup
            ' Vid omstart som administratör väntar vi kort tills den föregående instansen hunnit avsluta
            Dim isRestarting As Boolean = False
            For Each arg As String In e.CommandLine
                If String.Equals(arg, "--restarting", StringComparison.OrdinalIgnoreCase) Then
                    isRestarting = True
                    Exit For
                End If
            Next

            Dim waitMs As Integer = If(isRestarting, 5000, 0)
            If Not TryAcquireSingleInstanceMutex(waitMs) Then
                ' Försök lyfta fram det redan öppna Startup Manager-fönstret innan varningen visas
                BringExistingInstanceToFront()

                MessageBox.Show(
                    "Startup Manager is already running." & vbCrLf & vbCrLf &
                    "Only one instance of Startup Manager can run at a time.",
                    "Startup Manager",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                e.Cancel = True
            End If
        End Sub

        ' Frigör mutexen snyggt när programmet avslutas
        Private Sub MyApplication_Shutdown(sender As Object, e As EventArgs) Handles Me.Shutdown
            ReleaseSingleInstanceMutex()
        End Sub

        ' Försöker ta ägarskap över single-instance-mutexen (returnerar False om en annan instans redan äger den)
        Friend Function TryAcquireSingleInstanceMutex(Optional waitMs As Integer = 0) As Boolean
            If singleInstanceMutex IsNot Nothing Then Return True

            Dim candidateMutex As Mutex = Nothing
            Try
                ' Tillåt både vanlig användare och administratör i samma session att kontrollera samma mutex
                Dim allowEveryoneRule As New MutexAccessRule(
                    New SecurityIdentifier(WellKnownSidType.WorldSid, Nothing),
                    MutexRights.FullControl,
                    AccessControlType.Allow)
                Dim securitySettings As New MutexSecurity()
                securitySettings.AddAccessRule(allowEveryoneRule)

                Dim createdNew As Boolean = False
                candidateMutex = New Mutex(False, SingleInstanceMutexName, createdNew, securitySettings)

                Dim hasHandle As Boolean = False
                Try
                    hasHandle = candidateMutex.WaitOne(waitMs, False)
                Catch ex As AbandonedMutexException
                    ' Föregående instans avslutades oväntat och släppte mutexen -> denna instans har nu ägarskapet
                    hasHandle = True
                End Try

                If hasHandle Then
                    singleInstanceMutex = candidateMutex
                    candidateMutex = Nothing
                    Return True
                End If

                Return False
            Catch ex As UnauthorizedAccessException
                ' Mutexen ägs redan av en annan instans med högre behörighet (t.ex. administratör)
                Return False
            Finally
                If candidateMutex IsNot Nothing Then
                    candidateMutex.Dispose()
                End If
            End Try
        End Function

        ' Släpper single-instance-mutexen (anropas vid avslut samt direkt före omstart som administratör)
        Friend Sub ReleaseSingleInstanceMutex()
            If singleInstanceMutex IsNot Nothing Then
                Try
                    singleInstanceMutex.ReleaseMutex()
                Catch
                End Try
                Try
                    singleInstanceMutex.Dispose()
                Catch
                End Try
                singleInstanceMutex = Nothing
            End If
        End Sub

        ' Letar upp en redan körande Startup Manager-process och lyfter fram dess huvudfönster
        Private Sub BringExistingInstanceToFront()
            Try
                Dim currentProcess As Process = Process.GetCurrentProcess()
                For Each proc As Process In Process.GetProcessesByName(currentProcess.ProcessName)
                    Try
                        If proc.Id <> currentProcess.Id AndAlso proc.MainWindowHandle <> IntPtr.Zero Then
                            If IsIconic(proc.MainWindowHandle) Then
                                ShowWindow(proc.MainWindowHandle, SW_RESTORE)
                            End If
                            SetForegroundWindow(proc.MainWindowHandle)
                            Exit For
                        End If
                    Finally
                        proc.Dispose()
                    End Try
                Next
            Catch
                ' Ignorera om fönstret inte kan lyftas fram (t.ex. mellan vanlig användare och administratör)
            End Try
        End Sub

    End Class

End Namespace
