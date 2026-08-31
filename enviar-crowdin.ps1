$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

Write-Host 'Projeto Crowdin 915767 - upload dos 11 pacotes oficiais'
Write-Host 'O token será usado apenas nesta execução e não será gravado.'
$secureToken = Read-Host 'Cole o novo token do Crowdin' -AsSecureString
$tokenPtr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureToken)
try {
  $env:CROWDIN_API_TOKEN = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($tokenPtr)
  $temporaryConfig = Join-Path $env:TEMP 'crowdin-upload-minimal.yml'
  $projectConfig = Join-Path $PSScriptRoot '.crowdin.yml'
  $configBackup = Join-Path $PSScriptRoot '.crowdin.yml.upload-backup'
  if (Test-Path -LiteralPath $projectConfig) { Move-Item -LiteralPath $projectConfig -Destination $configBackup -Force }
  @(
    'project_id: 915767'
    'base_path: C:/'
    'base_url: https://api.crowdin.com'
  ) | Set-Content -LiteralPath $temporaryConfig -Encoding utf8
  $languages = @(
    @{Crowdin='ar'; Local='ar-SA'; Folder='MiddleEast/ArabicLocale'}, @{Crowdin='cs'; Local='cs-CZ'; Folder='Europe/CzechLocale'}, @{Crowdin='da'; Local='da-DK'; Folder='Europe/DanishLocale'},
    @{Crowdin='nl'; Local='nl-NL'; Folder='Europe/DutchLocale'}, @{Crowdin='pt-PT'; Local='pt-PT'; Folder='Europe/EuropeanPortugueseLocale'}, @{Crowdin='fi'; Local='fi-FI'; Folder='Europe/FinnishLocale'},
    @{Crowdin='el'; Local='el-GR'; Folder='Europe/GreekLocale'}, @{Crowdin='hi'; Local='hi-IN'; Folder='Asia/HindiLocale'}, @{Crowdin='hu'; Local='hu-HU'; Folder='Europe/HungarianLocale'},
    @{Crowdin='id'; Local='id-ID'; Folder='Asia/IndonesianLocale'}, @{Crowdin='no'; Local='nb-NO'; Folder='Europe/NorwegianLocale'}, @{Crowdin='fa'; Local='fa-IR'; Folder='MiddleEast/PersianLocalization'},
    @{Crowdin='ro'; Local='ro-RO'; Folder='Europe/RomanianLocale'}, @{Crowdin='ca'; Local='ca-ES'; Folder='Europe/SpainRegionalLocale'}, @{Crowdin='eu'; Local='eu-ES'; Folder='Europe/SpainRegionalLocale'}, @{Crowdin='gl'; Local='gl-ES'; Folder='Europe/SpainRegionalLocale'}, @{Crowdin='sv-SE'; Local='sv-SE'; Folder='Europe/SwedishLocale'},
    @{Crowdin='tr'; Local='tr-TR'; Folder='Europe/TurkishLocale'}
  )
  $packs = @(
    @{Source='City Stations.json'; LocalFolder='City Stations'; Dest='/Creator Packs/City Stations.json'},
    @{Source='Dragon.json'; LocalFolder='Dragon Gate'; Dest='/Creator Packs/Dragon Gate.json'},
    @{Source='Leisure.json'; LocalFolder='Leisure Venues'; Dest='/Creator Packs/Leisure Venues.json'},
    @{Source='Mediterranean.json'; LocalFolder='Mediterranean Heritage'; Dest='/Creator Packs/Mediterranean Heritage.json'},
    @{Source='Modern.json'; LocalFolder='Modern Architecture'; Dest='/Creator Packs/Modern Architecture.json'},
    @{Source='Office.json'; LocalFolder='Office Evolution'; Dest='/Creator Packs/Office Evolution.json'},
    @{Source='Skyscrapers.json'; LocalFolder='Skyscrapers'; Dest='/Creator Packs/Skyscrapers.json'},
    @{Source='Supply.json'; LocalFolder='Supply Chains'; Dest='/Creator Packs/Supply Chains.json'},
    @{Source='Urban.json'; LocalFolder='Urban Promenades'; Dest='/Creator Packs/Urban Promenades.json'},
    @{Source='Bridges.json'; LocalFolder='Bridges & Ports'; Dest='/DLC/Bridges & Ports.json'}
  )
  foreach ($entry in $languages) {
    $language = $entry.Crowdin
    $localCode = $entry.Local
    $stageCode = if ($language -eq 'no') { 'no-NO' } else { $localCode }
    Write-Host "A enviar $language ($localCode)..."
    $stageRoot = Join-Path $env:TEMP "crowdin-stage-$language"
    Remove-Item -LiteralPath $stageRoot -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Path $stageRoot -Force | Out-Null
    $stageBase = (($stageRoot) -replace '\\','/')
    $configLines = @('project_id: 915767',"base_path: '$stageBase'",'base_url: https://api.crowdin.com','preserve_hierarchy: true','','files:')
    foreach ($pack in $packs) {
      $sourceExternal = "C:/Users/ti4go.PCTIAGO/AppData/LocalLow/Colossal Order/Cities Skylines II/ModsData/I18NEverywhere/$($pack.Source)"
      $local = "C:/Dev/Community Localizations CSII/$($entry.Folder)/Localization/$localCode/$($pack.LocalFolder)/$localCode.json"
      Copy-Item -LiteralPath $sourceExternal -Destination (Join-Path $stageRoot $pack.Source) -Force
      $remoteRelative = $pack.Dest.TrimStart('/')
      $stageFile = Join-Path $stageRoot "$stageCode\$remoteRelative"
      New-Item -ItemType Directory -Path (Split-Path $stageFile) -Force | Out-Null
      Copy-Item -LiteralPath $local -Destination $stageFile -Force
      $configLines += "  - source: '/$($pack.Source)'"
      $configLines += "    translation: '/%locale%/$remoteRelative'"
      $configLines += "    dest: '$($pack.Dest)'"
    }
    Set-Content -LiteralPath $temporaryConfig -Value $configLines -Encoding utf8
    try {
      & npx --yes @crowdin/cli@next upload translations --language $language --token $env:CROWDIN_API_TOKEN --config $temporaryConfig --auto-approve-imported
      if ($LASTEXITCODE -ne 0) { throw "Falha no idioma $language (código $LASTEXITCODE)." }
    }
    finally { Remove-Item -LiteralPath $stageRoot -Recurse -Force -ErrorAction SilentlyContinue }
  }
  Write-Host 'Upload concluído.' -ForegroundColor Green
}
catch {
  Write-Host ''
  Write-Host 'ERRO:' -ForegroundColor Red
  Write-Host $_.Exception.Message -ForegroundColor Red
}
finally {
  if (Test-Path -LiteralPath $configBackup) { Move-Item -LiteralPath $configBackup -Destination $projectConfig -Force }
  if ($temporaryConfig) { Remove-Item -LiteralPath $temporaryConfig -Force -ErrorAction SilentlyContinue }
  if ($tokenPtr -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($tokenPtr) }
  Remove-Item Env:CROWDIN_API_TOKEN -ErrorAction SilentlyContinue
}
Read-Host 'Pressione Enter para fechar'
