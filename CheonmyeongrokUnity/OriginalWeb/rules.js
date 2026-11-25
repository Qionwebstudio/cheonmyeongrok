"use strict";

const ELEMENTS = [
  {name:"목", han:"木", color:"#27834E"}, {name:"화", han:"火", color:"#B33F35"},
  {name:"토", han:"土", color:"#657180"}, {name:"금", han:"金", color:"#A47A32"},
  {name:"수", han:"水", color:"#2863A6"}
];
const STEMS = Array.from("甲乙丙丁戊己庚辛壬癸", (han,i) =>
  ({han, name:"갑을병정무기경신임계"[i], e:Math.floor(i/2), yang:i%2===0}));
const ANIMALS = ["쥐","소","호랑이","토끼","용","뱀","말","양","원숭이","닭","개","돼지"];
const SPIRITS = ["영쥐","영소","영호","영토끼","영룡","영뱀","영마","영양","영원숭이","영계","영견","영돼지"];
const BRANCHES = Array.from("子丑寅卯辰巳午未申酉戌亥", (han,i) =>
  ({han, name:"자축인묘진사오미신유술해"[i], animal:ANIMALS[i], e:[4,2,0,0,2,1,1,2,3,3,2,4][i], yang:i%2===0}));
const CYCLE = Array.from({length:60}, (_,i) => ({
  s:STEMS[i%10], b:BRANCHES[i%12], animal:i%12, word:STEMS[i%10].han+BRANCHES[i%12].han
}));
const TRIOS = [[8,0,4],[11,3,7],[2,6,10],[5,9,1]];
const TRIO_ELEMENTS = [4,0,1,3];
const SEASONS = [
  {members:[2,3,4],element:0,name:"인묘진 · 봄"},
  {members:[5,6,7],element:1,name:"사오미 · 여름"},
  {members:[8,9,10],element:3,name:"신유술 · 가을"},
  {members:[11,0,1],element:4,name:"해자축 · 겨울"}
];
const ROLL_PARTS={pillar:"기둥",stem:"천간",branch:"지지"};
// Keeping one character restricts the pool to a parity-compatible subset of the 60-cycle.
const BY_BRANCH=BRANCHES.map((_,i)=>CYCLE.flatMap((c,id)=>c.animal===i?[id]:[]));
const BY_STEM=STEMS.map(s=>CYCLE.flatMap((c,id)=>c.s===s?[id]:[]));
// Earth has two branches of each polarity. Keep each game pairing reversible.
const OPPOSITE_BRANCH=new Map(["子亥","丑辰","寅卯","巳午","未戌","申酉"].flatMap(([a,b])=>[[a,b],[b,a]]));
const OPPOSITE_PILLAR=CYCLE.map(({s,b})=>CYCLE.findIndex(c=>
  c.s.e===s.e && c.s.yang!==s.yang && c.b.han===OPPOSITE_BRANCH.get(b.han)));
const PILLARS = ["연주","월주","일주","시주"];
const REWARDS = {
  stem:{2:30,3:90,4:200}, stemPairs:70, stemDiverse:40,
  animal:{2:100,3:300,4:800}, animalDiverse:40, pillar:50,
  trio:200, sharedPerMember:50, season:100, resonance:{4:1.25,5:1.5,6:2,7:3,8:4}
};
const CRESTS = ["","","은장","금장","왕관"];
const SCROLLS = ["목의 대각성","화의 대각성","토의 대각성","금의 대각성","수의 대각성","녹림의 맹세",...TRIO_ELEMENTS.map(e=>ELEMENTS[e].name+"국 삼중 공명")];
const WOOD_HAND = ["甲寅","甲寅","甲寅","乙卯"].map(word=>CYCLE.findIndex(card=>card.word===word));
const GROUPS = ["천간 오행","지지 동물","천지 공명"];
const RULES = [
  ...[2,3,4].map(n=>["s"+n,"같은 오행 "+n+"개",0,"layers"]),
  ["sp","오행 두 쌍",0,"layers"],["sd","서로 다른 오행 4개",0,"layers"],
  ...[2,3,4].map(n=>["a"+n,"같은 동물 "+n+"마리",1,"paw"]),
  ["ad","서로 다른 동물 4종",1,"paw"],["tri","삼합 완성",1,"tri"],["season","방합 완성",1,"elements"],
  ...[4,5,6,7,8].map(n=>["e"+n,"동일 오행 "+n+"글자",2,"spark"]),
  ...[1,2,3,4].map(n=>["p"+n,"공명 기둥 "+n+"개",2,"diamond"])
];
const info = Object.fromEntries(RULES.map(([key,label,group,icon])=>[key,{label,group,icon}]));
const zeros = n=>Array(n).fill(0);
const draw = (rng=Math.random)=>Math.floor(rng()*60);
function deal(rng=Math.random){return Array.from({length:4},()=>draw(rng));}

function analyze(hand,formationRules=true){
  const stems=zeros(5), beasts=zeros(12), elements=zeros(5), aligned=[];
  for (const [i,id] of hand.entries()){
    const {s,b,animal} = CYCLE[id];
    stems[s.e]++; beasts[animal]++; elements[s.e]++; elements[b.e]++;
    if(s.e===b.e) aligned.push(i);
  }
  const bonuses=[];
  function add(key,detail,points,factor=1){
    bonuses.push({key,detail,points,factor});
  }
  const stemMax=Math.max(...stems), animalMax=Math.max(...beasts);
  const nameElements = (counts,n)=>ELEMENTS.filter((_,i)=>counts[i]===n).map(x=>x.name).join("·");
  if(stemMax===1) add("sd","서로 다른 네 오행",REWARDS.stemDiverse);
  else if(stems.filter(n=>n===2).length===2) add("sp",nameElements(stems,2)+" 각 2개",REWARDS.stemPairs);
  else add("s"+stemMax,nameElements(stems,stemMax)+" "+stemMax+"개",REWARDS.stem[stemMax]);

  const crests=[];
  for(const [animal,count] of beasts.entries()){
    if(count<2) continue;
    const colors=zeros(5);
    for(const id of hand) if(CYCLE[id].animal===animal) colors[CYCLE[id].s.e]++;
    const stars=Math.max(...colors);
    crests.push({animal,count,stars,code:count*10+stars,colors:nameElements(colors,stars),
      points:REWARDS.animal[count]*stars});
  }
  if(animalMax===1) add("ad","지지 네 종류",REWARDS.animalDiverse);
  else add("a"+animalMax,crests.map(c=>ANIMALS[c.animal]+" "+CRESTS[c.count]+" · "+c.stars+"성").join(" / "),
    crests.reduce((n,c)=>n+c.points,0));
  // Each distinct animal contributes one column, including when a fourth card repeats it.
  const representativeSlots=members=>members.map(animal=>
    aligned.find(i=>CYCLE[hand[i]].animal===animal)??hand.findIndex(id=>CYCLE[id].animal===animal));
  const trioIndex=TRIOS.findIndex(members=>members.every(animal=>beasts[animal]>0));
  let harmony=null;
  if(trioIndex>=0&&formationRules){
    const members=TRIOS[trioIndex],element=TRIO_ELEMENTS[trioIndex];
    // Choose an aligned representative when a branch occupies two columns.
    const slots=representativeSlots(members);
    const level=slots.filter(i=>aligned.includes(i)).length;
    const name=members.map(animal=>BRANCHES[animal].han).join("")+" "+ELEMENTS[element].name+"국";
    const shared=level*(members.length-1)*REWARDS.sharedPerMember;
    harmony={members,slots,element,level,name,shared,index:trioIndex};
    add("tri",name+" · 공명 "+level+"/3 · 공유 +"+shared,REWARDS.trio+shared);
  }
  if(trioIndex>=0&&!formationRules)add("tri",TRIOS[trioIndex].map(i=>BRANCHES[i].han).join(""),REWARDS.trio);
  const seasonGroup=formationRules&&SEASONS.find(group=>group.members.every(animal=>beasts[animal]>0));
  const season=seasonGroup?{...seasonGroup,slots:representativeSlots(seasonGroup.members)}:null;
  if(season){
    const seasonal=aligned.filter(i=>CYCLE[hand[i]].b.e===season.element).length;
    add("season",season.name+" · "+ELEMENTS[season.element].name+" 공명 "+seasonal+"칸 × 2",
      REWARDS.season+seasonal*REWARDS.pillar);
  }
  if(aligned.length) add("p"+aligned.length,aligned.map(i=>PILLARS[i]+" "+CYCLE[hand[i]].b.animal).join(" · "),REWARDS.pillar*aligned.length);
  const peak=Math.max(...elements), multiplier=REWARDS.resonance[peak]||1;
  if(peak>=4)add("e"+peak,nameElements(elements,peak)+" "+peak+"글자",0,multiplier);
  const subtotal=bonuses.reduce((n,b)=>n+b.points,0);
  const element=peak===8?elements.indexOf(8):-1;
  const scrollIds=element<0?[]:[element];
  if(element===0 && beasts[2]===3 && beasts[3]===1)scrollIds.push(5);
  if(harmony?.level===3)scrollIds.push(6+trioIndex);
  return {elements,aligned,bonuses,crests,harmony,season,subtotal,multiplier,score:Math.round(subtotal*multiplier),scrollIds,total:hand.length};
}
function summon(hand){return hand.map(id=>CYCLE[id].animal);}
function newAwards(){
  return {marks:Array.from({length:12},()=>[]),scrolls:{},best:0,scoredWave:0,lastNew:0};
}
function recordAwards(g,a){
  const awards=g.awards, previous=awards.best;
  let discoveries=0;
  function mark(animal,code){
    const marks=awards.marks[animal];
    if(!marks.includes(code)){marks.push(code);discoveries++;}
  }
  for(const i of a.aligned)mark(CYCLE[g.hand[i]].animal,0);
  for(const c of a.crests)mark(c.animal,c.code);
  if(a.harmony?.level>0)for(const animal of a.harmony.members)mark(animal,100+a.harmony.element);
  for(const id of a.scrollIds){
    const previousHand=awards.scrolls[id];
    if(!previousHand)discoveries++;
    if(!previousHand || a.score>analyze(previousHand).score)awards.scrolls[id]=g.hand.slice();
  }
  awards.best=Math.max(previous,a.score);
  awards.scoredWave=g.waves;awards.lastNew=discoveries;
}
const MODES = {
  none:["리롤 없음","첫 명식을 그대로 확정합니다."],
  stem:["천간 동일 오행 최대화","가장 많은 천간 오행을 보존하고, 다른 기둥을 다시 뽑습니다."],
  animal:["지지 동일 동물 최대화","가장 많은 지지 동물을 보존하고, 다른 기둥을 다시 뽑습니다."],
  trio:["삼합 완성 우선","삼합을 모은 뒤 지지를 보존하고 세 구성 동물의 공명을 완성합니다."]
};
function chooseReroll(hand,mode){
  if(mode==="none") return -1;
  if(mode==="trio"){
    const animals=hand.map(id=>CYCLE[id].animal);
    let best=[],score=-1;
    for(const trio of TRIOS){
      const count=trio.filter(a=>animals.includes(a)).length;
      if(count>score){score=count;best=trio;}
    }
    if(score===3) return -1;
    const kept=new Set(best.map(a=>animals.indexOf(a)).filter(i=>i>=0));
    return hand.findIndex((_,i)=>!kept.has(i));
  }
  const values=hand.map(id=>mode==="stem"?CYCLE[id].s.e:CYCLE[id].animal);
  const counts=values.map(v=>values.filter(x=>x===v).length);
  const target=values[counts.indexOf(Math.max(...counts))];
  return values.findIndex(v=>v!==target);
}
// The saved limit selects the default simulation result. Practice tracks every roll.
function newGame(limit=2,rng=Math.random){
  return {version:1,awards:newAwards(),seasonStart:0,limit,hand:deal(rng),spent:0,confirmed:false,selected:null,lastRoll:null,
    waves:0,rolls:0,summoned:0,fused:0,army:zeros(12),spirits:zeros(12),counts:{},lastGain:null};
}
function rollHand(hand,index,part,rng){
  return hand.map((id,i)=>{
    if(index!==null && index!==i)return id;
    if(part==="pillar")return draw(rng);
    const pool=part==="stem"?BY_BRANCH[CYCLE[id].animal]:BY_STEM[id%10];
    return pool[Math.floor(rng()*pool.length)];
  });
}
function reroll(g,index,rng=Math.random,part="pillar"){
  if(g.confirmed||!Object.hasOwn(ROLL_PARTS,part))return false;
  if(index!==null&&(!Number.isInteger(index)||index<0||index>3))return false;
  const before=g.hand;
  g.hand=rollHand(before,index,part,rng);
  g.lastRoll={before,index,part};
  g.selected=index;
  g.spent++;
  g.rolls++;
  return true;
}
function flipPolarity(g,index){
  if(g.confirmed||!Number.isInteger(index)||index<0||index>=g.hand.length)return false;
  const before=g.hand;
  g.hand=before.slice();
  g.hand[index]=OPPOSITE_PILLAR[before[index]];
  g.selected=index;
  g.lastRoll={before,index,part:"pillar",flip:true};
  return true;
}
function confirmHand(g){
  if(g.confirmed)return false;
  const a=analyze(g.hand), gain=zeros(12);
  for(const animal of summon(g.hand)){gain[animal]++;g.army[animal]++;}
  for(const b of a.bonuses)g.counts[b.key]=(g.counts[b.key]||0)+1;
  g.lastGain=gain;g.waves++;g.summoned+=a.total;g.confirmed=true;recordAwards(g,a);return true;
}
function nextWave(g,rng=Math.random){
  if(!g.confirmed)return false;
  g.hand=deal(rng);g.spent=0;g.confirmed=false;g.selected=null;g.lastRoll=null;g.lastGain=null;return true;
}
function fuse(g,i){
  if(!Number.isInteger(i)||i<0||i>=12||g.army[i]<3)return false;
  g.army[i]-=3;g.spirits[i]++;g.fused++;return true;
}
function simAccumulator(){return {counts:{},total:0,rolls:0,score:0,best:0};}
function sampleSimulation(result, mode, rng=Math.random){
  let hand=deal(rng);
  let a=analyze(hand), spent=0, finished=false;
  for(let cap=0;cap<4;cap++){
    if(cap>0&&!finished){
      let index=chooseReroll(hand,mode),part="pillar";
      if(mode==="trio"&&a.harmony){
        index=a.harmony.slots.find(i=>!a.aligned.includes(i))??-1;
        part="stem";
      }
      if(index<0)finished=true;
      else{hand=rollHand(hand,index,part,rng);a=analyze(hand);spent++;}
    }
    const row=result[cap];row.total+=a.total;row.rolls+=spent;row.score+=a.score;row.best=Math.max(row.best,a.score);
    for(const b of a.bonuses)row.counts[b.key]=(row.counts[b.key]||0)+1;
  }
}
// Exact counts for 60^4 ordered hands, generated and independently checked during development.
const THEORY = {"s2":7464960,"s3":1658880,"s4":103680,"sp":1244160,"sd":2488320,"a2":5197500,"a3":330000,"a4":7500,"ad":7425000,"tri":630000,"season":630000,"e4":3105216,"e5":693504,"e6":99712,"e7":8448,"e8":320,"p1":5308416,"p2":1990656,"p3":331776,"p4":20736};
const SPACE = 60**4;

if(typeof module!=="undefined"&&module.exports){
  module.exports={ELEMENTS,STEMS,BRANCHES,CYCLE,TRIOS,SEASONS,RULES,REWARDS,THEORY,SPACE,WOOD_HAND,SCROLLS,draw,deal,analyze,summon,
    rollHand,OPPOSITE_PILLAR,chooseReroll,newGame,reroll,flipPolarity,confirmHand,nextWave,fuse,simAccumulator,sampleSimulation};
}

