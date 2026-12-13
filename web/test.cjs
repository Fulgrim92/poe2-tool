// Exercise the offline state and markup without a running game or browser.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'EmberGuide.html'),'utf8');
const code=html.split('<script>')[1].split('</script>')[0];
let saved,events={},els={};
function element(id){
  return els[id]??={id,hidden:false,value:'',dataset:{},querySelector:selector=>element(selector.slice(1)),
    addEventListener:(type,fn)=>events[type]=fn,querySelectorAll:()=>[]};
}
element('build').textContent=html.split('id="build">')[1].split('</script>')[0];
const context={assert,console,
  document:{getElementById:element,createElement:()=>element('placeholder'),body:{appendChild(){}}},
  localStorage:{getItem:()=>saved,setItem:(k,v)=>saved=v},
  click:(dataset,id='')=>events.click({target:{closest:()=>({dataset,id})}}),
  saved:()=>JSON.parse(saved)};
vm.runInNewContext(code+String.raw`
assert.equal(state.level,1);
assert.ok(get('view').innerHTML.includes('Preview'));
click({},'levelup');click({act:'confirm'});assert.equal(state.done,1);
click({act:'undo'});assert.equal(state.done,0);
state.level=18;state.done=17;click({act:'next'});assert.equal(state.stage,1);assert.equal(state.done,17);
state.bonus=2;click({act:'confirm'});assert.equal(state.done,18);
click({tab:'gems'});assert.ok(get('view').innerHTML.includes('Ember Fusillade'));
click({gem:'0,0'});assert.equal(saved().checked.length,1);
click({gem:'0,0'});assert.equal(saved().checked.length,0);
state.level=100;state.bonus=40;
for(let i=0;i<guide.length;i++){
  changeStage(i);
  for(let t of ['tree','gems','gear','price']){
    click({tab:t});let text=get('view').innerHTML;
    assert.ok(text.length>100&&!/undefined|NaN/.test(text));
  }
  click({tab:'tree'});
  for(let j=0;j<guide[i].steps.length;j++){
    state.done=j;render();let content=get('view').innerHTML;
    assert.ok(content.includes('<h2>'+nodes[guide[i].steps[j]].name+'</h2>'));
    assert.ok(!/undefined|NaN/.test(content));
    click({act:'confirm'});assert.equal(state.done,j+1);
  }
  assert.ok(get('view').innerHTML.includes('Route complete'));
}
assert.ok(quote('3 4 100','ex').includes('4 ex'));
assert.ok(quote('1,5 12 3 4','div').includes('3.5 div'));
assert.ok(quote('5 7','ex').includes('Need'));
assert.ok(quote('1 2 <invalid>','div').includes('Check'));
console.log('PASS: 10 stages, 40 tab states, 750 step confirmations, gem selections and prices.');
`,context);
