$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$src=Join-Path $root 'docs/media'
foreach($name in @('main.png','automation.png','profiles.png','demo.gif')){if(!(Test-Path (Join-Path $src $name))){throw "Capture real Windows media first: $name"}}
$dest=Join-Path $root 'website/media'; New-Item -ItemType Directory -Force $dest | Out-Null
foreach($name in @('main.png','automation.png','profiles.png','demo.gif')){Copy-Item -LiteralPath (Join-Path $src $name) -Destination $dest -Force}
$gallery=@'
<!-- media:start -->
## Screenshots and demonstration

![Main window](docs/media/main.png)
![Automation window](docs/media/automation.png)
![Profiles](docs/media/profiles.png)
![Recorded demonstration](docs/media/demo.gif)
<!-- media:end -->
'@
$readme=Join-Path $root 'README.md'; $text=Get-Content -Raw $readme
if($text -match '(?s)<!-- media:start -->.*?<!-- media:end -->'){$text=$text -replace '(?s)<!-- media:start -->.*?<!-- media:end -->',$gallery}else{$text=$text.Replace('## Distribution and code signing policy',"$gallery`r`n`r`n## Distribution and code signing policy")}
Set-Content -LiteralPath $readme -Value $text -Encoding UTF8
Set-Content -LiteralPath (Join-Path $root "website/media.js") -Encoding ASCII -Value "window.SF_MEDIA = {ready:true};"
Write-Host 'Media copied. Review source, version and privacy before publishing.'
