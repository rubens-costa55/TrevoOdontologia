@echo off
chcp 65001 >nul
title Instalação - Trevo Odontologia
cd /d "%~dp0"

echo.
echo   ================================================
echo     Trevo Odontologia - Instalação
echo   ================================================
echo.

if not exist "%~dp0arquivos\TrevoOdontologia.exe" (
    echo   Os arquivos do programa não foram encontrados.
    echo.
    echo   Primeiro extraia o arquivo .zip:
    echo   clique com o botão direito no .zip, escolha "Extrair tudo"
    echo   e depois abra o INSTALAR.bat de dentro da pasta extraída.
    echo.
    pause
    exit /b 1
)

tasklist /fi "imagename eq TrevoOdontologia.exe" 2>nul | find /i "TrevoOdontologia.exe" >nul
if not errorlevel 1 (
    echo   O Trevo Odontologia está aberto.
    echo   Feche o programa e rode o INSTALAR.bat de novo.
    echo.
    pause
    exit /b 1
)

set "DESTINO=%LOCALAPPDATA%\Programs\Trevo Odontologia"

rem Atualização: guarda uma cópia dos dados antes de trocar o programa.
set "DADOS=%LOCALAPPDATA%\TrevoOdontologia"
if exist "%DADOS%\trevo.db" (
    echo   Guardando uma cópia dos dados antes de atualizar...
    copy /y "%DADOS%\trevo.db" "%DADOS%\trevo_antes_da_atualizacao.db" >nul
)

echo   Copiando o programa...
robocopy "%~dp0arquivos" "%DESTINO%" /MIR /R:2 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 (
    echo.
    echo   Não foi possível copiar os arquivos. Reinicie o computador e tente de novo.
    echo.
    pause
    exit /b 1
)

echo   Criando os atalhos...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$d = $env:DESTINO; Get-ChildItem -LiteralPath $d -Recurse -File | Unblock-File;" ^
  "$s = New-Object -ComObject WScript.Shell;" ^
  "foreach ($p in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {" ^
  "  $l = $s.CreateShortcut((Join-Path $p 'Trevo Odontologia.lnk'));" ^
  "  $l.TargetPath = (Join-Path $d 'TrevoOdontologia.exe');" ^
  "  $l.WorkingDirectory = $d;" ^
  "  $l.IconLocation = (Join-Path $d 'TrevoOdontologia.exe') + ',0';" ^
  "  $l.Description = 'Trevo Odontologia';" ^
  "  $l.Save() }"

echo.
echo   Pronto! O Trevo Odontologia foi instalado.
echo   Para abrir, use o atalho "Trevo Odontologia" na área de trabalho.
echo.
echo   Abrindo o programa...
start "" "%DESTINO%\TrevoOdontologia.exe"
timeout /t 5 >nul
