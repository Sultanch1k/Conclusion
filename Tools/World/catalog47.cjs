// Generate a per-type bill of quantities; optionally inspect local baseline files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const groups=require('./catalog47.json'),{trial:t}=require('./plan47.json');
const totals={},codes=new Set(),lines=['# 47 · Відомість розміщення','',
'[ТЕСТ] Проєктні квоти на один світ. Рахуємо одну адресу, сутність, групу декору, маршрут або точку появи за один запис свого типу. Ідентифікатор має формат G01-T01-00001. Порядок типів зберігати.','',
'На кожен край припадає п’ята частина житла, закладів і полів. Після зміни кордону місця залишаються у своїх координатах. Декор, ліс і рельєф розміщувати за біомами.','',
'Приватні меблі, випадкові дропи, будівництво гравців, гості, викликані NPC і технічні дочірні вузли префабів не є стартовими записами. Трава задається матеріалом. 200 квартир входять у 25 будинків, до 200 одночасних базових кімнат за 10 входами. За повного сервера до 200 героїв і до 400 родичів окремо від стартових NPC.','','| Код | Тип | Кількість |','|---|---|---:|'];
const pad=x=>String(x+1).padStart(2,'0');
let count=0;
for(const [i,[group,entries]] of Object.entries(groups).entries()){
  totals[group]=0;
  for(const [j,[name,n]] of Object.entries(entries).entries()){
    const code='G'+pad(i)+'-T'+pad(j);
    assert.ok(!codes.has(code)&&Number.isInteger(n)&&n>0);
    codes.add(code);totals[group]+=n;count+=n;
    lines.push('| '+code+' | '+name+' | '+n+' |');
  }
  lines.push('| | **'+group+'** | **'+totals[group]+'** |');
}
assert.deepEqual(Object.values(groups['Житло']),[...t.property.normal.map(x=>x*t.regions),25,10]);
assert.equal(totals['Заклади'],55);
assert.equal(totals['Земля'],(t.extraPerRegion+t.property.commonFieldsPerRegion)*t.regions);
assert.equal(groups['Технічні точки']['Сектор завантаження'],t.cellsPerSide**2);
assert.equal(groups['Технічні точки']['Мітка іменованого місця'],t.anchors);
lines.push('','Разом '+codes.size+' типів і '+count+' записів різного призначення. Це контрольна сума реєстру. Вона не визначає кількості GameObject, мешів або викликів відмалювання.');
if(process.argv.includes('--baseline')){
  const scene=fs.readFileSync(path.resolve(__dirname,'../../conclusion/Assets/Scenes/MainWorld.unity'),'utf8');
  const w=require('./out/world.json'),b=fs.readFileSync(path.join(__dirname,'out/woods.bytes'));
  const trees=b.readUInt32LE(4);
  assert.equal(b.toString('ascii',0,4),'WOOD');assert.ok(16+21*trees<=b.length);
  const old={};
  function add(k){old[k]=(old[k]||0)+1}
  for(let i=0;i<trees;i++)add(w.kinds[b[16+i*21]]);
  lines.push('','## Попередня карта · окремий підрахунок','',
    'MainWorld.unity містить '+(scene.match(/^--- !u!1 /gm)||[]).length+' записів GameObject та '+(scene.match(/^--- !u!1001 /gm)||[]).length+' записів PrefabInstance. Це серіалізовані записи до розгортання префабів. Не додавати до квот.','',
    'Локальні дані Tools/World/out містять '+trees+' записів woods.bytes, '+w.lands.length+' ділянок, '+w.sites.length+' ресурсних точок, '+w.beasts.length+' тварин, '+w.blocks.length+' блоків і '+w.places.length+' міток. Дані генератора можуть відрізнятися від сцени.','');
  w.sites.forEach(x=>add('site.'+x.kind));w.beasts.forEach(x=>add('spawn.'+x.breed));
  for(const [k,v] of Object.entries(old))lines.push('- '+k+' — '+v);
}
console.log(lines.join('\n'));
