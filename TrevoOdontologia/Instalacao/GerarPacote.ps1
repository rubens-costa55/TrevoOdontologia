# Gera o pacote de entrega: Entrega\Trevo Odontologia <versão>.zip
# Uso (na pasta do repositório):  powershell -ExecutionPolicy Bypass -File TrevoOdontologia\Instalacao\GerarPacote.ps1
$ErrorActionPreference = 'Stop'

$instalacao = $PSScriptRoot
$projeto    = Join-Path $instalacao '..\TrevoOdontologia\TrevoOdontologia.csproj' | Resolve-Path
$raiz       = Join-Path $instalacao '..\..' | Resolve-Path
$entrega    = Join-Path $raiz 'Entrega'

[xml]$csproj = Get-Content $projeto
$versao = ($csproj.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ }) | Select-Object -First 1
if (-not $versao) { $versao = '1.0.0' }

$pasta = Join-Path $entrega 'Trevo Odontologia'
$zip   = Join-Path $entrega "Trevo Odontologia $versao.zip"

Write-Host "Gerando a versão $versao..."
if (Test-Path $pasta) { Remove-Item $pasta -Recurse -Force }
if (Test-Path $zip)   { Remove-Item $zip -Force }
New-Item -ItemType Directory -Force $pasta | Out-Null

dotnet publish $projeto -c Release -r win-x64 --self-contained true -o (Join-Path $pasta 'arquivos') -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'A publicação falhou.' }

# INSTALAR.bat com quebras de linha do Windows; LEIA-ME como está.
$bat = (Get-Content (Join-Path $instalacao 'INSTALAR.bat') -Raw -Encoding UTF8) -replace "`r?`n", "`r`n"
[IO.File]::WriteAllText((Join-Path $pasta 'INSTALAR.bat'), $bat, (New-Object Text.UTF8Encoding $false))
$leia = (Get-Content (Join-Path $instalacao 'LEIA-ME.txt') -Raw -Encoding UTF8) -replace "`r?`n", "`r`n"
[IO.File]::WriteAllText((Join-Path $pasta 'LEIA-ME.txt'), $leia, (New-Object Text.UTF8Encoding $true))

Compress-Archive -Path $pasta -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $pasta -Recurse -Force

$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Pronto: $zip ($mb MB)"
