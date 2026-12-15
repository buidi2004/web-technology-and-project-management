$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$headers=@{'X-Dev-User'='10000000-0000-0000-0000-000000000001'}
$endpoint='http://127.0.0.1:5082/api/v1/students/me'
try {$existing=Invoke-RestMethod -Uri $endpoint -Headers $headers} catch {
 if([int]$_.Exception.Response.StatusCode -ne 404){throw}
 $inputBody=Get-Content contracts/v1/fixtures/student-profile-input.json -Raw
 $existing=Invoke-RestMethod -Method Put -Uri $endpoint -Headers $headers -Body $inputBody -ContentType 'application/json; charset=utf-8'
}
$list=Invoke-RestMethod -Uri "$endpoint/cvs?includeArchived=true" -Headers $headers
if(!$list.items.Count){
 $client=[Net.Http.HttpClient]::new();$client.DefaultRequestHeaders.Add('X-Dev-User',$headers['X-Dev-User'])
 $form=[Net.Http.MultipartFormDataContent]::new()
 $content=[Net.Http.ByteArrayContent]::new([IO.File]::ReadAllBytes((Join-Path (Get-Location) 'contracts/v1/fixtures/cv-demo-frontend.pdf')))
 $content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new('application/pdf')
 $form.Add($content,'file','cv-demo-frontend.pdf')
 try {
  $response=$client.PostAsync("$endpoint/cvs",$form).GetAwaiter().GetResult()
  $null=$response.EnsureSuccessStatusCode()
  $cv=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
 } finally {$form.Dispose();$client.Dispose()}
 $existing=Invoke-RestMethod -Uri $endpoint -Headers $headers
 $body=@{cvId=$cv.cvId;expectedVersion=$existing.version}|ConvertTo-Json
 $null=Invoke-RestMethod -Method Put -Uri "$endpoint/default-cv" -Headers $headers -Body $body -ContentType 'application/json'
}
Write-Output 'Demo profile/CV ready; re-running keeps existing user data.'
