# Compila o Dock.exe com o csc.exe do .NET Framework (vem no Windows). Uso: powershell -File ferramentas\compilar.ps1
# Depois da primeira vez, o próprio Dock gera a versão nova (menu ⋯ do cartão Dock ▸ Gerar Dock.exe).
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$tmp = Join-Path $env:TEMP 'dock-compilar'
New-Item -ItemType Directory -Force $tmp | Out-Null
$saida = Join-Path $tmp 'Dock.exe'
$icone = Join-Path $tmp 'dock.ico'
$ref = '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll', '/r:System.Web.Extensions.dll'

# 1) ícone: um exe mínimo com o desenho do Dock grava o .ico (o mesmo código que o Dock usa para os outros)
$fonteIcone = Join-Path $tmp 'icone.cs'
@'
static class GerarIcone { static void Main(string[] a) { Tema.Aplicar("grafite"); IconeArquivo.Gravar(Icones.Caminhos["dock"], a[0]); } }
'@ | Set-Content -Encoding UTF8 $fonteIcone
$exeIcone = Join-Path $tmp 'icone.exe'
& $csc /nologo /codepage:65001 /target:exe /out:$exeIcone $ref "$raiz\src\Icones.cs" "$raiz\src\Tema.cs" "$raiz\src\IconeArquivo.cs" "$raiz\src\Catalogo.cs" $fonteIcone 2>&1 | Out-Null
$args2 = @()
if ($LASTEXITCODE -eq 0) { & $exeIcone $icone; if (Test-Path $icone) { $args2 = @("/win32icon:$icone") } }

# 2) o Dock
& $csc /nologo /codepage:65001 /target:winexe /optimize+ $ref $args2 "/out:$saida" "$raiz\src\*.cs"
if ($LASTEXITCODE -ne 0) { Write-Host 'Falhou.'; exit 1 }
$destino = Join-Path $raiz 'Dock.exe'
if (Test-Path $destino) {
    $velho = Join-Path $raiz 'Dock.old.exe'
    if (Test-Path $velho) { Remove-Item $velho -Force -ErrorAction SilentlyContinue }
    try { Copy-Item $saida $destino -Force } catch { Move-Item $destino $velho -Force; Copy-Item $saida $destino -Force }
} else { Copy-Item $saida $destino }
(Get-Item $destino).LastWriteTime = Get-Date
Write-Host "Dock.exe gerado."
