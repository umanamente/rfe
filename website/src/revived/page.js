// The lists, charts and filters of the page "What changed since Revived". The entries come from content/fixes.
const GH='https://github.com/zymex22/Project-RimFactory-Revived/issues/';
const MEDIA=document.documentElement.dataset.base+'/revived/media/';
const SITE=document.documentElement.dataset.base+'/';
const AREAS={storage:'Storage',belts:'Belts and arms',production:'Production',drones:'Drones',mining:'Mining',mods:'Other mods',ui:'Guide and menus'};
const STATUS={fixed:'Fixed',added:'Added',partly:'Partly',checked:'Checked'};
const {reports:ISSUES,finds:FINDS,top:TOP}=JSON.parse(document.getElementById('fix-data').textContent);
const FEATS=[
{id:'belts',n:'Belts and arms',s:'draw, route, batch',v:'d-logistics',h:'Draw a line, and the game plans the rest',b:['Draw belts with the mouse. Corners, wall belts and tunnels appear by themselves.','One turntable merges and splits. Its Route window sets directions, priorities and filters.','Transfer arms have both ends set by you, keep a number in stock or move batches.','A belt warns about a gap in a tunnel, and Connect tunnel repairs it.'],l:[['Live demo','guide/belts/'],['Arms','guide/pullers/']]},
{id:'storage',n:'Storage and ports',s:'colours, categories, safety',v:'d-storage',h:'Storage that tells you what it holds',b:['A storage unit and its ports share a colour, so you see which port serves which unit.','The Items tab has categories and counts items and stacks.','One smart port takes deliveries and hands items out.','A unit with items waits for your choice before it is deconstructed, packed or moved.','Archived items count as stock, and wagons can load from an archive.'],l:[['Live demo','guide/ports/'],['Devices','devices/storage/']]},
{id:'production',n:'Production',s:'groups, signals, kitchens',v:'d-manufacturing1',h:'A workshop you can read from across the map',b:['Bill groups join machines of one type. Change the bills on one, and the group follows.','Copy and paste settings and bills between machines.','Warning lights and a screen on each S.A.L. show the bench and the job.','Keep at output stops colonists from hauling back what a machine just delivered.','Furnaces stay hot between two orders.'],l:[['Live demo','guide/assemblers/']]},
{id:'drones',n:'Drones and fields',s:'shared search, recall',v:'d-fields1',h:'Drones that fly less and can be called home',b:['Drones of one station share the search and take the nearest cells first.','Recall one station, a group or the whole map.','A station can be moved while its drones are out. They keep what they carry.','The hatch opens before a drone lands.'],l:[['Live demo','guide/drones/']]},
{id:'wagons',n:'Construction wagons',s:'new in Evolved',v:'d-construction',h:'A stockpile that drives to the building site',b:['A courier and a caravan carry materials from storage to blueprints.','Order materials while the wagon is parked, and pin supplies on board.','Upgrades one part at a time, up to a drone bay.','A wagon clears its road, returns spare steel and refuels on the network.'],l:[['Live demo','guide/wagons/'],['Devices','devices/logistics/wagons/']]},
{id:'mining',n:'Mining',s:'new drills, haul chunks',v:'d-auger',h:'Drills with weight',b:['The auger drill is a 304-triangle model that turns and lights the ground around it.','Fuel is used while the drill works.','Haul chunks marks every new chunk for hauling.'],l:[['Live demo','guide/drills/']]}
];
const PERF={ // [median, p95] microseconds
 tick:{empty:[22,49],moving:{100:[31,87],1000:[91,413],5000:[374,2360]},blocked:{100:[33,72],1000:[89,211],5000:[373,1020]},nopower:{100:[34,96],1000:[83,347],5000:[359,1574]}},
 frame:{empty:[176,270],moving:{100:[245,365],1000:[465,870],5000:[1503,4334]},blocked:{100:[251,369],1000:[488,683],5000:[1659,2716]},nopower:{100:[280,421],1000:[647,1007],5000:[2595,4345]}}
};
const LANG=[['Russian',356,2054],['Korean',838,2052],['Simplified Chinese',1015,2137]];
const LANGS=['English','Russian','Simplified Chinese','Traditional Chinese','Korean','Brazilian Portuguese','Ukrainian','Italian','Finnish','French','German','Spanish (Spain)','Spanish (Latin America)'];

const $=s=>document.querySelector(s);
const el=(t,c,h)=>{const e=document.createElement(t);if(c)e.className=c;if(h!=null)e.innerHTML=h;return e};
const esc=s=>String(s).replace(/[&<>"]/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));
const fmt=n=>n.toLocaleString('en-US');
const still=matchMedia('(prefers-reduced-motion: reduce)').matches;

/* ledger */
const state={status:'all',area:'all',ver:'all',q:'',sort:'result'};
function chips(host,key,items){
  const all=[['all','All']].concat(items);
  for(const [v,label] of all){
    const n=v==='all'?ISSUES.length:ISSUES.filter(i=>({status:i.s,area:i.a,ver:i.v}[key])===v).length;
    const b=el('button','chip',esc(label)+'<i>'+n+'</i>');b.type='button';b.dataset.v=v;b.setAttribute('aria-pressed',v==='all');
    b.onclick=()=>{state[key]=v;host.querySelectorAll('.chip').forEach(c=>c.setAttribute('aria-pressed',c===b));draw()};
    host.append(b);
  }
}
chips($('#f-status'),'status',Object.entries(STATUS));
chips($('#f-area'),'area',Object.entries(AREAS));
chips($('#f-ver'),'ver',[['1.0.0','1.0.0'],['1.1.0','1.1.0']]);
$('#q').addEventListener('input',e=>{state.q=e.target.value.trim().toLowerCase();draw()});
$('#sort').addEventListener('change',e=>{state.sort=e.target.value;draw()});

function media(m){
  if(!m)return'';
  if(!m[0].includes('.'))return '<div class="shot"><video src="'+MEDIA+m[0]+'.mp4" poster="'+MEDIA+m[0]+'.jpg" muted loop playsinline controls preload="none" aria-label="'+esc(m[1])+'"></video></div>';
  return '<div class="shot"><img loading="lazy" src="'+MEDIA+m[0]+'" alt="'+esc(m[1])+'"></div>';
}
function entry(i,withId){
  const d=el('details','entry');if(withId)d.id='issue-'+i.n;
  const links=['<a href="'+GH+i.n+'">Issue #'+i.n+' on GitHub</a>'];
  links.unshift('<a href="'+SITE+'fixes/'+i.u+'/">'+(i.s==='added'?'This request':'This problem')+' on its own page</a>');
  if(i.steam)links.push('<a href="'+i.steam+'">Discussion on Steam</a>');
  for(const [t,u] of (i.l||[]))links.push('<a href="'+SITE+u+'">'+esc(t)+'</a>');
  const hasM=!!i.m;
  d.innerHTML='<summary><span class="no num">#'+i.n+'</span><span class="what"><b>'+esc(i.t)+'</b><small>'+AREAS[i.a]+' · since '+i.v+'</small></span><span class="stamp s-'+i.s+'">'+STATUS[i.s]+'</span><span class="chev" aria-hidden="true"></span></summary>'+
    '<div class="body'+(hasM?' has-media':'')+'"><div class="pf"><dl><div><dt>'+(i.s==='added'?'The request':'The problem')+'</dt><dd>'+esc(i.p)+'</dd></div><div><dt>In Evolved</dt><dd>'+esc(i.f)+'</dd></div></dl>'+
    '<div class="links">'+links.join('')+'</div><p class="meta">Title on GitHub: '+esc(i.g)+'</p></div>'+
    (hasM?'<div>'+media(i.m)+media(i.m2)+'</div>':'')+'</div>';
  return d;
}
const ORDER={added:0,fixed:1,checked:2,partly:3};
const vc=(a,b)=>(b.v>a.v?1:b.v<a.v?-1:0);
const SORTS={result:(a,b)=>ORDER[a.s]-ORDER[b.s]||vc(a,b)||b.n-a.n,new:(a,b)=>b.n-a.n,old:(a,b)=>a.n-b.n,ver:(a,b)=>vc(a,b)||b.n-a.n,area:(a,b)=>AREAS[a.a].localeCompare(AREAS[b.a])||b.n-a.n};
function draw(){
  const host=$('#ledger');host.textContent='';
  const list=ISSUES.filter(i=>(state.status==='all'||i.s===state.status)&&(state.area==='all'||i.a===state.area)&&(state.ver==='all'||i.v===state.ver)&&(!state.q||('#'+i.n+' '+i.t+' '+i.g+' '+i.p+' '+i.f).toLowerCase().includes(state.q))).sort(SORTS[state.sort]);
  $('#count').textContent=list.length===ISSUES.length?'All '+ISSUES.length+' reports':list.length+' of '+ISSUES.length+' reports';
  const hid=ISSUES.length-list.length;$('#reset').hidden=!hid;
  $('#reset-btn').textContent='Show all '+ISSUES.length+' reports';
  $('#reset-note').textContent=hid+(hid===1?' more report is':' more reports are')+' hidden by the filters or the search above.';
  if(!list.length){host.append(el('p','empty','Nothing matches. Clear the search or choose All.'));return}
  for(const i of list)host.append(entry(i,true));
}
$('#reset-btn').onclick=()=>{Object.assign(state,{status:'all',area:'all',ver:'all',q:''});$('#q').value='';
  document.querySelectorAll('#view-all .chip').forEach(c=>c.setAttribute('aria-pressed',c.dataset.v==='all'));draw();
  $('#count').scrollIntoView({block:'center'})};
draw();
TOP.forEach((n,k)=>{const d=entry(ISSUES.find(i=>i.n===n),false);if(!k)d.open=true;$('#top').append(d)});

/* two views: the page and the full list */
function route(){
  const h=location.hash,m=h.match(/^#issue-(\d+)$/),all=h==='#all-reports'||!!m;
  document.querySelectorAll('[data-main]').forEach(e=>e.hidden=all);$('#view-all').hidden=!all;
  if(m){const d=document.getElementById('issue-'+m[1]);if(d){d.open=true;d.scrollIntoView()}}
  else if(all)scrollTo(0,0);
  else if(h.length>1){const t=document.getElementById(h.slice(1));if(t)t.scrollIntoView()}
}
addEventListener('hashchange',route);route();

/* finds */
function found(i){
  const d=el('details','entry own');const hasM=!!i.m;
  const links='<a href="'+SITE+'fixes/'+i.u+'/">This problem on its own page</a>'+(i.l||[]).map(([t,u])=>'<a href="'+SITE+u+'">'+esc(t)+'</a>').join('');
  d.innerHTML='<summary><span class="what"><b>'+esc(i.t)+'</b><small>'+(AREAS[i.a]||i.a)+' · since '+i.v+'</small></span><span class="stamp s-fixed">Fixed</span><span class="chev" aria-hidden="true"></span></summary>'+
    '<div class="body'+(hasM?' has-media':'')+'"><div class="pf"><dl><div><dt>The problem</dt><dd>'+esc(i.p)+'</dd></div><div><dt>In Evolved</dt><dd>'+esc(i.f)+'</dd></div></dl>'+
    (links?'<div class="links">'+links+'</div>':'')+'</div>'+(hasM?'<div>'+media(i.m)+'</div>':'')+'</div>';
  return d;
}
FINDS.forEach((f,k)=>{$(k<6?'#findlist':'#findlist2').append(found(f))});

/* showcase */
function show(id){
  const f=FEATS.find(x=>x.id===id);
  document.querySelectorAll('.tab').forEach(t=>t.setAttribute('aria-selected',t.dataset.id===id));
  $('#stage').innerHTML='<video src="'+MEDIA+f.v+'.mp4" poster="'+MEDIA+f.v+'.jpg" muted loop playsinline '+(still?'controls':'autoplay')+' aria-label="'+esc(f.n)+' in the game"></video>';
  $('#stage-text').innerHTML='<h3>'+esc(f.h)+'</h3><ul>'+f.b.map(b=>'<li>'+esc(b)+'</li>').join('')+'</ul><div class="links">'+f.l.map(([t,u])=>'<a href="'+SITE+u+'">'+esc(t)+'</a>').join('')+'</div>';
}
for(const f of FEATS){const b=el('button','tab',esc(f.n));b.type='button';b.role='tab';b.dataset.id=f.id;b.onclick=()=>show(f.id);$('#tabs').append(b)}
show('belts');
if(still)document.querySelectorAll('video[data-loop]').forEach(v=>{v.removeAttribute('autoplay');v.pause();v.controls=true});



/* performance */
const ps={state:'moving',metric:'tick'};
function seg(id,key){document.querySelectorAll('#'+id+' button').forEach(b=>b.onclick=()=>{ps[key]=b.dataset.v;document.querySelectorAll('#'+id+' button').forEach(x=>x.setAttribute('aria-pressed',x===b));bars()})}
seg('seg-state','state');seg('seg-metric','metric');
function us(v){return v>=1000?(v/1000).toFixed(2)+' ms':v+' µs'}
function bars(){
  const M=PERF[ps.metric],rows=[['Empty map',M.empty],['100 belts',M[ps.state][100]],['1,000 belts',M[ps.state][1000]],['5,000 belts',M[ps.state][5000]]];
  const max=Math.max(...['moving','blocked','nopower'].map(k=>M[k][5000][1]));
  const host=$('#bars');host.textContent='';
  for(const [l,[med,p]] of rows){
    const r=el('div','brow');
    const w=med/max*100,pw=p/max*100;
    r.innerHTML='<span class="lbl">'+l+'</span><div class="track" title="'+l+': median '+us(med)+', 95th percentile '+us(p)+'"><i class="p95" style="left:'+w+'%;width:'+(pw-w)+'%"></i><i class="fill" style="width:'+w+'%"></i></div><span class="val num">'+us(med)+' <small>to '+us(p)+'</small></span>';
    host.append(r);
  }
  const top=M[ps.state][5000][0];
  $('#budget').textContent=ps.metric==='tick'?'5,000 belts take '+(top/16667*100).toFixed(1)+'% of one tick at normal speed (16.7 ms)':'A frame at 60 per second has 16.7 ms';
}
bars();
(()=>{let h='<tr><th>Belts</th><th>State</th><th>Tick median</th><th>Tick 95th</th><th>Frame median</th><th>Frame 95th</th></tr>';
  h+='<tr><td>0</td><td>Empty map</td><td>24</td><td>66</td><td>215</td><td>311</td></tr>';
  for(const n of [100,1000,5000])for(const [k,l] of [['moving','Moving'],['blocked','Blocked'],['nopower','No power']])h+='<tr><td>'+fmt(n)+'</td><td>'+l+'</td><td>'+fmt(PERF.tick[k][n][0])+'</td><td>'+fmt(PERF.tick[k][n][1])+'</td><td>'+fmt(PERF.frame[k][n][0])+'</td><td>'+fmt(PERF.frame[k][n][1])+'</td></tr>';
  $('#ptable').innerHTML=h+'<caption>Microseconds</caption>'})();

/* comparison with Revived: [median,p95,p99,mean] */
const CMP=[
 ['Mixed factory',[530,1393,5207,733],[228,613,858,283]],
 ['Archival storage, 9,980 stacks, 8 lines',[317,729,1164,389],[62,177,271,80]],
 ['5,000 belts',[393,2946,11434,892],[332,2055,2983,558]],
 ['1,000 belts',[88,401,1693,165],[84,325,486,118]],
 ['Digital storage, 760 stacks, 8 lines with ports',[75,207,305,92],[50,157,227,66]],
 ['20 drones on fields',[120,371,538,160],[108,315,495,137],'Not proven: the passes overlap, and Evolved sowed 7 to 9% fewer plants.']
];
let cmpK=3;
function cmpDraw(){
  const host=$('#cmp');host.textContent='';
  for(const [n,r,e,note] of CMP){
    const a=r[cmpK],b=e[cmpK],max=Math.max(a,b)*1.45,d=Math.round((1-b/a)*100);
    const row=el('div','crow');
    row.innerHTML='<div class="t"><b>'+esc(n)+'</b>'+(note?'<span class="open">no gain proven</span>':'<span class="num">'+(d>0?d+'% less time':(-d)+'% more time')+'</span>')+'</div>'+
     '<div class="cb"><span>Revived</span><div class="tr" title="Revived 3.0.0: '+us(a)+'"><i class="rv" style="width:'+(a/max*100)+'%"></i><em class="num" style="left:'+(a/max*100)+'%">'+us(a)+'</em></div></div>'+
     '<div class="cb"><span>Evolved</span><div class="tr" title="Evolved 1.1.0: '+us(b)+'"><i class="ev" style="width:'+(b/max*100)+'%"></i><em class="num" style="left:'+(b/max*100)+'%">'+us(b)+'</em></div></div>'+
     (note?'<small>'+esc(note)+'</small>':'');
    host.append(row);
  }
}
document.querySelectorAll('#seg-cmp button').forEach(b=>b.onclick=()=>{cmpK=+b.dataset.v;document.querySelectorAll('#seg-cmp button').forEach(x=>x.setAttribute('aria-pressed',x===b));cmpDraw()});
cmpDraw();
(()=>{let h='<tr><th>Scene</th><th>Mod</th><th>Median</th><th>95th</th><th>99th</th><th>Mean</th></tr>';
 for(const [n,r,e] of CMP)for(const [m,v] of [['Revived 3.0.0',r],['Evolved 1.1.0',e]])h+='<tr><td>'+esc(n)+'</td><td>'+m+'</td>'+v.map(x=>'<td>'+fmt(x)+'</td>').join('')+'</tr>';
 $('#ctable').innerHTML=h+'<caption>Microseconds per tick</caption>'})();

/* languages */
const lmax=2200;
for(const [n,a,b] of LANG)$('#lang').append(el('div','lrow','<div class="t"><b>'+n+'</b><span class="num">'+fmt(a)+' → '+fmt(b)+' texts</span></div><div class="lbar-wrap"><div class="lbar" style="width:'+(b/lmax*100)+'%;background:var(--bar)" title="Evolved: '+fmt(b)+'"></div><div class="lbar" style="width:'+(a/lmax*100)+'%" title="Revived 3.0.0: '+fmt(a)+'"></div></div>'));
$('#langs').textContent='In the game: '+LANGS.join(', ')+'.';
