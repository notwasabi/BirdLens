param([Parameter(Mandatory=$true)][string]$Managed,[Parameter(Mandatory=$true)][string]$Package,[Parameter(Mandatory=$true)][string[]]$Previous)
$ErrorActionPreference='Stop'
$original='5ECA629AF8BF5EFE7B0CC082AB91839B28C327FEBD19A6AE491FA2F190D01A98'
$patched='E9CA682FD92DFE4C2C873DFD53E4C4C0B16709DD88190ABF98351DF1F1B2A958'
$root=Join-Path (Get-Location).Path ("BirdLens 测试 "+[guid]::NewGuid().ToString('N').Substring(0,8))
$m="$root\Birdwatching Notebook_Data\Managed"
$f="$m\Assembly-CSharp.dll";$b="$f.birdlens.original";$t="$f.birdlens.sha256";$p="$m\BirdLens.dll"
function Check-Value($ok,$msg){if(!$ok){throw $msg}}
function Read-Digest($path){if(Test-Path -LiteralPath $path){(Get-FileHash -LiteralPath $path).Hash}else{'-'}}
function Read-State{(@($f,$b,$t,$p)|ForEach-Object {Read-Digest $_}) -join ','}
function Run-Setup($folder,$action='install',$fail=$false){
 $out=& "$folder\Setup.exe" $action $root 2>&1
 if(($LASTEXITCODE -ne 0) -ne $fail){throw "$action $out"}
 return "$out"
}
function Verify-Install{
 Check-Value ((Read-Digest $f) -eq $patched -and (Read-Digest $b) -eq $original -and (Read-Digest $p) -eq (Read-Digest "$Package\BirdLens.dll") -and (Get-Content $t -Raw) -eq $patched) 'install'
}
function Verify-Restore{
 $null=Run-Setup $Package restore
 Check-Value ((Read-State) -eq "$original,-,-,-") 'restore'
}
function Verify-Refusal{
 $state=Read-State
 $null=Run-Setup $Package install $true
 Check-Value ((Read-State) -eq $state) 'refusal changed files'
}
Check-Value ((Read-Digest "$Managed\Assembly-CSharp.dll") -eq $original) 'need clean game files'
New-Item -ItemType Directory $m|Out-Null
New-Item -ItemType File "$root\Birdwatching Notebook.exe"|Out-Null
Copy-Item "$Managed\*.dll" $m
foreach($v in $Previous){
 $null=Run-Setup $v
 Check-Value ((Read-Digest $p) -eq (Read-Digest "$v\BirdLens.dll")) 'old installer'
 $null=Run-Setup $Package
 Verify-Install
 Verify-Restore
 "PASS direct upgrade and restore $v"
}
foreach($mask in 0..7){
 if($mask -band 1){Set-Content $b 'stale'}
 if($mask -band 2){Set-Content $t 'old stamp'}
 if($mask -band 4){Copy-Item "$($Previous[0])\BirdLens.dll" $p}
 $before=@{};foreach($item in $b,$t,$p){if(Test-Path $item){$before[$item]=Read-Digest $item}}
 $null=Run-Setup $Package
 Verify-Install
 foreach($item in $before.Keys){
 $saved=Get-ChildItem "$root\BirdLens-Backups" -Recurse -Filter ((Split-Path $item -Leaf)+'.bak') |Where-Object {(Read-Digest $_.FullName) -eq $before[$item]}
 Check-Value ($null -ne $saved) 'missing archive'
 }
 Verify-Restore
 "PASS residual mask $mask"
}
$null=Run-Setup $Previous[-1]
Copy-Item "$Managed\Assembly-CSharp.dll" $f -Force
$null=Run-Setup $Package
Verify-Install
$state=Read-State
$out=Run-Setup $Package
Check-Value ($state -eq (Read-State) -and $out.Contains('无需重复安装')) 'same version'
Set-Content $p 'broken'
Set-Content $t 'broken'
$null=Run-Setup $Package
Verify-Install
Remove-Item -LiteralPath $p
$null=Run-Setup $Package
Verify-Install
'PASS Steam verify, same version, damaged files and missing DLL'
Set-Content $b 'invalid'
Verify-Refusal
Remove-Item -LiteralPath $b
Verify-Refusal
Copy-Item "$Managed\Assembly-CSharp.dll" $b
Set-Content $f 'unknown'
Set-Content $t (Read-Digest $f)
Verify-Refusal
'PASS invalid/missing original and unknown assembly with matching stamp'
Copy-Item "$Managed\Assembly-CSharp.dll" $f -Force
Verify-Restore
Set-Content $b 'stale'
Set-Content $t 'read-only'
$lock=[IO.File]::Open($t,'Open','Read','Read')
try{Verify-Refusal}finally{$lock.Dispose()}
'PASS rollback after locked stamp'
Verify-Restore
"Test directory: $root"

