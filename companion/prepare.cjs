// Read only the static build JSON from the existing guide. No HTML or script is included.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'../web/EmberGuide.html'),'utf8');
const data=JSON.parse(html.split('<script type="application/json" id="build">')[1].split('</script>')[0]);
assert.equal(data.guide.length,10);
data.guide.forEach((g,i)=>{
 const plan=JSON.parse(fs.readFileSync(path.join(__dirname,'../source/plans/'+(i+1)+'.build'),'utf8'));
 assert.equal(plan.skills.length,g.skills.length);
 assert.equal(plan.inventory_slots.length,g.items.length);
 assert.equal(g.steps[0],'spells18');
 const seen=new Set();
 for(const id of g.steps){
   assert.ok(!seen.has(id)&&(!seen.size||data.nodes[id].links.some(k=>seen.has(k))));
   seen.add(id);
 }
 g.skills=g.skills.map(([name,min,max,links])=>({name,min,max,links:links.map(([name,min,max])=>({name,min,max}))}));
 g.items=g.items.map(([slot,text,min,unique])=>({slot,text,min,unique}));
});
fs.writeFileSync(process.argv[2],JSON.stringify(data));
