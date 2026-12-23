/** The drawing of the arm for the movement study. */
function parts(g){const context=()=>g;

function fillStroke(fill, edge, width = 2) {
  if (fill) {g.fillStyle = fill; g.fill();}
  if (edge) {g.strokeStyle = edge; g.lineWidth = width; g.stroke();}
}
function rect(x,y,w,h,r,f,k,lw) {
  g.beginPath(); g.roundRect(x,y,w,h,r); fillStroke(f,k,lw);
}
function disk(x,y,r,f,k,lw) {
  g.beginPath(); g.arc(x,y,r,0,Math.PI*2); fillStroke(f,k,lw);
}
function poly(points,f,k,lw) {
  g.beginPath(); g.moveTo(points[0],points[1]);
  for(let i=2;i<points.length;i+=2)g.lineTo(points[i],points[i+1]);
  g.closePath(); fillStroke(f,k,lw);
}
function line(points,k,lw) {
  g.beginPath(); g.moveTo(points[0],points[1]);
  for(let i=2;i<points.length;i+=2)g.lineTo(points[i],points[i+1]);
  fillStroke(null,k,lw);
}

  const ink='#0f171c', steel='#556368', ivory='#d9e1d7', bright='#ffce82';
  const quarter=Math.PI/2;
  function transform(x,y,turns,fn,sx=1,sy=1) {
    const g=context();
    g.save();g.translate(x,y);g.rotate(turns*quarter);g.scale(sx,sy);
    fn();g.restore();
  }
  function gradient(start,end,...colors) {
    const paint=context().createLinearGradient(0,start,0,end);
    colors.forEach((c,i)=>paint.addColorStop(i/(colors.length-1),c));
    return paint;
  }
  function joint(x,y,r,paint=steel) {
    disk(x,y,r,paint,ink,3.3);
    disk(x,y,r*.53,ivory,ink,1.9);
    line([x-r*.24,y,x+r*.24,y],steel,1.8);
  }
  function bar(x,y,end,width,color) {
    line([x,y,x,end],ink,width+6);
    line([x,y,x,end],color,width);
    const edge=x-width*.28;
    line([edge,y,edge,end],'#ffffff85',width*.15);
  }
  function bolt(x,y,r) {
    disk(x,y,r,'#a6afa9',ink,1.6);
    line([x-r*.55,y+.3,x+r*.55,y-.3],'#27383e',1);
  }

  function slide() {
    bar(0,48,-48,14,'#aebcb7');
    bar(0,48,-9.5,22,'#606f72');
    rect(-14,-10.5,28,9,2,'#d78a38',ink,3);
  }
  const crosshead=()=>rect(-22,-10,44,20,5,'#738385',ink,4);
  function claw() {
    poly([-7,-4,10,-18,11,-30,26,-30,24,-10,5,6,-5,6],gradient(-30,5,'#c88c48','#efa54f','#aa622a'),ink,4);
    line([-1,-6,14,-18,15,-26],bright,3.4);
    poly([11,-29,26,-29,23,-48,8,-65,-1,-65,1,-55,11,-44],gradient(-65,-29,'#f9e0a0','#d68833','#e6a856'),ink,4);
    poly([11,-29,10,-43,2,-55,9,-52,16,-43,16,-29],'#374347',ink,2);
    joint(18,-29,7,'#69777a');joint(0,0,8.5);
  }
  function snip() {
    poly([-6,-3,14,-19,20,-42,27,-49,33,-26,27,-9,7,5],gradient(-46,5,'#ffe4a4','#eba74e','#bd692e'),ink,4);
    line([25,-40,20,-16,8,-8],'#f6d38c',3);
    line([19,-23,16,-19,21,-10],'#293033',3);
  }
  function shoulder() {
    bar(0,38,-38,20,'#c97830');
    bar(-14,18,-30,5,'#6d8485');
  }
  const forearm=()=>bar(0,38,-38,15,'#b9c4bb');
  const elbow=()=>joint(0,0,14,'#da9348');
  const wrist=()=>joint(0,0,10,'#82908e');

function arrows(turn){
    const intake=[-2.2,-6.65,-2.2,-21,-12.4,-29.6,-8.6,-33.6,0,-26.3,8.6,-33.6,12.4,-29.6,2.2,-21,2.2,-6.65];
    const output=[-2.2,-6.65,-2.2,-22.4,-10.8,-22.4,0,-35,10.8,-22.4,2.2,-22.4,2.2,-6.65];
    poly(intake,'#60ebc5',ink,2);
    transform(0,0,turn,()=>poly(output,'#ffbd47',ink,2));
    poly(intake,'#60ebc5');
    transform(0,0,turn,()=>poly(output,'#ffbd47'));
    disk(0,0,7.25,'#091316');disk(0,0,5.6,'#f7fbff');
  }

return {transform,gradient,bolt,arrows,rect,disk,line,poly,ink,slide,crosshead,shoulder,forearm,elbow,wrist,claw,snip};}
const period = 5;
const tau = Math.PI*2;
const rad = degrees => degrees*Math.PI/180;

function smoothstep(lo, hi, position) {
  const t = Math.max(0,Math.min(1,(position-lo)/(hi-lo)));
  return t*t*(3-2*t);
}

// Transfer and return follow the linkage and easing in RFE_TransitSprite.
function poseAt(seconds, tier) {
  const time = seconds % period;
  const pickup = .20, drop = 3.10, back = 3.26, home = 4.75;
  const carrying = time <= drop;
  const t = carrying ? Math.max(0,(time-pickup)/(drop-pickup))
                     : 1-Math.max(0, Math.min(1,(time-back)/(home-back)));
  const f = carrying ? smoothstep(.16,.92,t) : smoothstep(0,1,t);
  const close = carrying ? smoothstep(.05,.16,t)*(1-smoothstep(.92,1,t)) : 0;
  const stroke = carrying ? smoothstep(0,.08,t) : f;
  const arm = -1+2*f;
  const radius = 112*(1-.245*Math.sin(Math.PI*f));
  const idle = tier===1 ? .80 : .79;
  const reach = radius*(idle+(1-idle)*stroke)-(tier===1 ? 32 : 24);
  const held = carrying ? smoothstep(0,.15,t)*(1-smoothstep(.85,1,t)) : 0;
  return {arm, radius, reach, close, held, carrying, time};
}

function drawScene(g, design, tier, rotating, rotateArrows, seconds) {
  const {transform,gradient,bolt,arrows,rect,disk,line,poly,ink,
         slide,crosshead,shoulder,forearm,elbow,wrist,claw,snip} = parts(g);
  const {arm, radius, reach, close, held, carrying, time} = poseAt(seconds,tier);
  const rotation = rotating ? arm + 1 : 0;
  g.lineJoin=g.lineCap='round';

  function circle(r,paint,width) {
    g.beginPath(); g.arc(0,0,r,0,tau); g.strokeStyle=paint; g.lineWidth=width; g.stroke();
  }
  function arc(r,a,b,paint,width,cap='butt') {
    g.save(); g.beginPath(); g.arc(0,0,r,rad(a),rad(b));
    g.strokeStyle=paint; g.lineWidth=width; g.lineCap=cap; g.stroke(); g.restore();
  }
  function repeat(n,start,draw) {
    for(let i=0;i<n;i++) transform(0,0,4*i/n+start/90,draw);
  }
  function platform() {
    const warm = gradient(-51,51,'#ffe4a4','#efa54f','#da8734','#bd692e');
    const orange = gradient(-50,50,'#f9cd80','#eba74e','#d68833');
    disk(0,0,55,ink);
    if(design==='E') {
      disk(0,0,51.3,warm);
      circle(50.2,'#ffa84d',1.15);
      arc(49.4,198,320,'#ffe1a1',2,'round');
      arc(49.7,30,160,'#9f5627',1.4,'round');
      repeat(4,45,()=>bolt(0,-46.5,2.45));
    } else if(design==='F') {
      disk(0,0,51.6,'#414e50');
      circle(47.4,'#1c292c',9.2);
      for(let i=0;i<4;i++) {
        const a=90*i;
        arc(47.4,a+9,a+81,ink,10.3,'round');
        arc(47.4,a+9,a+81,orange,7.4,'round');
        arc(49.3,a+11,a+79,'#ffda93',1.4,'round');
      }
      repeat(4,0,()=>bolt(0,-47.4,2.25));
    } else {
      disk(0,0,51.5,'#435258');
      circle(46.8,'#1d2a2d',10.1);
      for(let i=0;i<2;i++) {
        const a=180*i;
        arc(46.7,a+11,a+169,warm,9.1,'round');
        arc(49.2,a+12,a+168,'#ffda93',1.35,'round');
      }
      repeat(2,0,()=>bolt(0,-47,2.6));
      repeat(2,90,()=>{
        for(const x of [-3,3]) line([x,-50,x,-43.5],ink,2.2);
      });
    }
  }
  function face() {
    disk(0,0,41.9,ink);
    disk(0,0,39.1,gradient(-40,40,'#223239','#151e22'));
    arc(38.6,192,326,'#526263',1.45,'round');
  }
  function lane(x) {
    transform(x,0,0,()=>{
      const shade=g.createLinearGradient(0,-133,0,89);
      for(const [p,c] of [[0,'#29353700'],[.37,'#293537'],[.67,'#293537'],[1,'#29353700']])shade.addColorStop(p,c);
      rect(-39,-133,78,222,0,shade);
      const edge=g.createLinearGradient(0,-133,0,89);
      for(const [p,c] of [[0,'#61717100'],[.4,'#617171'],[.66,'#617171'],[1,'#61717100']])edge.addColorStop(p,c);
      for(const side of [-1,1]){
        line([side*39,-133,side*39,89],edge,2.7);
        line([side*35,-133,side*35,89],edge,.75);
      }
      for(let y=-105;y<90;y+=35) {
        if(y===0)continue;
        g.save(); g.globalAlpha=.4*Math.max(0,1-Math.abs(y)/123);
        line([-30,y,30,y],'#627171',3.4); g.restore();
      }
      for(const side of [-1,1]){
        line([side*33,-7,side*33,7],x<0?'#63af9c':'#cd9e58',2.6);
      }
    });
  }
  function freight(x,y,scale) {
    if(y>117 || y < -161)return;
    transform(x,y,0,()=>{
      rect(-19,-16,38,36,5,'#344548',ink,2.4);
      rect(-19,-19,38,35,5,'#8cacae',ink,2.6);
      rect(-14,-14,28,24,2.8,'#53767c','#25373e',1.75);
      line([-12.5,-12,12.5,-12,12.5,8],'#709397',1.2);
      for(const x of [-9,9]) {
        rect(x-2.8,-18,5.6,33,1.5,'#c1cfc7','#283d43',1.2);
        line([x-1,-16,x-1,12],'#f0f0d6',.9);
      }
      rect(-4,-5,8,5,1,'#eece7d','#354b4d',1);
    },scale,scale);
  }
  lane(-112);
  lane(112);
  disk(0,2.2,55.3,'#1922249c');
  transform(0,0,rotation,platform);
  const first=tier===1;
  transform(0,0,arm,()=>{
    if(first) {
      transform(0,-reach/2,0,slide,1,reach/112);
      transform(0,-reach,0,crosshead);
    } else {
      const x=Math.sqrt(76*76-reach*reach/4);
      const bend=Math.acos(reach/152)/(Math.PI/2);
      transform(x/2,-reach/4,bend,shoulder);
      transform(x/2,-reach*.75,-bend,forearm);
      transform(x,-reach/2,-arm,elbow);
    }
  });
  if(carrying){
    const angle=arm*Math.PI/2;
    freight(radius*Math.sin(angle),-radius*Math.cos(angle),1.29-.38*held);
  } else {
    freight(112,-174*smoothstep(3.30,4.53,time),1.29);
    freight(-112,132*(1-smoothstep(3.59,4.91,time)),1.29);
  }
  transform(0,0,arm,()=>{
    for(const side of [-1,1]) {
      transform(first?14*side:0,-reach,side*(first?.235:.32)*(1-close),first?claw:snip,side);
    }
    if(!first)transform(0,-reach,-arm,wrist);
  });
  transform(0,0,rotation,face);
  transform(0,0,-1+(rotateArrows?rotation:0),()=>arrows(2));
}

export function paintCell(g,x,y,w,h,design,tier,rotating,rotateArrows,seconds) {
  g.save();
  g.beginPath(); g.rect(x,y,w,h); g.clip();
  g.fillStyle='#374143'; g.fillRect(x,y,w,h);
  const scale=Math.min(w/320,h/228);
  g.translate(x+w/2,y+h/2+22*scale); g.scale(scale,scale);
  drawScene(g,design,tier,rotating,rotateArrows,seconds);
  g.restore();
}


