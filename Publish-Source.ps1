param([switch]$Push)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!(Get-Command git -ErrorAction SilentlyContinue)){throw 'Install Git for Windows and sign in to GitHub first.'}
# Clone the existing public repository to a fresh folder; never force push or include user data.
$dest=Join-Path (Split-Path $root -Parent) ('sf-autoclicker-github-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
& git clone https://github.com/Simonfas/autoclicker.git $dest
if($LASTEXITCODE -ne 0){throw 'Clone failed'}
# Copy reviewed source files only, not profiles, binaries, build outputs or signing credentials.
$allow=@('*.cs','*.ps1','*.bat','*.md','LICENSE','app.manifest','release-repository.txt','.gitignore')
foreach($pattern in $allow){Get-ChildItem -LiteralPath $root -Filter $pattern -File -Force | Where-Object {$_.Name -notmatch '(?i)[._-](old|bak|backup|copy)([._-].*)?\.cs$'} | Copy-Item -Destination $dest -Force}
$folders=@('.github','sdk','languages','installer','distribution','docs','benchmarks','tools','website')
foreach($name in $folders){
    $source=Join-Path $root $name
    Get-ChildItem -LiteralPath $source -Recurse -File -Force | ForEach-Object {
        $relative=$_.FullName.Substring($root.Length).TrimStart('\','/')
        if($relative -notmatch '(^|[\\/])(bin|obj|dist|downloads|generated|TestResults|benchmark-output|\.vs)([\\/]|$)' -and $_.Extension -in @('.cs','.csproj','.props','.ps1','.md','.lang','.iss','.csv','.svg','.png','.gif','.html','.js','.css','.yml','.yaml','.json')) {
            $target=Join-Path $dest $relative
            New-Item -ItemType Directory -Force (Split-Path $target -Parent) | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $target -Force
        }
    }
}
& git -C $dest add --all
if($LASTEXITCODE -ne 0){throw 'git add failed'}
& git -C $dest diff --cached --stat
Write-Host "Review staged changes and privacy in $dest."
if($Push){
    if((Read-Host 'Type PUBLISH to commit and push source to public main') -cne 'PUBLISH'){throw 'Canceled'}
    & git -C $dest commit -m 'Add SF Autoclicker 1.2.0 development source'
    if($LASTEXITCODE -ne 0){throw 'Commit failed'}
    & git -C $dest push origin HEAD:main
    if($LASTEXITCODE -ne 0){throw 'Push failed'}
}else{Write-Host "After review, use git -C `"$dest`" commit -m 'Add development source' and git -C `"$dest`" push origin HEAD:main"}
