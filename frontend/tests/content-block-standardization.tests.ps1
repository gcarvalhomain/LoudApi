$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

function Read-ProjectFile([string]$relativePath) {
  Get-Content -Raw -LiteralPath (Join-Path $root $relativePath)
}

function Assert-Contains([string]$content, [string]$expected, [string]$message) {
  if (-not $content.Contains($expected)) { throw $message }
}

function Assert-Matches([string]$content, [string]$pattern, [string]$message) {
  if ($content -notmatch $pattern) { throw $message }
}

$css = Read-ProjectFile "frontend/visual/styles/velotv-events.css"
$homeHtml = Read-ProjectFile "frontend/index.html"
$teams = Read-ProjectFile "frontend/teams.html"
$market = Read-ProjectFile "frontend/market.html"
$tournament = Read-ProjectFile "frontend/tournament.html"

Assert-Contains $css ".brand-content-block" "Shared branded block styles are missing."
Assert-Contains $homeHtml 'class="brand-content-block home-hub-shell"' "HOME card shell is missing."
Assert-Contains $teams 'surface teams-overview brand-content-block' "Teams overview is not branded."
Assert-Contains $teams 'surface player-ranking-section brand-content-block' "Teams rankings are not branded."
Assert-Contains $market 'surface market-section brand-content-block' "Market grid is not branded."
Assert-Contains $market 'feature-panel brand-content-block' "Market feature panel is not branded."
Assert-Contains $market 'market-intro-transition" data-inner-intro-transition' "Market intro transition is missing."
Assert-Matches $tournament 'class="[^"]*\bsurface\b[^"]*\bbrand-content-block\b[^"]*\bfeature-panel\b[^"]*\btournament-recap-section\b[^"]*"' "Tournament recap block is not branded."
Assert-Contains $tournament 'tournament-intro-transition" data-inner-intro-transition' "Tournament intro transition is missing."
Assert-Contains $market '/visual/scripts/inner-page-intro-transition.js?v=inner-page-intro-2' "Market transition script is missing."
Assert-Contains $market '/visual/scripts/scroll-progress-smoothing.js?v=smooth-scroll-2' "Market smoother script is missing."
Assert-Contains $tournament '/visual/scripts/inner-page-intro-transition.js?v=inner-page-intro-2' "Tournament transition script is missing."
Assert-Contains $tournament '/visual/scripts/scroll-progress-smoothing.js?v=smooth-scroll-2' "Tournament smoother script is missing."

Write-Output "Branded content blocks are present on all frontend pages."
