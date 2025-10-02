$ErrorActionPreference = 'Stop'
try {
$fileContent = [System.IO.File]::ReadAllText('PluginLoaderProcessorApplication.cs', [System.Text.Encoding]::UTF8)
if ([string]::IsNullOrEmpty($fileContent)) {
throw 'File content is empty or null'
}
$hasher = [System.Security.Cryptography.SHA256]::Create()
$hashBytes = $hasher.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($fileContent))
$hash = [System.BitConverter]::ToString($hashBytes) -replace '-', ''
Write-Output $hash.ToLower()
$hasher.Dispose()
} catch {
Write-Error 'Hash generation failed'
exit 1
}
