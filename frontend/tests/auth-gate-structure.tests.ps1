$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$index = Get-Content -Raw (Join-Path $root "frontend\index.html")
$styles = Get-Content -Raw (Join-Path $root "frontend\visual\styles\velotv-events.css")

$requiredHtml = @(
  'class="brand-user" id="brandUser" hidden',
  'class="account-signout" id="signOutButton" type="button" hidden',
  'data-auth-required',
  'authUserKey',
  'signOutButton',
  'initializeAuthGate',
  'openAuthModal("loginModal")',
  'fetchCurrentUser',
  'setLoggedInUser',
  'signOut()',
  'window.location.reload()',
  'document.body.classList.add("auth-required")',
  'document.body.classList.add("is-authenticated")',
  'document.body.classList.remove("auth-required")',
  'localStorage.setItem(authUserKey',
  'credentials: "include"',
  '/api/auth/logout'
)

foreach ($pattern in $requiredHtml) {
  if (-not $index.Contains($pattern)) {
    throw "Missing auth gate HTML/script pattern: $pattern"
  }
}

$requiredCss = @(
  '.brand-user',
  '.account-signout',
  'body.auth-required .account-modal:not([hidden])',
  'body.auth-required main',
  'body.is-authenticated .brand-user',
  'body.is-authenticated .account-signout',
  'body.is-authenticated .nav-quick-links [data-modal-target]',
  '.account-switch'
)

foreach ($pattern in $requiredCss) {
  if (-not $styles.Contains($pattern)) {
    throw "Missing auth gate CSS pattern: $pattern"
  }
}

$markIndex = $index.IndexOf('class="mark">V</span>')
$brandWordIndex = $index.IndexOf('class="brand-word">VELO</span>')
$brandUserIndex = $index.IndexOf('class="brand-user" id="brandUser" hidden')
$brandCloseIndex = $index.IndexOf('</a>', $brandWordIndex)

if (-not ($markIndex -lt $brandWordIndex -and $brandWordIndex -lt $brandUserIndex -and $brandUserIndex -lt $brandCloseIndex)) {
  throw "The logged-in user name must sit beside VELO, outside the V mark."
}

if ($styles -notmatch '(?s)\.account-switch\s*\{[^}]*color:\s*var\(--bronze\);') {
  throw "Account switch buttons must use readable bronze text, not white-on-white styling."
}

if ($styles -notmatch '(?s)\.account-switch\s*\{[^}]*border:\s*1px\s+solid\s+rgba\(198,\s*150,\s*98,\s*0\.34\);') {
  throw "Account switch buttons must use a bronze border instead of a white line."
}

Write-Host "Auth gate structure and styling are present."
