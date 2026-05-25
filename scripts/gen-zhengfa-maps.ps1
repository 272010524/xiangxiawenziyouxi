# 生成征伐世界地图 8-84（保留 1-7 不变）
$main = @(
  @{ id=8; name='流云洞天'; recommend='超凡境前期'; boss='傀儡师'; power=6900; unlock=61 },
  @{ id=9; name='血色沼泽'; recommend='超凡境中期'; boss='僵尸武士'; power=8000; unlock=65 },
  @{ id=10; name='忘川之地'; recommend='超凡境后期'; boss='飞缘兽'; power=9200; unlock=70 },
  @{ id=11; name='坠星岭'; recommend='元婴境前期'; boss='骨女'; power=10800; unlock=91 },
  @{ id=12; name='回声沙漠'; recommend='元婴境中期'; boss='青行灯'; power=12000; unlock=95 },
  @{ id=13; name='璀璨冰原'; recommend='元婴境后期'; boss='核变水妖'; power=15000; unlock=100 },
  @{ id=14; name='沉默钟楼'; recommend='化神境前期'; boss='蛇女'; power=18000; unlock=101 },
  @{ id=15; name='永夜林海'; recommend='化神境中期'; boss='惠比寿'; power=21000; unlock=105 },
  @{ id=16; name='魔道深渊'; recommend='化神境后期'; boss='核变猪妖'; power=24000; unlock=110 },
  @{ id=17; name='绝龙渊'; recommend='渡劫境前期'; boss='魔鲨'; power=28000; unlock=111 },
  @{ id=18; name='焚天路'; recommend='渡劫境中期'; boss='阿奴火婆'; power=33000; unlock=115 },
  @{ id=19; name='泣道崖'; recommend='渡劫境后期'; boss='青鬼'; power=38000; unlock=120 },
  @{ id=20; name='绝情谷'; recommend='通神境前期'; boss='赤鬼'; power=43000; unlock=121 },
  @{ id=21; name='时空长廊'; recommend='通神境中期'; boss='络新妇'; power=50000; unlock=125 },
  @{ id=22; name='常世之海'; recommend='通神境后期'; boss='茨木童子'; power=55000; unlock=130 },
  @{ id=23; name='黄泉国'; recommend='大乘境前期'; boss='黄泉刀皇'; power=60000; unlock=131 },
  @{ id=24; name='高天原'; recommend='大乘境中期'; boss='双面妖蛾'; power=65000; unlock=135 },
  @{ id=25; name='出云国'; recommend='大乘境后期'; boss='比古迟神'; power=70000; unlock=140 },
  @{ id=26; name='大八岛国'; recommend='天道境前期'; boss='素戋呜尊'; power=75000; unlock=141 },
  @{ id=27; name='夜之食国'; recommend='天道境中期'; boss='建御雷神'; power=80000; unlock=145 },
  @{ id=28; name='天之神域'; recommend='天道境后期'; boss='大国主神'; power=100000; unlock=150 }
)

$endgameNames = @(
  '玄霄残垒','灵潮暗港','星陨古道','宙光裂隙','归墟浅滩','太虚风廊','鸿蒙碎岛','混沌前哨',
  '东征帅府','倭营血旗','神魔交界','诸神黄昏','征伐长城','都时废墟·深处','灵脉战场',
  '创世神宫·外殿','创世神宫·内殿','七大罪·嫉妒','七大罪·愤怒','七大罪·懒惰','七大罪·贪婪',
  '叛逆龙巢','冰霜龙墓','虚空龙渊','尊者机库','旋刃试验场','龙神武库','传说格纳库',
  '暗影格纳库','魔神ZERO中枢','终焉神域','灭世回廊','祖神祭坛','祖魔祭坛','征伐终章·东门',
  '征伐终章·西门','征伐终章·南门','征伐终章·北门','时都天阙','万灵归途','诸天残响',
  '神骸荒原','法则断河','因果倒悬','命轮废墟','仙盟战痕','昆仑遗脉','镇倭塔顶·幻影',
  '秘境聚合点','未竟仙缘','征伐令坛','时空裂隙·α','时空裂隙·β','时空裂隙·γ',
  '宇宙境·星河栈道','宇宙境·虚界门','宇宙境·归墟台'
)

$lines = New-Object System.Collections.Generic.List[string]
foreach ($m in $main) {
  $lines.Add(@"
    {
      "id": $($m.id),
      "name": "$($m.name)",
      "recommend": "$($m.recommend)",
      "bossName": "$($m.boss)",
      "bossPower": $($m.power),
      "unlockLevel": $($m.unlock)
    }
"@)
}

for ($i = 29; $i -le 84; $i++) {
  $idx = $i - 29
  $name = if ($idx -lt $endgameNames.Count) { $endgameNames[$idx] } else { "征伐秘域·$i" }
  $unlock = 151 + [int](($i - 29) * 3.8)
  if ($unlock -gt 360) { $unlock = 360 }
  $power = 105000 + ($i - 28) * 2500
  $realmIdx = [math]::Min([int]($unlock / 10), 27)
  $rec = switch -Regex ($unlock) {
    { $_ -lt 161 } { '玄仙境' }
    { $_ -lt 191 } { '天仙境' }
    { $_ -lt 221 } { '金仙境' }
    { $_ -lt 251 } { '洞玄境' }
    { $_ -lt 281 } { '天尊境' }
    { $_ -lt 311 } { '神王境' }
    { $_ -lt 341 } { '仙帝境' }
    default { '终局境' }
  }
  $suffix = @('前期','中期','后期')[($i % 3)]
  $lines.Add(@"
    {
      "id": $i,
      "name": "$name",
      "recommend": "$rec$suffix",
      "bossName": "$name·镇守",
      "bossPower": $power,
      "unlockLevel": $unlock
    }
"@)
}

$lines -join ",`n" | Set-Content -Encoding utf8 d:\xiuxian\scripts\_maps_8_84.json.fragment
