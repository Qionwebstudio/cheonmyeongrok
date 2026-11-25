"use strict";
if(typeof module!=="undefined"&&module.exports)module.exports=require("./rules.js");
if(typeof document!=="undefined") initUI();
function initUI(){
  const $=selector=>document.querySelector(selector);
  const icon=(id,cls="ico")=>'<svg class="'+cls+'" aria-hidden="true"><use href="#i-'+id+'"/></svg>';
  const img=(i,cls="")=>'<img class="'+cls+'" src="assets/animal-'+i+'.webp" alt="" draggable="false">';
  const fmt=n=>n.toLocaleString("ko-KR");
  const percent=(n,d)=>d?(100*n/d).toLocaleString("ko-KR",{maximumFractionDigits:n/d<.001?4:2})+"%":"—";
  const sum=arr=>arr.reduce((s,n)=>s+n,0);
  const fmtWave=g=>String(g.waves+(g.confirmed?0:1)).padStart(2,"0");
  const storageKey="cheonmyeongrok.v1";
  const allowedHand=hand=>Array.isArray(hand)&&hand.length===4&&hand.every(id=>Number.isInteger(id)&&id>=0&&id<60);
  function loadGame(){
    try{
      const s=JSON.parse(localStorage.getItem(storageKey));
      const counter=n=>Number.isSafeInteger(n)&&n>=0;
      if(s?.version===1&&allowedHand(s.hand)&&[s.army,s.spirits].every(a=>Array.isArray(a)&&a.length===12&&a.every(counter))&&
        [s.limit,s.spent,s.waves,s.rolls,s.summoned,s.fused].every(counter)&&s.limit<=3&&typeof s.confirmed==="boolean"&&
        s.counts&&Object.values(s.counts).every(counter)&&(!s.lastRoll||allowedHand(s.lastRoll.before))&&
        (!s.lastGain||Array.isArray(s.lastGain)&&s.lastGain.length===12&&s.lastGain.every(counter))){
        const awards=s.awards;
        if(!awards || ![awards.best,awards.scoredWave,awards.lastNew].every(counter) ||
          !Array.isArray(awards.marks) || awards.marks.length!==12 ||
          !awards.marks.every(m=>Array.isArray(m)&&m.every(counter)) || !awards.scrolls ||
          !Object.entries(awards.scrolls).every(([id,hand])=>allowedHand(hand)&&analyze(hand).scrollIds.includes(Number(id))))s.awards=newAwards();
        if(!counter(s.seasonStart)||s.seasonStart>s.waves)s.seasonStart=s.waves;
        if(!Number.isInteger(s.selected)||s.selected<0||s.selected>=s.hand.length)s.selected=null;
        delete s.counts.h1;delete s.counts.h2;
        return s;
      }
    }catch{}
    return newGame();
  }
  let g=loadGame(),simMode="none",simSize=0,simDone=0,simRunning=false,simData=null,toastTimer,dialogAnimal=null;
  const modal=$("#modal"), view=$("#view");
  const titles={
    play:["운명의 소환진","네 기둥의 명식을 리롤하고, 운명에 깃든 동물을 소환하세요."],
    army:["내 동물 군단","십이지 동물의 문장과 명식으로 펼친 비전 두루마리를 확인하세요."],
    stats:["확률 기록","리롤 전 이론 확률과 직접 확정한 명식의 조합을 비교하세요."],
    sim:["명식 시뮬레이션","같은 출발 명식으로 리롤 전략과 횟수에 따른 차이를 살펴보세요."]
  };
  const tab=()=>Object.hasOwn(titles,location.hash.slice(1))?location.hash.slice(1):"play";
  function save(){try{localStorage.setItem(storageKey,JSON.stringify(g));}catch{toast("이 브라우저에서는 현재 창에서만 기록이 유지됩니다.");}}
  function toast(message){const t=$("#toast");t.textContent=message;t.classList.add("on");clearTimeout(toastTimer);toastTimer=setTimeout(()=>t.classList.remove("on"),2300);}
  function render(){
    const current=tab();
    document.querySelectorAll("[data-tab]").forEach(a=>{
      const on=a.dataset.tab===current;
      a.classList.toggle("active",on);
      if(on)a.setAttribute("aria-current","page");else a.removeAttribute("aria-current");
    });
    $("#hero-kicker").textContent=current==="play"?"웨이브 "+fmtWave(g):{army:"십이지 도감",stats:"플레이 기록",sim:"확률 실험"}[current];
    $("#hero-title").textContent=titles[current][0];$("#hero-sub").textContent=titles[current][1];
    document.title="천명록 · "+titles[current][0];
    if(current==="play")view.innerHTML=playPage();
    if(current==="army")view.innerHTML=armyPage();
    if(current==="stats")view.innerHTML=statsPage();
    if(current==="sim")view.innerHTML=simPage();
  }
  const head=(id,title,extra="")=>'<div class="heading">'+icon(id)+'<h2>'+title+'</h2>'+extra+'</div>';
  const boardAnalysis=hand=>analyze(hand,!g.confirmed||g.waves>g.seasonStart);
  const polarity=glyph=>glyph.yang?"양":"음";
  const elementType=glyph=>polarity(glyph)+ELEMENTS[glyph.e].name;
  function rollButton(index,part,label,extraClass="",symbol="reroll"){
    const target=index===null?"all":index;
    return '<button type="button" class="roll-action '+extraClass+'" data-reroll="'+target+'" data-roll-part="'+part+'" aria-label="'+label+'" title="'+label+'"'+(g.confirmed?' disabled':'')+'>'+icon(symbol)+'</button>';
  }
  function pillarHeading(i,a){
    const stem=CYCLE[g.hand[i]].s;
    const next=CYCLE[OPPOSITE_PILLAR[g.hand[i]]];
    const label=PILLARS[i]+' 음양 전환 · 현재 '+polarity(stem)+', '+polarity(next.s)+'으로 무료 전환';
    const res=a.aligned.includes(i),linked=a.harmony?.level>0&&a.harmony.slots.includes(i);
    const badge=linked&&!res?'<span class="res-mark">공유</span>':'';
    return '<div class="pillar-head"><div class="pillar-label">'+PILLARS[i]+'<small>'+["年柱","月柱","日柱","時柱"][i]+'</small></div>'+
      '<button type="button" id="pillar-flip-'+i+'" class="polarity-toggle '+(stem.yang?'yang':'yin')+'" data-flip="'+i+'" aria-label="'+label+'" title="'+label+'"'+(g.confirmed?' disabled':'')+'>'+
      icon("taiji")+'<span>'+polarity(stem)+'</span></button>'+badge+'</div>';
  }
  function glyphCell(id,i,part,a){
    const pillar=CYCLE[id],{s,b,word}=pillar;
    const stem=part==="stem",glyph=stem?s:b;
    const name=PILLARS[i]+' '+ROLL_PARTS[part];
    const linked=a.harmony?.level>0&&a.harmony.slots.includes(i);
    const selected=(g.selected??0)===i;
    const resonant=a.aligned.includes(i);
    const points=a.season?.element===b.e?REWARDS.pillar*2:REWARDS.pillar;
    const badge=!stem&&resonant?'<span class="res-mark seam-mark" aria-hidden="true">✦ 공명</span>':'';
    return '<div class="glyph-cell"><button type="button" class="card '+(linked?'linked ':'')+(selected?'selected':'')+'" data-select="'+i+'" data-glyph="'+part+'" aria-pressed="'+selected+'" aria-label="'+name+' '+glyph.han+' '+glyph.name+' · '+elementType(glyph)+(stem?'':' · '+b.animal)+', '+word+(resonant?', 공명 기둥 '+points+'점':'')+', 지지 후보 보기"'+(!stem&&resonant?' title="공명 기둥 · '+points+'점"':'')+'>'+
      pillarFace(pillar,stem)+'</button>'+
      rollButton(i,part,name+' 한 칸 돌리기',"cell-roll")+badge+'</div>';
  }
  function boardGrid(a){
    function edge(part,title,label=""){
      return '<div class="edge-action">'+(label?'<span>'+label+'</span>':'')+rollButton(null,part,title,"edge-roll",part==="pillar"?"reroll":"row")+'</div>';
    }
    const headings=g.hand.map((_,i)=>pillarHeading(i,a)).join("")+edge("pillar","명식 여덟 글자 전체 돌리기","명식");
    const rows=["stem","branch"].map(part=>{
      const faces=g.hand.map((id,i)=>glyphCell(id,i,part,a)).join("");
      return (part==="branch"?branchRow(faces,a):faces)+edge(part,ROLL_PARTS[part]+' 한 줄 전체 돌리기');
    }).join("");
    const rolls=PILLARS.map((name,i)=>rollButton(i,"pillar",name+' 기둥 리롤 · 천간과 지지 함께 돌리기',"pillar-roll","col")).join("");
    return '<div class="pillars">'+headings+rows+rolls+'</div>';
  }
  function polarityPanel(){
    const i=g.selected??0,id=g.hand[i],current=CYCLE[id],nextId=OPPOSITE_PILLAR[id],next=CYCLE[nextId];
    function candidates(pillarId,label){
      const stem=CYCLE[pillarId].s;
      const animals=BY_STEM[pillarId%10].map(n=>CYCLE[n].animal).sort((a,b)=>a-b);
      return '<p><b>'+label+' · '+stem.name+'</b> '+animals.map(n=>ANIMALS[n]).join(' · ')+'</p>';
    }
    return '<section class="polarity-panel" aria-label="선택한 기둥의 음양과 지지 후보"><div class="polarity-head"><h3>'+PILLARS[i]+' · '+current.word+' '+current.s.name+current.b.name+'</h3>'+
      '<button type="button" id="preview-flip" data-flip="'+i+'" aria-label="'+PILLARS[i]+' '+polarity(next.s)+'으로 무료 전환, '+next.word+' '+next.b.animal+'"'+(g.confirmed?' disabled':'')+'>음양 전환 · 무료</button></div>'+
      '<p class="flip-preview">전환하면 <strong>'+next.word+' '+next.s.name+next.b.name+' · '+next.b.animal+'</strong></p>'+
      candidates(id,'현재 후보')+candidates(nextId,'전환 후 후보')+
      '<p class="pool-note">지지만 돌리면 각 동물은 1/6입니다. 다른 기둥은 글자 칸을 눌러 보세요.</p></section>';
  }
  function comparison(a){
    if(!g.lastRoll)return "";
    const {before,index,part="pillar",flip=false}=g.lastRoll;
    const prev=boardAnalysis(before);
    const scope=(index===null?"전체 명식":PILLARS[index])+(part==="pillar"?"":" · "+ROLL_PARTS[part]);
    const same=before.every((id,i)=>id===g.hand[i]);
    const signature=b=>b.key+"/"+b.detail+"/"+b.points+"/"+b.factor;
    const diff=(xs,ys)=>xs.filter(b=>!ys.some(o=>signature(o)===signature(b)));
    const added=diff(a.bonuses,prev.bonuses),lost=diff(prev.bonuses,a.bonuses);
    const labels=xs=>xs.map(b=>info[b.key].label+" ("+b.detail+")").join(" · ");
    const row=(name,hand)=>'<div class="row"><span>'+name+'</span>'+hand.map((id,i)=>{
      const current=CYCLE[g.hand[i]],previous=CYCLE[before[i]],c=CYCLE[id];
      return '<b><i class="'+(current.s!==previous.s?'changed':'')+'">'+c.s.han+'</i><i class="'+(current.b!==previous.b?'changed':'')+'">'+c.b.han+'</i></b>';
    }).join('<em>·</em>')+'</div>';
    const action=flip?"음양 전환":"리롤";
    return '<section class="comparison"><h3>'+action+' 전후 비교 · '+scope+(flip?' · 무료':'')+(same?' · 같은 결과':'')+'</h3>'+row(action+" 전",before)+row(action+" 후",g.hand)+
      (added.length?'<div class="delta bonus-added">획득　'+labels(added)+'</div>':'')+(lost.length?'<div class="delta lost">소멸　'+labels(lost)+'</div>':'')+
      (!added.length&&!lost.length?'<div class="delta lost">조합 보너스 유지</div>':'')+'<div class="delta">명식 점수　'+fmt(prev.score)+' → '+fmt(a.score)+'점</div></section>';
  }
  function elementPanel(a){
    return '<section class="panel"><div class="panel-head">'+head("elements","오행 분포")+'<span class="sub-meta">총 8글자</span></div><div class="element-list">'+
      ELEMENTS.map((e,i)=>'<div class="element-pick" style="--e:'+e.color+'"><span class="coin">'+e.han+'</span><span class="element-count">'+e.name+' <b>'+a.elements[i]+'</b></span></div>').join("")+
      '</div><div class="split-bar" aria-hidden="true">'+a.elements.map((n,i)=>n?'<i style="--e:'+ELEMENTS[i].color+';flex:'+n+'"></i>':'').join("")+'</div></section>';
  }
  const latestReward=()=>g.confirmed&&g.awards.scoredWave===g.waves;
  const crestName=c=>ANIMALS[c.animal]+" "+CRESTS[c.count]+" "+c.stars+"성";
  const awardName=a=>a.scrollIds.length?SCROLLS[a.scrollIds.at(-1)]:a.crests.length?a.crests.map(crestName).join(" · "):"명식 완성";
  function bonusRows(a){
    return a.bonuses.map(b=>{
      const rule=info[b.key],crests=rule.icon==="paw"&&a.crests.length;
      const detail=crests?a.crests.map(c=>crestName(c)+" · "+REWARDS.animal[c.count]+" × "+c.stars).join(" / "):b.detail;
      return '<div class="bonus-row"><span class="bonus-icon">'+icon(rule.icon)+'</span><div class="bonus-label">'+rule.label+'<small>'+detail+'</small></div><b class="bonus-qty">'+(b.factor===1?'+'+fmt(b.points)+'점':'×'+b.factor)+'</b></div>';
    }).join("");
  }
  function trioGuide(hand,a,interactive=false){
    const h=a.harmony;
    if(!h)return "";
    const pending=h.slots.find(i=>!a.aligned.includes(i));
    const next=pending===undefined?null:CYCLE[BY_BRANCH[CYCLE[hand[pending]].animal].find(id=>CYCLE[id].s.e===CYCLE[id].b.e)];
    const chips=h.slots.map(i=>{
      const c=CYCLE[hand[i]],on=a.aligned.includes(i);
      return '<span class="'+(on?"lit":"")+'">'+c.b.han+' '+c.b.animal+' · '+(on?"✦ 공명":"미공명")+'</span>';
    }).join("");
    const hint=next?'다음 목표 · '+PILLARS[pending]+' '+next.b.han+'의 천간을 '+next.s.han+'('+next.s.name+'·'+ELEMENTS[next.s.e].name+')으로 맞추면 공명 '+(h.level+1)+'/3, 삼합 보상 '+fmt(REWARDS.trio+(h.level+1)*REWARDS.sharedPerMember*2)+'점입니다. 천간 한 칸 리롤의 성공 확률은 1/5입니다.':'세 종 모두 공명했습니다. 확정 보상은 '+SCROLLS[6+h.index]+' 두루마리입니다.';
    const reward=h.level===0?"첫 공명에서 세 동물의 "+ELEMENTS[h.element].name+"국 공유인이 열립니다.":ELEMENTS[h.element].name+"국 공유인 3종 · 공유 보너스 +"+h.shared+"점";
    const action=interactive&&!g.confirmed&&next?'<div class="trio-action"><span>'+PILLARS[pending]+' 천간</span>'+rollButton(pending,"stem",PILLARS[pending]+' 천간 한 칸 돌리기',"hint-roll")+'</div>':'';
    return '<section class="trio-guide"><div><strong>'+h.name+' 삼합</strong><b>공명 '+h.level+' / 3</b></div><div class="trio-members">'+chips+'</div><p>'+reward+'</p><p>'+hint+'</p>'+action+'</section>';
  }
  function seasonGuide(a){
    if(!a.season)return "";
    return '<div class="season-guide"><strong>'+a.season.name+' 방합</strong><p>기본 '+REWARDS.season+'점 · 명식 전체의 '+ELEMENTS[a.season.element].name+' 공명은 칸마다 '+2*REWARDS.pillar+'점입니다.</p></div>';
  }
  function trioExample(level){
    const hand=[level>=1?56:32,level>=2?48:0,level>=3?4:16,9];
    const a=analyze(hand);
    const controls=[0,1,2,3].map(n=>'<button data-trio-demo="'+n+'" aria-pressed="'+(n===level)+'">'+(n?n+"공명":"기본")+'</button>').join("");
    openDialog("삼합 강화 비교",'<p>신·자·진 지지를 고정하고 세 동물의 천간을 한 칸씩 맞춘 예시입니다.</p><div class="demo-choices trio-switch">'+controls+'</div><p class="trio-words">'+hand.map(id=>CYCLE[id].word).join("　")+'</p>'+trioGuide(hand,a)+'<div class="bonus-foot"><span>삼합 보상 · 기본 '+REWARDS.trio+' + 공유 '+a.harmony.shared+'</span><b>'+fmt(REWARDS.trio+a.harmony.shared)+'점</b></div><p class="award-note">1공명부터 세 종에 수국 공유인을 새깁니다. 예시는 기록에 저장되지 않습니다.</p>');
  }
  function bonusPanel(a){
    const legacy=g.confirmed&&!latestReward();
    return '<section class="panel"><div class="panel-head">'+head("spark","조합 보너스")+'<span class="live">'+(legacy?"이전 명식":g.confirmed?"확정":"실시간")+'</span></div><div class="bonus-list">'+bonusRows(a)+
      '</div>'+seasonGuide(a)+'<div class="bonus-foot"><span>'+(legacy?'새 규칙으로 환산':g.confirmed?'확정 점수':'예상 점수')+' · '+fmt(a.subtotal)+' × '+a.multiplier+'</span><b>'+fmt(a.score)+'점</b></div><button class="award-link" data-demo="wood">예시 명식 체험</button> <button class="award-link" data-trio-demo="0">삼합 강화 비교</button></section>';
  }
  function crestBadge(animal,code,showName){
    const name=showName?ANIMALS[animal]+" ":"";
    if(code>=100&&code<105)return '<span class="seal-stamp">✦ '+name+ELEMENTS[code-100].name+'국 공유인</span>';
    if(code===0)return '<span class="seal-stamp"><i aria-hidden="true">✦</i>'+(showName?name+'공명인 · '+ELEMENTS[BRANCHES[animal].e].name:ELEMENTS[BRANCHES[animal].e].name+' 공명인')+'</span>';
    const count=Math.floor(code/10),stars=code%10;
    return '<span class="crest-badge crest-'+count+'"><i aria-hidden="true">'+({2:"◇",3:"✥",4:"♛"})[count]+'</i>'+name+CRESTS[count]+' '+stars+'성 <small aria-hidden="true">'+'★'.repeat(stars)+'</small></span>';
  }
  function collection(i){
    const marks=g.awards.marks[i];
    if(!marks.length)return "";
    return '<div class="owned-marks">'+[...marks].sort((a,b)=>b-a).map(code=>crestBadge(i,code,false)).join("")+'</div>';
  }
  function scrollShelf(){
    return '<section class="panel page-panel"><div class="panel-head">'+head("scroll","비전 두루마리")+'<span class="sub-meta">'+Object.keys(g.awards.scrolls).length+' / '+SCROLLS.length+'종</span></div><div class="scroll-shelf">'+SCROLLS.map((name,i)=>{
      const hand=g.awards.scrolls[i];
      const condition=i>=6?TRIOS[i-6].map(n=>BRANCHES[n].han).join("")+" 세 종 공명":i===5?'甲寅 세 기둥 + 乙卯 한 기둥':ELEMENTS[i].name+' 여덟 글자';
      return '<button class="scroll-item" data-scroll="'+i+'" '+(hand?'':'disabled')+'>'+icon(hand?"scroll":"lock")+'<b>'+name+'</b><small>'+(hand?fmt(analyze(hand).score)+'점 · 다시 보기':condition)+'</small></button>';
    }).join("")+'</div></section>';
  }
  function openReward(hand,mode,showId){
    const a=mode==="live"?boardAnalysis(hand):analyze(hand),special=a.scrollIds.includes(5)&&showId!==0;
    const element=a.harmony?.element??a.elements.indexOf(8);
    const accent=element>=0?ELEMENTS[element].color:"#a47a32";
    const subjects=[...new Set(hand.map(id=>CYCLE[id].animal))];
    const title=showId===undefined?awardName(a):SCROLLS[showId];
    const demo=mode==="demo",woodDemo=demo&&special;
    const status=demo?"예시 명식 · 미리보기":mode==="archive"?"소장한 두루마리":"명식 확정";
    const sceneClass=special?" wood-art":"";
    const figures=special?"":'<div class="award-animals">'+subjects.map(i=>img(i)).join("")+'</div>';
    const seals=a.aligned.map(i=>CYCLE[hand[i]].animal);
    const chips=[...a.crests.map(c=>crestBadge(c.animal,c.code,true)),...[...new Set(seals)].map(i=>crestBadge(i,0,true)),
      ...(a.harmony?.level>0?a.harmony.members.map(i=>crestBadge(i,100+a.harmony.element,true)):[]),
      ...a.scrollIds.map(i=>'<span>' +SCROLLS[i]+'</span>')].join("");
    const sequence=a.bonuses.map((b,i)=>{
      const title=b.key[0]==="a"&&a.crests.length?a.crests.map(crestName).join(" · "):info[b.key].label;
      const desc=b.key[0]==="a"&&a.crests.length?a.crests.map(c=>ANIMALS[c.animal]+' '+CRESTS[c.count]+' '+REWARDS.animal[c.count]+'점 × 같은 천간 오행 '+c.stars+'칸').join(' / '):b.detail;
      return '<li style="--delay:'+i*100+'ms"><span>'+title+'<small>'+desc+'</small></span><b>'+(b.factor===1?'+'+fmt(b.points):'×'+b.factor)+'</b></li>';
    }).join("");
    const demoNav=demo?'<div class="demo-choices"><button data-demo="wood" aria-pressed="'+woodDemo+'">호랑이 셋과 토끼</button><button data-demo="t'+(woodDemo?1:a.crests[0].stars)+'" aria-pressed="'+!woodDemo+'">호랑이 넷</button></div>'+
      (woodDemo?'':'<div class="demo-stars"><span>겹친 천간 오행</span>'+[1,2,3,4].map(n=>'<button data-demo="t'+n+'" aria-pressed="'+(n===a.crests[0].stars)+'">'+n+'칸</button>').join("")+'</div>'):'';
    openDialog(status,demoNav+'<article class="reveal" style="--aura:'+accent+'"><div class="reveal-art'+sceneClass+'">'+figures+'<div class="reveal-name"><small>'+hand.map(id=>CYCLE[id].word).join("　")+'</small><h3>'+title+'</h3>'+(special?'<span class="scroll-odds">첫 추첨 확률 324만 분의 1</span>':'')+'</div></div><div class="reveal-body"><ul class="reveal-steps">'+sequence+'</ul><div class="reveal-total"><span>'+fmt(a.subtotal)+' × '+a.multiplier+'</span><b>'+fmt(a.score)+'<small>점</small></b></div>'+
      (chips?'<div class="owned-marks">'+chips+'</div>':'')+'</div></article><p class="award-note">'+(demo?'체험 명식은 플레이 기록에 저장되지 않습니다.':mode==="archive"?'이 두루마리를 연 명식 중 가장 높은 점수를 기록한 순간입니다.':'도감에 기록했습니다. 새로 얻은 문장과 두루마리 '+g.awards.lastNew+'종')+'</p>');
  }
  function demoReward(which){
    if(which==="wood")return openReward(WOOD_HAND,"demo");
    const hand={t1:[50,2,14,26],t2:[50,50,2,14],t3:[50,50,50,2],t4:[50,50,50,50]}[which];
    if(hand)openReward(hand,"demo");
  }
  function armyStrip(){
    return '<section class="panel army-panel"><div class="panel-head">'+head("paw","내 동물 군단")+'<div class="army-meta"><span>일반 <b>'+fmt(sum(g.army))+'</b></span><span>영수 <b>'+fmt(sum(g.spirits))+'</b></span></div></div><div class="army-strip">'+
      ANIMALS.map((name,i)=>'<button class="beast-mini '+(g.army[i]+g.spirits[i]?"owned":"")+'" data-animal="'+i+'" aria-label="'+name+' 일반 '+g.army[i]+'마리, 영수 '+g.spirits[i]+'마리">'+img(i)+'<span>'+name+'</span><b>× '+fmt(g.army[i])+'</b>'+(g.spirits[i]?'<small>영수 '+g.spirits[i]+'</small>':'')+'</button>').join("")+'</div></section>';
  }
  function playPage(){
    const a=boardAnalysis(g.hand);
    const award=latestReward()?'<div class="wave-award"><div><small>확정 점수 · '+fmt(a.subtotal)+' × '+a.multiplier+'</small><b>'+fmt(a.score)+'점</b></div><div><strong>'+awardName(a)+'</strong><small>새로 획득 '+g.awards.lastNew+'종</small><button class="award-link" data-replay>보상 다시 보기</button></div></div>':'';
    const gain=g.confirmed?'<div class="summon-result"><h3>소환 완료 · <strong class="gain-number">'+sum(g.lastGain)+'마리</strong> <small> / 누적 '+fmt(g.summoned)+'마리</small></h3><div class="gain-line">'+g.lastGain.flatMap((n,i)=>n?['<span>'+ANIMALS[i]+' ×'+n+'</span>']:[]).join("")+'</div></div>':'';
    return '<div class="play-grid"><section class="panel board"><div class="panel-head">'+head("cards","사주 명식",'<span class="han-sub">四柱命式</span>')+
      '<div class="roll-control">'+icon("reroll")+'무한 리롤 <b class="roll-n" aria-hidden="true">∞</b><span class="roll-cap">사용 '+fmt(g.spent)+'회</span></div></div>'+
      boardGrid(a)+polarityPanel()+trioGuide(g.hand,a,true)+gain+award+'<button id="summon" class="summon">'+icon(g.confirmed?"cards":"spark")+
      (g.confirmed?'다음 웨이브 시작':'명식 확정 및 소환<span class="summon-count">예상 '+a.total+'마리</span>')+'</button>'+comparison(a)+'</section><aside class="side">'+elementPanel(a)+bonusPanel(a)+'</aside></div>'+armyStrip();
  }
  function metric(label,n,unit){return '<div class="stat-tile"><span>'+label+'</span><b>'+fmt(n)+'</b><small>'+unit+'</small></div>';}
  function armyPage(){
    return '<div class="stat-tiles">'+metric("누적 소환",g.summoned,"마리")+metric("일반 동물",sum(g.army),"마리")+metric("합성 영수",g.fused,"마리")+metric("도감 수집",g.army.filter((n,i)=>n+g.spirits[i]>0).length,"/ 12종")+metric("이번 웨이브",g.lastGain?sum(g.lastGain):0,"마리")+'</div>'+
      '<section class="panel page-panel"><div class="panel-head">'+head("paw","십이지 동물")+'</div><p class="section-note">같은 동물 2·3·4마리는 은장·금장·왕관을 얻습니다. 그 동물들 위에서 가장 많이 겹친 천간 오행 수가 별의 수입니다.</p><div class="beast-grid">'+ANIMALS.map((name,i)=>'<article class="beast-tile">'+img(i)+'<h3>'+name+' <small>'+BRANCHES[i].han+'</small></h3><p>일반 '+g.army[i]+' · '+SPIRITS[i]+' '+g.spirits[i]+'</p>'+collection(i)+'<button data-fuse="'+i+'" '+(g.army[i]<3?'disabled':'')+' aria-label="'+name+' 3마리 합성">영수 합성</button></article>').join("")+
      '</div></section>'+scrollShelf()+'<section class="panel page-panel"><div class="panel-head">'+head("lock","사신수")+'</div><div class="lock-grid">'+["청룡","주작","백호","현무"].map(x=>'<div class="lock-cell">'+icon("lock")+x+'<small>구현 예정</small></div>').join("")+'</div></section>';
  }
  function ruleRows(makeRow,colspan){
    return GROUPS.map((name,gid)=>'<tr class="category"><th colspan="'+colspan+'" scope="colgroup">'+name+'</th></tr>'+RULES.filter(r=>r[2]===gid).map(makeRow).join("")).join("");
  }
  function cumulativeStats(){
    const aggregates=[
      ["천간 같은 오행 2개 이상",["s2","sp","s3","s4"]],["천간 같은 오행 3개 이상",["s3","s4"]],
      ["지지 같은 동물 2마리 이상",["a2","a3","a4"]],["지지 같은 동물 3마리 이상",["a3","a4"]]
    ];
    const rows=aggregates.map(([label,keys])=>{
      const exact=sum(keys.map(k=>THEORY[k])),actual=sum(keys.map(k=>g.counts[k]||0));
      return '<tr><th scope="row">'+label+'</th><td>'+percent(exact,SPACE)+'</td><td>'+percent(actual,g.waves)+'</td><td>'+fmt(actual)+'회</td></tr>';
    }).join("");
    return '<details class="prob-detail"><summary>상위 단계를 포함한 누적 확률</summary><p>최소 조건을 만족한 모든 웨이브의 비율입니다. 천간 2개 이상에는 두 쌍도 포함합니다.</p><div class="table-scroll"><table><thead><tr><th>조건</th><th>이론 확률</th><th>실제 확정 비율</th><th>발생 횟수</th></tr></thead><tbody>'+rows+'</tbody></table></div></details>';
  }
  function statsPage(){
    return '<p class="jokbo-entry"><a class="award-link" href="jokbo.html">명식 족보 · 전체 조합 확률</a></p><div class="stat-tiles">'+metric("확정 웨이브",g.waves,"회")+metric("사용한 리롤",g.rolls,"회")+metric("조합 보너스",sum(Object.values(g.counts)),"회")+metric("누적 소환",g.summoned,"마리")+metric("합성 영수",g.fused,"마리")+'</div>'+
      '<section class="panel page-panel"><div class="panel-head">'+head("stats","조합별 확률 대시보드")+'<span class="sub-meta">최고 명식 '+fmt(g.awards.best)+'점</span></div><p class="section-note">이론 확률은 리롤 전 12,960,000개 명식의 분포입니다. 실제 비율은 직접 확정한 '+fmt(g.waves)+'개 명식을 기준으로 하며, 리롤 전략에 따라 달라집니다.</p><div class="table-scroll"><table class="data-table"><thead><tr><th>조합</th><th>이론 확률</th><th>실제 확정 비율</th><th>발생 횟수</th></tr></thead><tbody>'+
      ruleRows(([key,label])=>'<tr><th scope="row">'+label+'</th><td>'+percent(THEORY[key],SPACE)+'</td><td class="em">'+percent(g.counts[key]||0,key==="season"?g.waves-g.seasonStart:g.waves)+'</td><td>'+fmt(g.counts[key]||0)+'회</td></tr>',4)+'</tbody></table></div><p class="details-foot">각 계열은 최고 단계로 집계합니다. 천간의 두 쌍은 독립 항목입니다. 방합은 새 규칙 적용 후 확정한 '+fmt(g.waves-g.seasonStart)+'개 명식에서 집계합니다.</p>'+cumulativeStats()+'</section>';
  }
  function simPage(){
    const selected=simData?.cap??g.limit, rows=simData?.rows, result=rows?.[selected];
    const controls='<section class="panel page-panel"><div class="panel-head">'+head("sim","대량 시뮬레이션")+'</div><div class="sim-controls"><label class="form-label">리롤 전략<span class="select-wrap"><select id="mode" class="sim-select" '+(simRunning?"disabled":"")+'>'+Object.entries(MODES).map(([k,[label]])=>'<option value="'+k+'" '+(simMode===k?'selected':'')+'>'+label+'</option>').join("")+'</select></span></label><div class="form-label">실행할 웨이브<div class="button-set">'+[100,1000,10000].map(n=>'<button class="action-btn" data-run="'+n+'" '+(simRunning?'disabled':'')+'>'+fmt(n)+'웨이브</button>').join("")+'</div></div></div><p class="section-note sim-desc">'+MODES[simMode][1]+' 기본으로 표시할 결과는 리롤 '+g.limit+'회입니다.</p></section>';
    let contents='<div class="sim-empty">전략과 웨이브 수를 선택하면 조합별 결과가 표시됩니다.</div>';
    if(simRunning)contents='<p class="section-note" role="status">명식 추첨 중 · '+fmt(simDone)+' / '+fmt(simSize)+'웨이브</p><progress class="sim-progress" value="'+simDone+'" max="'+simSize+'"></progress>';
    else if(simData)contents='<div class="sim-result-head"><h3>'+MODES[simData.mode][0]+' · '+fmt(simData.size)+'웨이브</h3><label class="form-label"><span class="select-wrap"><select class="sim-select" id="result-cap" aria-label="결과 리롤 한도">'+[0,1,2,3].map(n=>'<option value="'+n+'" '+(n===selected?'selected':'')+'>리롤 '+n+'회 결과</option>').join("")+'</select></span></label></div>'+
      '<div class="sim-summary"><span>웨이브당 평균 소환 <b>'+ (result.total/simData.size).toFixed(2)+'마리</b></span><span>실제 사용 리롤 <b>'+fmt(result.rolls)+'회</b></span><span>평균 명식 <b>'+(result.score/simData.size).toFixed(1)+'점</b></span><span>최고 명식 <b>'+fmt(result.best)+'점</b></span></div>'+
      '<p class="section-note">각 열은 같은 시작 명식에 리롤 한도만 다르게 적용한 결과입니다. 발생 횟수는 선택한 '+selected+'회 한도를 기준으로 합니다.</p><div class="table-scroll"><table class="data-table"><thead><tr><th>조합</th>'+[0,1,2,3].map(n=>'<th class="'+(selected===n?'sim-cap':'')+'">리롤 '+n+'회</th>').join("")+'<th>발생 횟수</th></tr></thead><tbody>'+
      ruleRows(([key,label])=>'<tr><th scope="row">'+label+'</th>'+rows.map((r,i)=>'<td class="'+(i===selected?'sim-cap':'')+'">'+percent(r.counts[key]||0,simData.size)+'</td>').join("")+'<td>'+fmt(result.counts[key]||0)+'회</td></tr>',6)+'</tbody></table></div>';
    return controls+'<section class="panel page-panel"><div class="panel-head">'+head("stats","시뮬레이션 결과")+'</div>'+contents+'</section>';
  }
  async function simulate(size){
    if(simRunning)return;
    const mode=simMode,cap=g.limit,rows=Array.from({length:4},simAccumulator);
    simRunning=true;simSize=size;simDone=0;
    while(simDone<size){
      if(tab()==="sim")render();
      await new Promise(r=>setTimeout(r,0));
      const end=Math.min(size,simDone+400);
      for(;simDone<end;simDone++)sampleSimulation(rows,mode);
    }
    simData={mode,cap,size,rows};simRunning=false;
    if(tab()==="sim")render();
    toast(fmt(size)+"웨이브 시뮬레이션 완료");
  }
  function openDialog(title,body,animal=null){
    modal.classList.toggle('ceremony',body.includes('class="reveal"'));dialogAnimal=animal;$("#dialog-title").textContent=title;$("#dialog-body").innerHTML=body;
    if(!modal.open)modal.showModal();
  }
  function settings(){
    openDialog("게임 설정",'<p>시뮬레이션 기본 리롤 횟수</p><div class="limit-options">'+[0,1,2,3].map(n=>'<button data-limit="'+n+'" aria-pressed="'+(g.limit===n)+'" class="'+(g.limit===n?'active':'')+'">'+n+'회</button>').join("")+'</div><p>다음 시뮬레이션에서 먼저 볼 결과를 선택하세요. 연습 플레이에서는 명식을 확정할 때까지 무한 리롤할 수 있습니다.</p>');
  }
  function animalDialog(i){
    openDialog(ANIMALS[i]+" · "+BRANCHES[i].han,'<div class="detail-beast">'+img(i)+'<div><p>일반 동물 <b>'+g.army[i]+'마리</b></p><p>'+SPIRITS[i]+' <b>'+g.spirits[i]+'마리</b></p></div></div>'+collection(i)+'<p class="dialog-note">'+ANIMALS[i]+' 3마리를 합성하면 '+SPIRITS[i]+' 1마리를 얻습니다.</p><button class="action-btn modal-action" data-fuse="'+i+'" '+(g.army[i]<3?'disabled':'')+'>영수 합성 · 재료 '+g.army[i]+' / 3</button>',i);
  }
  function guide(){
    const download=location.protocol==="file:"?"":'<a download class="small-link" href="cheonmyeongrok.zip">오프라인 게임 다운로드</a>';
    openDialog("게임 안내",'<ol><li>웨이브마다 유효한 60갑자에서 네 기둥을 독립적으로 뽑습니다.</li><li>각 글자 칸 안쪽 맨 아래의 작은 회전 화살표는 그 한 칸을, 행 오른쪽 화살표는 천간 또는 지지 네 칸을 돌립니다. 명식칸 아래의 리롤 버튼은 바로 위 기둥의 두 글자를, 오른쪽 위 명식 화살표는 여덟 글자를 돌립니다. 리롤 버튼을 누를 때마다 1회로 기록하며 연습은 무제한입니다. 천간과 지지의 오행이 같으면 두 칸 사이에 ✦ 공명이 표시됩니다.</li><li>글자 칸을 누르면 해당 기둥의 지지 후보 여섯 종과 음양을 바꾼 뒤의 후보를 볼 수 있습니다. 같은 오행에서도 양 칸은 밝게, 음 칸은 어둡게 표시합니다. 기둥 위 음양 문양은 현재 음·양을 표시합니다. 누르면 리롤 횟수를 쓰지 않고 각 글자의 오행을 유지한 채 두 글자를 반대 음양의 짝으로 바꿉니다. 확정 전까지 다시 눌러 원래 기둥으로 돌아올 수 있습니다.</li><li>같은 동물이 2·3·4마리면 은장·금장·왕관을 얻습니다. 해당 동물의 천간에서 같은 오행이 겹칠수록 별이 늘어납니다. 기둥 공명마다 50점과 해당 종의 공명인을 얻습니다. 여덟 글자 한 오행은 점수 4배와 비전 두루마리를 엽니다. 명식을 확정하면 동물 4마리와 완성한 보상을 받습니다. 같은 동물 3마리를 영수 1마리로 합성할 수 있습니다.</li><li>삼합은 세 동물의 개별 공명을 맞출수록 보상이 커지고 방합은 계절 속성의 공명 보상을 두 배로 만듭니다. 확률 기록에서 실전 비율을 확인하고, 시뮬레이션에서 리롤 전략을 비교하세요.</li></ol><button class="award-link" data-demo="wood">예시 명식 체험</button> <button class="award-link" data-trio-demo="0">삼합 강화 비교</button><div class="guide-downloads"><a class="small-link" href="README.md" download>규칙과 테스트 결과</a>'+download+'</div>');
  }
  function animateGain(){
    const number=view.querySelector(".gain-number");
    if(!number||matchMedia("(prefers-reduced-motion: reduce)").matches)return;
    const total=sum(g.lastGain),start=performance.now();
    const tick=now=>{
      if(!number.isConnected)return;
      const t=Math.min(1,(now-start)/450);
      number.textContent=Math.round(total*(1-(1-t)**3))+"마리";
      if(t<1)requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }
  function effect(roll=null){
    const board=$(".board");if(!board)return;
    if(roll)board.querySelectorAll("[data-glyph]").forEach(card=>{
      if(roll.index!==null&&Number(card.dataset.select)!==roll.index)return;
      if(roll.part==="pillar"||roll.part===card.dataset.glyph)card.querySelector(".half").classList.add("roll-flash");
    });
    if(!g.confirmed)return;
    const rare=analyze(g.hand).bonuses.find(b=>["s4","a3","a4","tri","season","e6","e7","e8","p4"].includes(b.key));
    if(rare){board.classList.add("rare-glow","shake");toast("✦ "+info[rare.key].label+" · "+rare.detail);}
  }
  function focusAction(selector){view.querySelector(selector)?.focus({preventScroll:true});}
  document.addEventListener("click",event=>{
    const b=event.target.closest("button");if(!b||b.disabled)return;
    if(b.dataset.trioDemo!==undefined){
      const level=Number(b.dataset.trioDemo);trioExample(level);
      modal.querySelector('[data-trio-demo="'+level+'"]').focus({preventScroll:true});
      return;
    }
    if(b.dataset.demo!==undefined){
      const choice=b.dataset.demo;
      demoReward(choice);
      modal.querySelector('[data-demo="'+choice+'"]')?.focus({preventScroll:true});
      return;
    }
    if(b.dataset.replay!==undefined&&latestReward())return openReward(g.hand,"live");
    if(b.dataset.scroll!==undefined){
      const id=Number(b.dataset.scroll),hand=g.awards.scrolls[id];
      if(hand)openReward(hand,"archive",id);
      return;
    }
    if(b.id==="settings")return settings();
    if(b.id==="guide")return guide();
    if(b.id==="close")return modal.close();
    if(b.dataset.limit!==undefined){g.limit=Number(b.dataset.limit);save();render();settings();modal.querySelector('[data-limit="'+g.limit+'"]').focus();return;}
    if(b.dataset.animal!==undefined)return animalDialog(Number(b.dataset.animal));
    if(b.dataset.fuse!==undefined){
      const i=Number(b.dataset.fuse);
      if(fuse(g,i)){save();render();if(modal.open&&dialogAnimal===i)animalDialog(i);else focusAction('[data-fuse="'+i+'"]:enabled');toast(SPIRITS[i]+" 1마리 합성 완료");}
      return;
    }
    if(b.dataset.run!==undefined){simulate(Number(b.dataset.run));return;}
    if(b.dataset.select!==undefined){
      g.selected=Number(b.dataset.select);save();render();
      focusAction('[data-select="'+g.selected+'"][data-glyph="'+b.dataset.glyph+'"]');return;
    }
    if(b.dataset.flip!==undefined){
      const i=Number(b.dataset.flip);
      if(flipPolarity(g,i)){
        save();render();effect(g.lastRoll);focusAction('#'+b.id);
      }
      return;
    }
    if(b.dataset.reroll!==undefined){
      const index=b.dataset.reroll==="all"?null:Number(b.dataset.reroll);
      const part=b.dataset.rollPart;
      if(reroll(g,index,Math.random,part)){
        save();render();effect(g.lastRoll);
        const target='[data-reroll="'+b.dataset.reroll+'"][data-roll-part="'+part+'"]';
        focusAction(b.classList.contains("hint-roll")&&view.querySelector(".hint-roll"+target)?".hint-roll"+target:".pillars "+target);
      }
      return;
    }
    if(b.id==="summon"){
      const wasConfirmed=g.confirmed;
      if(wasConfirmed)nextWave(g);else confirmHand(g);
      save();render();effect();focusAction("#summon");
      if(!wasConfirmed){
        animateGain();
        const a=analyze(g.hand);
        if(a.scrollIds.length||a.crests.some(c=>c.count>=3))openReward(g.hand,"live");
      }
    }
  });
  document.addEventListener("change",e=>{
    if(e.target.id==="mode"){simMode=e.target.value;render();$("#mode").focus();}
    if(e.target.id==="result-cap"&&simData){simData.cap=Number(e.target.value);render();$("#result-cap").focus();}
  });
  modal.addEventListener("click",e=>{if(e.target===modal){const r=modal.getBoundingClientRect();if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)modal.close();}});
  window.addEventListener("hashchange",()=>{render();window.scrollTo(0,0);});
  window.addEventListener("storage",e=>{if(e.key===storageKey){g=loadGame();render();if(modal.open){if(dialogAnimal!==null)animalDialog(dialogAnimal);else if($("#dialog-title").textContent==="게임 설정")settings();}}});
  render();save();
}
