// Make a browser smoke test in a disposable directory. No game or profile access.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'EmberGuide.html'),'utf8');
const {nodes,guide}=JSON.parse(html.split('id="build">')[1].split('</script>')[0]);
assert.equal(guide.length,10);
assert.ok(!JSON.stringify({nodes,guide}).includes('<'));
assert.ok(!/XMLHttpRequest|navigator\.clipboard|fetch\(|WebSocket|<iframe|<object|<script src=/i.test(html));
for(const [i,g] of guide.entries()){
  let seen=new Set();
  for(let id of g.steps){
    assert.ok(!seen.has(id)&&nodes[id].r!==3);
    assert.ok(seen.size?nodes[id].links.some(x=>seen.has(x)):id==='spells18');
    seen.add(id);
  }
  if(i>0&&i<6)assert.deepEqual(g.steps.slice(0,guide[i-1].steps.length),guide[i-1].steps);
}
const checks=String.raw`let tests=0;
function expect(v){if(!v)throw Error('Failed '+(tests+1));tests++}
function input(id,n){get(id).value=n;get(id).dispatchEvent(new Event('change'))}
function click(id){app.querySelector(id).click()}
input('stage',0);input('level',1);input('done',0);input('bonus',0);
expect(app.querySelector('[data-act=confirm]').disabled);
click('#levelup');click('[data-act=confirm]');expect(state.done===1);
click('[data-act=undo]');expect(state.done===0);
input('level',18);input('done',17);click('[data-act=next]');expect(state.stage===1&&state.done===17);
input('bonus',2);click('[data-act=confirm]');expect(state.done===18);
click('[data-tab=gems]');expect(get('view').innerText.includes('Ember Fusillade'));
click('.pill');expect(app.querySelector('.pill').getAttribute('aria-pressed')==='true');
click('.pill');expect(app.querySelector('.pill').getAttribute('aria-pressed')==='false');
for(let i=0;i<10;i++){
  input('stage',i);
  for(let t of ['gems','gear','tree','price']){
    click('[data-tab='+t+']');
    expect(get('view').innerText.trim().length>20);
    expect(document.documentElement.scrollWidth<=innerWidth+1);
  }
}
expect(quote('3 4 100','ex').includes('4 ex'));
expect(quote('1,5 12 3 4','div').includes('3.5 div'));
expect(quote('5 7','ex').includes('Need'));
expect(quote('1 2 <invalid>','div').includes('Check'));
input('stage',1);input('level',20);input('bonus',2);input('done',17);click('[data-tab=tree]');
expect(get('tree')&&get('tree').querySelectorAll('circle').length>20);
document.title='PASS '+tests;
`;
fs.writeFileSync(path.join(process.argv[2],'test.html'),html.replace('</script></body>',checks+'\n</script></body>'));
console.log('Passives checked',guide.reduce((sum,g)=>sum+g.steps.length,0));
