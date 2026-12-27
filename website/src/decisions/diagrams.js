// Select one example or film. Without JavaScript the reader gets all of them in order.
function picker(parent, labels, panes) {
  const controls = parent.querySelector('.picker')
  const select = index => {
    panes.forEach((pane, i) => {
      pane.hidden = i !== index
      if (pane.hidden && pane.tagName === 'VIDEO') pane.pause()
      controls.children[i].setAttribute('aria-pressed', String(i === index))
    })
  }
  labels.forEach((label, i) => {
    const button = document.createElement('button')
    button.type = 'button'
    button.textContent = label
    button.addEventListener('click', () => select(i))
    controls.append(button)
  })
  select(0)
}

// Each example in the Markdown starts with a bold label and title, then a paragraph.
function choices(parent) {
  const labels = [], panes = []
  const controls = document.createElement('div')
  controls.className = 'picker'
  const body = document.createElement('div')
  body.setAttribute('aria-live', 'polite')
  for (const heading of parent.querySelectorAll('p > strong:only-child')) {
    const parts = heading.textContent.split(' · ')
    const pane = document.createElement('section'), title = document.createElement('h3')
    title.textContent = parts.pop()
    labels.push(parts.join(' · '))
    pane.append(title, heading.parentElement.nextElementSibling)
    panes.push(pane)
    body.append(pane)
  }
  const caption = parent.lastElementChild
  parent.replaceChildren(controls, body, caption)
  picker(parent, labels, panes)
}

const panels = document.querySelectorAll('.panel:has(.diagram)')
for (const panel of panels) panel.classList.add('ready')
for (const parent of document.querySelectorAll('.diagram.choices')) choices(parent)
for (const parent of document.querySelectorAll('.diagram.comparison')) {
  const films = [...parent.querySelectorAll('video')]
  picker(parent, ['Trip and reset', 'With sparks'], films)
}

const route = document.getElementById('rfe79route')
if (route) routeDiagram(route)
const component = document.getElementById('rfe79class')
if (component) classDiagram(component)
if (document.getElementById('outputSample')) showEdge()

function routeDiagram(root) {
  const svg=root.querySelector('svg'),buttons=[...root.querySelectorAll('button')]
  let mode=0
  const c=['var(--viz-series-1,var(--blue))','var(--viz-series-2,var(--orange))','var(--viz-series-3,var(--green))']
  const tone=(i,p)=>'color-mix(in srgb,'+c[i]+' '+p+'%,var(--bg))'
  const icons=[
  '<circle cx="12" cy="12" r="9"/><path d="M12 5v7l5 3M8 1h8"/>',
  '<rect x="1" y="11" width="22" height="9" rx="4.5"/><circle cx="5.5" cy="15.5" r="1.5"/><circle cx="18.5" cy="15.5" r="1.5"/><path d="M9 10V4h6v6M2 6h4m-2-2 2 2-2 2"/>',
  '<path d="M2 4h7m6 0h7M5.5 4v4l5 2m8-6v4l-5 2M9 8h6v5H9zM12 22v-2c0-4-4-4-6-4q1 5 6 5 6 0 6-5-6 0-6 5"/>',
  '<path d="M1 21h11M4 20l3-10m3 10 1-9M8 7l8-4 4 7m-6-5 3 6M16 13l4-3 3 2M16 13v2m6-3 1 2M15 16h6v6h-6z"/><circle cx="8" cy="9" r="3"/>',
  '<rect x="2" y="2" width="20" height="20" rx="3"/><path d="M7 6h2m-2 12h2M15 6h2m-2 12h2M8 16l4-8m4 8V8"/>'
  ]
  const desc=['Map updates','Next belt section','Growing zones','Cargo on belts and arms','Two RT Fuse breakers']
  const fields=['MapComponentTick()','NextBeltCache','DroneFarms','SectionLayer_Transit.cs','RT_Fuse.xml']
  const dirs=['Runtime / Map','Logistics / Conveyors','Drones','Logistics / Shared','Mods / RTFuse']
  const ids=[0,1,1,1,2]
  const T=(x,y,s,k='',max=0)=>'<text x="'+x+'" y="'+y+'" class="'+k+'" '+(max?'data-fit="'+max+'"':'')+'>'+s+'</text>'
  function draw(){
   const w=Math.floor(root.getBoundingClientRect().width)
   if(!w)return
   const small=w<565,tiny=w<405,A=Math.round(w*(small?.422:.416)),B=Math.round(w*(small?.57:.564)),D=w-B-2
   const l=[88,133,178,263,344],r=[83,175,220,265,354],height=391
   let t='<defs>'
   for(let i=0;i<3;i++)t+='<marker id="tip79'+i+'" markerUnits="userSpaceOnUse" refX="8" refY="5" markerWidth="10" markerHeight="10" orient="auto"><path d="M1 1L8 5 1 9" stroke="'+c[i]+'" fill="none" stroke-width="1.65" stroke-linejoin="round" stroke-linecap="round"/></marker>'
   t+='</defs>'+T(3,28,'BEFORE','head')+T(B+1,28,'AFTER','head')
   function sheet(y,h,label){
    const m=A-17
    return '<path d="M2 '+y+'H'+m+'l15 15v'+(h-15)+'H2Z" fill="var(--soft)" stroke="var(--line)" stroke-linejoin="round"/><path d="M'+m+' '+y+'v15h15" fill="none" stroke="var(--line)"/>'+T(12,y+20,label,'small',A-30)
   }
   t+=sheet(43,159,small?'One map file':'PRFMapComponent.cs')+sheet(220,66,small?'Drawing code':'AutoMachineTool')+sheet(301,66,'Patches')
   function folder(y,h,k,title){
    let top=Math.min(D-17,Math.max(70,title.length*7.7+23))
    return '<path d="M'+B+' '+(y+8)+'q0-6 6-6h'+(top-16)+'l10 10H'+(w-9)+'q7 0 7 7V'+(y+h-6)+'q0 6-6 6H'+(B+6)+'q-6 0-6-6Z" fill="'+tone(k,12)+'" stroke="'+tone(k,54)+'"/>'+T(B+11,y+24,title,'lead',D-17)
   }
   t+=folder(39,69,0,'Core')+folder(128,160,1,'Modules')+folder(307,71,2,'Compatibility')
   for(let j=0;j<5;j++){
    const y=l[j],z=r[j],i=ids[j]
    const x0=A+7,x1=B-9,mid=(x0+x1)/2
    const line='M'+x0+' '+y+' C'+mid+' '+y+' '+mid+' '+z+' '+x1+' '+z
    t+='<path d="'+line+'" stroke="'+tone(i,28)+'" fill="none" stroke-width="6"/><path d="'+line+'" stroke="'+c[i]+'" marker-end="url(#tip79'+i+')" stroke-width="1.6" fill="none"/><path d="'+line+'" stroke="'+c[i]+'" class="run79" stroke-dasharray="2 48" stroke-linecap="round" stroke-width="4" fill="none"/>'
    const dx=small?9:14
    if(!small)t+='<g transform="translate('+dx+','+(y-13)+')" fill="none" stroke="color-mix(in srgb,'+c[i]+' 72%, var(--ink))" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round">'+icons[j]+'</g>'
    let text=mode?fields[j]:desc[j]
    if(small)text=mode?['MapComponentTick','NextBeltCache','DroneFarms','SectionLayer_Transit','RT_Fuse.xml'][j]:['Map updates','Next belt','Crop zones','Moving cargo','RT Fuse'][j]
    const start=small?dx:dx+35
    if(tiny&&mode&&(j===3||j===0)){
     t+=T(start,y-3,j?'SectionLayer_':'MapComponent','code',A-start-6)+T(start,y+11,j?'Transit':'Tick()','code',A-start-6)
    }else t+=T(start,y+5,text,mode?'code':'',A-start-7)
    t+='<circle cx="'+(B+13)+'" cy="'+z+'" r="3.4" fill="'+c[i]+'"/>'
    const folderLabel=small?['Runtime / Map','Conveyors','Drones','Shared','Mods / RTFuse'][j]:dirs[j]
    t+=T(B+24,z+5,folderLabel,mode?'code':'',D-31)
    if(j===1||j===2)t+='<path d="M'+(B+11)+' '+(z+22)+'h'+(D-22)+'" stroke="'+tone(1,30)+'"/>'
    if(j<2)t+='<path d="M12 '+(y+22)+'H'+(A-10)+'" stroke="var(--line)"/>'
   }
   svg.setAttribute('viewBox','0 0 '+w+' '+height)
   svg.setAttribute('height',height)
   svg.innerHTML=t
   for(const node of svg.querySelectorAll('[data-fit]')){
    let font=parseFloat(getComputedStyle(node).fontSize)
    while(node.getComputedTextLength()>Number(node.dataset.fit)&&font>11){font-=.5;node.style.fontSize=font+'px'}
   }
   root.querySelector('.r79end').textContent=mode?'C# partial class  ·  Core, Conveyors and Drones still compile into one PRFMapComponent.':'The game still calls one map component. The two extra breakers appear only with RT Fuse.'
   buttons.forEach(b=>b.setAttribute('aria-pressed',String(+b.dataset.mode===mode)))
  }
  buttons.forEach(b=>b.onclick=()=>{mode=+b.dataset.mode;draw();})
  draw()
  new ResizeObserver(draw).observe(root)
}

function classDiagram(root) {
  const svg=root.querySelector('svg'),pick=root.querySelector('select')
  const files=[
   ['Core','MapComponentTick()',280,159,''],
   ['Conveyors','NextBeltCache',38,12,'Conveyors'],
   ['Drones','DroneFarms',14,12,'Drones'],
   ['Memorials','RefreshMemorialShadow()',141,12,'Memorials'],
   ['Assemblers','Quantum',15,12,'Assemblers'],
   ['Recipe data','recipeSubscribers',40,12,'RecipeDatabase'],
   ['Ports','GetAdvancedIOLocations',36,12,'Ports'],
   ['Storage shared','iHideRightMenus',28,13,'Shared'],
   ['Storage units','ColdStorageBuildings',30,12,'StorageUnits']]
  function draw(){
   const n=pick.selectedIndex,member=files[n],w=Math.floor(root.clientWidth)
   if(w<1)return
   const narrow=w<560,tiny=w<350,left=narrow?w*.285:w*.22,across=narrow?w-left:w*.425,last=narrow?0:left+across
   const bg='var(--bg)',edge='var(--e)',ink='var(--k)',hi='var(--s)',light='var(--f)',blue='var(--a)',orange='var(--b)',color=n?orange:blue
   root.style.setProperty('--track79',color)
   const txt=(x,y,s,cls='',anchor='start')=>'<text x="'+x+'" y="'+y+'" text-anchor="'+anchor+'" class="'+cls+'">'+s+'</text>'
   const path=(d,fill='none',line=edge,sw=1,opt='')=>'<path fill="'+fill+'" stroke="'+line+'" stroke-width="'+sw+'" stroke-linecap="round" stroke-linejoin="round" d="'+d+'" '+opt+'/>'
   const rect=(x,y,W,H,F,stroke='none',r=0)=>'<rect x="'+x+'" y="'+y+'" width="'+W+'" height="'+H+'" fill="'+F+'" stroke="'+stroke+'" rx="'+r+'"/>'
   const arrow=d=>path(d,'none',color,1.8,'marker-end="url(#typearrow79)"')
   const group=(x,y,s,t)=>'<g transform="translate('+x+' '+y+') scale('+s+')">'+t+'</g>'
   let html='<defs><marker id="typearrow79" markerUnits="userSpaceOnUse" refX="7" refY="5" markerWidth="10" markerHeight="10" orient="auto"><path d="M1 1l6 4-6 4" stroke="'+color+'" stroke-width="1.6" fill="none"/></marker></defs>'
   const a=left-8,boxwidth=Math.max(58,a-6),center=left+(tiny?39:54)
   const y=53+n*25,from=46+member[2]/324*203
   html+=txt(2,17,'Before','title79')+txt(center,17,'After','title79')
   html+=rect(3,36,boxwidth,221,light,edge,4)+rect(1,33,boxwidth,221,bg,edge,4)
   html+=rect(8,39,Math.max(22,boxwidth*.39),3,hi)
   for(let j=0;j<57;j++){
    const x=9+((j*19)%6)*1.6,Y=46+j*3.61,spare=boxwidth-(x+7)
    if(j%8!==6)html+=rect(x,Y,spare*(.29+((j*23)%33)/49),2,edge,'none',1)
   }
   html+=rect(4,from-3,boxwidth-6,6,color,'none',1.5)
   const target=center-(narrow?9:16),start=boxwidth+6,mid=(start+target)/2
   html+=arrow('M'+start+' '+from+' C'+mid+' '+from+' '+mid+' '+y+' '+target+' '+y)
   html+=txt(2,281,'1 file','title79')+txt(2,299,'324 lines','note79')
   const xText=center+34
   const xEnd=Math.min(xText+116,narrow?w-3:last-6)
   for(const [i,data] of files.entries()){
     let Y=53+i*25
     if(i===n)html+=rect(center-6,Y-12,xEnd-center+6,23,'var(--t)','none',5)
     let icon=path('M0 0H17l5 5v12H0Z',bg,i===n?color:hi)+path('M17 0v5h5','none',hi,.8)+path('M4 5h7M4 9h13M4 13h8','none',i===n?ink:hi,1.1)+rect(1,1,2.5,15,i?orange:blue)
     html+=group(center,Y-8,1,icon)+txt(xText,Y+4,data[0],i===n?'title79':'')
   }
   html+=txt(center,281,'9 files','title79')+txt(center,299,'C# partial class','note79')
   function chip(){
     let m=''
     for(let j=0;j<7;j++){
      const q=17+j*12
      m+=rect(q,0,6,110,edge,hi,1.5)+rect(0,q,110,6,edge,hi,1.5)
     }
     m+=rect(9,9,92,92,light,hi,6)+rect(16,16,78,78,bg,edge,4)
     for(let i=0;i<9;i++){
      const x=22+(i%3)*23,z=22+Math.floor(i/3)*23
      m+=rect(x,z,20,20,i===n?color:'var(--f)',i===n?hi:edge,2)
      m+=path('M'+(x+4)+' '+(z+5)+'h8v5h4m-12 4h7v-3','none',i===n?ink:hi,1)
     }
     return m
   }
   if(!narrow){
    const dest=last+(w-last-110)/2,midway=(xEnd+dest)/2
    html+=txt(last+(w-last)/2,17,'In the game','title79','middle')
    for(let i=0;i<9;i++)if(n!==i)html+=path('M'+(xEnd+4)+' '+(53+i*25)+'H'+midway+'V153','none',edge,1.1)
    html+=arrow('M'+(xEnd+4)+' '+y+'H'+midway+'V153H'+(dest-10))+group(dest,98,1,chip())
    html+=txt(last+(w-last)/2,238,'PRFMapComponent','', 'middle')+txt(last+(w-last)/2,281,'1 type','title79','middle')+txt(last+(w-last)/2,299,'ProjectRimFactory.dll','note79','middle')
   }else{
    html+=arrow('M'+(center+11)+' 309v20')
    const X=17
    html+=group(X,333,.67,chip())+txt(108,350,'In the game · 1 type','title79')+txt(108,374,'PRFMapComponent')+txt(108,393,'ProjectRimFactory.dll','note79')
   }
   const h=narrow?417:311
   svg.setAttribute('viewBox','0 0 '+w+' '+h)
   svg.setAttribute('height',h)
   svg.innerHTML=html
   const dest=member[4]?'.'+member[4]:''
   root.querySelector('.lookup').innerHTML='<strong>Before</strong><span>PRFMapComponent.cs · line '+member[2]+'</span><strong>After</strong><span>PRFMapComponent'+dest+'.cs · line '+member[3]+'</span><strong>In both</strong><span>PRFMapComponent.'+member[1]+'</span>'
  }
  draw()
  pick.addEventListener('change',()=>{draw();})
  new ResizeObserver(draw).observe(root)
}

function showEdge(w=3,rot=0,side=0){
 const frame=document.querySelector('#outputSample'), svg=frame.querySelector('svg'), unit=52,H=2,mid=180;
 const y0=163-H*unit/2,x0=mid-w*unit/2,cell=n=>x0+(n+.5)*unit;
 const out=w===3?1:w===1?0:side*(w-1), rec=side*(w-1);
 const x=x0+out*unit,y=y0-unit, cx=cell(out),angle=rot*90;
 let t='<g transform="rotate('+angle+' 180 163)">';
 t+='<rect x="'+x0+'" y="'+y0+'" width="'+w*unit+'" height="'+H*unit+'" fill="#345554" stroke="#88a29a" stroke-width="1.4" rx="5"/>';
 for(let j=0;j<w;j++){
  const a=x0+j*unit;
  t+='<rect x="'+(a+3)+'" y="'+(y+3)+'" width="46" height="46" fill="'+(j===out?'#f7c676':'#183335')+'" stroke="'+(j===out?'#ffcf7c':'#85a8a0')+'" stroke-width="1.5" rx="5"/>';
  for(let r=0;r<H;r++)t+='<rect x="'+(a+4)+'" y="'+(y0+r*unit+4)+'" width="44" height="44" rx="4" stroke="#6f9087" fill="#355a57"/>';
 }
 t+='<path d="M 180 163 L '+cx+' '+(y0-4)+'" fill="none" stroke="#ffce81" stroke-width="3" stroke-linecap="round"/><circle cx="180" cy="163" r="6.5" fill="#ffce81"/>';
 t+='<rect x="'+(cell(rec)-13)+'" y="'+(y+13)+'" width="26" height="26" rx="4" fill="#006961" stroke="#9ce0cf" stroke-width="2"/><circle cx="'+cell(rec)+'" cy="'+(y+26)+'" r="5" fill="#b0e9df"/></g>';
 svg.innerHTML=t+'<g font-family="Segoe UI, sans-serif" font-size="14" font-weight="600" fill="#ccd9d1" text-anchor="middle"><text x="180" y="28">N</text><text x="314" y="168">E</text><text x="180" y="307">S</text><text x="45" y="168">W</text></g>';
 const exp=['','Only one cell lies on this side. The receiver and the output must coincide.','Both cells are equally close to the centre. The receiver breaks the tie.','The middle cell is an exact match. Moving the receiver along the edge leaves the output in the middle.'][w]
 frame.querySelector('output').textContent='The marked side faces '+['north','east','south','west'][rot]+'. '+exp
 for(const b of frame.querySelectorAll('button')){
  let a=b.dataset.a;
  if(a==='swap')b.disabled=w===1;
  if(!isNaN(Number(a)))b.setAttribute('aria-pressed',String(Number(a)===w));
  b.onclick=()=>showEdge(a==='turn'||a==='swap'?w:Number(a),a==='turn'?(rot+1)%4:rot,a==='swap'?1-side:side);
 }
}

// The six worked examples share the same controls and responsive connections.
const diagrams = document.querySelectorAll('.diagram[data-case]')
const button=(i,s,pressed)=>'<button type="button" data-option="'+i+'" aria-pressed="'+pressed+'">'+s+'</button>'
const block=(a,b,c=0,small='')=>'<div class="cell tone'+c+'">'+(small?'<small>'+small+'</small>':'')+'<strong>'+a+'</strong><span>'+b+'</span></div>'
const stack=(...items)=>'<div class="pile">'+items.join('')+'</div>'
const chart=(...nodes)=>'<div class="wiring cols'+nodes.length+'">'+nodes.join('')+'<svg class="wires" aria-hidden="true"></svg></div>'
const lines=(title,controls,graphic,text,dev)=>({title,controls,graphic,text,dev})
const list=(labels,ix)=>labels.map((s,i)=>button(i,s,i===ix)).join('')
function ports(i){
 const changed=i!==0
 return lines('Two ports in the same colony',list(['Load Revived save','Edit port A','Restart Evolved'],i),
 chart(stack(block('Port A',i===0?'No saved switches':i===1?'Player changes settings':'Explicit values',1),block('Port B',i===0?'No saved switches':i===1?'No edits':'Settings retained',0)),
 stack(block('Machines '+(changed?'on':'off'),'Colonists '+(changed?'off':'on'),changed?2:0),block('Machines off','Colonists on',0)),
 block('Same store','Both links intact',3)),
 ['Neither port has the new fields. Colonists can bring goods in. Machines have no direct access.','Only A now supplies machines. Colonists can still bring goods to B.','The two settings survive the restart. Applying the defaults again would undo the edit to A.'][i],
 'In the save, machineAccess controls direct supply and pawnIntake controls deliveries by colonists. Only missing fields take the defaults. The test also compares the two port links with the original store ID.')
}
function queue(i){
 const tick=i+1, ids=Array.from({length:12},(_,j)=>j+1)
 const first=8*i,order=ids.map((_,j)=>(first+j)%12+1)
 const tile=(n,runs)=>'<div class="ticket '+(runs?'served':'deferred')+'"><strong>'+n+'</strong><span>'+Array.from({length:2},(_,k)=>'<i class="'+((n+k*12<=tick*8)?'filled':'')+'"></i>').join('')+'</span></div>'
 const row=(start,size,caption)=>'<div class="lane"><b>'+caption+'</b><div class="tickets">'+order.slice(start,start+size).map(n=>tile(n,start===0)).join('')+'</div></div>'
 let drawing=row(0,8,'This tick')+row(8,4,'Waiting')+'<div class="keyrow">Number = search ID &nbsp; · &nbsp; Each filled dot = one turn so far</div>'
 return lines('Twelve searches, eight turns per tick',list(['Tick 1','Tick 2','Tick 3'],i),drawing,
 ['Searches 1–8 go to the back of the queue. The last four have yet to inspect a cell.','Searches 9–12 get their first turn before 1–4 get a second. Searches 5–8 are next.','All twelve have had two turns. Each could have checked up to 32 entries.'][i],
 'Each turn covers up to 16 entries. Eight turns cost at most 128 entries per tick. In this example all twelve searches still have work after their second turn.')
}
function group(i){
 const edit=i>0,joined=i===2
 return lines('Which drill gets the next edit?',list(['Paste A into B','Edit B afterwards','Edit B in a group'],i),
 chart(stack(block('Drill A','Original queue',0),block('Drill B',joined?'Shares with C':'Independent copy',1),block('Drill C',joined?'Shares with B':'Independent',joined?1:0)),
 stack(block('Order A','Unchanged',0),block(joined?'One shared queue':'Order B',edit?'Edited on B':'Copied from A',edit?2:1),...(joined?[]:[block('Order C','Unchanged',0)]))),
 ['We paste only the orders. B keeps its output cell and its power setting.','Changing the copy affects B alone. A still has the original order.','Here B and C already share a queue. Changing an order on B also changes it on C. A paste that replaces the shared queue prompts for confirmation if C is outside the selection.'][i],
 'Edit the ingredient filter on an independent copy and the original must keep its own allowed materials. With a shared queue, both drills read the same order.')
}
function rice(i){
 const n=[6,13,3][i]
 return lines('One store seen through two ports',list(['Start with 6','Add 7','Cook once'],i),
 chart(block(n+' rice','In storage',1),stack(block('Port A','Sees '+n,0),block('Port B','Sees '+n,0)),block(i===0?'Waiting':i===1?'Ready':'One meal',i===2?'3 left':'Needs 10',i?3:2)),
 ['Each port can see the same six rice. The cooker still needs four more.','The store now holds thirteen. The order can take ten.','The two views both show the three rice left in the store. The next order cannot start.'][i],
 'Adding both views would give '+(2*n)+'. Counting the physical stack once gives '+n+'. The test also follows the worker who takes the meal and checks the stock again 600 ticks later.')
}
function restart(i){
 const at=[500,750,3000,5000,8000,10000][i]
 const ticks=['+500','+750','+3,000','+5,000','+8,000','+10,000']
 const expected=i<2?'Work in progress':i<4?'80 blocks':'100 blocks'
 const card=(label,detail,c)=>block(label,detail,c)
 const st=i===0?chart(card('Original run','Save at +500',1),stack(card('Control','Keeps running',0),card('Restart 1','Loads +500',2))):
 i===1?chart(card('Restart 1','Save at +750',1),card('Restart 2','Loads +750',2)):
 chart(stack(card('Control','No restart',0),card('Restart 2','Two restarts',2)),card('Both runs',expected,3))
 return lines('Expected results after two restarts',list(ticks,i),st,
 ['The uninterrupted run supplies the comparison for each later tick.','The second restart begins from a save made by the first. Check the loaded state before advancing one tick.','Four batches of twenty should be present in each continuing run.','The total should still be 80. Now give each run a new granite order.','The new order should add exactly twenty blocks.','No extra batch should appear during the last 2,000 ticks.'][i],
 'Ticks are measured from the initial orders. The original stonecutting jobs keep their chunks and reservations. A new job after the split may receive a different input ID.')
}
function cider(i){
 const brew=!!(i&1),plants=!!(i&2),both=brew&&plants
 return lines('Which translations can load?',button(0,'Vanilla Brewing Expanded',brew)+button(1,'Vanilla Plants Expanded',plants),
 chart(stack(block('Brewing',brew?'Active':'Off',brew?1:0),block('Plants',plants?'Active':'Off',plants?1:0)),
 stack(block('Brewing catalogue',brew?'Loaded':'Left out',brew?1:0),block('Shared catalogue',both?'Loaded':'Left out',both?2:0)),
 stack(block('Ambrandy',brew?'Included':'Absent',brew?3:0),block('Cider',both?'Three fields':'Absent',both?3:0))),
 both?'The cider name, description and job text load together.':brew?'The brewing set can load. The cider fields still need the plants add-on.':plants?'Plants alone provides neither of these brewing entries.':'Both optional sets stay out. The main catalogue still loads.',
 'The loader uses IfModActive for the brewing folder and IfModActiveAll for the shared folder. The second rule supplies three fields for Brew_VBE_Cider. Both older factories are disabled in this example.')
}
const factories={ports,queue,group,rice,restart,cider}
function connect(node){
 const wrap=node.querySelector('.wiring')
 if(!wrap)return
 const svg=wrap.querySelector('svg'),outer=wrap.getBoundingClientRect()
 if(!outer.width)return
 const vertical=getComputedStyle(wrap).flexDirection==='column'
 const cols=[...wrap.children].filter(el=>el!==svg).map(el=>el.matches('.cell')?[el]:[...el.children])
 const kind=node.dataset.case
 let out=''
 for(let i=0;i<cols.length-1;i++){
  const a=cols[i],b=cols[i+1],edges=[]
  if(kind==='group'&&b.length===2)edges.push([0,0],[1,1],[2,1])
  else if(kind==='cider'&&i===0)edges.push([0,0],[0,1],[1,1])
  else for(let k=0;k<Math.max(a.length,b.length);k++)edges.push([k%a.length,k%b.length])
  for(const [from,to] of edges){
   const r=a[from].getBoundingClientRect(),s=b[to].getBoundingClientRect()
   const x=vertical?r.left+r.width/2-outer.left:r.right-outer.left+4,y=vertical?r.bottom-outer.top+4:r.top+r.height/2-outer.top
   const X=vertical?s.left+s.width/2-outer.left:s.left-outer.left-5,Y=vertical?s.top-outer.top-5:s.top+s.height/2-outer.top
   const m=(x+X)/2,h=(y+Y)/2
   const tint=getComputedStyle(b[to]).getPropertyValue('--edge')
   let d='M'+x+' '+y+(vertical?'C'+x+' '+h+' '+X+' '+h:'C'+m+' '+y+' '+m+' '+Y)+' '+X+' '+Y
   out+='<path d="'+d+'" stroke="'+tint+'" stroke-width="1.8"/><path d="M'+X+' '+Y+(vertical?'l-4-6m4 6 4-6':'l-6-4m6 4-6 4')+'" stroke="'+tint+'" stroke-width="1.7"/>'
  }
 }
 svg.setAttribute('viewBox','0 0 '+outer.width+' '+outer.height)
 svg.innerHTML=out
}
for(const chartEl of diagrams){
 const kind=chartEl.dataset.case
 let index=kind==='cider'?1:0
 const shown=chartEl.querySelector('.chart-part'),tools=chartEl.querySelector('.actions')
 function render(){
  const {title,controls,graphic,text,dev}=factories[kind](index)
  chartEl.querySelector('h3').textContent=title
  if(!tools.children.length)tools.innerHTML=controls
  for(const btn of tools.children)btn.setAttribute('aria-pressed',String(kind==='cider'?!!(index&(1<<btn.dataset.option)):index===+btn.dataset.option))
  shown.innerHTML=graphic
  chartEl.querySelector('output').textContent=text
  chartEl.querySelector('.tech').textContent=dev
  connect(chartEl)
 }
 tools.addEventListener('click',e=>{
  const btn=e.target.closest('[data-option]')
  if(!btn)return
  const n=+btn.dataset.option
  index=kind==='cider'?index^(1<<n):n
  render()
 })
 render()
 new ResizeObserver(()=>connect(chartEl)).observe(shown)
}

for (const panel of panels) {
  const fallback = panel.nextElementSibling
  if (fallback?.classList.contains('diagram-fallback')) fallback.hidden = true
}

// The browser may have looked for the fragment while only the Markdown table was visible.
if (window.scrollY === 0) document.querySelector('.diagram:target')?.scrollIntoView({ behavior: 'instant' })
