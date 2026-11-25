'use strict';

(() => {
  const {total, categories, core, all, joint} = JOKBO_DATA;
  const byId = id => document.getElementById(id);
  const number = n => n.toLocaleString('ko-KR');
  const percent = n => (100 * n / total).toLocaleString('ko-KR', {maximumFractionDigits:8}) + '%';
  const frequency = n => (total / n).toLocaleString('ko-KR', {maximumFractionDigits:2}) + '판';
  const positions = ['연주','월주','일주','시주'];
  const profileNames = ['간지 중복','천간 글자 중복','천간 오행 중복','지지 동물 중복','지지 오행 중복','최다 오행 칸','공명 기둥','양 기둥','삼합·방합','합의 공명 단계','현행 정수','잭팟'];
  const viewInfo = {
    core:['대표 족보','잭팟과 수집 명식, 공명, 삼합·방합, 중복 패의 희귀도를 비교하세요.'],
    all:['세부 족보','동물 이름·간지·오행을 지정한 조건까지 확인할 수 있어요. 조건을 누르면 예시 명식이 열립니다.'],
    joint:['교차 조건','여러 조건을 함께 고르면 일치하는 명식 전체의 확률을 계산합니다. 한 패는 한 행에만 들어가요.'],
    hand:['명식 조회','']
  };
  function element(tag, cls, value) {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    if (value !== undefined) node.textContent = value;
    return node;
  }
  function fraction(n) {
    let x = n, y = total;
    while (y) [x, y] = [y, x % y];
    return number(n / x) + ' / ' + number(total / x);
  }
  function searchText(s) {return String(s).toLowerCase().replace(/[\s·()]/g,'');}
  function namedRows(list) {
    return list.map(([category,title,detail,count,example]) => ({
      category,title,detail,count,example,search:searchText(title+' '+detail+' '+categories[category])
    }));
  }
  function crossRow([v,count,example]) {
    const title = '지지 '+v[3]+' · 천간 글자 '+v[1]+' · 최다 '+v[5]+'칸 · 공명 '+v[6];
    const parts = v.map((x,i)=>profileNames[i]+' '+(x===-1?'해당 없음':x));
    return {category:'joint',title,titleNote:(v[8]==='없음'?'합 없음':v[8])+' · 양 '+v[7]+' / 음 '+(4-v[7])+' · 정수 '+v[10]+'개',
      detail:parts.join(' / '),count,example,values:v,search:searchText(title+' '+parts.join(' '))};
  }
  const tables = {core:namedRows(core),all:namedRows(all),joint:joint.map(crossRow)};
  for (const rows of Object.values(tables)) {
    let previous = -1, rank = 0;
    for (const item of rows) {
      if (item.count!==previous) {rank++;previous=item.count;}
      item.rank=rank;
    }
  }
  const pageSize=25, filters=new Map();
  let view='core', page=0, matched=[], expanded=null;
  const crossControls=[[3,'지지 동물 중복'],[1,'천간 글자 중복'],[5,'여덟 칸 최다 오행'],[6,'공명 기둥 수'],[7,'양 기둥 수'],[8,'삼합·방합'],[9,'합의 공명 단계'],[10,'정수 지급량'],[11,'잭팟 신수'],[0,'간지 중복'],[2,'천간 오행 중복'],[4,'지지 오행 중복']];
  function addOptions(select, choices, first='전체') {
    select.replaceChildren(new Option(first,''));
    for (const [key,name] of choices) select.add(new Option(name,String(key)));
  }
  function initializeCrossControls() {
    const box=byId('joint-tools');
    for (const [index,label] of crossControls) {
      const unique=[...new Set(joint.map(([v])=>v[index]))];
      unique.sort((a,b)=>typeof a==='number'?a-b:String(a).localeCompare(String(b),'ko'));
      const title=element('label','',label), select=element('select');
      select.setAttribute('aria-label',label);
      addOptions(select,unique.map(x=>[x,x===-1?'해당 없음':x]));
      select.addEventListener('change',()=>{
        if (select.value==='') filters.delete(index); else filters.set(index,select.value);
        refresh();
      });
      title.append(select);box.append(title);
    }
    const clear=element('button','clear','조건 초기화');
    clear.type='button';clear.onclick=()=>{for(const s of box.querySelectorAll('select'))s.value='';filters.clear();byId('find').value='';refresh();};
    box.append(clear);
  }
  function openView(nextView) {
    view=Object.hasOwn(viewInfo,nextView)?nextView:'core';
    for (const tab of document.querySelectorAll('[data-view]')) tab.setAttribute('aria-pressed',String(tab.dataset.view===view));
    byId('browse').hidden=view==='hand';byId('hand').hidden=view!=='hand';
    if (view==='hand') {drawHand();return;}
    byId('view-title').textContent=viewInfo[view][0];byId('view-intro').textContent=viewInfo[view][1];
    byId('joint-tools').hidden=view!=='joint';byId('group-label').hidden=view==='joint';
    byId('find').value='';byId('col-name').textContent=view==='joint'?'함께 성립한 조건':'족보';
    if(view!=='joint'){
      const allowed=new Set(tables[view].map(r=>r.category));
      addOptions(byId('group'),Object.entries(categories).filter(([key])=>allowed.has(key)));
    }
    refresh();
  }
  function refresh() {
    page=0;expanded=null;
    const tokens=byId('find').value.trim().split(/[\s,·]+/).map(searchText).filter(Boolean);
    const group=byId('group').value;
    matched=tables[view].filter(r=>{
      if (tokens.some(token=>!r.search.includes(token))) return false;
      if (view!=='joint')return !group||group===r.category;
      for(const [idx,value] of filters)if(String(r.values[idx])!==value)return false;
      return true;
    });
    const totalCases=view==='joint'?matched.reduce((s,r)=>s+r.count,0):0;
    byId('summary').textContent=view==='joint'?'일치하는 명식 '+number(totalCases)+'가지 · '+percent(totalCases):number(matched.length)+'개 조건 · 희귀한 순';
    byId('basis').textContent=view==='joint'?number(matched.length)+'개 분류 · 전체 첫 추첨 기준':'첫 추첨 기준 · 동률은 공동 순위';
    drawPage();
  }
  function detailRow(record) {
    const tr=element('tr','extra'),td=element('td');td.colSpan=5;
    td.append(element('strong','','판정 '),document.createTextNode(record.detail),document.createElement('br'),
      element('strong','','확률 '),document.createTextNode(fraction(record.count)+' · 평균 '+frequency(record.count)+'당 1회'),document.createElement('br'),
      element('strong','','예시 명식 '),document.createTextNode(record.example));
    tr.append(td);return tr;
  }
  function drawPage() {
    const rows=byId('records'),fragment=document.createDocumentFragment();
    const pages=Math.max(1,Math.ceil(matched.length/pageSize));
    if (!matched.length) {
      const tr=element('tr'),td=element('td','empty','일치하는 족보가 없어요. 조건을 바꿔 보세요.');td.colSpan=5;tr.append(td);fragment.append(tr);
    }
    for(const record of matched.slice(page*pageSize,(page+1)*pageSize)){
      const tr=element('tr'),name=element('td'),button=element('button','name',record.title);
      button.type='button';button.setAttribute('aria-expanded',String(record===expanded));
      button.onclick=()=>{
        expanded=record===expanded?null:record;drawPage();
        const same=[...rows.querySelectorAll('button')].find(n=>n.textContent===record.title);
        same?.focus({preventScroll:true});
      };
      name.append(button,element('small','family',record.titleNote||categories[record.category]));
      tr.append(element('td','rank',number(record.rank)),name,element('td','num',number(record.count)),element('td','num',percent(record.count)),element('td','odds num',frequency(record.count)));
      fragment.append(tr);if(record===expanded)fragment.append(detailRow(record));
    }
    rows.replaceChildren(fragment);byId('prev').disabled=page===0;byId('next').disabled=page+1>=pages;
    byId('page-number').textContent=number(page+1)+' / '+number(pages);
  }
  function switchPage(delta){page+=delta;expanded=null;drawPage();byId('view-title').scrollIntoView({block:'nearest'});}
  const handSelects=[];
  function initializeHand() {
    positions.forEach((p,i)=>{
      const label=element('label','',p),select=element('select');
      for(const [id,c] of CYCLE.entries())select.add(new Option(c.s.name+c.b.name+' '+c.word+' · '+c.b.animal,id));
      select.value=String(WOOD_HAND[i]);select.addEventListener('change',drawHand);
      label.append(select);byId('pillars').append(label);handSelects.push(select);
    });
    for(const btn of document.querySelectorAll('[data-preset]'))btn.onclick=()=>{
      let ids;
      if(btn.dataset.preset==='live'){
        try{ids=JSON.parse(localStorage.getItem('cheonmyeongrok.defense.v1'))?.hand;}catch{}
        if(!Array.isArray(ids)||ids.length!==4||!ids.every(x=>Number.isInteger(x)&&x>=0&&x<60)){
          drawHand();
          byId('reading').prepend(element('p','smallnote','저장된 방어전 명식이 없어요. 네 기둥을 직접 고를 수 있어요.'));
          return;
        }
      }else if(btn.dataset.preset==='wood')ids=WOOD_HAND;
      else if(btn.dataset.preset==='jack')ids=Array(4).fill(CYCLE.findIndex(c=>c.word==='甲寅'));
      else ids=['庚申','壬子','戊辰','乙卯'].map(word=>CYCLE.findIndex(c=>c.word===word));
      ids.forEach((x,i)=>handSelects[i].value=String(x));drawHand();
    };
  }
  function drawHand() {
    const hand=handSelects.map(s=>Number(s.value)),analysis=analyze(hand),reward=DefenseEngine.rewards(hand);
    const counts=new Map();
    for(const id of hand)counts.set(id,(counts.get(id)||0)+1);
    let ways=24;for(const n of counts.values())ways/=[1,1,2,6,24][n];
    const box=element('div','hand-result');
    box.append(element('h3','',hand.map(id=>CYCLE[id].s.name+CYCLE[id].b.name).join(' · ')));
    box.append(element('p','','연·월·일·시 순서 고정　1가지 · '+percent(1)+' · '+fraction(1)),
      element('p','','네 간지의 순서 자유　'+number(ways)+'가지 · '+percent(ways)+' · '+fraction(ways)));
    const tags=element('div','traits'), labels=[];
    if(reward.jackpot!==null)labels.push('JACKPOT · '+['청룡','주작','황룡','백호','현무'][reward.jackpot]);
    if(reward.stem)labels.push('동일 천간 네 글자');
    if(analysis.harmony)labels.push('삼합 · '+analysis.harmony.name+' · 구성종 공명 '+analysis.harmony.level+'/3');
    if(analysis.season)labels.push('방합 · '+analysis.season.name);
    if(analysis.scrollIds.includes(5))labels.push('녹림의 맹세');
    for(const crest of analysis.crests)labels.push(BRANCHES[crest.animal].animal+' '+crest.count+'칸 · '+crest.stars+'성');
    const y=hand.filter(i=>CYCLE[i].b.yang).length;
    labels.push('공명 '+analysis.aligned.length+'기둥','양 '+y+' · 음 '+(4-y),'현행 정수 '+reward.essence+'개');
    for(let i=0;i<5;i++)if(analysis.elements[i]===Math.max(...analysis.elements))labels.push(ELEMENTS[i].name+' '+analysis.elements[i]+'/8칸');
    for(const text of labels)tags.append(element('span','',text));
    box.append(tags);byId('reading').replaceChildren(box);
  }
  initializeCrossControls();initializeHand();
  document.querySelectorAll('[data-view]').forEach(btn=>btn.onclick=()=>{location.hash=btn.dataset.view;});
  window.addEventListener('hashchange',()=>openView(location.hash.slice(1)));
  byId('find').addEventListener('input',refresh);byId('group').addEventListener('change',refresh);
  byId('prev').onclick=()=>switchPage(-1);byId('next').onclick=()=>switchPage(1);
  openView(location.hash.slice(1));
})();
