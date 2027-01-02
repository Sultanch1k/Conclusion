const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'atlas47.html'),'utf8').replace('CATALOG',JSON.stringify(require('./catalog47.json')));
const script=html.split('<script>')[1].split('</script>')[0].split('try{if(query.has')[0];
const stub=new Proxy({},{get:(_,key)=>key==='getContext'?()=>stub:key==='measureText'?()=>({width:1}):()=>{}});
const document={createElement:()=>stub,querySelector:()=>stub};
new Function('document','location','assert','exportData',script+`
terrain=()=>{for(let i=0;i<65536+32000*4;i++)rand()};
for(const k of [2000,3000]){
 build(k);const unique=new Set(items.map(id));
 assert.equal(unique.size,86488);assert.equal(Object.keys(collection).length,160);
 const wet=items.filter(p=>p.g<3&&water(p.x,p.y));
 assert.equal(wet.length,0);
 exportData(k,items.map(p=>[id(p),p.name,...pos(p)].join(";")));console.log(k,items.length,areas.length,wet.length);
}`)(document,{search:''},assert,(k,rows)=>fs.writeFileSync(path.resolve(__dirname,'../../Builds/Atlas47/World'+k+'.csv'),'\ufeffID;Тип;X;Z\n'+rows.join('\n')));
fs.writeFileSync(path.resolve(__dirname,'../../Builds/Atlas47/Atlas.html'),html);
