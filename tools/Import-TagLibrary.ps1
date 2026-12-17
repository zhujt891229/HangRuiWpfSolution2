<#
.SYNOPSIS
    Import WinCC exported Excel tag table to JSON tag library.

.DESCRIPTION
    Parses the .xlsx file exported by WinCC Configuration Studio without Excel or Python.
    Outputs:
      - tags.all.json       all tags
      - groups.json         group statistics
      - connections.json    connection settings (defaults, verify on site)

.PARAMETER ExcelPath
    Path to the WinCC exported .xlsx file.

.PARAMETER OutputDirectory
    Output directory. Default: <repo>/HangRuiBendApp/taglibrary

.EXAMPLE
    .\tools\Import-TagLibrary.ps1 -ExcelPath "C:\path\to\Export.xlsx"
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$ExcelPath,

    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    $OutputDirectory = Join-Path $scriptDir '..\HangRuiBendApp\taglibrary'
}

function Read-XmlEntry {
    param($Zip, [string]$Name)
    $entry = $Zip.GetEntry($Name)
    if ($null -eq $entry) { throw "Missing xlsx entry: $Name" }
    $reader = New-Object System.IO.StreamReader($entry.Open(), [System.Text.Encoding]::UTF8)
    try { $text = $reader.ReadToEnd() } finally { $reader.Close() }
    $doc = New-Object System.Xml.XmlDocument
    $doc.LoadXml($text)
    return $doc
}

function Get-ColumnLetters {
    param([string]$CellRef)
    return ($CellRef -replace '\d', '')
}

function ConvertTo-TagDataType {
    param([string]$WinCcType)
    # Match by ASCII markers only to avoid encoding issues with localized type names
    if ($WinCcType -match '64') { return 'LReal' }
    if ($WinCcType -match '16') { return 'Int' }
    if ($WinCcType -match '32') {
        if ($WinCcType -match 'IEEE') { return 'Real' }
        return 'DWord'
    }
    return 'Bit'
}

function ConvertTo-S7Address {
    param([string]$WinCcAddress)
    if ([string]::IsNullOrWhiteSpace($WinCcAddress)) { return $WinCcAddress }
    if ($WinCcAddress -match '^(DB\d+),D(\d+)\.(\d+)$') {
        return "$($matches[1]).DBX$($matches[2]).$($matches[3])"
    }
    if ($WinCcAddress -match '^(DB\d+),DD(\d+)$') {
        return "$($matches[1]).DBD$($matches[2])"
    }
    if ($WinCcAddress -match '^(DB\d+),DBW(\d+)$') {
        return "$($matches[1]).DBW$($matches[2])"
    }
    if ($WinCcAddress -match '^(DB\d+),DBB(\d+)$') {
        return "$($matches[1]).DBB$($matches[2])"
    }
    return $WinCcAddress
}

function Get-Access {
    param([string]$WriteProtect, [string]$ReadProtect)
    $canWrite = ($WriteProtect -ne '1')
    $canRead = ($ReadProtect -ne '1')
    if ($canRead -and $canWrite) { return 'ReadWrite' }
    if ($canWrite) { return 'Write' }
    return 'Read'
}

function ConvertTo-JsonUtf8 {
    param($Object, [string]$Path)
    $json = $Object | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($Path, $json, (New-Object System.Text.UTF8Encoding($false)))
}

if (-not (Test-Path $ExcelPath)) { throw "File not found: $ExcelPath" }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$zip = [System.IO.Compression.ZipFile]::OpenRead($ExcelPath)
try {
    $sharedXml = Read-XmlEntry $zip 'xl/sharedStrings.xml'
    $ns = New-Object System.Xml.XmlNamespaceManager($sharedXml.NameTable)
    $ns.AddNamespace('x', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main')

    $sharedStrings = @()
    foreach ($si in $sharedXml.SelectNodes('//x:si', $ns)) {
        $sharedStrings += (($si.SelectNodes('.//x:t', $ns) | ForEach-Object { $_.InnerText }) -join '')
    }

    $sheetXml = Read-XmlEntry $zip 'xl/worksheets/sheet3.xml'
    $ns2 = New-Object System.Xml.XmlNamespaceManager($sheetXml.NameTable)
    $ns2.AddNamespace('x', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main')
    $rows = $sheetXml.SelectNodes('//x:sheetData/x:row', $ns2)

    $tags = @()
    foreach ($row in $rows) {
        # Skip header rows (r=1..3). Data starts at row 4.
        $rowNumber = 0
        if ([int]::TryParse($row.GetAttribute('r'), [ref]$rowNumber) -and $rowNumber -le 3) { continue }

        $cells = @{}
        foreach ($cell in $row.SelectNodes('x:c', $ns2)) {
            $col = Get-ColumnLetters $cell.GetAttribute('r')
            $type = $cell.GetAttribute('t')
            $valueNode = $cell.SelectSingleNode('x:v', $ns2)
            if ($null -eq $valueNode) { continue }
            $text = if ($type -eq 's') { $sharedStrings[[int]$valueNode.InnerText] } else { $valueNode.InnerText }
            $cells[$col] = $text
        }

        $name = $cells['A']
        if ([string]::IsNullOrWhiteSpace($name)) { continue }
        if ($name -eq 'Name' -or $name -eq 'DmTag' -or $name -like '*NAME*') { continue }

        $groupValue = $cells['G']
        if ([string]::IsNullOrWhiteSpace($groupValue)) { $groupValue = 'Ungrouped' }
        $connValue = $cells['F']
        if ([string]::IsNullOrWhiteSpace($connValue)) { $connValue = '1500PLC' }

        $tags += [PSCustomObject]@{
            name          = $name
            comment       = $cells['B']
            dataType      = ConvertTo-TagDataType $cells['C']
            winccType     = $cells['C']
            address       = ConvertTo-S7Address $cells['H']
            winccAddress  = $cells['H']
            unit          = ''
            group         = $groupValue
            connection    = $connValue
            scale         = 1.0
            offset        = 0.0
            access        = Get-Access $cells['AA'] $cells['AB']
            writeProtect  = $cells['AA']
            readProtect   = $cells['AB']
            plcVarName    = $cells['Y']
            plcBlockName  = $cells['Z']
            length        = $cells['D']
        }
    }
}
finally {
    $zip.Dispose()
}

ConvertTo-JsonUtf8 $tags (Join-Path $OutputDirectory 'tags.all.json')

$groups = $tags | Group-Object group | ForEach-Object {
    [PSCustomObject]@{
        name       = $_.Name
        count      = $_.Count
        bitCount   = ($_.Group | Where-Object dataType -eq 'Bit').Count
        realCount  = ($_.Group | Where-Object { $_.dataType -in @('Real', 'LReal') }).Count
        intCount   = ($_.Group | Where-Object { $_.dataType -in @('Int', 'Word', 'DInt', 'DWord') }).Count
        writeCount = ($_.Group | Where-Object { $_.access -in @('Write', 'ReadWrite') }).Count
    }
} | Sort-Object count -Descending
ConvertTo-JsonUtf8 $groups (Join-Path $OutputDirectory 'groups.json')

$connection = [PSCustomObject]@{
    ip                   = '192.168.0.1'
    cpuType              = 'S71500'
    rack                 = 0
    slot                 = 1
    port                 = 102
    pollIntervalMs       = 500
    readTimeoutMs        = 2000
    writeTimeoutMs       = 2000
    autoReconnect        = $true
    reconnectBaseDelayMs = 1000
    reconnectMaxDelayMs  = 30000
    sourceConnectionName = '1500PLC'
    remark               = 'IP/CPU/Rack/Slot are defaults. Verify on site.'
}
ConvertTo-JsonUtf8 $connection (Join-Path $OutputDirectory 'connections.json')

Write-Host "Imported $($tags.Count) tags in $($groups.Count) groups"
Write-Host "Output: $OutputDirectory"
