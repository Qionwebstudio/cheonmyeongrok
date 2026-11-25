"use strict";

// Combat advances in fixed ticks. UI, storage and animation never change a result.
const DefenseEngine = (() => {
  const rules = typeof module === "object" && module.exports ? require("./rules.js") :
    {CYCLE,BRANCHES,ELEMENTS,THEORY,SPACE,OPPOSITE_PILLAR,deal,analyze,rollHand};
  const {CYCLE:cycle,BRANCHES:branches,ELEMENTS:elements,THEORY:counts,SPACE:space}=rules;
  const phases=["prepare","fight","clear","won","lost"];
  const total=values=>values.reduce((a,b)=>a+b,0);
  const counter=n=>Number.isSafeInteger(n)&&n>=0;
  const branchLane=species=>branches[species].yang?0:1;
  const gateLimit=data=>data.gateHp/2;
  function fresh(data,rng=Math.random){
    return {version:3,wave:1,phase:"prepare",gates:[gateLimit(data),gateLimit(data)],gate:data.gateHp,kills:0,hand:rules.deal(rng),
      rollsUsed:0,gold:data.economy.startingGold,essence:0,formation:data.formation.slice(),
      found:Array.from({length:12},()=>[0,0]),divines:Array(5).fill(0),divineYin:Array(5).fill(0),
      claimed:[],buff:0,battle:null,latest:null,record:[]};
  }
  function isHand(hand){return Array.isArray(hand)&&hand.length===4&&hand.every(n=>counter(n)&&n<60);}
  function freeLeft(run,data){return Math.max(0,data.rerolls-run.rollsUsed);}
  function price(run,data){
    const paid=run.rollsUsed-data.rerolls;
    return paid<0?0:data.economy.firstPaid+paid*data.economy.step;
  }
  function change(run,column,part,data,rng=Math.random){
    const single=Number.isInteger(column)&&column>=0&&column<4;
    if(!single&&column!==null)return false;
    if(part==="flip"){
      if(!single)return false;
      run.hand=run.hand.slice();run.hand[column]=rules.OPPOSITE_PILLAR[run.hand[column]];return true;
    }
    if(run.phase!=="prepare"||!["pillar","stem","branch"].includes(part))return false;
    const cost=price(run,data);
    if(run.gold<cost)return false;
    const result=rules.rollHand(run.hand,column,part,rng);
    run.hand=result;run.gold-=cost;run.rollsUsed++;return true;
  }
  function place(run,from,to){
    if(run.phase!=="prepare"||![from,to].every(n=>counter(n)&&n<12))return false;
    if(branchLane(run.formation[from])!==branchLane(run.formation[to]))return false;
    [run.formation[from],run.formation[to]]=[run.formation[to],run.formation[from]];return true;
  }
  function rewards(hand){
    const dist=Array(5).fill(0);
    for(const id of hand){const c=cycle[id];dist[c.s.e]++;dist[c.b.e]++;}
    const peak=Math.max(...dist);
    const stem=hand.every(id=>cycle[id].s===cycle[hand[0]].s)?1:0;
    const colors=peak===8?3:peak===7?2:0;
    const jackpot=peak===8&&hand.every(id=>id===hand[0])?dist.indexOf(8):null;
    return {stem,colors,essence:stem+colors,jackpot};
  }
  function formations(hand) {
    const a=rules.analyze(hand), list=[];
    function add(key,name,probability,attack=0,health=0) {
      list.push({key,name,probability,attack,health});
    }
    if(a.aligned.length){
      const n=a.aligned.length;
      add("p"+n,n===1?"천지 공명":n+"중 공명",counts["p"+n]/space);
    }
    const codes=a.bonuses.map(b=>b.key);
    if(a.harmony)add("tri",a.harmony.name+" 삼합",counts.tri/space,12+a.harmony.level*3);
    if(a.season)add("season",a.season.name.split(" · ")[0]+" 방합",counts.season/space,0,28);
    if(codes.includes("s4"))add("s4","천간 한 오행",counts.s4/space,14);
    if(hand.every(id=>cycle[id].s===cycle[hand[0]].s))add("stem4","동일 천간 4개",1/1000,32);
    if(codes.includes("a4"))add("a4","동일 동물 4마리",counts.a4/space,38,16);
    for(const n of [6,7,8])if(codes.includes("e"+n))add("e"+n,elements[cycleElement(a.elements)].name+" "+n+"글자",counts["e"+n]/space,({6:10,7:36,8:80})[n]);
    const jackpot=rewards(hand).jackpot;
    if(jackpot!==null)add("jackpot","JACKPOT",cycle.filter(c=>c.s.e===c.b.e).length/space);
    return list.sort((x,y)=>x.probability-y.probability);
  }
  function cycleElement(dist){return dist.indexOf(Math.max(...dist));}
  function progress(run,quest) {
    const seen=i=>run.found[i][0]+run.found[i][1]>0;
    if(quest.elements)return [new Set(branches.filter((b,i)=>seen(i)).map(b=>b.e)).size,5];
    return [quest.members.filter(seen).length,quest.members.length];
  }
  function questRewards(run,data) {
    const rewards=[];
    for(const q of data.quests){
      if(run.claimed.includes(q.id))continue;
      const [done,goal]=progress(run,q);
      if(done!==goal)continue;
      run.claimed.push(q.id);run.buff+=q.bonus;
      for(let i=0;i<q.repair&&run.gate<data.gateHp;i++){
        const weaker=run.gates[0]<=run.gates[1]?0:1;
        run.gates[weaker]++;run.gate++;
      }
      rewards.push(q.id);
    }
    return rewards;
  }
  function formOf(id){
    const card=cycle[id];return card.animal*2+Number(card.s.e===card.b.e);
  }
  function stats(code,data){
    const adult=code%2===1, a=data.animals[Math.floor(code/2)];
    return {attack:Math.round(a.attack*(adult?data.adultAttack:1)),hp:Math.round(a.hp*(adult?data.adultHealth:1)),period:a.period};
  }
  const elementOf=i=>i<12?branches[i].e:i-12;
  const info=(i,data)=>i<12?data.animals[i]:data.divine[i-12];
  function troops(run){
    const list=[];
    run.formation.forEach((species,slot)=>{
      const [cubs,adults]=run.found[species];
      if(cubs+adults)list.push({slot,species,cubs,adults,count:cubs+adults});
    });
    run.divines.forEach((n,e)=>{
      const yin=run.divineYin?.[e]||0;
      [n-yin,yin].forEach((count,lane)=>{
        if(count)list.push({slot:12+e+lane*5,species:12+e,cubs:0,adults:count,count});
      });
    });
    return list;
  }
  function army(run,data,attackBonus,healthBonus){
    return troops(run).map(group=>{
      const {species,cubs,adults,slot}=group,unit=info(species,data);
      let hp,attack;
      if(species<12){
        const young=stats(species*2,data),grown=stats(species*2+1,data);
        hp=cubs*young.hp+adults*grown.hp;attack=cubs*young.attack+adults*grown.attack;
      }else{
        const scale=adults*(1+.17*(run.wave-1));hp=unit.hp*scale;attack=unit.attack*scale;
      }
      hp=Math.round(hp*(1+healthBonus/100));
      return {slot,species,hp,maxHp:hp,attack:Math.round(attack*(1+attackBonus/100)),
        period:unit.period,cooldown:.12+(slot%5)*.05,casts:0};
    });
  }
  function enemyLane(wave,id,boss=false){
    if(boss)return (Math.floor(wave/5)-1)%2;
    const front=Math.floor((wave-1)/2)%2;
    return [0,1,1,0,0][id%5]^front;
  }
  function encounter(wave,data){
    const boss=wave%5===0, count=3+Math.ceil(wave*.43)+(boss?1:0);
    return Array.from({length:count},(_,i)=>{
      const type=boss&&i===count-1?"warden":wave>=3&&(i+wave)%4===0?"boar":(i+wave)%3===0?"imp":"wisp";
      const card=data.enemies[type], armored=type==="warden";
      const hp=Math.round(card.hp*(1+(wave-1)*.258)*(armored?1+wave*.037:1)*(1+(wave-1)*.22));
      const attack=Math.round(card.attack*(1+(wave-1)*.215)*(armored?1.24:1)*(1+(wave-1)*.19));
      return {type,hp,maxHp:hp,attack,period:card.period,speed:card.speed*(1+Math.min(wave,18)*.010),
        breach:card.breach,lane:enemyLane(wave,i,armored),id:i,x:1.035,cooldown:.35,
        at:Math.round(i*Math.max(.65,1.12-wave*.016)*10)/10};
    });
  }
  function bounty(type,wave,data){return data.enemies[type].bounty+Math.floor((wave-1)/4)*2;}
  function start(run,data){
    if(run.phase!=="prepare")return false;
    const combos=formations(run.hand),reward=rewards(run.hand);
    for(const id of run.hand){const code=formOf(id);run.found[Math.floor(code/2)][code%2]++;}
    run.essence+=reward.essence;
    if(reward.jackpot!==null){
      run.divines[reward.jackpot]++;
      if(!cycle[run.hand[0]].b.yang)run.divineYin[reward.jackpot]++;
    }
    const quests=questRewards(run,data);
    const attack=run.buff+total(combos.map(c=>c.attack)),health=total(combos.map(c=>c.health));
    run.latest={combos,quests,hand:run.hand.slice(),adult:run.hand.filter(id=>formOf(id)%2).length,attack,health,reward};
    run.battle={time:0,spawned:0,defeated:0,leaks:0,goldEarned:0,plan:encounter(run.wave,data),enemies:[],allies:army(run,data,attack,health)};
    run.phase="fight";return true;
  }
  function hit(e,damage){e.hp=Math.max(0,e.hp-damage);}
  function cast(unit,b,data,events){
    const pos=data.positions[unit.slot],skill=info(unit.species,data).skill;
    const targets=b.enemies.filter(e=>e.lane===pos.lane&&e.hp>0&&e.x<.95).sort((a,b)=>a.x-b.x);
    if(!targets.length)return;
    const target=targets[0];unit.casts++;unit.cooldown=unit.period;
    const crit=Boolean(skill.crit&&unit.casts%4===0),damage=Math.round(unit.attack*(crit?1+skill.crit:1));
    hit(target,damage);
    if(skill.slow){target.slow=Math.max(target.slow||0,skill.slow);target.slowLeft=1.5;}
    if(skill.push)target.x=Math.min(.96,target.x+skill.push);
    if(skill.burn){target.burn=Math.max(target.burn||0,damage*skill.burn);target.burnLeft=1.6;}
    events.push({type:"shot",slot:unit.slot,species:unit.species,id:target.id,x:target.x,lane:target.lane,damage,crit});
    if(!skill.pierce&&!skill.splash)return;
    const secondaries=targets.slice(1).filter(e=>skill.pierce?e.x>=target.x-.01:Math.abs(e.x-target.x)<.24)
      .sort((a,b)=>Math.abs(a.x-target.x)-Math.abs(b.x-target.x)).slice(0,unit.species>=12?2:1);
    for(const foe of secondaries){
      const extra=Math.max(1,Math.round(damage*(skill.pierce||skill.splash)));
      hit(foe,extra);events.push({type:"splash",slot:unit.slot,species:unit.species,id:foe.id,x:foe.x,lane:foe.lane,damage:extra});
    }
  }
  function tick(run,data){
    if(run.phase!=="fight")return [];
    const b=run.battle,dt=data.tick,events=[];
    b.time=Math.round((b.time+dt)*1000)/1000;
    while(b.spawned<b.plan.length&&b.plan[b.spawned].at<=b.time)b.enemies.push({...b.plan[b.spawned++]});
    for(const unit of b.allies){
      if(unit.hp<=0)continue;
      unit.cooldown-=dt;if(unit.cooldown<=0)cast(unit,b,data,events);
    }
    for(const enemy of b.enemies){
      if(enemy.burnLeft>0){hit(enemy,(enemy.burn||0)*dt);enemy.burnLeft-=dt;if(enemy.burnLeft<=0)enemy.burn=0;}
      if(enemy.hp<=0){
        const coins=bounty(enemy.type,run.wave,data);
        b.defeated++;run.kills++;b.goldEarned+=coins;run.gold+=coins;
        events.push({type:"fall",id:enemy.id,x:enemy.x,lane:enemy.lane,coins});continue;
      }
      const defenders=b.allies.filter(a=>a.hp>0&&data.positions[a.slot].lane===enemy.lane&&data.positions[a.slot].x<=enemy.x+.01);
      const target=defenders.sort((a,b)=>data.positions[b.slot].x-data.positions[a.slot].x)[0];
      const stop=target?data.positions[target.slot].x+.067:.035;
      const speed=enemy.speed*(enemy.slowLeft>0?1-enemy.slow:1);
      if(enemy.slowLeft>0){enemy.slowLeft-=dt;if(enemy.slowLeft<=0)enemy.slow=0;}
      if(enemy.x>stop+.004){enemy.x=Math.max(stop,enemy.x-speed*dt);continue;}
      if(!target){
        run.gates[enemy.lane]=Math.max(0,run.gates[enemy.lane]-enemy.breach);
        run.gate=total(run.gates);b.leaks++;enemy.escaped=true;
        events.push({type:"breach",id:enemy.id,lane:enemy.lane});continue;
      }
      enemy.cooldown-=dt;
      if(enemy.cooldown<=0){
        const damage=Math.round(enemy.attack*(1-(info(target.species,data).skill.guard||0)));
        enemy.cooldown=enemy.period;target.hp=Math.max(0,target.hp-damage);
        events.push({type:"strike",id:enemy.id,slot:target.slot,damage});
      }
    }
    b.enemies=b.enemies.filter(e=>e.hp>0&&!e.escaped);
    const breach=run.gates.includes(0);
    if(breach||(b.spawned===b.plan.length&&!b.enemies.length)){
      run.phase=breach?"lost":run.wave===data.waves?"won":"clear";
      run.record.push({wave:run.wave,hand:run.latest.hand.slice(),kills:b.defeated,leaks:b.leaks,gate:run.gate,gates:run.gates.slice(),
        gold:b.goldEarned,essence:run.latest.reward.essence,jackpot:run.latest.reward.jackpot,combos:run.latest.combos.map(c=>c.key)});
      events.push({type:"end"});
    }
    return events;
  }
  function advance(run,data,rng=Math.random){
    if(run.phase!=="clear"||run.wave>=data.waves)return false;
    run.wave++;run.phase="prepare";run.hand=rules.deal(rng);run.rollsUsed=0;run.battle=null;return true;
  }
  function valid(run,data){
    if(!run||run.version!==3||!phases.includes(run.phase)||!isHand(run.hand)||
       !Number.isInteger(run.wave)||run.wave<1||run.wave>data.waves||
       ![run.gate,run.kills,run.gold,run.essence,run.rollsUsed,run.buff].every(counter)||run.gate>data.gateHp||
       !Array.isArray(run.gates)||run.gates.length!==2||!run.gates.every(h=>counter(h)&&h<=gateLimit(data))||total(run.gates)!==run.gate||
       !Array.isArray(run.formation)||run.formation.length!==12||new Set(run.formation).size!==12||!run.formation.every((n,slot)=>counter(n)&&n<12&&branchLane(n)===data.positions[slot].lane)||
       !Array.isArray(run.found)||run.found.length!==12||!run.found.every(a=>Array.isArray(a)&&a.length===2&&a.every(counter))||
       !Array.isArray(run.divines)||run.divines.length!==5||!run.divines.every(counter)||
       !Array.isArray(run.divineYin)||run.divineYin.length!==5||!run.divineYin.every((n,e)=>counter(n)&&n<=run.divines[e])||
       !Array.isArray(run.claimed)||!run.claimed.every(id=>data.quests.some(q=>q.id===id))||
       !Array.isArray(run.record)||!run.record.every(r=>isHand(r.hand)))return false;
    if(run.latest&&(!isHand(run.latest.hand)||!run.latest.reward||!Array.isArray(run.latest.combos)||!Array.isArray(run.latest.quests)||
       !run.latest.quests.every(id=>data.quests.some(q=>q.id===id))))return false;
    if(run.phase==="prepare")return true;
    const b=run.battle;
    return !!run.latest&&!!b&&[b.defeated,b.leaks,b.goldEarned,b.spawned].every(counter)&&Number.isFinite(b.time)&&
      Array.isArray(b.plan)&&b.plan.every(e=>e&&(e.lane===0||e.lane===1))&&b.spawned<=b.plan.length&&Array.isArray(b.enemies)&&b.enemies.every(e=>e&&(e.lane===0||e.lane===1)&&Object.hasOwn(data.enemies,e.type)&&Number.isFinite(e.x)&&Number.isFinite(e.hp))&&
      Array.isArray(b.allies)&&b.allies.every(a=>a&&counter(a.slot)&&a.slot<data.positions.length&&counter(a.species)&&a.species<17&&a.maxHp>0&&Number.isFinite(a.hp));
  }
  function fromV1(saved,data){
    // V1 tracked all confirmed animals in found, and kept every settled hand in record.
    // Translate the in-flight encounter without replaying summons, defeats or gate damage.
    try{
      const run={...saved,version:2,formation:data.formation.slice(),rollsUsed:data.rerolls-saved.remaining,
        gold:data.economy.startingGold+saved.kills*data.economy.legacyBounty,essence:0,divines:Array(5).fill(0)};
      delete run.remaining;delete run.squads;delete run.order;
      function credit(hand){const r=rewards(hand);run.essence+=r.essence;if(r.jackpot!==null)run.divines[r.jackpot]++;return r;}
      run.record=saved.record.map(item=>{
        const r=credit(item.hand);return {...item,essence:r.essence,jackpot:r.jackpot,gold:item.kills*data.economy.legacyBounty};
      });
      if(saved.latest){
        const hand=saved.latest.hand;
        const pending=saved.phase==="fight"&&!run.record.some(row=>row.wave===run.wave);
        run.latest={...saved.latest,combos:formations(hand),reward:pending?credit(hand):rewards(hand)};
      }
      if(saved.battle){
        const b=saved.battle,ratio=total(b.allies.map(a=>a.hp))/Math.max(1,total(b.allies.map(a=>a.maxHp)));
        const allies=army(run,data,run.latest.attack,run.latest.health);
        for(const a of allies)a.hp=Math.round(a.maxHp*ratio);
        const lanes=e=>({...e,lane:e.lane===1?2:0});
        run.battle={...b,allies,plan:b.plan.map(lanes),enemies:b.enemies.map(lanes),goldEarned:b.defeated*data.economy.legacyBounty};
      }
      return run;
    }catch{return null;}
  }
  function restore(saved,data){
    try{
      if(saved?.version===3)return valid(saved,data)?saved:null;
      const old=saved?.version===1?fromV1(saved,data):saved;
      if(old?.version!==2)return null;
      // Preserve collections, paid rolls and active combat. Split the original shared gate once.
      const totalHp=old.gate===1?2:old.gate;
      const run={...old,version:3,gate:totalHp,gates:[Math.ceil(totalHp/2),Math.floor(totalHp/2)],
        formation:[...old.formation.filter(i=>branchLane(i)===0),...old.formation.filter(i=>branchLane(i)===1)],
        divineYin:Array(5).fill(0)};
      const confirmed=old.record.map(item=>item.hand);
      if(old.phase==="fight"&&old.latest&&!old.record.some(row=>row.wave===old.wave))confirmed.push(old.latest.hand);
      for(const hand of confirmed){
        const e=rewards(hand).jackpot;
        if(e!==null&&!cycle[hand[0]].b.yang&&run.divineYin[e]<run.divines[e])run.divineYin[e]++;
      }
      run.record=old.record.map(r=>({...r,combos:(r.combos||[]).filter(key=>key!=="h1"&&key!=="h2")}));
      if(old.latest){
        const combos=formations(old.latest.hand);
        run.latest={...old.latest,combos,attack:run.buff+total(combos.map(c=>c.attack)),health:total(combos.map(c=>c.health))};
      }
      if(old.battle){
        const before=old.battle;
        const allied=army(run,data,run.latest.attack,run.latest.health);
        for(const unit of allied){
          const previous=before.allies.find(a=>a.species===unit.species);
          if(!previous)continue;
          unit.hp=Math.round(unit.maxHp*previous.hp/Math.max(1,previous.maxHp));
          unit.cooldown=previous.cooldown;unit.casts=previous.casts;
        }
        const toLane=e=>({...e,lane:e.lane===0?0:e.lane===2?1:enemyLane(run.wave,e.id,e.type==="warden")});
        run.battle={...before,allies:allied,plan:before.plan.map(toLane),enemies:before.enemies.map(toLane)};
      }
      return valid(run,data)?run:null;
    }catch{return null;}
  }
  return {fresh,valid,restore,branchLane,gateLimit,freeLeft,price,change,place,formations,rewards,formOf,stats,progress,elementOf,info,troops,bounty,encounter,start,tick,advance};
})();
if(typeof module==="object"&&module.exports)module.exports=DefenseEngine;
