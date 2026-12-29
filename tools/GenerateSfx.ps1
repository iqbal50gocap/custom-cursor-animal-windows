param(
    [string]$KeyFile = $env:ELEVENLABS_KEY_FILE,
    [string]$RawDir = (Join-Path $PSScriptRoot '..\sfx_raw'),
    [string]$OutBin = (Join-Path $PSScriptRoot '..\sfx\sfxpack.bin')
)

$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$packerCs = Join-Path $scriptDir 'SfxPacker.cs'
$packerExe = Join-Path $scriptDir 'SfxPacker.exe'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe not found - .NET Framework 4.x is required.' }

if ((-not (Test-Path $packerExe)) -or ((Get-Item $packerCs).LastWriteTime -gt (Get-Item $packerExe).LastWriteTime)) {
    & $csc /nologo /optimize+ /platform:anycpu /r:System.dll "/out:$packerExe" $packerCs
    if ($LASTEXITCODE -ne 0) { throw 'Failed to compile SfxPacker.exe' }
    Write-Output "Compiled: $packerExe"
}

if (-not $KeyFile -or -not (Test-Path $KeyFile)) { throw 'Pass -KeyFile or set ELEVENLABS_KEY_FILE to a file holding the API key.' }
$apiKey = (Get-Content -Raw -Path $KeyFile).Trim()
if ([string]::IsNullOrWhiteSpace($apiKey)) { throw 'API key file is empty.' }

if (-not (Test-Path $RawDir)) { New-Item -ItemType Directory -Force -Path $RawDir | Out-Null }
$outParent = Split-Path -Parent $OutBin
if (-not (Test-Path $outParent)) { New-Item -ItemType Directory -Force -Path $outParent | Out-Null }

# Use System.Net.HttpWebRequest / WebClient with TLS 1.2 for raw binary downloads in PS 5.1.
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$clips = @(
    # 10 shared UI / sleep / idle clips
    @{ key = 'ui_scroll';       dur = 0.8; prompt = 'Crisp clear mechanical mouse scroll wheel wooden click detent tick, sharp close-up tactile switch snap foley, isolated' },
    @{ key = 'ui_click';        dur = 0.5; prompt = 'Single soft crisp wooden desk tap, gentle cute paw pat on smooth wood, dry close-mic foley, no reverb' },
    @{ key = 'ui_rclick';       dur = 0.5; prompt = 'Single clear punchy warm hollow wooden desk knock tap, crisp close-mic foley, clean isolated, no reverb' },
    @{ key = 'ui_mclick';       dur = 0.5; prompt = 'Quick gentle double wooden tap, two soft paw pats in rapid succession on wood, dry close-mic foley' },
    @{ key = 'ui_shake';        dur = 0.8; prompt = 'Cute playful cartoon dizzy wobble sparkle chime sound effect, light whimsical twirl, clean isolated' },
    @{ key = 'ui_sleep_in';     dur = 0.9; prompt = 'Clear gentle warm cozy sleepy animal soft sigh exhale settling onto soft pillow, close-mic foley, clean isolated' },
    @{ key = 'ui_sleep_breath'; dur = 2.4; prompt = 'Sleeping cat warm rhythmic purring and two slow cozy breathing sighs inhale exhale, clear close-up studio microphone, isolated, no background noise' },
    @{ key = 'ui_purr';         dur = 1.2; prompt = 'Clear warm close-mic domestic cat rhythmic contented purring vibration, rich gentle throat rumble, clean studio recording, isolated, no background noise' },
    @{ key = 'ui_water_bubble'; dur = 1.1; prompt = 'Clear cheerful underwater rising water bubbles blooping ripple, warm close-mic liquid foley recording, clean isolated' },
    @{ key = 'dog_pant';        dur = 0.8; prompt = 'Cute happy small puppy two soft light panting breaths, friendly warm close-mic, isolated' },
    @{ key = 'ui_breath_small'; dur = 2.4; prompt = 'Tiny small animal sleeping peacefully, two soft slow gentle breaths with a faint cute nasal snore, no purring, no voice, close-mic, isolated' },
    @{ key = 'ui_breath_big';   dur = 2.4; prompt = 'Large animal sleeping, two slow deep relaxed breaths with a soft low snore through the nose, no purring, no voice, close-mic, isolated' },

    # 38 unique animal voices
    @{ key = 'cat';             dur = 0.8; prompt = 'Cute small house cat short sweet meow, friendly clear close-mic, isolated, no background noise' },
    @{ key = 'dog';             dur = 0.7; prompt = 'Cute small playful puppy short cheerful bark woof, friendly clear close-mic, isolated' },
    @{ key = 'fox';             dur = 0.7; prompt = 'Cute red fox short high-pitched playful yip bark, crisp clear isolated wildlife sound' },
    @{ key = 'rabbit';          dur = 0.9; prompt = 'Cute pet bunny rabbit soft happy honking grunt and two quick nose sniffs, then one light crisp hind foot tap on wood, clear close-mic, isolated' },
    @{ key = 'bear';            dur = 0.9; prompt = 'Friendly cute brown bear short low gentle rumble growl grumble, warm isolated animal sound' },
    @{ key = 'panda';           dur = 0.9; prompt = 'Real giant panda cute friendly gentle bleat honk vocalization, authentic zoo wildlife recording, warm clear close-mic, isolated, no music' },
    @{ key = 'koala';           dur = 1.0; prompt = 'Real Australian koala deep low gravelly rattling snore-grunt bellow vocalization, authentic wildlife recording, dry close-mic, isolated' },
    @{ key = 'tiger';           dur = 1.0; prompt = 'Real Bengal tiger deep resonant short guttural growl and friendly chuff snort vocalization, authentic wildlife documentary recording, dry close-mic, isolated, no music' },
    @{ key = 'lion';            dur = 1.2; prompt = 'Real African lion deep resonant short natural roar growl, authentic wildlife documentary recording, dry close-mic, no music, no background noise' },
    @{ key = 'monkey';          dur = 0.8; prompt = 'Cute small playful monkey quick cheerful ooh-ooh chirp chatter, bright isolated wildlife sound' },
    @{ key = 'raccoon';         dur = 0.7; prompt = 'Cute raccoon quick playful chittering purr chirp vocalization, bright isolated wildlife sound' },
    @{ key = 'redpanda';        dur = 0.7; prompt = 'Cute red panda short sweet high-pitched squeak twitter vocalization, gentle isolated' },
    @{ key = 'squirrel';        dur = 0.7; prompt = 'Cute squirrel quick lively rapid chirp squeak chatter, crisp isolated wildlife sound' },
    @{ key = 'mouse';           dur = 0.6; prompt = 'Cute tiny field mouse two crisp delicate high-pitched squeaks, clean isolated' },
    @{ key = 'hamster';         dur = 0.6; prompt = 'Cute chubby golden hamster tiny adorable rapid squeak chirr, clean close-mic isolated' },
    @{ key = 'hedgehog';        dur = 0.7; prompt = 'Cute small hedgehog gentle sniffle snuffle and tiny soft puffing huff, close-mic isolated' },
    @{ key = 'pig';             dur = 0.7; prompt = 'Cute little piglet two cheerful playful short oink grunts, bright clear isolated' },
    @{ key = 'cow';             dur = 1.0; prompt = 'Cute friendly dairy cow short warm gentle moo, clear clean isolated farm animal sound' },
    @{ key = 'sheep';           dur = 0.9; prompt = 'Cute fluffy sheep short gentle cheerful baa bleat, clear isolated farm animal sound' },
    @{ key = 'deer';            dur = 0.8; prompt = 'Cute baby fawn deer short soft sweet gentle bleat mew, delicate isolated wildlife sound' },
    @{ key = 'giraffe';         dur = 0.9; prompt = 'Gentle low soft warm humming snort vocalization of a giraffe, calm cute isolated sound' },
    @{ key = 'zebra';           dur = 0.8; prompt = 'Cute zebra short bright high-pitched barking whinny bray vocalization, clear isolated wildlife sound' },
    @{ key = 'elephant';        dur = 1.0; prompt = 'Cute baby elephant short cheerful playful little trumpet toot, bright clear isolated' },
    @{ key = 'capybara';        dur = 0.8; prompt = 'Real capybara two clear cute cheerful medium-pitched whistle squeak chirps, warm zoo wildlife recording, close-mic isolated' },
    @{ key = 'axolotl';         dur = 0.7; prompt = 'Cute tiny underwater cartoon water bubble bloop pop splash sound effect, bright clean isolated' },
    @{ key = 'penguin';         dur = 0.7; prompt = 'Cute baby penguin short cheerful playful honk chirp noot vocalization, bright isolated' },
    @{ key = 'duck';            dur = 0.7; prompt = 'Cute little yellow duckling two cheerful playful quack peeps, crisp clear isolated' },
    @{ key = 'chicken';         dur = 0.7; prompt = 'Cute friendly hen chicken quick cheerful cluck-cluck vocalization, crisp clear isolated' },
    @{ key = 'owl';             dur = 0.9; prompt = 'Cute cozy owl gentle resonant two-note hoo-hoo hoot vocalization, soft warm isolated' },
    @{ key = 'frog';            dur = 0.7; prompt = 'Cute green tree frog crisp cheerful double ribbit croak, clear clean isolated' },
    @{ key = 'turtle';          dur = 0.6; prompt = 'Cute tortoise gentle soft warm short low breathy grunt exhale with clean subtle hollow wooden shell tap, close-mic isolated' },
    @{ key = 'eagle';           dur = 0.9; prompt = 'Real bald eagle red-tailed hawk sharp majestic soaring screech cry, authentic wildlife recording, clean isolated, no background noise' },
    @{ key = 'garuda';          dur = 1.0; prompt = 'Majestic noble golden eagle powerful resonant soaring cry call, clear crisp wildlife recording, isolated, no music' },
    @{ key = 'pigeon';          dur = 0.9; prompt = 'Real city pigeon gentle soft soothing two-note coo-coo vocalization, warm close-mic wildlife sound, clean isolated' },
    @{ key = 'arowana';         dur = 0.9; prompt = 'Graceful ornamental tropical fish sweeping tail splash and shimmering underwater water swish with delicate rising bubbles, clean close-mic aquatic foley, isolated' },
    @{ key = 'shark';           dur = 0.9; prompt = 'Powerful underwater shark deep low rushing water swoosh followed by crisp decisive snapping jaw bite splash, clean aquatic foley, isolated, no music' },
    @{ key = 'whale';           dur = 1.2; prompt = 'Real humpback whale loud clear resonant melodic underwater whale song moan call sweeping smoothly in pitch, authentic marine wildlife recording, isolated, no music' },
    @{ key = 'jellyfish';       dur = 0.9; prompt = 'Soft ethereal underwater translucent jellyfish gentle water bell pulse whoosh with delicate magical watery liquid chime bloop, soothing aquatic sound, isolated, no music' }
)

function Invoke-ElevenSfx {
    param(
        [string]$Text,
        [double]$Duration,
        [string]$Format
    )
    $url = "https://api.elevenlabs.io/v1/sound-generation?output_format=$Format"
    $payload = @{
        text = $Text
        duration_seconds = $Duration
        prompt_influence = 0.55
    } | ConvertTo-Json -Compress
    $bodyBytes = [Text.Encoding]::UTF8.GetBytes($payload)

    $req = [Net.HttpWebRequest]::Create($url)
    $req.Method = 'POST'
    $req.ContentType = 'application/json'
    $req.Accept = '*/*'
    $req.Timeout = 45000
    $req.Headers.Add('xi-api-key', $apiKey)
    $req.ContentLength = $bodyBytes.Length

    $reqStream = $req.GetRequestStream()
    try {
        $reqStream.Write($bodyBytes, 0, $bodyBytes.Length)
    } finally {
        $reqStream.Dispose()
    }

    try {
        $resp = $req.GetResponse()
        try {
            $rs = $resp.GetResponseStream()
            $ms = New-Object IO.MemoryStream
            try {
                $rs.CopyTo($ms)
                return @{
                    Ok = $true
                    Status = [int]([Net.HttpWebResponse]$resp).StatusCode
                    Bytes = $ms.ToArray()
                    ContentType = $resp.ContentType
                }
            } finally {
                $ms.Dispose()
                $rs.Dispose()
            }
        } finally {
            $resp.Dispose()
        }
    } catch [Net.WebException] {
        $status = 0
        $errBody = ''
        if ($_.Exception.Response) {
            $hr = [Net.HttpWebResponse]$_.Exception.Response
            $status = [int]$hr.StatusCode
            $es = $hr.GetResponseStream()
            if ($es) {
                $sr = New-Object IO.StreamReader($es)
                try { $errBody = $sr.ReadToEnd() } finally { $sr.Dispose(); $es.Dispose() }
            }
            $hr.Dispose()
        }
        return @{
            Ok = $false
            Status = $status
            Error = $errBody
        }
    }
}

function Test-LooksLikeMp3 {
    param([byte[]]$Bytes, [string]$ContentType)
    if ($ContentType -match 'mpeg|mp3') { return $true }
    if ($Bytes.Length -ge 3 -and $Bytes[0] -eq 0x49 -and $Bytes[1] -eq 0x44 -and $Bytes[2] -eq 0x33) { return $true } # ID3
    return $false
}

$activeFormat = 'pcm_22050'
$probed = $false
$generated = 0
$skipped = 0

foreach ($clip in $clips) {
    $key = $clip.key
    $dur = $clip.dur
    $prompt = $clip.prompt
    $pcmPath = Join-Path $RawDir "$key.pcm"
    $mp3Path = Join-Path $RawDir "$key.mp3"

    if ((Test-Path $pcmPath) -and ((Get-Item $pcmPath).Length -gt 128)) {
        $skipped++
        continue
    }

    $res = $null
    for ($attempt = 1; $attempt -le 2; $attempt++) {
        $res = Invoke-ElevenSfx -Text $prompt -Duration $dur -Format $activeFormat
        if ($res.Ok) { break }

        if (-not $probed -and $activeFormat -eq 'pcm_22050' -and ($res.Status -in @(400, 403, 422))) {
            Write-Output "INFO: pcm_22050 rejected (HTTP $($res.Status)), switching to mp3_44100_128"
            $activeFormat = 'mp3_44100_128'
            $probed = $true
            $res = Invoke-ElevenSfx -Text $prompt -Duration $dur -Format $activeFormat
            if ($res.Ok) { break }
        }

        if ($attempt -eq 1 -and ($res.Status -eq 429 -or $res.Status -ge 500)) {
            Write-Output "RETRY: $key (HTTP $($res.Status)) waiting 2s..."
            Start-Sleep -Seconds 2
            continue
        }
        break
    }

    if (-not $res.Ok) {
        throw "FAILED clip '$key' HTTP $($res.Status): $($res.Error)"
    }

    $bytes = $res.Bytes
    $isMp3 = ($activeFormat -like 'mp3_*') -or (Test-LooksLikeMp3 -Bytes $bytes -ContentType $res.ContentType)
    if (-not $probed) {
        Write-Output "INFO: content-type='$($res.ContentType)' isMp3=$isMp3 format=$activeFormat"
    }
    if (-not $probed -and $activeFormat -eq 'pcm_22050' -and $isMp3) {
        Write-Output "INFO: pcm_22050 returned MP3 data, decoding via Media Foundation and switching format to mp3_44100_128"
        $activeFormat = 'mp3_44100_128'
    }
    $probed = $true

    if ($isMp3) {
        [IO.File]::WriteAllBytes($mp3Path, $bytes)
        & $packerExe --decode-mp3 $mp3Path $pcmPath
        if ($LASTEXITCODE -ne 0) { throw "Failed to decode $mp3Path" }
    } else {
        [IO.File]::WriteAllBytes($pcmPath, $bytes)
    }

    $generated++
    Write-Output ("OK [{0}/{1}]: {2} format={3} bytes={4}" -f ($generated + $skipped), $clips.Count, $key, $(if ($isMp3) { 'mp3->pcm' } else { 'pcm' }), (Get-Item $pcmPath).Length)
    Start-Sleep -Milliseconds 200
}

Write-Output "FETCH_SUMMARY: generated=$generated skipped=$skipped total=$($clips.Count) format=$activeFormat"

if ($activeFormat -eq 'pcm_22050') {
    & $packerExe --pack $RawDir $OutBin stereo
} else {
    & $packerExe --pack $RawDir $OutBin
}
if ($LASTEXITCODE -ne 0) { throw 'SfxPacker --pack failed' }

$sub = Invoke-RestMethod -Uri 'https://api.elevenlabs.io/v1/user/subscription' -Headers @{ 'xi-api-key' = $apiKey }
Write-Output ("TIER=$($sub.tier) USED=$($sub.character_count) LIMIT=$($sub.character_limit) REM=$($sub.character_limit - $sub.character_count)")
