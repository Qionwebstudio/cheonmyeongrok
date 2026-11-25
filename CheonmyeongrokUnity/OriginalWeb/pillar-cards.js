"use strict";

// Both game modes share the illustrated card face and the branch connection layer.
function pillarFace(pillar, isStem) {
  const glyph = isStem ? pillar.s : pillar.b;
  const element = ELEMENTS[glyph.e].han;
  const row = isStem ? "upper" : "lower";
  const polarity = glyph.yang ? "yang" : "yin";
  const character = '<b class="glyph">' + glyph.han + '</b>';
  const reading = '<span class="reading">' + glyph.name +
    (isStem ? '' : '<i aria-hidden="true"></i>' + glyph.animal) + '</span>';
  const content = isStem
    ? '<span class="stem-inscription">' + character + reading + '</span>'
    : '<img class="zodiac-art" src="assets/animal-' + pillar.animal + '.webp" alt="" draggable="false">' + character + reading;
  return '<span class="half ' + row + ' ' + polarity + '" data-element="' + element + '">' +
    '<span class="half-tag"><span class="element-stamp">' + element + '</span></span>' + content + '</span>';
}

function branchRow(cards, analysis) {
  function connection(group, kind, name) {
    if (!group) return "";
    const slots = [...group.slots].sort((a,b) => a-b);
    const x = col => col * 100 + 62;
    const y = kind === "trio" ? 77 : 72;
    // Route the connection below the labels and controls. Only a matching card gets a pin.
    const rail = 96, start = x(slots[0]), middle = x(slots[1]), end = x(slots[2]);
    const path = 'M ' + start + ' ' + y + ' Q ' + start + ' ' + rail + ' ' + (start+6) + ' ' + rail +
      ' H ' + (end-6) + ' Q ' + end + ' ' + rail + ' ' + end + ' ' + y +
      ' M ' + middle + ' ' + rail + ' V ' + y;
    const label = name + ' 연결 · ' + slots.map(i=>PILLARS[i]).join('·');
    const pins = slots.map(col => '<i class="bond-pin" style="left:' + x(col)/4 + '%;top:' + y + '%"></i>').join('');
    return '<div class="branch-bond ' + kind + '" role="img" aria-label="' + label + '"><svg viewBox="0 0 400 100" preserveAspectRatio="none" aria-hidden="true">' +
      '<path class="bond-shadow" d="' + path + '"/><path class="bond-line" d="' + path + '"/><path class="bond-light" d="' + path + '"/></svg>' + pins + '</div>';
  }
  return '<div class="branch-row">' + cards + connection(analysis.harmony,"trio","삼합") +
    connection(analysis.season,"season","방합") + '</div>';
}
