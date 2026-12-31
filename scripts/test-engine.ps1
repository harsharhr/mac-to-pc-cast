# Checks a bundled engine folder using ONLY its own files, the way it will run
# on a PC that has no MSYS2 or GStreamer installed.
#
#   test-engine.ps1 -Engine <engine folder>
param([Parameter(Mandatory)][string]$Engine)

$ErrorActionPreference = 'Stop'
$Engine = (Resolve-Path $Engine).Path
$bin = Join-Path $Engine 'bin'

# Same environment the app sets (see EngineLocator.BundleEnvironment), with
# everything else removed from PATH.
$env:PATH = "$bin;$env:SystemRoot\System32;$env:SystemRoot"
$env:GST_PLUGIN_SYSTEM_PATH_1_0 = Join-Path $Engine 'lib\gstreamer-1.0'
$env:GST_PLUGIN_PATH_1_0 = ''
$env:GST_PLUGIN_PATH = ''
$env:GST_PLUGIN_SCANNER_1_0 = Join-Path $Engine 'libexec\gstreamer-1.0\gst-plugin-scanner.exe'
$env:GST_REGISTRY_1_0 = Join-Path ([IO.Path]::GetTempPath()) "mtpc-gst-registry-$PID.bin"

$elements = @(
  'appsrc', 'queue', 'typefind', 'decodebin',
  'avdec_aac', 'avdec_alac', 'audioconvert', 'audioresample', 'volume',
  'autoaudiosink', 'wasapisink', 'wasapi2sink',
  'avdec_h264', 'avdec_h265', 'h264parse', 'h265parse',
  'videoconvert', 'videoscale', 'autovideosink', 'd3d11videosink', 'd3d12videosink'
)

Write-Host '== GStreamer elements'
$missing = @()
foreach ($element in $elements) {
  & (Join-Path $bin 'gst-inspect-1.0.exe') --exists $element
  if ($LASTEXITCODE -ne 0) { $missing += $element }
}
if ($missing.Count) { throw "Missing GStreamer elements: $($missing -join ', ')" }
Write-Host "All $($elements.Count) elements load."

Write-Host '== uxplay.exe -v'
$version = (& (Join-Path $bin 'uxplay.exe') -v 2>&1 | Out-String)
Write-Host $version
if ($version -notmatch 'UxPlay') { throw 'uxplay.exe did not print its version. A DLL is probably missing.' }

Write-Host '== Start the engine and wait until it listens'
$out = Join-Path ([IO.Path]::GetTempPath()) "mtpc-uxplay-$PID.out"
$err = Join-Path ([IO.Path]::GetTempPath()) "mtpc-uxplay-$PID.err"
$process = Start-Process -FilePath (Join-Path $bin 'uxplay.exe') -ArgumentList '-n', 'CI-Test', '-nh' `
  -RedirectStandardOutput $out -RedirectStandardError $err -PassThru -WindowStyle Hidden
$ready = $false
for ($i = 0; $i -lt 40 -and -not $process.HasExited; $i++) {
  Start-Sleep -Milliseconds 500
  if ((Test-Path $out) -and (Select-String -Path $out -SimpleMatch 'Initialized server socket(s)' -Quiet)) {
    $ready = $true
    break
  }
}
if (-not $process.HasExited) { $process.Kill() ; $process.WaitForExit() }
Write-Host '--- engine output ---'
Get-Content $out, $err -ErrorAction SilentlyContinue | Write-Host
Write-Host '---------------------'
if (-not $ready) { throw 'The engine did not reach "Initialized server socket(s)".' }
Write-Host 'Engine starts and listens.'
