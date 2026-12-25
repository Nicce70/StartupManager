Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Security.Cryptography.X509Certificates

'------------------------------------------------------------------------------
'HJÄLPMODUL FÖR VERIFIERING AV DIGITALA SIGNATURER (Authenticode + Windows .cat):
'------------------------------------------------------------------------------
Friend Module SignatureVerifier

    Private ReadOnly WINTRUST_ACTION_GENERIC_VERIFY_V2 As New Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}")
    Private Const WTD_UI_NONE As UInteger = 2UI
    Private Const WTD_REVOKE_NONE As UInteger = 0UI
    Private Const WTD_CHOICE_FILE As UInteger = 1UI
    Private Const WTD_CHOICE_CATALOG As UInteger = 2UI
    Private Const WTD_STATEACTION_VERIFY As UInteger = 1UI
    Private Const WTD_STATEACTION_CLOSE As UInteger = 2UI
    Private Const WTD_CACHE_ONLY_URL_RETRIEVAL As UInteger = &H1000UI

    ' Vanliga WinVerifyTrust-returkoder som betyder att filen helt saknar inbäddad signatur (t.ex. osignerad .exe eller .bat-skript)
    Private Const TRUST_E_NOSIGNATURE As Integer = &H800B0100
    Private Const TRUST_E_PROVIDER_UNKNOWN As Integer = &H800B0001
    Private Const TRUST_E_SUBJECT_FORM_UNKNOWN As Integer = &H800B0003

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure WINTRUST_FILE_INFO
        Public cbStruct As UInteger
        <MarshalAs(UnmanagedType.LPWStr)> Public pcwszFilePath As String
        Public hFile As IntPtr
        Public pgKnownSubject As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure WINTRUST_CATALOG_INFO
        Public cbStruct As UInteger
        Public dwCatalogVersion As UInteger
        <MarshalAs(UnmanagedType.LPWStr)> Public pcwszCatalogFilePath As String
        <MarshalAs(UnmanagedType.LPWStr)> Public pcwszMemberTag As String
        <MarshalAs(UnmanagedType.LPWStr)> Public pcwszMemberFilePath As String
        Public hMemberFile As IntPtr
        Public pbCalculatedFileHash As IntPtr
        Public cbCalculatedFileHash As UInteger
        Public pcCatalogContext As IntPtr
        Public hCatAdmin As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure WINTRUST_DATA
        Public cbStruct As UInteger
        Public pPolicyCallbackData As IntPtr
        Public pSIPClientData As IntPtr
        Public dwUIChoice As UInteger
        Public fdwRevocationChecks As UInteger
        Public dwUnionChoice As UInteger
        Public pInfoStruct As IntPtr
        Public dwStateAction As UInteger
        Public hWVTStateData As IntPtr
        <MarshalAs(UnmanagedType.LPWStr)> Public pwszURLReference As String
        Public dwProvFlags As UInteger
        Public dwUIContext As UInteger
        Public pSignatureSettings As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure CATALOG_INFO
        Public cbStruct As UInteger
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=260)> Public wszCatalogFile As String
    End Structure

    <DllImport("wintrust.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function WinVerifyTrust(hwnd As IntPtr, <[In]()> ByRef pgActionID As Guid, ByRef pWVTData As WINTRUST_DATA) As Integer
    End Function

    <DllImport("wintrust.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function CryptCATAdminAcquireContext2(ByRef phCatAdmin As IntPtr, pgSubsystem As IntPtr, <MarshalAs(UnmanagedType.LPWStr)> pwszHashAlgorithm As String, pStrongHashPolicy As IntPtr, dwFlags As UInteger) As Boolean
    End Function

    <DllImport("wintrust.dll", SetLastError:=True)>
    Private Function CryptCATAdminReleaseContext(hCatAdmin As IntPtr, dwFlags As UInteger) As Boolean
    End Function

    <DllImport("wintrust.dll", SetLastError:=True)>
    Private Function CryptCATAdminCalcHashFromFileHandle2(hCatAdmin As IntPtr, hFile As IntPtr, ByRef pcbHash As UInteger, pbHash As Byte(), dwFlags As UInteger) As Boolean
    End Function

    <DllImport("wintrust.dll", SetLastError:=True)>
    Private Function CryptCATAdminEnumCatalogFromHash(hCatAdmin As IntPtr, pbHash As Byte(), cbHash As UInteger, dwFlags As UInteger, ByRef phPrevCatInfo As IntPtr) As IntPtr
    End Function

    <DllImport("wintrust.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function CryptCATCatalogInfoFromContext(hCatInfo As IntPtr, ByRef psCatInfo As CATALOG_INFO, dwFlags As UInteger) As Boolean
    End Function

    <DllImport("wintrust.dll", SetLastError:=True)>
    Private Function CryptCATAdminReleaseCatalogContext(hCatAdmin As IntPtr, hCatInfo As IntPtr, dwFlags As UInteger) As Boolean
    End Function

    ' Läser ut signatärens namn (CN / SimpleName) ur en signerad fil eller Windows .cat-katalog
    Private Function GetSignerName(filePath As String) As String
        Try
            Dim cert As X509Certificate = X509Certificate.CreateFromSignedFile(filePath)
            Using cert2 As New X509Certificate2(cert)
                Dim cn As String = cert2.GetNameInfo(X509NameType.SimpleName, False)
                If Not String.IsNullOrWhiteSpace(cn) Then Return cn.Trim()
            End Using
        Catch
            ' Returnera tom sträng om certifikatnamnet inte kunde läsas ut
        End Try
        Return ""
    End Function

    ' Kontrollerar först inbäddad Authenticode-signatur och därefter Windows säkerhetskataloger (.cat)
    Public Function VerifyFileSignature(filePath As String) As String
        If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then
            Return ""
        End If

        Try
            ' 1. Kontrollera inbäddad Authenticode-signatur lokalt (utan nätverksfördröjning)
            Dim fi As New WINTRUST_FILE_INFO() With {
                .cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_FILE_INFO))),
                .pcwszFilePath = filePath
            }
            Dim pFi As IntPtr = Marshal.AllocHGlobal(Marshal.SizeOf(fi))
            Try
                Marshal.StructureToPtr(fi, pFi, False)
                Dim wtd As New WINTRUST_DATA() With {
                    .cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_DATA))),
                    .dwUIChoice = WTD_UI_NONE,
                    .fdwRevocationChecks = WTD_REVOKE_NONE,
                    .dwUnionChoice = WTD_CHOICE_FILE,
                    .pInfoStruct = pFi,
                    .dwStateAction = WTD_STATEACTION_VERIFY,
                    .dwProvFlags = WTD_CACHE_ONLY_URL_RETRIEVAL
                }
                Dim action As Guid = WINTRUST_ACTION_GENERIC_VERIFY_V2
                Dim res As Integer = WinVerifyTrust(IntPtr.Zero, action, wtd)
                wtd.dwStateAction = WTD_STATEACTION_CLOSE
                WinVerifyTrust(IntPtr.Zero, action, wtd)

                If res = 0 Then
                    Dim signer As String = GetSignerName(filePath)
                    Return If(String.IsNullOrEmpty(signer), "Verified", $"Verified ({signer})")
                End If

                ' Om filen hade en signatur men den inte är giltig/betrodd
                If res <> TRUST_E_NOSIGNATURE AndAlso res <> TRUST_E_SUBJECT_FORM_UNKNOWN AndAlso res <> TRUST_E_PROVIDER_UNKNOWN Then
                    Return "Invalid signature"
                End If
            Finally
                Marshal.FreeHGlobal(pFi)
            End Try

            ' 2. Ingen inbäddad signatur: kontrollera om filen är katalogsignerad i Windows (.cat, vanligt i System32)
            Dim hCatAdmin As IntPtr = IntPtr.Zero
            If CryptCATAdminAcquireContext2(hCatAdmin, IntPtr.Zero, "SHA256", IntPtr.Zero, 0UI) Then
                Try
                    Using fs As FileStream = File.OpenRead(filePath)
                        Dim fileHandle As IntPtr = fs.SafeFileHandle.DangerousGetHandle()
                        Dim hashSize As UInteger = 0UI
                        CryptCATAdminCalcHashFromFileHandle2(hCatAdmin, fileHandle, hashSize, Nothing, 0UI)

                        If hashSize > 0UI Then
                            Dim hashBytes(CInt(hashSize) - 1) As Byte
                            If CryptCATAdminCalcHashFromFileHandle2(hCatAdmin, fileHandle, hashSize, hashBytes, 0UI) Then
                                Dim prev As IntPtr = IntPtr.Zero
                                Dim hCatInfo As IntPtr = CryptCATAdminEnumCatalogFromHash(hCatAdmin, hashBytes, hashSize, 0UI, prev)

                                If hCatInfo <> IntPtr.Zero Then
                                    Try
                                        Dim ci As New CATALOG_INFO() With {.cbStruct = CUInt(Marshal.SizeOf(GetType(CATALOG_INFO)))}
                                        If CryptCATCatalogInfoFromContext(hCatInfo, ci, 0UI) Then
                                            Dim memberTag As String = BitConverter.ToString(hashBytes).Replace("-", "")
                                            Dim wci As New WINTRUST_CATALOG_INFO() With {
                                                .cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_CATALOG_INFO))),
                                                .pcwszCatalogFilePath = ci.wszCatalogFile,
                                                .pcwszMemberTag = memberTag,
                                                .pcwszMemberFilePath = filePath,
                                                .hMemberFile = fileHandle,
                                                .hCatAdmin = hCatAdmin
                                            }
                                            Dim pWci As IntPtr = Marshal.AllocHGlobal(Marshal.SizeOf(wci))
                                            Try
                                                Marshal.StructureToPtr(wci, pWci, False)
                                                Dim wtd As New WINTRUST_DATA() With {
                                                    .cbStruct = CUInt(Marshal.SizeOf(GetType(WINTRUST_DATA))),
                                                    .dwUIChoice = WTD_UI_NONE,
                                                    .fdwRevocationChecks = WTD_REVOKE_NONE,
                                                    .dwUnionChoice = WTD_CHOICE_CATALOG,
                                                    .pInfoStruct = pWci,
                                                    .dwStateAction = WTD_STATEACTION_VERIFY,
                                                    .dwProvFlags = WTD_CACHE_ONLY_URL_RETRIEVAL
                                                }
                                                Dim action As Guid = WINTRUST_ACTION_GENERIC_VERIFY_V2
                                                Dim res As Integer = WinVerifyTrust(IntPtr.Zero, action, wtd)
                                                wtd.dwStateAction = WTD_STATEACTION_CLOSE
                                                WinVerifyTrust(IntPtr.Zero, action, wtd)

                                                If res = 0 Then
                                                    Dim signer As String = GetSignerName(ci.wszCatalogFile)
                                                    Return If(String.IsNullOrEmpty(signer), "Verified (Catalog)", $"Verified ({signer})")
                                                End If

                                                Return "Invalid signature"
                                            Finally
                                                Marshal.FreeHGlobal(pWci)
                                            End Try
                                        End If
                                    Finally
                                        CryptCATAdminReleaseCatalogContext(hCatAdmin, hCatInfo, 0UI)
                                    End Try
                                End If
                            End If
                        End If
                    End Using
                Finally
                    CryptCATAdminReleaseContext(hCatAdmin, 0UI)
                End Try
            End If

            Return "Not signed"
        Catch
            Return ""
        End Try
    End Function

End Module
