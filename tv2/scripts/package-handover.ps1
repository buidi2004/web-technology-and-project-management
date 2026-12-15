$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$workspaceRoot=(Get-Location).Path
$deliveryPath=[IO.Path]::GetFullPath((Join-Path $workspaceRoot 'delivery'))
if(!$deliveryPath.StartsWith($workspaceRoot+[IO.Path]::DirectorySeparatorChar)){throw 'Invalid delivery path'}
New-Item -ItemType Directory -Force -Path $deliveryPath | Out-Null
$zipPath=Join-Path $deliveryPath 'TV2-M2-handover.zip'
$excludedDirs=@('node_modules','bin','obj','.local','.git','dist','test-results','playwright-report','delivery')
$excludedFiles=@('.env','docker-compose.override.yml')
$files=[Collections.Generic.List[IO.FileInfo]]::new()
function AddSourceFiles([string]$directory){
 foreach($entry in Get-ChildItem -LiteralPath $directory -Force){
  if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){continue}
  if($entry.PSIsContainer){if($entry.Name -notin $excludedDirs){AddSourceFiles $entry.FullName}}
  elseif($entry.Name -notin $excludedFiles -and $entry.Extension -notin @('.zip','.tsbuildinfo')){$files.Add($entry)}
 }
}
AddSourceFiles $workspaceRoot
Add-Type -AssemblyName System.IO.Compression
if(Test-Path -LiteralPath $zipPath){Remove-Item -LiteralPath $zipPath -Force}
$stream=[IO.File]::Open($zipPath,[IO.FileMode]::CreateNew)
$zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
$manifest=[Collections.Generic.List[string]]::new()
try{
 foreach($file in $files|Sort-Object FullName){
  $relative=[IO.Path]::GetRelativePath($workspaceRoot,$file.FullName).Replace('\','/')
  $entry=$zip.CreateEntry($relative,[IO.Compression.CompressionLevel]::Optimal)
  $target=$entry.Open();$source=[IO.File]::Open($file.FullName,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
  try{
   $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($source)).ToLowerInvariant()
   $manifest.Add("$hash  $relative");$source.Position=0;$source.CopyTo($target)
  }finally{$source.Dispose();$target.Dispose()}
 }
 $entry=$zip.CreateEntry('HANDOVER-MANIFEST.sha256')
 $writer=[IO.StreamWriter]::new($entry.Open(),[Text.UTF8Encoding]::new($false))
 try{$writer.WriteLine(($manifest -join "`n"))}finally{$writer.Dispose()}
}finally{$zip.Dispose();$stream.Dispose()}
Write-Output "Source package: $zipPath ($($files.Count) files). Secrets and generated dependencies excluded."
