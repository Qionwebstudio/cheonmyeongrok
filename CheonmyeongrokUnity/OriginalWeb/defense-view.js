"use strict";

(async function initDefense(){
  const $=q=>document.querySelector(q);
  const root=$("#game");
  let data;
  try{
    const offline=$("#offline-defense-data");
    if(offline)data=JSON.parse(offline.textContent);
    else{
      const response=await fetch("defense-data.json");
      if(!response.ok)throw new Error("missing game data");
      data=await response.json();
    }
  }catch{
    root.innerHTML='<section class="loading">전투 데이터를 불러오지 못했어요. <button onclick="location.reload()">다시 열기</button></section>';return;
  }
  const E=DefenseEngine, key="cheonmyeongrok.defense.v1", prefsKey=key+".settings";
  const position=data.positions, animals=data.animals, dialog=$("#game-dialog");
  const icon=(name,extra="")=>'<svg class="icon '+extra+'" aria-hidden="true"><use href="#i-'+name+'"/></svg>';
  const img=(code,cls="",alt="")=>'<img class="'+cls+'" src="assets/defense/units/'+animals[Math.floor(code/2)].id+'-'+(code%2?"adult":"cub")+'.webp" alt="'+alt+'" draggable="false">';
  const emblem=(i,cls="")=>'<img class="gold-emblem '+cls+'" src="assets/animal-'+i+'.webp" alt="" draggable="false">';
  const divineImg=(e,cls="",alt="")=>'<img class="'+cls+'" src="assets/defense/divine/'+data.divine[e].id+'.webp" alt="'+alt+'" draggable="false">';
  const foeImg=t=>'<img class="foe-art" src="assets/defense/enemies/'+t+'.webp" alt="" draggable="false">';
  const pad=n=>String(n).padStart(2,"0");
  const tone=e=>ELEMENTS[e].color;
  const tints=["#82d69a","#ff8b66","#b3c1d0","#efc168","#67bfff"];
  const laneNames=["양","음"], gateNames=["양문","음문"];
  const countAnimals=()=>E.troops(run).reduce((n,g)=>n+g.count,0);
  const chapter=()=>data.chapters[Math.floor((run.wave-1)/5)];
  const growing=code=>code%2?"공명 성체":"새끼";
  function read(id){try{return JSON.parse(localStorage.getItem(id));}catch{return null;}}
  let run=E.restore(read(key),data)||E.fresh(data);
  const prefs=read(prefsKey)||{};
  let speed=[1,2,3].includes(prefs.speed)?prefs.speed:1;
  let reduced=typeof prefs.reduced==="boolean"?prefs.reduced:matchMedia("(prefers-reduced-motion: reduce)").matches;
  let paused=false,chosen=null,toastTimer,fxTimer,lastFrame=0,acc=0,saveAt=0,dialogReturn=null;
  let enemies=new Map(),lastCheckpoint="",focusedDialog="";
  const mainEl=()=>$("#field");
  function checkpoint(){
    try{const s=JSON.stringify(run);if(s!==lastCheckpoint){localStorage.setItem(key,s);lastCheckpoint=s;}}catch{}
  }
  function savePrefs(){try{localStorage.setItem(prefsKey,JSON.stringify({speed,reduced}));}catch{}}
  function toast(s){const el=$(".toast");el.textContent=s;el.classList.add("on");clearTimeout(toastTimer);toastTimer=setTimeout(()=>el.classList.remove("on"),2300);}
  function modal(title,html,type=""){
    if(!dialog.open)dialogReturn=document.activeElement;
    $("#dialog-heading").textContent=title;$("#dialog-content").innerHTML=html;
    dialog.className=type;focusedDialog=type;
    if(!dialog.open)dialog.showModal();
    resetClock();
  }
  function resetClock(){lastFrame=0;acc=0;}
  function badge(label,cls=""){return '<span class="tag '+cls+'">'+label+'</span>';}
  function topHUD(){
    const n=run.wave,chapterIndex=Math.floor((n-1)/5)+1;
    const segments=Array.from({length:data.waves},(_,i)=>{
      const done=i+1<n||(i+1===n&&["clear","won"].includes(run.phase));
      return '<i class="'+(done?"done ":i+1===n?"here ":"") + ((i+1)%5===0?"milestone":"")+'"></i>';
    }).join("");
    return '<section class="journey" aria-label="원정 현황"><div class="chapter-name"><span class="chapter-seal" aria-hidden="true">守</span><div><p>산문 방어전 <i></i> 제'+chapterIndex+'장</p><h1>'+chapter().name+'</h1></div></div>'+
      '<div class="wave-meter"><div><span>'+icon("flag")+'웨이브</span><b>'+pad(n)+' <em>/ '+data.waves+'</em></b></div><div class="wave-line" aria-hidden="true">'+segments+'</div></div>'+
      '<div class="hud-stat"><span class="hud-icon jade">'+icon("gate")+'</span><div><small>성문 내구</small><b id="gate-stat">'+run.gate+'<em> / '+data.gateHp+'</em></b></div></div>'+
      '<div class="wallet"><div class="resource cash">'+icon("coin")+'<span><small>보유 금액</small><b id="gold-stat">'+run.gold.toLocaleString("ko-KR")+'<em>원</em></b></span></div><div class="resource essence">'+icon("crystal")+'<span><small>정수</small><b>'+run.essence+'<em>개</em></b></span></div></div></section>';
  }
  let selectedPillar=0;
  function card(id,col,isStem){
    const c=CYCLE[id],g=isStem?c.s:c.b,el=ELEMENTS[g.e];
    const label=PILLARS[col]+' '+(isStem?"천간":"지지")+' '+g.han+' '+g.name+' · '+el.name+' · '+(g.yang?'양':'음')+(isStem?"":" · "+c.b.animal);
    return '<button type="button" class="card'+(col===selectedPillar?' selected':'')+'" data-action="card" data-col="'+col+'" data-part="'+(isStem?"stem":"branch")+'" aria-haspopup="dialog" aria-label="'+label+'">'+
      pillarFace(c,isStem)+'</button>';
  }
  function rollControl(col,part,style,label,caption="",symbol="single"){
    const cost=E.price(run,data),available=run.phase==="prepare"&&run.gold>=cost;
    const title=label+" · "+(cost?cost+"원":"무료");
    return '<button type="button" class="spin-control '+style+'" data-action="roll" data-col="'+(col===null?"all":col)+'" data-part="'+part+'" aria-label="'+title+'" title="'+title+'"'+(available?"":" disabled")+'>'+icon(symbol)+caption+'</button>';
  }
  function board(){
    const prep=run.phase==="prepare",a=analyze(run.hand),reward=E.rewards(run.hand),cost=E.price(run,data);
    const previewing=!prep&&run.latest&&run.hand.some((id,i)=>run.latest.hand[i]!==id);
    const heads=run.hand.map((id,col)=>{
      const yang=CYCLE[id].s.yang;
      return '<div class="pillar-label"><b>'+PILLARS[col]+'</b><button type="button" class="yin-toggle '+(yang?"sun":"moon")+'" data-action="flip" data-col="'+col+'" aria-label="'+PILLARS[col]+' 음양 전환, 현재 '+(yang?"양":"음")+'" title="음양 전환 · 무료">'+icon("taiji")+'<span>'+(yang?"양":"음")+'</span></button></div>';
    }).join("")+rollControl(null,"pillar","all-spin","명식 전체 리롤","<span>전체</span>","reroll");
    const rows=["stem","branch"].map(part=>{
      const isStem=part==="stem",name=isStem?"천간":"지지";
      const cells=run.hand.map((id,col)=>{
        const res=a.aligned.includes(col),mark=!isStem&&res?'<span class="res-seal">✦ 공명</span>':"";
        return '<div class="glyph-stack glyph-cell '+(res?"resonant":"")+'" data-column="'+col+'" data-row="'+part+'">'+card(id,col,isStem)+mark+
          rollControl(col,part,"cell-roll",PILLARS[col]+" "+name+" 한 칸 리롤","","reroll")+'</div>';
      }).join("");
      return (isStem?cells:branchRow(cells,a))+rollControl(null,part,"row-spin",name+" 행 전체 리롤","","row");
    }).join("");
    const colRolls=PILLARS.map((p,i)=>rollControl(i,"pillar","pillar-spin",p+" 기둥 리롤","","col")).join("");
    const action={prepare:"명식 확정 · 소환",fight:"전투 진행 중",clear:"다음 웨이브",won:"새 원정 시작",lost:"다시 도전"}[run.phase];
    const resources='<div class="board-cost">'+icon("reroll")+(cost?'다음 리롤 <b>'+cost+'원</b>':'무료 리롤 <b>'+E.freeLeft(run,data)+' / '+data.rerolls+'</b>')+'</div>';
    const upper=run.hand.filter(id=>CYCLE[id].b.yang).length;
    const allocation=prep?'<div class="summon-forecast" aria-label="이번 명식 소환 예정"><span>소환 예정</span><b>양 '+upper+'마리</b><b>음 '+(4-upper)+'마리</b></div>':'';
    const advice=prep?(run.gold<cost?'리롤에 '+(cost-run.gold)+'원 더 필요합니다. 음양 전환은 무료예요.':'음양 전환은 무료 · 모든 리롤은 한 번씩 차감'):'확정 후 음양 전환은 미리보기입니다.';
    const god=prep?null:run.latest?.reward.jackpot;
    const jackpot=god!=null?'<div class="jackpot-ribbon" style="--tint:'+tints[god]+'"><b>JACKPOT</b><span>'+ELEMENTS[god].name+' · '+data.divine[god].name+'</span></div>':"";
    return '<section class="game-panel board-panel" aria-label="사주 명식"><div class="panel-hd"><h2>'+icon("cards")+'사주 명식</h2>'+resources+'</div>'+
      '<div class="board-body">'+jackpot+'<div class="roll-matrix">'+heads+rows+colRolls+'</div>'+
      '<div class="res-preview"><span>'+icon("diamond")+'공명 기둥</span><div class="res-diamonds">'+PILLARS.map((_,i)=>'<i class="'+(a.aligned.includes(i)?"lit":"")+'"></i>').join("")+'</div><strong>'+a.aligned.length+' / 4</strong>'+
      (reward.essence?'<span class="essence-preview">'+icon("crystal")+(prep?"예상 ":previewing?"미리보기 ":"")+'정수 +'+reward.essence+'</span>':'')+'</div>'+
      '<div class="board-bottom">'+allocation+'<p>'+advice+'</p><button class="summon-btn" data-action="main"'+(run.phase==="fight"?" disabled":"")+'>'+icon(prep?"spark":run.phase==="fight"?"swords":"flag")+action+(prep?'<small>'+(reward.jackpot!==null?"4마리 + 신수":"4마리")+'</small>':'')+'</button></div></div><div id="board-fireworks" aria-live="polite"></div></section>';
  }
  function guardianNode(group){
    const {slot,species,cubs,adults,count}=group,p=position[slot],divine=species>=12;
    const a=E.info(species,data),e=E.elementOf(species),tint=tints[e],grown=adults>0;
    const className="fighter ally element-"+e+(grown?" grown":"")+(divine?" divine":"")+(chosen===slot?" picked":"");
    const description=divine?'신수 '+count+'마리':'새끼 '+cubs+'마리, 성체 '+adults+'마리';
    const art=divine?divineImg(e,"unit-art",a.name):img(species*2+Number(grown),"unit-art",a.name);
    return '<button type="button" class="'+className+'" data-action="position" data-lane="'+p.lane+'" data-slot="'+slot+'" title="'+laneNames[p.lane]+'진 · '+a.name+' · '+a.skill.name+'" aria-label="'+a.name+' · '+description+' · '+ELEMENTS[e].name+'" style="--x:'+p.x*100+'%;--y:'+p.y*100+'%;--depth:'+Math.round(p.y*100)+';--tint:'+tint+';--stagger:'+slot*-.12+'s">'+
      '<span class="unit-shadow"></span><span class="allied-ring"></span>'+(cubs&&adults&&!divine?img(species*2,"companion-cub"):'')+
      '<span class="body-sprite">'+art+'</span><span class="affinity-wisp" aria-hidden="true">'+icon(a.skill.mark)+'</span><span class="unit-life" aria-hidden="true"><i></i></span>'+
      '<span class="stack-count">'+(divine?"✦ ":"")+'×'+count+'</span></button>';
  }
  function vacantSlots(){
    if(chosen===null||run.phase!=="prepare")return "";
    return run.formation.map((species,slot)=>{
      if(run.found[species].some(Boolean)||position[slot].lane!==position[chosen].lane)return "";
      const pos=position[slot];
      return '<button class="vacant-slot" data-action="position" data-slot="'+slot+'" style="left:'+pos.x*100+'%;top:'+pos.y*100+'%" aria-label="'+(slot+1)+'번 빈자리로 교환">+</button>';
    }).join("");
  }
  function foeY(lane,id){return .465+lane*.405+(id%3-1)*.018;}
  function foeNode(foe){
    const el=document.createElement("div"),y=foeY(foe.lane,foe.id);
    el.className="fighter foe "+(foe.type==="warden"?"boss ":"");
    el.dataset.enemy=foe.id;el.dataset.lane=foe.lane;el.style.setProperty("--x",foe.x*100+"%");el.style.setProperty("--y",y*100+"%");
    el.style.setProperty("--depth",Math.round(y*100));el.style.setProperty("--stagger",foe.id*-.17+"s");
    el.setAttribute("aria-label",laneNames[foe.lane]+"진 · "+data.enemies[foe.type].name);
    el.innerHTML='<span class="unit-shadow"></span><span class="body-sprite">'+foeImg(foe.type)+'</span><span class="unit-life"><i></i></span>';
    return el;
  }
  function statusText(){
    return {prepare:"소환 준비",fight:paused?"일시정지":"교전 중",clear:"방어 성공",won:"원정 승리",lost:"방어 실패"}[run.phase];
  }
  function laneField(plan){
    const troops=E.troops(run),max=E.gateLimit(data);
    return '<div class="field-lanes">'+laneNames.map((name,lane)=>{
      const count=troops.filter(g=>position[g.slot].lane===lane).reduce((n,g)=>n+g.count,0);
      const hp=run.gates[lane],incoming=plan.filter(e=>e.lane===lane&&e.type==="warden").length;
      return '<div class="polarity-zone '+(lane?"moon-zone":"sun-zone")+'" aria-label="'+name+' 진영">'+
        '<div class="lane-crest"><i aria-hidden="true">'+(lane?"陰":"陽")+'</i><div><span>'+gateNames[lane]+' <b data-lane-hp="'+lane+'">'+hp+'</b><small>/'+max+'</small></span>'+
        '<span class="gate-track"><i data-lane-bar="'+lane+'" style="transform:scaleX('+hp/max+')"></i></span></div></div>'+
        '<span class="lane-tally">아군 '+count+' · 침입 '+plan.filter(e=>e.lane===lane).length+(incoming?' · 보스':'')+'</span></div>';
    }).join("")+'<div class="lane-seam">'+icon("taiji")+'</div></div>';
  }
  function arena(){
    const prep=run.phase==="prepare",fighting=run.phase==="fight";
    const plan=run.battle?.plan||E.encounter(run.wave,data),cap=plan.length;
    const combos=prep?[]:run.latest.combos;
    const footer=prep?'양·음 동물은 자기 진영만 지킵니다.':combos.length?combos.map(c=>c.name).join(" · "):"일반 소환";
    return '<section class="game-panel arena-panel"><div class="panel-hd"><h2>'+icon("swords")+'수호 전장</h2><div class="arena-actions"><button data-action="speed" aria-label="전투 속도 변경">'+icon("fast")+'<b id="speed-label">'+speed+'×</b></button><button data-action="pause" aria-label="'+(paused?"전투 재개":"전투 일시정지")+'" title="'+(paused?"전투 재개":"전투 일시정지")+'"'+(fighting?"":" disabled")+'>'+icon(paused?"play":"pause")+'</button></div></div>'+
      '<div class="field chapter-'+Math.floor((run.wave-1)/5)+' '+(prep?"is-prep":"")+(fighting?" is-fight":"")+'" id="field" aria-label="위쪽 양진과 아래쪽 음진, 오른쪽에서 진입하는 적군"><div class="field-land"></div><div class="field-vignette"></div>'+laneField(plan)+
      '<div class="field-captions"><span class="phase-label"><i></i><b id="phase-label">'+statusText()+'</b></span><span class="wave-enemy">'+icon(run.wave%5===0?"flag":"swords")+(run.wave%5===0?chapter().boss:"침입 몬스터")+' <b id="foe-meter">'+(prep?cap:(run.battle?.defeated||0)+" / "+cap)+'</b></span></div>'+
      '<div id="actors">'+E.troops(run).map(guardianNode).join("")+vacantSlots()+'</div><div id="field-ink" aria-hidden="true"></div><div id="field-effect" role="status" aria-live="polite"></div>'+
      (["clear","won","lost"].includes(run.phase)?outcome():"")+
      '<div class="field-side ours">'+icon("shield")+'아군 '+countAnimals()+'마리</div><div class="field-side theirs">적군'+icon("flag")+'</div></div>'+
      '<div class="field-footer"><span class="mini-emblem">'+icon("tri")+'</span><div><small>'+(prep?"음양 전장":"확정 조합")+'</small><b id="combo-line">'+footer+'</b></div><button data-action="log" class="text-action">'+icon("list")+'전투 기록</button></div></section>';
  }
  function outcome(){
    const win=run.phase!=="lost",b=run.battle,fallen=gateNames.filter((_,i)=>run.gates[i]===0).join("·");
    return '<div class="result-wrap"><div class="result-card '+(win?"success":"failed")+'"><span class="result-icon">'+icon(win?"flag":"gate")+'</span><small>웨이브 '+pad(run.wave)+' / '+data.waves+'</small><h3>'+({clear:"산문 방어 성공",won:"천명 산문 수호",lost:fallen+" 함락"})[run.phase]+'</h3><p>토벌 '+b.defeated+' · 돌파 '+b.leaks+' · 양문 '+run.gates[0]+' / 음문 '+run.gates[1]+'</p><p class="wave-income">토벌 수입 +'+b.goldEarned+'원</p>'+
      '<button data-action="main">'+(run.phase==="clear"?"다음 웨이브":win?"새 원정 시작":"다시 도전")+'</button></div></div>';
  }
  function roster(){
    const list=E.troops(run),cubs=run.found.reduce((n,a)=>n+a[0],0),adults=run.found.reduce((n,a)=>n+a[1],0);
    const cards=run.formation.map((i,slot)=>{
      const g=run.found[i],n=g[0]+g[1],e=BRANCHES[i].e,a=animals[i];
      return '<button type="button" class="army-entry '+(n?"owned":"unseen")+'" data-action="unit" data-i="'+i+'" data-age="'+Number(g[1]>0)+'" style="--tint:'+tints[e]+'" title="'+(slot+1)+'번 자리 · '+laneNames[position[slot].lane]+'진 · '+a.name+' · '+a.skill.name+'" aria-label="'+a.name+' '+ANIMALS[i]+', 새끼 '+g[0]+', 성체 '+g[1]+'">'+
        emblem(i,"army-emblem")+'<span><strong>'+ANIMALS[i]+' <i>'+ELEMENTS[e].han+'</i></strong><small>'+(n?'새끼 '+g[0]+' · 성체 '+g[1]:'미소환')+'</small></span>'+(n?'<b class="army-count">×'+n+'</b>':'')+'</button>';
    }).join("");
    const gods=list.filter(g=>g.species>=12).map(g=>'<button class="divine-entry" data-action="god" data-e="'+(g.species-12)+'">'+divineImg(g.species-12,"",data.divine[g.species-12].name)+'<b>'+data.divine[g.species-12].name+' · '+laneNames[position[g.slot].lane]+' ×'+g.count+'</b></button>').join("");
    return '<section class="game-panel roster"><div class="panel-hd"><h2>'+icon("paw")+'내 동물 군단</h2><span class="subtle">새끼 <b>'+cubs+'</b> · 성체 <b>'+adults+'</b> · 신수 <b>'+run.divines.reduce((a,b)=>a+b,0)+'</b></span></div>'+
      '<div class="army-grid">'+cards+'</div>'+(gods?'<div class="divine-list">'+gods+'</div>':"")+'</section>';
  }
  function questBox(){
    const q=data.quests.find(q=>!run.claimed.includes(q.id))||data.quests.at(-1),[n,goal]=E.progress(run,q);
    return '<section class="game-panel quest-box"><div class="panel-hd"><h2>'+icon("scroll")+'수집 의뢰</h2><button class="text-action" data-action="quests">전체 보기</button></div>'+
      '<div class="quest-row"><div class="quest-art">'+icon("lotus")+'</div><div><strong>'+q.name+'</strong><p>'+q.goal+'</p></div><b>'+n+' <em>/ '+goal+'</em></b></div>'+
      '<div class="quest-bar"><i style="width:'+100*n/goal+'%"></i></div><div class="essence-rules"><b>'+icon("crystal")+'정수 보상</b><span>동일 천간 4글자 <strong>+1</strong></span><span>동일 오행 7 / 8칸 <strong>+2 / +3</strong></span></div></section>';
  }
  function render(){
    enemies=new Map();clearTimeout(fxTimer);document.body.classList.toggle("reduce-motion",reduced);
    root.innerHTML=topHUD()+'<div class="battle-layout">'+board()+arena()+'</div><div class="camp">'+roster()+questBox()+'</div>';
    if(run.battle&&run.phase!=="prepare")paintBattle([]);
  }
  function openCard(col,part){
    selectedPillar=col;
    root.querySelectorAll('[data-action="card"]').forEach(card=>{
      card.classList.toggle("selected",Number(card.dataset.col)===col);
    });
    const id=run.hand[col],c=CYCLE[id],stem=part==="stem",glyph=stem?c.s:c.b,cost=E.price(run,data);
    modal(PILLARS[col]+" · "+(stem?"천간":"지지"),'<div class="cell-detail" style="--gem:'+tone(glyph.e)+'"><strong>'+glyph.han+'</strong><div><h3>'+glyph.name+' · '+(glyph.yang?"양":"음")+ELEMENTS[glyph.e].name+'</h3><p>'+c.word+' · '+c.b.animal+'</p></div></div><p class="modal-copy">'+(stem?'지지 '+c.b.han+'('+c.b.animal+')를 보존하고 천간 한 글자를 다시 뽑습니다.':'천간 '+c.s.han+'('+c.s.name+')을 보존하고 지지 동물을 다시 뽑습니다.')+'</p><button class="dialog-primary" data-action="cell-roll" data-col="'+col+'" data-part="'+part+'"'+(run.phase==="prepare"&&run.gold>=cost?"":" disabled")+'>'+icon("single")+(stem?"천간":"지지")+' 한 칸 리롤 · '+(cost?cost+'원':'무료')+'</button>');
  }
  function skillLine(a,e){
    return '<div class="skill-detail" style="--tint:'+tints[e]+'">'+icon(a.skill.mark)+'<div><strong>'+a.skill.name+'</strong><small>'+a.skill.desc+'</small></div></div>';
  }
  function unitDetail(i,age){
    const a=animals[i],b=BRANCHES[i],code=i*2+age,st=E.stats(code,data),fieldUnit=run.battle?.allies.find(u=>u.species===i);
    const known=run.found[i][age]>0,portrait=known?img(code,"large-portrait",a.name+" "+growing(code)):emblem(i,"undiscovered");
    modal(a.name+' · '+ANIMALS[i],'<div class="unit-detail" style="--tint:'+tints[b.e]+'"><div class="portrait-stage">'+portrait+(known?"":'<span>소환하면 모습이 열립니다</span>')+'</div><div class="age-toggle">'+[0,1].map(v=>'<button data-action="unit" data-i="'+i+'" data-age="'+v+'" aria-pressed="'+(v===age)+'">'+(v?"✦ 공명 성체":"새끼")+'</button>').join("")+'</div><div class="unit-meta">'+badge(ELEMENTS[b.e].name+' · '+b.han)+badge(laneNames[E.branchLane(i)]+'진')+badge(a.role)+'</div><p>'+a.trait+'</p>'+skillLine(a,b.e)+'<div class="unit-stats"><span>체력 <b>'+st.hp+'</b></span><span>공격 <b>'+st.attack+'</b></span><span>공격 간격 <b>'+st.period+'초</b></span></div>'+(fieldUnit?'<p>부대 체력 '+Math.ceil(fieldUnit.hp)+' / '+fieldUnit.maxHp+' · 합산 공격 '+fieldUnit.attack+'</p>':'')+'<small>보유 새끼 '+run.found[i][0]+' · 성체 '+run.found[i][1]+'</small></div><button class="dialog-back" data-action="codex">수호수 도감</button>',"character-dialog");
  }
  function godDetail(e){
    const a=data.divine[e],owned=run.divines[e];
    modal(a.name+' · '+ELEMENTS[e].name+' 신수','<div class="unit-detail" style="--tint:'+tints[e]+'"><div class="portrait-stage">'+(owned?divineImg(e,"large-portrait",a.name):'<b class="divine-seal">'+ELEMENTS[e].han+'</b><span>JACKPOT 소환 시 모습 공개</span>')+'</div><p>'+ELEMENTS[e].name+' 여덟 칸과 동일한 네 기둥을 확정하면 출현합니다.</p>'+skillLine(a,e)+'<div class="unit-stats"><span>기본 체력 <b>'+a.hp+'</b></span><span>기본 공격 <b>'+a.attack+'</b></span><span>보유 <b>'+owned+'</b></span></div></div><button class="dialog-back" data-action="codex">수호수 도감</button>',"character-dialog");
  }
  function codex(){
    const owned=run.found.filter(a=>a[0]+a[1]).length;
    modal("수호수 도감",'<p class="modal-copy">십이지 '+owned+' / 12종 수집 · 수호수를 눌러 오행 기술과 성장 모습을 확인하세요.</p><div class="codex-grid">'+animals.map((a,i)=>{
      const age=Number(run.found[i][1]>0),n=run.found[i][0]+run.found[i][1],b=BRANCHES[i];
      return '<button data-action="unit" data-i="'+i+'" data-age="'+age+'" style="--tint:'+tints[b.e]+'">'+(n?img(i*2+age):emblem(i,"codex-emblem"))+'<strong>'+a.name+'</strong><small>'+ANIMALS[i]+' · '+ELEMENTS[b.e].name+'</small><em>'+(n?"소환 "+n:"미소환")+'</em></button>';
    }).join("")+'</div><h3 class="modal-sub">오행 신수</h3><div class="god-grid">'+data.divine.map((a,e)=>'<button data-action="god" data-e="'+e+'" style="--tint:'+tints[e]+'"><i>'+ELEMENTS[e].han+'</i><strong>'+a.name+'</strong><small>×'+run.divines[e]+'</small></button>').join("")+'</div>',"wide-dialog");
  }
  function quests(){
    modal("수집 의뢰",'<p class="modal-copy">같은 원정에서 한 번씩 받습니다. 완료 보상은 소환할 때 자동으로 적용돼요.</p><div class="quest-list">'+data.quests.map(q=>{
      const [n,g]=E.progress(run,q),done=run.claimed.includes(q.id);
      return '<article><span class="quest-medal '+(done?"complete":"")+'">'+icon(done?"shield":"lotus")+'</span><div><b>'+q.name+'</b><span>'+q.goal+' · 공격 +'+q.bonus+'% · 성문 +'+q.repair+'</span></div><strong>'+(done?"완료":n+" / "+g)+'</strong></article>';
    }).join("")+'</div><p class="modal-copy">원정 누적 공격 보너스 +'+run.buff+'%</p>');
  }
  function log(){
    const now=run.latest, q=now?.quests.map(id=>data.quests.find(q=>q.id===id));
    modal("전투 기록",(now?'<h3 class="modal-sub">최근 소환</h3><p class="modal-copy">'+now.hand.map(id=>CYCLE[id].word).join("　")+' · 새끼 '+(4-now.adult)+' · 공명 성체 '+now.adult+(now.reward.essence?' · 정수 +'+now.reward.essence:'')+'</p><div class="chip-row">'+now.combos.map(c=>badge(c.name)).join("")+'</div>'+(q.length?'<p class="modal-copy">달성 의뢰 · '+q.map(s=>s.name).join(", ")+'</p>':''):'<p class="modal-copy">첫 명식을 확정하면 이곳에 소환과 전투 결과가 기록됩니다.</p>')+'<div class="log-list">'+[...run.record].reverse().map(r=>'<div><b>'+pad(r.wave)+' 웨이브</b><span>토벌 '+r.kills+' · 돌파 '+r.leaks+' · +'+r.gold+'원'+(r.essence?' · 정수 +'+r.essence:'')+'</span><em>성문 '+r.gate+'</em></div>').join("")+'</div>');
  }
  function guide(){
    modal("방어전 안내",'<ol class="guide-list"><li><b>리롤 범위를 골라 명식을 맞추세요.</b> 각 칸 안쪽 맨 아래의 회전 화살표는 한 칸, 오른쪽 가로 화살표는 한 행, 맨 아래 양방향 아이콘은 한 기둥, 우측 상단 ‘전체’는 여덟 칸을 돌립니다. 어느 범위든 1회입니다.</li><li><b>웨이브마다 첫 2회는 무료입니다.</b> 세 번째부터 100원, 150원, 200원 순으로 50원씩 오릅니다. 원정 자금은 100원으로 시작하며 처치한 몬스터마다 돈을 얻습니다. 같은 오행에서도 양 칸은 밝게, 음 칸은 어둡게 표시합니다. 음양 전환은 언제나 무료이고 확정 후에는 미리보기로 작동합니다.</li><li><b>확정하면 네 마리가 전장에 합류합니다.</b> 천간과 지지의 오행이 같은 기둥은 성체를 소환합니다. 같은 종은 한 자리에서 전원 공격·체력을 합칩니다. 부대 아래 ×숫자가 보유 수입니다. 준비 단계에서 같은 진영의 두 자리를 차례로 눌러 앞뒤 배치를 바꿀 수 있습니다.</li><li><b>오행 기술로 산문을 지키세요.</b> 물로 적을 늦추거나 불로 화상을 입힐 수 있습니다. 양 동물은 위쪽 양문, 음 동물은 아래쪽 음문을 지키며 자기 진영의 적만 공격합니다. 두 성문의 내구는 각각 50입니다. 소환 전에 각 진영의 적 수와 보스 위치를 보고 기둥의 음양을 조정하세요. 20웨이브까지 두 성문을 지키면 승리합니다.</li><li><b>지지 동물 세 마리가 연결되면 삼합 또는 방합입니다.</b> 삼합은 세모 마디의 청록 실선, 방합은 마름모 마디의 금빛 점선으로 표시됩니다. 소환하면 전장에 확정한 조합이 뜹니다.</li><li><b>정수와 신수는 명식 확정 때 받습니다.</b> 동일 천간 네 글자는 정수 1개, 같은 오행 일곱 칸은 2개, 여덟 칸은 3개입니다. 천간 보상과 색 보상은 더하고, 색 보상은 가장 높은 단계 하나를 받습니다. 네 기둥이 같은 간지이고 여덟 칸의 오행도 같으면 JACKPOT 신수가 참전합니다.</li></ol>'+
      '<div class="god-legend">'+data.divine.map((a,e)=>'<span style="--tint:'+tints[e]+'"><b>'+ELEMENTS[e].han+'</b>'+a.name+'</span>').join("")+'</div>'+
      '<div class="guide-links"><a href="practice.html#stats">연습 확률 기록</a><a href="practice.html#sim">확률 시뮬레이션</a>'+(location.protocol==="file:"?"":'<a href="cheonmyeongrok.zip" download>오프라인 게임</a>')+'</div>');
  }
  function settings(){
    modal("게임 설정",'<div class="setting"><div><b>전투 속도</b><small>한 웨이브의 진행 속도</small></div><div class="segmented">'+[1,2,3].map(v=>'<button data-action="set-speed" data-v="'+v+'" aria-pressed="'+(v===speed)+'">'+v+'×</button>').join("")+'</div></div><div class="setting"><div><b>연출 줄이기</b><small>큰 섬광과 움직임 줄이기</small></div><button data-action="motion" aria-pressed="'+reduced+'">'+(reduced?"켜짐":"꺼짐")+'</button></div><div class="setting"><div><b>현재 원정</b><small>웨이브 '+run.wave+' · 성문 '+run.gate+'</small></div><button data-action="restart-confirm">처음부터</button></div>');
  }
  function fireworks(element,subtitle){
    const holder=$("#board-fireworks");if(!holder)return;
    const fireworks=reduced?"":[[18,21],[82,19],[49,11],[21,64],[78,58]].map(([x,y],i)=>
      '<i class="firework-spray" style="left:'+x+'%;top:'+y+'%;--launch:'+i*95+'ms">'+Array.from({length:15},(_,j)=>'<i style="--angle:'+j*24+'deg;--reach:'+(24+(i+j)%5*7)+'px"></i>').join("")+'</i>').join("");
    holder.innerHTML='<div class="jackpot-celebration" style="--tint:'+tints[element]+'">'+fireworks+'<div class="jackpot-title"><small>'+subtitle+'</small><strong>JACKPOT</strong><b>'+ELEMENTS[element].name+' · '+data.divine[element].name+'</b></div></div>';
    const burst=holder.firstElementChild;setTimeout(()=>burst.remove(),2400);
  }
  function effect(events,caption){
    if(!events.length)return;
    if(events.some(c=>c.key==="jackpot")){
      const e=run.latest.reward.jackpot;
      if(e!==null)fireworks(e,"신수 강림");
    }
    const holder=$("#field-effect");if(!holder)return;
    const rare=events[0],strength=Math.max(0,Math.min(1,-Math.log10(rare.probability)/4.6));
    const tier=1+Math.min(4,Math.floor(strength*5)),count=reduced?0:Math.round(4+strength*25);
    holder.innerHTML='<div class="seal-burst tier-'+tier+'" style="--strength:'+strength.toFixed(3)+';--flash-color:'+["","#abd5b6","#b0dddb","#e6c980","#f5ac73","#ffe3a0"][tier]+'"><i class="seal-ring"></i><i class="seal-ring outer"></i><div class="sparks">'+Array.from({length:count},(_,i)=>'<i style="--angle:'+Math.round(i*360/count)+'deg;--reach:'+(45+strength*104+i%4*9)+'px;--wait:'+(i%5*27)+'ms"></i>').join("")+'</div><div class="burst-label"><small>'+caption+'</small><b>'+rare.name+'</b>'+(events.length>1?'<div class="burst-combos">'+events.slice(1).map(c=>'<span>'+c.name+'</span>').join("")+'</div>':'')+'</div></div>';
    clearTimeout(fxTimer);fxTimer=setTimeout(()=>{holder.replaceChildren();},reduced?2200:2000+strength*650);
  }
  function swap(slot){
    if(slot>=12){godDetail((slot-12)%5);return;}
    const i=run.formation[slot];
    if(run.phase!=="prepare"){unitDetail(i,Number(run.found[i][1]>0));return;}
    if(chosen===null){
      chosen=slot;render();toast(animals[i].name+' · '+laneNames[position[slot].lane]+'진 안에서 이동할 자리를 누르세요.');return;
    }
    if(!E.place(run,chosen,slot)){toast(laneNames[position[chosen].lane]+" 동물은 같은 진영 안에서만 이동할 수 있어요.");return;}
    chosen=null;checkpoint();render();
  }
  function roll(col,part){
    const cost=part==="flip"?0:E.price(run,data);
    if(!E.change(run,col,part,data))return;
    chosen=null;checkpoint();render();
    root.querySelectorAll(".glyph-stack").forEach(cell=>{
      if((col===null||Number(cell.dataset.column)===col)&&(part==="pillar"||part==="flip"||cell.dataset.row===part))cell.classList.add("rolled");
    });
    if(cost)toast("리롤 −"+cost+"원 · 잔액 "+run.gold.toLocaleString("ko-KR")+"원");
    const target=part==="flip"?'[data-action="flip"][data-col="'+col+'"]':'[data-action="roll"][data-col="'+(col===null?"all":col)+'"][data-part="'+part+'"]';
    (root.querySelector(target+":enabled")||root.querySelector('[data-action="main"]:enabled'))?.focus({preventScroll:true});
  }
  function main(){
    if(run.phase==="fight")return;
    let start=false;
    if(run.phase==="prepare"){start=E.start(run,data);}
    else if(run.phase==="clear"){E.advance(run,data);}
    else{run=E.fresh(data);}
    paused=false;chosen=null;checkpoint();render();resetClock();
    if(start){
      effect(run.latest.combos,"소환 · 조합 완성");
      const announcements=[];
      if(run.latest.reward.essence)announcements.push("정수 +"+run.latest.reward.essence+"개");
      if(run.latest.quests.length)announcements.push("의뢰 완료 · "+run.latest.quests.map(id=>data.quests.find(q=>q.id===id).name).join(" · "));
      if(announcements.length)toast(announcements.join(" / "));
      mainEl().classList.add("arrival");
      if(matchMedia("(max-width: 700px) and (orientation: portrait)").matches){
        mainEl().scrollIntoView({block:"center",behavior:reduced?"instant":"smooth"});
      }
    }
  }
  function changeSpeed(value){
    speed=value;savePrefs();const label=$("#speed-label");if(label)label.textContent=speed+"×";
    if(dialog.open&&focusedDialog==="")settings();
  }
  function pause(){
    if(run.phase!=="fight")return;
    paused=!paused;resetClock();mainEl().classList.toggle("paused",paused);$("#phase-label").textContent=statusText();
    const button=root.querySelector('[data-action="pause"]');button.innerHTML=icon(paused?"play":"pause");button.setAttribute("aria-label",paused?"전투 재개":"전투 일시정지");button.title=button.getAttribute("aria-label");
    if(paused)checkpoint();
  }
  document.addEventListener("click",event=>{
    const b=event.target.closest("[data-action]");if(!b||b.disabled)return;
    const col=b.dataset.col==="all"?null:Number(b.dataset.col);
    switch(b.dataset.action){
      case "roll":roll(col,b.dataset.part);break;
      case "flip":roll(col,"flip");break;
      case "card":openCard(col,b.dataset.part);break;
      case "cell-roll":dialog.close();roll(col,b.dataset.part);break;
      case "position":swap(Number(b.dataset.slot));break;
      case "main":main();break;
      case "speed":changeSpeed(speed%3+1);break;
      case "set-speed":changeSpeed(Number(b.dataset.v));break;
      case "pause":pause();break;
      case "unit":unitDetail(Number(b.dataset.i),Number(b.dataset.age));break;
      case "god":godDetail(Number(b.dataset.e));break;
      case "codex":codex();break;
      case "guide":guide();break;
      case "quests":quests();break;
      case "log":log();break;
      case "settings":settings();break;
      case "motion":reduced=!reduced;document.body.classList.toggle("reduce-motion",reduced);savePrefs();settings();break;
      case "restart-confirm":modal("새 원정을 시작할까요?",'<p class="modal-copy">현재 원정의 편대와 웨이브 기록이 초기화됩니다.</p><div class="dialog-actions"><button data-action="close">계속 플레이</button><button class="dialog-primary" data-action="restart">새 원정 시작</button></div>');break;
      case "restart":dialog.close();run=E.fresh(data);paused=false;chosen=null;resetClock();checkpoint();render();break;
      case "close":dialog.close();break;
    }
  });
  dialog.addEventListener("click",event=>{if(event.target!==dialog)return;const r=dialog.getBoundingClientRect();if(event.clientX<r.left||event.clientX>r.right||event.clientY<r.top||event.clientY>r.bottom)dialog.close();});
  dialog.addEventListener("close",()=>{resetClock();if(dialogReturn?.isConnected)dialogReturn.focus({preventScroll:true});});
  function particle(type,x,y,tint,value){
    const plane=$("#field-ink");if(!plane)return;
    const node=document.createElement("span");node.className=type;
    node.style.left=x*100+"%";node.style.top=y*100+"%";node.style.setProperty("--tint",tint);
    if(value)node.textContent=value;plane.append(node);setTimeout(()=>node.remove(),650);
  }
  function bolt(ev,tint){
    if(reduced)return;
    const stage=mainEl(),p=position[ev.slot],y=foeY(ev.lane,ev.id)-.075;
    const a=E.info(ev.species,data),e=E.elementOf(ev.species),divine=ev.species>=12,layer=$("#field-ink");
    const dx=(ev.x-p.x-.012)*stage.clientWidth,dy=(y-p.y+.062)*stage.clientHeight,angle=Math.atan2(dy,dx)*180/Math.PI;
    const travel=Math.max(120,Math.min(380,Math.hypot(dx,dy)*.72))/Math.sqrt(speed);
    const fire=offset=>{
      const n=document.createElement("span");n.className="spell-shot element-"+e+(divine?" divine-shot":"");
      n.style.left=(p.x+.012)*100+"%";n.style.top=(p.y-.062)*100+"%";
      n.style.setProperty("--tint",tint);n.style.setProperty("--tilt",angle+"deg");n.innerHTML=icon(a.skill.mark);layer.append(n);
      const flight=n.animate([{transform:"translate(0,"+offset+"px) scale(.63)",opacity:.75},{transform:"translate("+dx+"px,"+dy+"px) scale(1.05)",opacity:1}],{duration:travel,easing:"ease-in",fill:"forwards"});
      flight.onfinish=()=>{n.remove();if(layer.isConnected)particle("spell-hit hit-"+e,ev.x,y,tint);};
    };
    fire(0);if(a.skill.double)fire(-9);
  }
  function react(node,cls){
    if(!node||reduced)return;node.classList.remove(cls);void node.offsetWidth;node.classList.add(cls);
  }
  function paintBattle(events){
    const b=run.battle,layer=$("#actors");if(!b||!layer)return;
    const cash=$("#gold-stat").firstChild,amount=run.gold.toLocaleString("ko-KR");
    if(cash.nodeValue!==amount)cash.nodeValue=amount;
    $("#foe-meter").textContent=b.defeated+" / "+b.plan.length;
    $("#gate-stat").innerHTML=run.gate+'<em> / '+data.gateHp+'</em>';
    run.gates.forEach((hp,lane)=>{
      const label=root.querySelector('[data-lane-hp="'+lane+'"]');
      if(label.textContent!==String(hp))label.textContent=hp;
      root.querySelector('[data-lane-bar="'+lane+'"]').style.transform='scaleX('+hp/E.gateLimit(data)+')';
    });
    for(const ally of b.allies){
      const node=layer.querySelector('[data-slot="'+ally.slot+'"]');if(!node)continue;
      node.querySelector(".unit-life i").style.transform="scaleX("+ally.hp/ally.maxHp+")";
      node.classList.toggle("knocked",ally.hp<=0);
    }
    const live=new Set();
    for(const foe of b.enemies){
      live.add(foe.id);let node=enemies.get(foe.id);
      if(!node){node=foeNode(foe);layer.append(node);enemies.set(foe.id,node);}
      node.style.setProperty("--x",foe.x*100+"%");
      node.querySelector(".unit-life i").style.transform="scaleX("+foe.hp/foe.maxHp+")";
    }
    for(const ev of events){
      if(ev.type==="shot"){
        const e=tints[E.elementOf(ev.species)];
        bolt(ev,e);react(layer.querySelector('[data-slot="'+ev.slot+'"] .body-sprite'),"attacking");
        react(enemies.get(ev.id)?.querySelector(".body-sprite"),"struck");
        if(!reduced)particle("damage",ev.x,foeY(ev.lane,ev.id)-.19,e,ev.damage);
      }else if(ev.type==="splash"&&!reduced){
        particle("spell-hit hit-"+E.elementOf(ev.species),ev.x,foeY(ev.lane,ev.id)-.075,tints[E.elementOf(ev.species)]);
      }else if(ev.type==="strike"){
        const p=position[ev.slot];react(layer.querySelector('[data-slot="'+ev.slot+'"] .body-sprite'),"struck");
        if(!reduced)particle("damage wound",p.x,p.y-.22,"#ff946c","−"+ev.damage);
      }else if(ev.type==="fall"&&!reduced){particle("fall-ink",ev.x,foeY(ev.lane,ev.id)-.07,"#ffcd8f");particle("coin-rise",ev.x,foeY(ev.lane,ev.id)-.12,"#ffd078","+"+ev.coins+"원");}
      else if(ev.type==="breach"){react(mainEl(),"breached");toast(gateNames[ev.lane]+" 돌파 · 남은 내구 "+run.gates[ev.lane]);}
    }
    for(const [id,node] of enemies){if(!live.has(id)){node.remove();enemies.delete(id);}}
  }
  function frame(now){
    if(run.phase==="fight"&&!paused&&!document.hidden&&!dialog.open){
      const elapsed=lastFrame?Math.min(.25,(now-lastFrame)/1000):0;acc+=elapsed*speed;
      const events=[];let stepped=false;
      while(acc>=data.tick&&run.phase==="fight"){events.push(...E.tick(run,data));acc-=data.tick;stepped=true;}
      if(stepped){
        if(run.phase!=="fight"){checkpoint();render();paintBattle(events);resetClock();}
        else{paintBattle(events);if(now-saveAt>1200){checkpoint();saveAt=now;}}
      }
    }else{acc=0;}
    lastFrame=now;requestAnimationFrame(frame);
  }
  window.addEventListener("pagehide",checkpoint);
  document.addEventListener("visibilitychange",()=>{resetClock();if(document.hidden)checkpoint();});
  window.addEventListener("storage",event=>{
    if(event.key!==key||!event.newValue||event.newValue===lastCheckpoint)return;
    try{const saved=E.restore(JSON.parse(event.newValue),data);if(saved){run=saved;lastCheckpoint=event.newValue;chosen=null;paused=false;resetClock();dialog.close();render();}}catch{}
  });
  render();checkpoint();requestAnimationFrame(frame);
})();
