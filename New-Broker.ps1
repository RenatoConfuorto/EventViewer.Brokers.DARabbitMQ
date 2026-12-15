<#
.SYNOPSIS
    Turns this template into a new EventViewer broker.

.DESCRIPTION
    Run it once, in the root of a clone of the template (the repository created with "Use this template").
    It replaces the placeholder "Template" with the broker name in:
      - the content of the source files (Template -> Foo, TEMPLATE -> FOO, camelCase template -> foo,
        lower-case template -> foo);
      - the names of files and folders (Library_Template -> Library_Foo, Template.Common -> Foo.Common, ...);
    gives the projects, the solution folders and the solution new GUIDs, and replaces README.md with a short
    one for the new broker.
    WPF words that contain "Template" (DataTemplate, ItemTemplate, ...) are left untouched.

    It does not run git: review the result and commit it yourself.

.PARAMETER Name
    The broker key, for example Foo. It becomes the value of [assembly: Broker("Foo")], the DLL name
    Library_Foo.dll and the broker folder Documents\EventViewer\Brokers\Foo. Letters and digits only,
    starting with an upper-case letter. The broker key is repeated in the type names, so a key that ends
    with "Broker" gives FooBrokerBrokerService: that is expected.

.PARAMETER Root
    Root of the template. Default: the folder of the script.

.PARAMETER KeepScript
    Do not delete New-Broker.ps1 at the end.

.EXAMPLE
    .\New-Broker.ps1 -Name Foo
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [string]$Root,
    [switch]$KeepScript
)

$ErrorActionPreference = 'Stop'

$scriptPath = $MyInvocation.MyCommand.Path
if ([string]::IsNullOrEmpty($Root)) { $Root = Split-Path -Parent $scriptPath }

# --- validation ---------------------------------------------------------------------------------------------
if ($Name -cnotmatch '^[A-Z][A-Za-z0-9]*$') {
    throw "Invalid name '$Name': use letters and digits only, starting with an upper-case letter (for example Foo)."
}
if ($Name -match 'template') {
    throw "Invalid name '$Name': it must not contain the word 'template'."
}
$Root = (Resolve-Path -LiteralPath $Root).Path
if (-not (Test-Path -LiteralPath (Join-Path $Root 'Library_Template'))) {
    throw "Library_Template not found in '$Root': the template has already been renamed, or Root is wrong."
}

$upper = $Name.ToUpperInvariant()
$lower = $Name.ToLowerInvariant()
$camel = $Name.Substring(0, 1).ToLowerInvariant() + $Name.Substring(1)

# GUIDs that belong to Visual Studio or to EventViewer and must never change:
# project types (C#, solution folder) and the project GUIDs of EventViewer.Contract / EventViewer.Library.
$keepGuids = @(
    '2150E333-8FDC-42A3-9474-1A3956D46DE8',
    'FAE04EC0-301F-11D3-BF4B-00C04F79EFBC',
    '3E2946CC-BE9B-4ED5-94DC-FD1160401FA7',
    '1531424B-8C6E-4AF6-8B33-48F19290B735'
)

$skipDirs = @('.git', '.vs', 'bin', 'obj', 'packages', 'Assemblies')
$textExt = @('.cs', '.csproj', '.xaml', '.sln', '.props', '.targets', '.config', '.json', '.xml', '.resx', '.settings')
$strictUtf8 = New-Object System.Text.UTF8Encoding($false, $true)
$plainUtf8 = New-Object System.Text.UTF8Encoding($false)

function Test-Skipped([string]$fullName) {
    $relative = $fullName.Substring($Root.Length).TrimStart([char[]]'\/')
    foreach ($part in $relative.Split([char[]]'\/')) {
        if ($skipDirs -contains $part) { return $true }
    }
    return $false
}

function Convert-Name([string]$text) {
    $text = [regex]::Replace($text, '(?<![A-Za-z])TEMPLATE', $upper)
    $text = [regex]::Replace($text, '(?<![A-Za-z])Template', $Name)
    $text = [regex]::Replace($text, '(?<![A-Za-z])template(?=[A-Z])', $camel)
    $text = [regex]::Replace($text, '(?<![A-Za-z])template', $lower)
    return $text
}

# --- files to process ---------------------------------------------------------------------------------------
$files = @(Get-ChildItem -LiteralPath $Root -Recurse -File | Where-Object {
        -not (Test-Skipped $_.FullName) -and ($textExt -contains $_.Extension.ToLowerInvariant())
    })

# --- GUID map -----------------------------------------------------------------------------------------------
$guidPattern = '[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}'
$guidMap = @{}
foreach ($file in $files) {
    $content = [System.IO.File]::ReadAllText($file.FullName, $plainUtf8)
    foreach ($m in [regex]::Matches($content, $guidPattern)) {
        $key = $m.Value.ToUpperInvariant()
        if (($keepGuids -notcontains $key) -and (-not $guidMap.ContainsKey($key))) {
            $guidMap[$key] = [guid]::NewGuid().ToString().ToUpperInvariant()
        }
    }
}

$guidEvaluator = [System.Text.RegularExpressions.MatchEvaluator] {
    param($m)
    $key = $m.Value.ToUpperInvariant()
    if (-not $guidMap.ContainsKey($key)) { return $m.Value }
    $new = $guidMap[$key]
    if ($m.Value -cmatch '[a-f]' -and $m.Value -cnotmatch '[A-F]') { return $new.ToLowerInvariant() }
    return $new
}

# --- content ------------------------------------------------------------------------------------------------
$changed = 0
foreach ($file in $files) {
    $bytes = [System.IO.File]::ReadAllBytes($file.FullName)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $offset = 0
    if ($hasBom) { $offset = 3 }
    try {
        $original = $strictUtf8.GetString($bytes, $offset, $bytes.Length - $offset)
    }
    catch {
        Write-Warning "Skipped (not UTF-8): $($file.FullName)"
        continue
    }

    $text = Convert-Name $original
    $text = [regex]::Replace($text, $guidPattern, $guidEvaluator)
    if ($text -ceq $original) { continue }

    $out = $plainUtf8.GetBytes($text)
    if ($hasBom) { $out = [byte[]](0xEF, 0xBB, 0xBF) + $out }
    [System.IO.File]::WriteAllBytes($file.FullName, $out)
    $changed++
}
Write-Host "Content updated in $changed file(s)."

# --- names of files and folders (deepest first) ---------------------------------------------------------------
$items = @(Get-ChildItem -LiteralPath $Root -Recurse | Where-Object { -not (Test-Skipped $_.FullName) } |
        Where-Object { [regex]::IsMatch($_.Name, '(?<![A-Za-z])Template') } |
        Sort-Object { $_.FullName.Length } -Descending)
foreach ($item in $items) {
    $newName = Convert-Name $item.Name
    if ($newName -cne $item.Name) {
        Rename-Item -LiteralPath $item.FullName -NewName $newName
    }
}
Write-Host "Renamed $($items.Count) file(s)/folder(s)."

# --- README ---------------------------------------------------------------------------------------------------
$readme = @"
# EventViewer.Brokers.$Name

EventViewer broker for **$Name**.

| Project | Role |
| --- | --- |
| ``Library_$Name`` | The broker library: ``${Name}BrokerService``, ``${Name}ConnectionInfo``, ``${Name}BrokerFeatures``, ``${Name}MessageDefinitionsUpdater``. No user interface. |
| ``EventViewer.Views.$Name`` | The views module: messages configuration popup, load-messages popup, decoders, database access. |
| ``$Name.Common`` | Constants shared by the two projects above. |

Implementation guide: ``Add New Broker Library_X.md`` (``X`` is ``$Name`` here). Search the solution for
``TODO`` to find what is left to implement.

## Build and deployment

Open ``EventViewer.Brokers.$Name.sln`` and build. A **Debug** build copies the output of every project into
``Documents\EventViewer\Brokers_Debug\$Name\``, the folder the application scans for brokers. Release builds
deploy nothing.

The projects reference ``EventViewer.Contract`` and ``EventViewer.Library`` through
``EventViewer.Contract.props`` and ``EventViewer.Library.props``: the DLLs in ``Assemblies\EventViewer\``
when the repository is built alone, the projects of ``EventViewer.App`` when it is built inside
``EventViewer.Master``.
"@
[System.IO.File]::WriteAllText((Join-Path $Root 'README.md'), $readme, $plainUtf8)

# --- leftovers ------------------------------------------------------------------------------------------------
$left = @()
Get-ChildItem -LiteralPath $Root -Recurse -File | Where-Object {
    -not (Test-Skipped $_.FullName) -and ($textExt -contains $_.Extension.ToLowerInvariant())
} | ForEach-Object {
    $lineNo = 0
    foreach ($line in [System.IO.File]::ReadAllLines($_.FullName)) {
        $lineNo++
        if ([regex]::IsMatch($line, '(?<![A-Za-z])[Tt][Ee][Mm][Pp][Ll][Aa][Tt][Ee]')) {
            $left += "$($_.FullName):${lineNo}: $($line.Trim())"
        }
    }
}
if ($left.Count -gt 0) {
    Write-Warning 'Placeholder still found (check by hand):'
    $left | ForEach-Object { Write-Warning $_ }
}

if (-not $KeepScript) {
    Remove-Item -LiteralPath $scriptPath -Force
}

Write-Host ''
Write-Host "Broker '$Name' ready. Next:"
Write-Host "  1. open EventViewer.Brokers.$Name.sln and build (Debug deploys to Documents\EventViewer\Brokers_Debug\$Name);"
Write-Host '  2. implement the TODOs (search the solution for TODO);'
Write-Host '  3. review and commit.'
