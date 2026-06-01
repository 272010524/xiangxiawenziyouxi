# 生成 equipment_realms.json（1-360，36 段）
$bands = @(
    @{ min=1; max=10; name="觉醒前期" }
    @{ min=11; max=20; name="觉醒中期" }
    @{ min=21; max=30; name="觉醒后期" }
    @{ min=31; max=40; name="通灵前期" }
    @{ min=41; max=50; name="通灵中期" }
    @{ min=51; max=60; name="通灵后期" }
    @{ min=61; max=70; name="脱凡前期" }
    @{ min=71; max=80; name="脱凡中期" }
    @{ min=81; max=90; name="脱凡后期" }
    @{ min=91; max=100; name="元婴境" }
    @{ min=101; max=110; name="化神境" }
    @{ min=111; max=120; name="渡劫境" }
    @{ min=121; max=130; name="太玄境" }
    @{ min=131; max=140; name="大乘境" }
    @{ min=141; max=150; name="合道境" }
    @{ min=151; max=160; name="地仙境" }
    @{ min=161; max=170; name="天仙境" }
    @{ min=171; max=180; name="金仙境" }
    @{ min=181; max=190; name="天道境" }
    @{ min=191; max=200; name="圣人境" }
    @{ min=201; max=210; name="空涅境" }
    @{ min=211; max=220; name="太乙境" }
    @{ min=221; max=230; name="天尊境" }
    @{ min=231; max=240; name="仙王境" }
    @{ min=241; max=250; name="仙帝境" }
    @{ min=251; max=260; name="道君境" }
    @{ min=261; max=270; name="道祖境" }
    @{ min=271; max=280; name="混沌境" }
    @{ min=281; max=290; name="神境.体衰" }
    @{ min=291; max=300; name="神境.煞衰" }
    @{ min=301; max=310; name="神境.命衰" }
    @{ min=311; max=320; name="神境.源衰" }
    @{ min=321; max=330; name="神境.魂衰" }
    @{ min=331; max=340; name="祖神境.开天" }
    @{ min=341; max=350; name="祖神境.造物" }
    @{ min=351; max=360; name="祖神境.传道" }
)
$realmBands = foreach ($b in $bands) {
    $mid = ($b.min + $b.max) / 2.0
    $scale = [math]::Round(1.0 + ($mid - 1.0) / 359.0 * 3.0, 4)
    @{
        key = "$($b.min)"
        minLevel = $b.min
        maxLevel = $b.max
        displayName = $b.name
        statScale = $scale
    }
}
$obj = @{
    schemaVersion = 1
    status = "active"
    version = 2
    module = "equipment-realms"
    realmBands = $realmBands
    slots = @("weapon","hat","clothes","bracelet","belt","shoes")
    forgeLevelCap = 360
    statScaleFormula = "1.0 + ((minLevel+maxLevel)/2 - 1) / 359 * 3.0"
}
$json = $obj | ConvertTo-Json -Depth 6
$path = Join-Path $PSScriptRoot "..\data\assets\game\equipment_realms.json"
[System.IO.File]::WriteAllText($path, ($json -replace '(\d+\.\d+)', { $args[0].Value }) , [System.Text.UTF8Encoding]::new($false))
Write-Host "Wrote $path"
