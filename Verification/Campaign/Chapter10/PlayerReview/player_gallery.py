"""Build the offline player review from checked device records and difficulty trials."""
import json
from zipfile import ZipFile
from publish_android import HERE, LEVELS, read, require, table


def main():
    report = read(HERE / "AndroidResults.json")
    stats = {int(row["level"]):row for row in table("Difficulty.csv")}
    pairs = table("ComboTurns.csv")
    screens = HERE / "Screens"
    screens.mkdir(exist_ok=True)
    data = {}
    with ZipFile(HERE / "AndroidEvidence.zip") as archive:
        for record in report["stages"]:
            n = record["level"]
            row = stats[n]
            require(record["rating"] == row["rating"], n)
            shots = [("Opening", "Opening"), ("FirstCombo", "First pair")]
            if record["lesson"]:
                shots.append(("Introduction","Tutorial"))
            if n==452:
                shots.append(("Offer","Separate loss"))
                (screens / "452-Offer.webp").write_bytes(archive.read("Independent452/Offer.webp"))
            if n==500:
                shots.extend([("ChapterOpening","New chapter"),("ChapterChest","Chest")])
            for filename, _ in shots:
                if filename=="Offer":
                    continue
                (screens / f"{n}-{filename}.webp").write_bytes(archive.read(f"L{n}/{filename}.webp"))
            moves = [dict(turn=int(p["move"]), label=p["pair"], effect=p["goalProgress"],
                          pins=int(p["pinHits"]), rolls=int(p["sheetsOpened"])) for p in pairs if int(p["level"])==n]
            require(len(moves)==record["pairs"], n)
            data[n] = dict(level=n, rating=row["rating"], moves=record["moves"], budget=record["limit"],
                           playback=record["speed"], goal=int(row["goalFirstWins"]), combo=int(row["comboFirstWins"]),
                           attempts=int(row["seedsPerStrategy"]), tip=row["playerTip"],
                           remaining=row["mostFrequentUnfinished"], shots=shots, pairs=moves,
                           losses=row["referenceLosses"], refMoves=row["referenceWinMoves"],
                           extra=record.get("extraCoins",0),
                           goalCoins=row["medianGoalCoins"], pairCoins=row["medianPairCoins"])
    require(list(data)==list(LEVELS), "Missing a screen")
    raw = json.dumps(data, ensure_ascii=False, separators=(",",":")).replace("</", "<\\/")
    options = "".join(f'<option id="level{n}" value="{n}">Level {n}</option>' for n in LEVELS)
    html = PAGE.replace("LEVEL_OPTIONS", options).replace("REVIEW_ROWS", raw)
    (HERE/"Gallery.html").write_text(html, encoding="utf-8")


PAGE = """<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Chapter 10 · Player review</title>
<style>
*{box-sizing:border-box}body{margin:0;color:#163334;background:#f8f6ed;font:16px/1.45 system-ui,sans-serif}
header{background:#113739;color:#fffbef}header div,main{max-width:1180px;margin:auto;padding:16px 3%}
header div,nav,.row,.tabs{display:flex;align-items:center;gap:12px;flex-wrap:wrap}
header div,.row{justify-content:space-between}a{color:#125d61;text-underline-offset:.2em}header a{color:inherit;font-size:.88rem}
h1,h2{font-family:Georgia,serif;margin:0}h1{font-size:clamp(1.6rem,4vw,2.4rem)}h2{font-size:1.28rem}
button,select{font:inherit;color:inherit;cursor:pointer;background:#fffdf6;border:1px solid #c8cfbf;border-radius:8px;padding:.35rem .7rem}
button[aria-pressed=true],button:hover{background:#155955;color:white;border-color:#155955}
button:disabled{opacity:.42;cursor:default}#levels{display:grid;grid-template-columns:repeat(10,1fr);gap:5px;margin:12px 0}
#levels button{padding:.32rem .04rem;font-size:.88rem;font-weight:650}#levels .zero{box-shadow:inset 0 -3px #be602c}
.layout{display:grid;grid-template-columns:minmax(260px,36%) 1fr;gap:32px;align-items:start}
aside,section{background:#fffef9;border:1px solid #dfded3;border-radius:16px;padding:17px}
img{display:block;width:100%;height:auto;max-height:76vh;object-fit:contain}
.tabs{gap:6px;justify-content:center;margin-bottom:12px}.tabs button{font-size:.84rem;padding:.28rem .55rem}
section{margin-bottom:14px}p{margin:.5em 0}small,.sub{color:#4b6260;font-size:.87rem}.intro{margin:1rem 0 1.3rem}
.rating{background:#fae3c4;padding:.28em .66em;border-radius:18px;font-size:.85rem;font-weight:650}
.bar{margin:13px 0;font-size:.95rem}.track{height:11px;background:#ece9d9;border-radius:11px;overflow:hidden;margin-top:5px}
.track div{height:100%;background:#16746c}#comboBar{background:#ad6133}
#turns li{margin:.6em 0}ul{padding-left:1.25rem}#turns span{display:block;color:#546460;font-size:.88rem}
footer{padding-bottom:2em}#tip{font-family:Georgia,serif;font-size:1.17rem}#note{margin-top:1em}
@media(max-width:720px){.layout{grid-template-columns:1fr;gap:12px}#levels{grid-template-columns:repeat(5,1fr)}aside img{max-height:65vh}main{padding:10px 4%}section{padding:14px}header div{padding:10px 4%}}
</style></head>
<body><header><div><strong>Golden Heart · Chapter 10</strong><nav><a href="../Gallery.html">Reference boards</a><a href="../Motion/Gallery.html">Motion</a><a href="Difficulty.md">Difficulty</a><a href="Difficulty.csv">Stage data</a><a href="AndroidEvidence.zip">Android evidence</a></nav></div></header>
<main><div class="row"><h1>Player review</h1><nav aria-label="Stage selection"><button id="prev">← Previous</button><select id="pick" aria-label="Level">LEVEL_OPTIONS</select><button id="next">Next →</button></nav></div>
<details><summary>Browse all 50 stages</summary><div id="levels"></div><small>The orange underline marks a stage with no wins in the 180 independent attempts.</small></details>
<p class="intro">Each Android replay follows a known solution using taps and swipes. Difficulty comes from two independent strategies with no view of future refills. The counts describe automated play. Human win rates are unknown.</p>
<div class="layout"><aside><div class="tabs" id="shots"></div><a id="full"><img id="image" width="900" height="1600" alt=""></a>
<p class="sub">LDPlayer · Android 14 · 900 × 1600<br>Open the image for the original screenshot.</p></aside>
<div aria-live="polite">
<section><div class="row"><h2 id="stage"></h2><span class="rating" id="rating"></span></div>
<p id="tip"></p><a id="ref">Compare this opening with the recording</a><p><a id="comparison" hidden></a></p></section>
<section><h2 id="measure">Independent clears</h2>
<div class="bar"><div class="row"><span>Goals first</span><strong id="goal"></strong></div><div class="track"><div id="goalBar"></div></div></div>
<div class="bar"><div class="row"><span>Power-up pairs first</span><strong id="combo"></strong></div><div class="track"><div id="comboBar"></div></div></div>
<p id="remaining"></p><p id="recorded" class="sub"></p></section>
<section><h2>Android clear</h2><p id="used"></p><ul id="turns"></ul>
<p class="sub" id="note"></p></section></div></div>
<footer><a href="Difficulty.md">Methods and stage notes</a> · <a href="Tutorials.md">Tutorials</a> · <a href="Obstacles.md">Obstacle tests</a></footer>
</main><script>
const data=REVIEW_ROWS;
const el=id=>document.getElementById(id);
const put=(id,t)=>el(id).textContent=t;
let level=451;
function choose(n){if(data[n])location.hash='level'+n}
for(const row of Object.values(data)){
 const n=row.level,b=document.createElement('button');
 b.textContent=n;b.onclick=()=>choose(n);b.id='b'+n;b.title=row.rating;
 if(row.goal+row.combo===0)b.className='zero';
 el('levels').appendChild(b);
}
function show(){
 el('b'+level).setAttribute('aria-pressed','false');
 const n=Number(location.hash.replace('#level',''));level=data[n]?n:451;
 const r=data[level];el('b'+level).setAttribute('aria-pressed','true');el('pick').value=level;
 el('prev').disabled=level===451;el('next').disabled=level===500;
 put('stage','Level '+level);put('rating',r.rating);put('tip',r.tip);
 el('comparison').hidden=level!==453&&level!==454&&level!==455;
 el('comparison').href=level===453?'Before453.png':level===454?'Petals454.html':'Level455/Gallery.html';
 put('comparison',level===453?'See the old target order':level===454?'Review the petal counter fix':'Compare Blueprint hits and the roll-up');
 el('ref').href='../Gallery.html#level'+level;
 for(const id of ['goal','combo']){put(id,r[id]+' / '+r.attempts);el(id+'Bar').style.width=(100*r[id]/r.attempts)+'%'}
 put('measure',level===500?'Median coins in 90 rounds per strategy':'Independent clears');
 if(level===500){
  const best=Math.max(+r.goalCoins,+r.pairCoins);
  for(const [id,value] of [['goal',r.goalCoins],['combo',r.pairCoins]]){
   put(id,Number(value)+' coins');el(id+'Bar').style.width=(100*Number(value)/best)+'%';
  }
 }
 put('remaining',level===500?'The Android run earned '+r.extra+' coins in 18 moves, plus 50 for the first clear.':r.remaining && r.remaining!=='None'?'Most frequent unfinished goals and their counts among losses — '+r.remaining:'');
 put('recorded','Reference player · '+r.losses+(r.losses==='1'?' prior loss · ':' prior losses · ')+r.refMoves+' moves in the win');
 put('used',r.moves+' of '+r.budget+' moves · '+r.pairs.length+' power-up '+(r.pairs.length===1?'pair':'pairs'));
 put('note',(r.playback===1?'Normal playback.':'Board playback accelerated between decisions.')+' No inventory items or extra moves were used.');
 el('shots').replaceChildren();el('turns').replaceChildren();
 for(const [key,name] of r.shots){
  const b=document.createElement('button');b.textContent=name;el('shots').appendChild(b);
  b.onclick=()=>{for(const t of el('shots').children)t.setAttribute('aria-pressed',String(t===b));
    el('image').alt='Level '+level+' · '+name;el('full').href=el('image').src='Screens/'+level+'-'+key+'.webp'};
 }
 el('shots').firstChild.click();
 for(const m of r.pairs){
  const li=document.createElement('li'),text=document.createElement('span');
  li.textContent='Move '+m.turn+' · '+m.label;
  text.textContent=[m.effect,m.pins?'Pins removed '+m.pins:'',m.rolls?'Sheets opened '+m.rolls:''].filter(Boolean).join(' · ');
  li.appendChild(text);el('turns').appendChild(li);
 }
}
el('pick').onchange=e=>choose(Number(e.target.value));el('prev').onclick=()=>choose(level-1);el('next').onclick=()=>choose(level+1);
addEventListener('hashchange',show);show();
</script></body></html>"""


if __name__ == "__main__":
    main()
