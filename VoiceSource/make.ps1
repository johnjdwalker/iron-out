# The dummy's voice: spoken by Windows, then made deeper. Run from the project folder.
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Media.SpeechSynthesis.SpeechSynthesizer,Windows.Media.SpeechSynthesis,ContentType=WindowsRuntime]
$as=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0]
function Wait-It($o,$t){$k=$as.MakeGenericMethod($t).Invoke($null,@($o));$k.Wait();$k.Result}
$s=New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$s.Voice=[Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices|?{$_.DisplayName -match 'Mark'}|select -First 1
$out="$PSScriptRoot\..\Assets\Art\Resources\Voice"; New-Item -ItemType Directory -Force $out|Out-Null
foreach($l in Get-Content "$PSScriptRoot\..\Assets\Art\Resources\Voice\lines.txt"){ $n,$t=$l.Split('|'); if(Test-Path "$out\$n.ogg"){continue}; $rate=if($n -match '^(hey|mad)'){'1.02'}else{'1.18'}; $vol='100'
 $x="<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><prosody rate='$rate' pitch='$(if($n -match '^(ow|arm)'){'+14%'}else{'+0%'})'>$t</prosody></speak>"
 $r=Wait-It ($s.SynthesizeSsmlToStreamAsync($x)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]); $i=[System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($r.GetInputStreamAt(0)); $w="$env:TEMP\voice.wav"; $f=[IO.File]::Create($w); $i.CopyTo($f); $f.Close()
 & ffmpeg -y -loglevel error -i $w -af "aresample=44100,asetrate=44100*0.84,aresample=32000,atempo=1.10,bass=g=5:f=140,acompressor=threshold=-20dB:ratio=5:makeup=6,silenceremove=start_periods=1:start_threshold=-45dB,volume=1.4,alimiter=limit=0.95" -ac 1 -c:a libvorbis -q:a 4 "$out\$n.ogg" }
"$($s.Voice.DisplayName): $((Get-ChildItem $out\*.ogg).Count) lines"
