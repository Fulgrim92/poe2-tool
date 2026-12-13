// Regenerate the embedded guide data from the repository's plain-text exports.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const read=f=>fs.readFileSync(path.join(__dirname,'../source',f),'utf8').replace(/^\uFEFF/,'');
const rows=(f,sep)=>read(f).trim().split(/\r?\n/).map(x=>x.split(sep));
const plans=Array.from({length:10},(_,i)=>JSON.parse(read('plans/'+(i+1)+'.build')));
const stats=Object.fromEntries(rows('passive-stats.txt','|').map(([key,...values])=>[key,values.join(' · ')]));
const nodes=Object.fromEntries(rows('layout.txt','|').filter(a=>a[4]).map(([x,y,r,k,id,name,links])=>[id,{x:+x,y:+y,r:+r,name,stats:stats[k]||'',links:links.split(',')}]));
const gems=Object.fromEntries(rows('references.tsv','\t').map(([key,name])=>[key,name]));
const stageText=read('Build.cs');
const stages=JSON.parse('['+stageText.split('string[] Titles={')[1].split('};')[0]+']');
const notes=JSON.parse('['+stageText.split('string[] Notes={')[1].split('};')[0]+']');
const order=[...read('Priority.cs').split('priorities={')[1].split('};')[0].matchAll(/new\[\]\{([^}]+)\}/g)].map(m=>JSON.parse('['+m[1]+']'));
assert.equal(order.length,10);
function weight(id,i){
  let n=nodes[id],k=order[i].indexOf(n.name),s=n.stats.toLowerCase();
  if(k>=0)return 135-k*8;
  return (n.r===2?88:12)+(/spell damage|elemental damage/.test(s)||s.includes('cast speed')&&!s.includes('reduced cast speed')?11:0)
    +(i>=6&&i<8&&s.includes('energy shield')||i>=8&&s.includes('maximum mana')?12:0);
}
function route(pool,i,prior){
  const done=new Set(),pending=new Set(pool);
  function take(id){if(pending.has(id)&&(done.size?nodes[id].links.some(x=>done.has(x)):id==='spells18')){done.add(id);pending.delete(id)}}
  if(i<6)prior.forEach(take);
  take('spells18');
  while(pending.size){
    let best=null,score=-Infinity;
    for(const id of pending){
      if(!nodes[id].links.some(x=>done.has(x)))continue;
      let seen=new Set([id]),q=[[id,0]];
      for(let [t,d] of q){
        const w=weight(t,i)-16*d+Math.floor(weight(id,i)/6);
        if(w>score){best=id;score=w}
        if(d<7&&nodes[t].r<=1)for(let k of nodes[t].links)if(pending.has(k)&&!seen.has(k)){seen.add(k);q.push([k,d+1])}
      }
    }
    if(!best)break;
    take(best);
  }
  assert.equal([...done][0],'spells18');
  return [...done];
}
const label=g=>{let name=gems[g.id.split('/').pop()];assert.ok(name,g.id);return [name,...(g.level_interval||[1,100])]};
const used=new Set(),guide=[];
plans.forEach((p,i)=>{
  assert.ok(p.skills.length&&p.inventory_slots.length&&p.passives.every(n=>nodes[n.id]));
  const pool=new Set(p.passives.filter(n=>!n.weapon_set&&!n.id.startsWith('Ascendancy')&&nodes[n.id].r!==3).map(n=>n.id));
  const bridge=[];
  for(const id of ['attributes57','attributes83','attributes86'])if(!pool.has(id)&&nodes[id].links.filter(k=>pool.has(k)).length>=2){bridge.push(id);pool.add(id)}
  const steps=route(pool,i,i?guide[i-1].steps:[]);
  steps.forEach(n=>used.add(n));
  const skills=p.skills.map(g=>[...label(g),(g.support_skills||[]).map(label)]);
  const items=p.inventory_slots.map(s=>[s.inventory_id.replace(/([a-z])([A-Z])/g,'$1 $2').replace(/(\d+)$/,' $1'),s.additional_text||s.unique_name,s.level_interval?.[0]||1,!!s.unique_name]);
  assert.ok(items.every(a=>a[1]));
  guide.push({title:stages[i],note:notes[i],steps,bridge,skills,items,skipped:pool.size-steps.length});
  console.log(stages[i],steps.length,'connected,',pool.size-steps.length,'isolated');
});
const data={guide,nodes:Object.fromEntries([...used].map(k=>[k,{...nodes[k],links:nodes[k].links.filter(t=>used.has(t))}]))};
const file=path.join(__dirname,'EmberGuide.html');
assert.ok(!JSON.stringify(data).includes('<'),'Expected plain labels and stats');
const marker=/<script type="application\/json" id="build">[\s\S]*?<\/script>/;
const html=fs.readFileSync(file,'utf8');
assert.ok(marker.test(html));
fs.writeFileSync(file,html.replace(marker,()=>'<script type="application/json" id="build">'+JSON.stringify(data).replace(/</g,'\\u003c')+'</script>'));

