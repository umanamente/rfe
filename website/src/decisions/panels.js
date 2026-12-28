/** The interactive panels in the articles about decisions. Each part looks for its own panel. */
import { paintCell } from './arm.js';

const reduced=matchMedia('(prefers-reduced-motion: reduce)')
const source=document.getElementById('traces')
if(source){
 const runs=JSON.parse(source.textContent),limit=document.getElementById('ticks'),at=document.getElementById('moment'),full=document.getElementById('whole'),which=document.querySelector('.panel select'),plots=document.querySelectorAll('.plot')
 let whole=true
 function render(){
  const cutoff=whole?Infinity:Number(limit.value)
  const selected=Number(which.value)
  at.setAttribute('aria-pressed',String(cutoff===4289))
  full.setAttribute('aria-pressed',String(whole))
  const text=whole?'Full trips':cutoff.toLocaleString('en-US')
  document.getElementById('time').textContent=text
  limit.setAttribute('aria-valuetext',whole?text:text+' ticks')
  runs.forEach((run,index)=>{
   const done=run.d.filter(t=>t<=cutoff).length
   plots[index].querySelector('output').textContent=whole?(index?'314 cells · 4,289 ticks':'1,679 cells · 11,944 ticks'):done+' / 203 planted'
   plots[index].querySelectorAll('.track').forEach((g,k)=>{
    g.style.display=selected===-1||k===selected?'':'none'
    const drone=run.tracks[k]
    const pts=drone.m.filter(p=>p[0]<=cutoff).map(p=>(48+p[1]*18)+','+(224+p[2]*14))
    g.querySelector('polyline').setAttribute('points',pts.join(' '))
    g.querySelectorAll('circle').forEach((c,j)=>c.style.display=drone.a[j][0]<=cutoff?'':'none')
   })
  })
 }
 at.onclick=()=>{whole=false;limit.value=4289;render()}
 full.onclick=()=>{whole=true;limit.value=11944;render()}
 limit.oninput=()=>{whole=false;render()}
 which.onchange=render
 render()
}
const study=document.getElementById('drill-study')
if(study){
 const rows=Array.from(study.querySelectorAll('.options button'))
 const bench=study.querySelector('.testbench')
 const set=study.querySelector('#artset'),size=study.querySelector('#pixels')
 function showMenu(){
  bench.style.setProperty('--icon-size',size.value+'px')
  bench.classList.toggle('mono',study.querySelector('#mono').checked)
  rows.forEach(row=>{
   row.querySelector('img').src=row.dataset[set.value.toLowerCase()]
  })
 }
 study.addEventListener('change',showMenu)
 rows.forEach(row=>row.onclick=()=>{
  for(const button of rows)button.setAttribute('aria-pressed',String(button===row))
  const preview=study.querySelector('.large-preview img')
  preview.src=row.dataset.model
  preview.alt=row.textContent
  study.querySelector('output').textContent=row.textContent
 })
 showMenu()
}
const pulse=document.querySelector('#pulse-study')
if(pulse){
 const button=pulse.querySelector('button')
 const lamp=pulse.querySelector('.indicators div:last-child img')
 const cycle=lamp.animate(Array.from({length:121},(_,i)=>({opacity:.55+.25*Math.cos(i*Math.PI/60)})),{duration:3000,iterations:Infinity})
 let stopped=reduced.matches
 function refresh(){
  if(stopped)cycle.pause()
  else cycle.play()
  button.textContent=stopped?'Play pulse':'Pause pulse'
 }
 button.onclick=()=>{stopped=!stopped;refresh()}
 reduced.addEventListener('change',e=>{if(e.matches){stopped=true;refresh()}})
 refresh()
}
const arms=document.getElementById('arm-study')
if(arms){
 const canvases=[...arms.querySelectorAll('canvas')]
 const rim=arms.querySelector('#rim'),grip=arms.querySelector('#gripper'),slider=arms.querySelector('#arm-phase')
 const toggle=arms.querySelector('#arm-play'),readout=arms.querySelector('output')
 let playing=!reduced.matches,visible=false,frame=0,previous=null,position=Number(slider.value)
 function paint(){
  canvases.forEach((c,i)=>paintCell(c.getContext('2d'),0,0,c.width,c.height,rim.value,Number(grip.value),i===1,false,position/1000))
  slider.value=Math.floor(position)
  readout.textContent=(position/1000).toFixed(2)+' s'
  slider.setAttribute('aria-valuetext',readout.textContent)
 }
 function step(now){
  if(previous!==null)position=(position+Math.min(100,now-previous))%5000
  previous=now
  paint()
  frame=requestAnimationFrame(step)
 }
 function sync(){
  cancelAnimationFrame(frame)
  previous=null
  toggle.textContent=playing?'Pause':'Play'
  paint()
  if(playing&&visible&&!document.hidden)frame=requestAnimationFrame(step)
 }
 toggle.onclick=()=>{playing=!playing;sync()}
 rim.onchange=grip.onchange=paint
 slider.oninput=()=>{position=Number(slider.value);playing=false;sync()}
 document.addEventListener('visibilitychange',sync)
 reduced.addEventListener('change',e=>{if(e.matches){playing=false;sync()}})
 new IntersectionObserver(([entry])=>{visible=entry.isIntersecting;sync()}).observe(arms)
 sync()
}
for(const chapters of document.querySelectorAll('.chapters')){
 const group=chapters.closest('figure')
 const clip=group.querySelector('video')
 const cues=[...chapters.querySelectorAll('button')]
 const steps=group.querySelector('.steps')
 const scrub=group.querySelector('.belt-seek input')
 const playButton=group.querySelector('.belt-play')
 const fps=60
 const index=()=>Math.min(Math.round(clip.duration*fps)-1,Math.max(0,Math.floor(clip.currentTime*fps+.0001)))
 const mark=()=>{
  const t=clip.currentTime
  cues.forEach((b,i)=>b.setAttribute('aria-pressed',String(t>=Number(b.dataset.time)&&(!cues[i+1]||t<Number(cues[i+1].dataset.time)))))
  if(steps&&Number.isFinite(clip.duration)){
   const total=Math.round(clip.duration*fps)
   scrub.max=total-1
   scrub.value=index()
   scrub.setAttribute('aria-valuetext','Frame '+(index()+1)+' of '+total)
   steps.querySelector('output').textContent='Frame '+(index()+1)+' / '+total
   steps.querySelector('[data-step="-1"]').disabled=index()===0
   steps.querySelector('[data-step="1"]').disabled=index()===total-1
  }
 }
 if(steps){
  clip.controls=false
  group.querySelector('.film-controls').hidden=false
  const togglePlay=()=>{
   if(clip.paused){
    clip.play().catch(()=>{})
   }else clip.pause()
  }
  playButton.onclick=togglePlay
  clip.onclick=togglePlay
  let update=0
  function playback(){
   mark()
   if(!clip.paused)update=requestAnimationFrame(playback)
  }
  clip.addEventListener('play',()=>{
   playButton.textContent='Pause'
   cancelAnimationFrame(update)
   update=requestAnimationFrame(playback)
  })
  clip.addEventListener('pause',()=>{
   cancelAnimationFrame(update)
   playButton.textContent='Play'
  })
  clip.addEventListener('ended',()=>{playButton.textContent='Replay'})
  scrub.oninput=()=>{
   if(!Number.isFinite(clip.duration))return
   clip.pause()
   clip.currentTime=(Number(scrub.value)+.5)/fps
   mark()
  }
  const speed=steps.querySelector('select')
  speed.onchange=()=>{clip.playbackRate=Number(speed.value)}
  const showFast=()=>{
   if(clip.paused&&clip.currentTime===0)clip.currentTime=5.2
   mark()
  }
  if(clip.readyState>=1)showFast()
  else clip.addEventListener('loadedmetadata',showFast,{once:true})
  for(const b of steps.querySelectorAll('button'))b.onclick=()=>{
   if(!Number.isFinite(clip.duration))return
   clip.pause()
   const n=Math.min(Math.round(clip.duration*fps)-1,Math.max(0,index()+Number(b.dataset.step)))
   clip.currentTime=(n+.5)/fps
   mark()
  }
  clip.addEventListener('pause',mark)
  clip.addEventListener('seeked',mark)
 }
 for(const b of cues)b.onclick=()=>{
  clip.currentTime=Number(b.dataset.time)+.1
  clip.play().catch(()=>{})
  mark()
 }
 clip.addEventListener('timeupdate',mark)
 mark()
}

const cooker=document.querySelector('#cooker-study')
if(cooker){
 // Glass bounds from CookerGlass, in the 1,254-pixel source textures.
 const models=[[2,620,654,744,600],[3,450,466,700,672],[3,625,463,666,518]]
 const board=cooker.querySelector('.cook-board'), picture=board.querySelector('img'), model=cooker.querySelector('select')
 const old=cooker.querySelector('input'), svg=board.querySelector('svg')
 const point=(selector,x,y)=>{
  const dot=svg.querySelector(selector)
  dot.setAttribute('cx',x)
  dot.setAttribute('cy',y)
 }
 const line=(selector,x1,y1,x2,y2)=>{
  const segment=svg.querySelector(selector)
  for(const [k,v] of Object.entries({x1,y1,x2,y2}))segment.setAttribute(k,v)
 }
 function draw(){
  const [size,x,y,w,h]=models[model.selectedIndex],scale=size*100/1254
  const selected=board.querySelector('[aria-pressed=true]')
  const tx=100*Number(selected.dataset.x)+50,ty=100*Number(selected.dataset.y)+50
  const centre=(size+2)*50
  // A non-compact icon with a visible percentage at full zoom.
  const ax=100+x*scale,ay=100+(y-.055*h)*scale
  const dx=tx-(old.checked?centre:ax),dy=ty-(old.checked?centre:ay)
  const edge=Math.min(dx===0?Infinity:w*scale*.5/Math.abs(dx),dy===0?Infinity:h*scale*(dy>0?.555:.445)/Math.abs(dy))
  const ex=ax+edge*dx,ey=ay+edge*dy
  line('.cook-guide',ax,ay,tx,ty)
  line('.cook-ray',ax,ay,ex,ey)
  point('.cook-origin',ax,ay)
  point('.cook-end',ex,ey)
  const angle=Math.atan2(dx,-dy)*180/Math.PI
  const degrees=Math.round((360+angle)%360)%360
  cooker.querySelector('output').textContent='Cell '+selected.textContent+' · '+degrees+'° clockwise from north'
 }
 function setup(){
  const n=models[model.selectedIndex][0],count=n+2
  board.style.setProperty('--cells',count)
  picture.src=picture.dataset.models.split(' ')[model.selectedIndex]
  svg.setAttribute('viewBox','0 0 '+(count*100)+' '+(count*100))
  board.querySelectorAll('button').forEach(b=>b.remove())
  for(let y=0;y<count;y++)for(let x=0;x<count;x++){
   if(x>0&&y>0&&x<count-1&&y<count-1)continue
   const b=document.createElement('button')
   b.type='button'
   b.textContent=String.fromCharCode(65+x)+(y+1)
   b.style.gridArea=(y+1)+' / '+(x+1)
   b.dataset.x=x
   b.dataset.y=y
   b.setAttribute('aria-pressed',y===0&&x===Math.floor(count/2))
   b.onclick=()=>{
    board.querySelector('[aria-pressed=true]').setAttribute('aria-pressed','false')
    b.setAttribute('aria-pressed','true')
    draw()
   }
   board.append(b)
  }
  draw()
 }
 model.onchange=setup
 old.onchange=draw
 setup()
 cooker.hidden=false
}

const rates=document.querySelector('#dust-rates')
if(rates){
 const first=document.querySelector('video[src$="/dust-first.mp4"]')
 const last=document.querySelector('video[src$="/dust-approved.mp4"]')
 const choices=rates.querySelectorAll('button')
 function setRate(rate){
  choices.forEach(b=>b.setAttribute('aria-pressed',Number(b.dataset.rate)===rate))
  first.playbackRate=rate||1
  if(!rate){first.pause()}
  for(const movie of rate?[first,last]:[last]){
   movie.play().catch(()=>{})
  }
  rates.querySelector('output').textContent='First version '+(rate?'×'+rate:'paused')+' · Final spiral ×1'
 }
 for(const b of choices)b.onclick=()=>setRate(Number(b.dataset.rate))
 rates.querySelector('output').textContent='First version ×1 · Final spiral ×1'
 rates.hidden=false
 first.addEventListener('play',()=>{
  if(rates.querySelector('[aria-pressed=true]').dataset.rate==='0')setRate(1)
 })
}

for(const study of document.querySelectorAll('.record-study')){
 const buttons=study.querySelectorAll('.switches button')
 const records=study.querySelectorAll('.reading')
 for(const button of buttons)button.addEventListener('click',()=>{
  for(const b of buttons)b.setAttribute('aria-pressed',String(b===button))
  for(const panel of records)panel.hidden=panel.id!==button.getAttribute('aria-controls')
 })
}

for(const gallery of document.querySelectorAll('.kitchen-art')){
 const choices=gallery.querySelectorAll('[data-zoom]')
 for(const b of choices)b.addEventListener('click',()=>{
  gallery.dataset.view=b.dataset.zoom
  for(const other of choices)other.setAttribute('aria-pressed',String(other===b))
 })
}
const wagonFrame=document.querySelector('.wagon-demo iframe')
if(wagonFrame)window.addEventListener('message',event=>{
 if(event.source!==wagonFrame.contentWindow)return
 const height=event.data?.wagonStudyHeight
 if(Number.isFinite(height)&&height>=300&&height<=1400)wagonFrame.style.height=Math.ceil(height)+'px'
})
// The model of a store that unloads reports its height, which depends on the width and on the open card.
const clearingFrame=document.querySelector('.clearing-demo iframe')
if(clearingFrame)window.addEventListener('message',event=>{
 if(event.source!==clearingFrame.contentWindow)return
 const height=event.data?.clearingDemoHeight
 if(Number.isFinite(height)&&height>=300&&height<=1600)clearingFrame.style.height=Math.ceil(height)+'px'
})
for(const frame of document.querySelectorAll('.compare9')){
 const slider=frame.querySelector('input')
 const surface=frame.querySelector('.views9')
 const draw=()=>surface.style.setProperty('--split',slider.value+'%')
 const drag=e=>{
  const rect=surface.getBoundingClientRect()
  slider.value=Math.round((e.clientX-rect.left)*100/rect.width)
  draw()
 }
 surface.addEventListener('pointerdown',e=>{
  if(e.button!==0)return
  surface.setPointerCapture(e.pointerId)
  drag(e)
 })
 surface.addEventListener('pointermove',e=>{
  if(surface.hasPointerCapture(e.pointerId))drag(e)
 })
 slider.addEventListener('input',draw)
 draw()
}

(() => {
 const film=document.querySelector('video[src$="drive13-angle.mp4"]')
 const buttons=[...document.querySelectorAll('.route13 button')]
 if(!film)return
 const update=()=>buttons.forEach((b,i)=>b.setAttribute('aria-pressed',String(Math.min(2,Math.floor(film.currentTime/5))===i)))
 film.addEventListener('timeupdate',update)
 for(const b of buttons)b.addEventListener('click',()=>{
  film.currentTime=Number(b.dataset.time)
  update()
  film.play().catch(()=>{})
 })
})()

for(const panel of document.querySelectorAll('figure.ten')){
 const controls=[...panel.querySelectorAll('.ten-tabs button')]
 const pages=[...panel.querySelectorAll('.ten-page')]
 controls.forEach((button,index)=>button.addEventListener('click',()=>{
   panel.dispatchEvent(new Event('tenchange'))
   controls.forEach((c,i)=>c.setAttribute('aria-pressed',String(i===index)))
   pages.forEach((p,i)=>p.hidden=i!==index)
 }))
}
const walks=document.getElementById('ten-walks')
if(walks){
 const data=JSON.parse(walks.textContent)
 document.querySelectorAll('.ten-run').forEach((panel,i)=>{
   const scrub=panel.querySelector('input')
   const play=panel.querySelector('.ten-play')
   const output=panel.querySelector('output')
   const maps=[...panel.querySelectorAll('.ten-map')]
   const buttons=[...panel.querySelectorAll('[data-tick]')]
   const end=Number(scrub.max)
   let frame=0
   function display(){
     const tick=Number(scrub.value)
     output.value='Tick '+tick
     scrub.setAttribute('aria-valuetext',tick+' game ticks')
     for(const b of buttons)b.setAttribute('aria-pressed',String(+b.dataset.tick===tick))
     maps.forEach((map,j)=>{
       const path=data[i][j]
       const p=path.findLast(row=>row[0]<=tick)
       const dot=map.querySelector('.ten-dot')
       const done=tick>=path.at(-1)[0]
       dot.setAttribute('cx',p[1])
       dot.setAttribute('cy',p[2])
       const status=done?'Delivered at '+p[0]:p[3]?'Carrying 5 steel':tick===0?'At the start':'Walking to pickup'
       map.querySelector('.ten-read').textContent=status+' · '+p[4]+(p[4]===1?' step':' steps')
     })
   }
   function halt(){
     cancelAnimationFrame(frame)
     frame=0
     play.textContent=Number(scrub.value)===end?'Replay':'Play'
   }
   function jump(n){
     scrub.value=n
     halt()
     display()
   }
   panel.closest('figure').addEventListener('tenchange',halt)
   document.addEventListener('visibilitychange',()=>{if(document.hidden)halt()})
   for (const b of buttons)b.addEventListener('click',()=>jump(b.dataset.tick))
   scrub.addEventListener('input',()=>jump(scrub.value))
   play.addEventListener('click',()=>{
     if(frame){halt();return}
     if(+scrub.value===end)scrub.value=0
     const from=+scrub.value
     const t0=performance.now()
     play.textContent='Pause'
     function update(now){
       scrub.value=Math.min(end,from+Math.floor((now-t0)*.06))
       display()
       if(+scrub.value>=end){halt();return}
       frame=requestAnimationFrame(update)
     }
     frame=requestAnimationFrame(update)
   })
   display()
 })
}

const signRack=document.querySelector('#tiles11')
if(signRack){
 const states=[...signRack.querySelectorAll('.pick11')]
 const buttons=[...signRack.querySelectorAll('.rack11 button')]
 const small=signRack.querySelectorAll('.pixels11 img')
 const turn=signRack.querySelector('.pixels11 button')
 let rotation=0
 buttons.forEach((button,n)=>button.addEventListener('click',()=>{
   states.forEach((s,i)=>s.hidden=n!==i)
   buttons.forEach((b,i)=>b.setAttribute('aria-pressed',String(n===i)))
   small.forEach(el=>el.src=button.querySelector('img').src)
 }))
 turn.addEventListener('click',()=>{
   rotation=(rotation+90)%360
   signRack.style.setProperty('--angle11',rotation+'deg')
   turn.textContent='Rotate · '+rotation+'°'
 })
}
for(const panel of document.querySelectorAll('.compare-view11')){
 const slider=panel.querySelector('input')
 function update(){
   panel.style.setProperty('--x11',slider.value+'%')
   slider.setAttribute('aria-valuetext',slider.value+' percent original')
 }
 slider.addEventListener('input',update)
 update()
}

(() => {
 const bed = document.querySelector('#cargo12')
 if (bed) {
  const slider=bed.querySelector('input')
  const draw=()=>{
   const amount=Number(slider.value)
   bed.querySelector('output').value=amount
   const bins=[['Steel',Math.min(75,amount)]]
   if(amount>75)bins.push(['Steel',amount-75])
   bins.push(['Components',8])
   const free=4-bins.length
   while(bins.length<4)bins.push(['Granite',75])
   bed.querySelectorAll('.w12-bins span').forEach((slot,i)=>{
    slot.firstChild.textContent=bins[i][0]
    slot.querySelector('b').textContent=bins[i][1]
    slot.classList.toggle('free',bins[i][0]==='Granite')
   })
   bed.querySelector('p').textContent=free===2?'Two free slots can carry 150 granite blocks.':'One free slot can carry 75 granite blocks.'
   bed.querySelectorAll('button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.value===slider.value)))
  }
  slider.addEventListener('input',draw)
  for(const button of bed.querySelectorAll('button'))button.addEventListener('click',()=>{slider.value=button.dataset.value;draw()})
  draw()
 }
 const transfer=document.querySelector('#transfer12')
 if(transfer) {
  const [back,next,reset]=transfer.querySelectorAll('button')
  const steps=[{counts:[52,52,0,0],line:'The Courier needs 95 steel. Store 1 can supply 43.'}]
  const reserve=[9,0],goal=95
  let index=0
  for(let total=0;total<goal;){
   const counts=steps.at(-1).counts.slice()
   const source=reserve.findIndex((min,j)=>counts[j]>min)
   const stack=counts[2]<75?2:3
   if(source<0)break
   const qty=Math.min(30,counts[source]-reserve[source],goal-total,75-counts[stack])
   counts[source]-=qty
   counts[stack]+=qty
   total+=qty
   const info=total===goal?'The order is complete.':counts[2]===75?'The first stack is full.':counts[source]===reserve[source]?'The first store has reached its reserve.':(goal-total)+' still needed.'
   steps.push({counts,line:'Store '+(source+1)+' sends '+qty+'. '+info})
  }
  const draw=()=>{
   transfer.querySelectorAll('.w12-bins b').forEach((b,i)=>b.textContent=steps[index].counts[i])
   transfer.querySelector('p').textContent=steps[index].line
   transfer.querySelector('output').value=index+' / '+(steps.length-1)
   back.disabled=index===0
   next.disabled=index===steps.length-1
  }
  next.onclick=()=>{index++;draw()}
  back.onclick=()=>{index--;draw()}
  reset.onclick=()=>{index=0;draw()}
  draw()
 }
})()

if (document.querySelector('.processor-demo')) import('./processors.js');
