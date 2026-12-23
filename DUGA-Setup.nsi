Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "WinVer.nsh"
!include "FileFunc.nsh"
!include "Sections.nsh"

!ifndef VERSION
!define VERSION "2.81"
!endif
!ifndef VERSION_FULL
!define VERSION_FULL "2.81.0.0"
!endif
!ifndef APP_EXE
!define APP_EXE "DUGA.exe"
!endif
!ifndef APP_ICON
!define APP_ICON "DUGA-Orb.ico"
!endif
!ifndef OUTPUT_EXE
!define OUTPUT_EXE "DUGA-Setup-Core-${VERSION}.exe"
!endif

Name "DUGA ${VERSION}"
OutFile "${OUTPUT_EXE}"
InstallDir "$LOCALAPPDATA\Programs\DUGA"
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /SOLID lzma
VIProductVersion "${VERSION_FULL}"
VIAddVersionKey /LANG=1033 "ProductName" "DUGA"
VIAddVersionKey /LANG=1033 "FileDescription" "DUGA installer"
VIAddVersionKey /LANG=1033 "FileVersion" "${VERSION_FULL}"
VIAddVersionKey /LANG=1033 "ProductVersion" "${VERSION_FULL}"
VIAddVersionKey /LANG=1033 "CompanyName" "DUGA"
VIAddVersionKey /LANG=1033 "LegalCopyright" "DUGA"

!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\DUGA"
!define RUN_KEY "Software\Microsoft\Windows\CurrentVersion\Run"
!define INSTANCE_MUTEX "Local\FrostLine-Lens-Desktop-Widget"
!define MUI_ICON "${APP_ICON}"
!define MUI_UNICON "${APP_ICON}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\DUGA.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!define MUI_LANGDLL_REGISTRY_ROOT HKCU
!define MUI_LANGDLL_REGISTRY_KEY "${UNINSTALL_KEY}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "Installer Language"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Russian"

LangString CloseDuga ${LANG_ENGLISH} "Exit DUGA from its system tray menu and try again. Your shortcuts and settings will be kept."
LangString CloseDuga ${LANG_RUSSIAN} "Закройте DUGA через меню значка в трее и повторите попытку. Ярлыки и настройки сохранятся."
LangString CoreName ${LANG_ENGLISH} "DUGA (required)"
LangString CoreName ${LANG_RUSSIAN} "DUGA (обязательно)"
LangString DesktopName ${LANG_ENGLISH} "Desktop shortcut"
LangString DesktopName ${LANG_RUSSIAN} "Ярлык на рабочем столе"
LangString InstallError ${LANG_ENGLISH} "Could not write DUGA. Make sure the app is closed and the installation folder is writable."
LangString InstallError ${LANG_RUSSIAN} "Не удалось записать DUGA. Проверьте, что программа закрыта и папка доступна для записи."
LangString RemoveError ${LANG_ENGLISH} "Could not remove DUGA. Close the program and retry."
LangString RemoveError ${LANG_RUSSIAN} "Не удалось удалить DUGA. Закройте программу и повторите попытку."
LangString WrongPath ${LANG_ENGLISH} "This uninstaller must be run from DUGA's installation folder."
LangString WrongPath ${LANG_RUSSIAN} "Запустите удаление из папки установленной DUGA."

!macro CheckClosed
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "${INSTANCE_MUTEX}") p.r0'
  ${If} $0 != 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(CloseDuga)" /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
!macroend



Section "$(CoreName)" SEC_CORE
  SectionIn RO
  !insertmacro CheckClosed
  ClearErrors
  SetOutPath "$INSTDIR"
  SetOverwrite on
  File /oname=DUGA.exe "${APP_EXE}"
  IfErrors install_failed
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors install_failed
  ; Only migrate an already enabled startup entry owned by this installation.
  ReadRegStr $0 HKCU "${RUN_KEY}" "FrostLineLens"
  StrCmp $0 '$\"$INSTDIR\DUGA.exe$\"' 0 +2
    WriteRegStr HKCU "${RUN_KEY}" "FrostLineLens" '$\"$INSTDIR\DUGA.exe$\" --startup'
  ClearErrors
  CreateDirectory "$SMPROGRAMS\DUGA"
  CreateShortcut "$SMPROGRAMS\DUGA\DUGA.lnk" "$INSTDIR\DUGA.exe"
  CreateShortcut "$SMPROGRAMS\DUGA\Uninstall DUGA.lnk" "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "DUGA"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "DUGA"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\DUGA.exe"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" 1024
  IfErrors install_failed
  Goto install_done
install_failed:
  MessageBox MB_OK|MB_ICONSTOP "$(InstallError)" /SD IDOK
  SetErrorLevel 1
  Abort
install_done:
SectionEnd

Section /o "$(DesktopName)" SEC_DESKTOP
  IfFileExists "$DESKTOP\DUGA (Installed).lnk" desktop_done
  CreateShortcut "$DESKTOP\DUGA (Installed).lnk" "$INSTDIR\DUGA.exe"
  IfErrors desktop_done
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "DesktopLinkCreated" 1
desktop_done:
SectionEnd

Function .onInit
  SetShellVarContext current
  StrCpy $INSTDIR "$LOCALAPPDATA\Programs\DUGA"
  !insertmacro CheckClosed
  !insertmacro MUI_LANGDLL_DISPLAY
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/DESKTOP" $R1
  IfErrors +2
    SectionSetFlags ${SEC_DESKTOP} ${SF_SELECTED}
FunctionEnd

Function un.onInit
  SetShellVarContext current
  !insertmacro MUI_UNGETLANGUAGE
  StrCmp $INSTDIR "$LOCALAPPDATA\Programs\DUGA" +3
    MessageBox MB_OK|MB_ICONSTOP "$(WrongPath)" /SD IDOK
    Abort
  !insertmacro CheckClosed
FunctionEnd

Section "Uninstall"
  !insertmacro CheckClosed
  ClearErrors
  Delete "$INSTDIR\DUGA.exe"
  IfErrors remove_failed
  IfFileExists "$INSTDIR\DUGA.exe" remove_failed
  ; Do not remove a startup entry pointing at a portable copy.
  ReadRegStr $0 HKCU "${RUN_KEY}" "FrostLineLens"
  StrCmp $0 '$\"$INSTDIR\DUGA.exe$\"' startup_remove
  StrCmp $0 '$\"$INSTDIR\DUGA.exe$\" --startup' 0 +2
  startup_remove:
    DeleteRegValue HKCU "${RUN_KEY}" "FrostLineLens"
  ; Delete only our own shortcuts and files. Never remove the user data folder.
  Delete "$SMPROGRAMS\DUGA\DUGA.lnk"
  Delete "$SMPROGRAMS\DUGA\Uninstall DUGA.lnk"
  RMDir "$SMPROGRAMS\DUGA"
  ReadRegDWORD $0 HKCU "${UNINSTALL_KEY}" "DesktopLinkCreated"
  StrCmp $0 1 0 +2
    Delete "$DESKTOP\DUGA (Installed).lnk"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Goto remove_done
remove_failed:
  MessageBox MB_OK|MB_ICONSTOP "$(RemoveError)" /SD IDOK
  SetErrorLevel 1
  Abort
remove_done:
SectionEnd
