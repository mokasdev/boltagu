const groups = [['전체','All'],['손길','Touch'],['이동','Move'],['볼주머니','Cheeks'],['작업','Work'],['일상','At rest']];
const moves = [
  ['Nuzzle',1,'쓰다듬기','Head rub','머리나 등을 누르지 말고 살살 왕복하면 손에 기대요.','Move back and forth over the head or back without clicking. Your hamster leans in.'],
  ['ChinUp',1,'턱 들기','Chin up','볼이나 턱을 좌우로 문지르면 턱을 쭉 내밀어요.','Rub a cheek or the chin to see a little chin lift.'],
  ['Tickle',1,'간지럼','Tickles','배를 문지르거나 뒷발을 톡 눌러 보세요.','Rub the belly or tap a hind paw.'],
  ['Pinch',1,'볼 늘이기','Cheek pull','볼을 잠깐 누른 뒤 살짝 당겨요. 멀리 끌면 몸이 들려요.','Hold a cheek briefly and pull a little. A longer drag lifts the whole hamster.'],
  ['Boop',1,'코 톡','Nose boop','코를 한 번 누르면 움찔해요.','Tap the nose for a tiny flinch.'],
  ['EarFlick',1,'귀 쫑긋','Ear flick','한쪽 귀를 누르면 그쪽 귀가 파르르 떨려요.','Tap either ear to make it twitch.'],
  ['HighFive',1,'하이파이브','High five','앞발을 누르면 손바닥을 마주쳐요.','Tap a front paw for a high five.'],
  ['Startle',1,'화들짝','Startled','꼬리를 누르거나 가끔 마우스가 빠르게 다가오면 깜짝 놀라요.','Tap the tail. A quick approach can also surprise your hamster.'],
  ['Sulk',1,'삐치기','Sulking','짧은 시간에 자꾸 톡톡 건드리면 돌아앉아요.','Repeated taps in quick succession can make the hamster turn away.'],
  ['Petted',1,'기분 좋은 표정','Bliss','아직 앱에서는 나오지 않는 표정이에요. 여기서 미리 볼 수 있어요.','Not triggered in the app yet. Preview it here.'],
  ['Roll',1,'데굴데굴','Roll','마우스 휠을 위로 굴려 보세요. 두 번 클릭해도 무작위 재주가 나와요.','Scroll up over the hamster. Double-click for a random trick.'],
  ['Dance',1,'춤추기','Dance','휠을 아래로 굴리거나 한참 노래할 때 춤을 춰요.','Scroll down. A long singalong can also turn into a dance.'],
  ['Held',2,'들어 올리기','Pick up','몸을 누른 채 드래그하면 앞발을 들고 매달려요.','Drag the body to pick your hamster up.'],
  ['Fall',2,'사뿐히 낙하','Drop','자리에 고정하지 않았다면 공중에서 놓을 때 아래로 떨어져요.','Release in midair with position locking off.'],
  ['Land',2,'착지','Landing','바닥에 닿으면 몸을 낮춰 충격을 받아내요.','The body squashes gently on landing.'],
  ['Dizzy',2,'어질어질','Dizzy','흔들리거나 크게 떨어진 뒤에 눈이 빙글빙글 돌아요.','A shaky ride or hard landing can leave your hamster dizzy.'],
  ['Hear',2,'부르면 쫑긋','Listening','바탕화면 빈 곳을 우클릭하거나 트레이에서 ‘여기로 부르기’를 골라요.','Right-click empty desktop space with calling enabled, or select 여기로 부르기 in the tray.'],
  ['Walk',2,'종종걸음','Walk','부른 곳으로 달려오거나 혼자 산책해요.','Call your hamster over or watch it go for a stroll.'],
  ['Wave',2,'반가운 인사','Hello','앱을 켜거나 부른 곳에 도착하면 앞발을 흔들어요.','A little wave on startup or after answering a call.'],
  ['Trip',2,'발이 꼬였어요','Stumble','혼자 빠르게 걷다가 가끔 자기 발에 걸려요.','Sometimes a brisk walk ends in a stumble.'],
  ['Beg',3,'씨앗 조르기','Beg for a seed','트레이에서 ‘씨앗 주기’를 누르고 마우스를 잠깐 멀리 두세요.','Choose 씨앗 주기 in the tray and keep the pointer away briefly.'],
  ['Eat',3,'오물오물','Nibble','씨앗을 주고 마우스를 가까이 대거나 잠시 기다리면 먹어요.','After offering a seed, move closer or wait a few seconds.'],
  ['Open',3,'입 벌리기','Open wide','글이나 그림, 파일을 끌어 몸 위에 잠시 멈춰 보세요.','Pause over the hamster while dragging text, an image or files.'],
  ['Stuff',3,'볼에 쏙','Tuck away','클립보드 담기가 켜져 있을 때 복사하거나 몸 위에 놓아 담으면 볼이 차올라요.','Copy with history enabled or drop a supported item onto the hamster.'],
  ['Full',3,'더는 못 담아요','No room','볼주머니가 꽉 찼거나 끌어온 것을 담지 못하면 고개를 저어요.','If a drop cannot be stored, the hamster shakes its head.'],
  ['Count',3,'씨앗 세기','Count seeds','볼에 든 것이 있으면 가끔 꺼내서 세어 봐요.','When it has something in its cheeks, your hamster may count the seeds.'],
  ['Cheer',3,'만세','Cheer','볼주머니에서 항목을 꺼내 클립보드에 올리면 두 앞발을 번쩍 들어요.','Restore an item from the pouch to the clipboard for a cheer.'],
  ['SpitOut',3,'볼 비우기','Empty cheeks','볼주머니의 마지막 항목을 지우거나 목록을 비워 보세요.','Clear the pouch or remove the last item.'],
  ['HopOn',4,'쳇바퀴 타기','Hop on','타이핑이 이어지면 쳇바퀴에 폴짝 올라가요.','Keep typing with wheel reactions enabled.'],
  ['Wheel',4,'쳇바퀴 달리기','Wheel run','타이핑하는 동안 쳇바퀴가 돌아요. 어떤 키인지는 읽지 않아요.','Typing keeps the wheel spinning. Key identities are not read.'],
  ['HopOff',4,'쳇바퀴에서 내리기','Hop off','입력이 잦아들면 쳇바퀴에서 내려와요.','Pause typing and the hamster climbs down.'],
  ['Tumble',4,'한 바퀴 휘리릭','Tumble','타이핑을 갑자기 멈출 때 가끔 쳇바퀴에 딸려 돌아요.','An abrupt pause can send the hamster tumbling around the wheel.'],
  ['Pant',4,'헥헥','Catch a breath','오래 달리고 난 뒤엔 가쁜 숨을 골라요.','After a long run, your hamster may need a breather.'],
  ['Sing',4,'노래 부르기','Sing along','음악 반응을 켜 두면 스피커 출력의 음량 변화에 맞춰 노래해요.','With music reactions on, changes in output volume can start a singalong.'],
  ['Flop',4,'납작 엎드리기','Lie down','집중 모드에서는 구석에서 쉬어요. 피곤할 때도 엎드려요.','In focus mode, Boltagu rests in a corner. Tired hamsters lie down too.'],
  ['Delivery',4,'택배 도착','Special delivery','새 버전 검증이 끝나고 방해되지 않을 때 작은 상자를 내밀어요.','After verifying an automatic update, Boltagu presents a parcel when you are not busy.'],
  ['Idle',5,'쉬어 가기','Rest','특별한 일이 없을 때 숨을 고르며 눈을 깜빡여요.','Between activities, look for breathing and little blinks.'],
  ['LookAround',5,'두리번두리번','Look around','한가하면 가끔 주변을 살펴요.','Watch your hamster scan the desktop during a break.'],
  ['Groom',5,'세수하기','Wash up','산책을 쉬는 동안 가끔 두 앞발로 얼굴을 닦아요.','Between strolls, your hamster may wash its face.'],
  ['Scratch',5,'귀 뒤 긁기','Scratch','한가할 때 뒷발로 귀 뒤를 긁곤 해요.','Idle moments sometimes call for a scratch behind the ear.'],
  ['Sniff',5,'킁킁','Sniff','호기심 많은 성격이면 더 자주 코를 들이밀어요.','Curious hamsters are more likely to sniff around.'],
  ['Sneeze',5,'에취','Sneeze','혼자 놀다가 드물게 재채기를 해요.','A rare surprise during quiet play.'],
  ['Yawn',5,'하품','Yawn','밤이 늦거나 졸리면 하품이 더 자주 나와요.','Yawns are more likely late at night or when sleepy.'],
  ['Burrow',5,'잠자리 파기','Burrow','입력이 1분 이상 없고 주변이 조용해지면 잠자리를 만들어요.','After a minute or more of quiet inactivity, Boltagu may make a bed.'],
  ['Sleep',5,'새근새근','Nap','잠자리를 만든 뒤 방해가 없으면 잠들어요.','Once settled and undisturbed, your hamster falls asleep.'],
  ['Wake',5,'잠 깨기','Wake up','다시 마우스를 움직이거나 입력을 시작하면 잠에서 깨요.','Resume activity to wake your hamster.'],
  ['Stretch',5,'기지개','Stretch','낮잠에서 깬 뒤 몸을 쭉 펴기도 해요.','A long stretch sometimes follows a nap.']
];
const el = id => document.getElementById(id);
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const image = (move, play) => `assets/v2/motions/${move[0]}${play && !reduced.matches ? '-play' : ''}.webp`;
let group = 0;
let current = moves[0];
const en = () => document.documentElement.lang === 'en';
const label = row => row[en() ? 3 : 2];
function show(row, play) {
  current = row;
  el('example').hidden = !row;
  if (!row) return;
  el('pose').src = image(row, play);
  el('name').textContent = label(row);
  el('when').textContent = row[en() ? 5 : 4];
  el('again').hidden = reduced.matches;
  for (const b of el('moves').children) b.setAttribute('aria-pressed', b.dataset.id === row[0]);
}
function filter() {
  const q = el('search').value.toLowerCase().trim();
  const rows = moves.filter(r => (!group || r[1] === group) && r.join(' ').toLowerCase().includes(q));
  el('count').textContent = rows.length ? (en() ? `${rows.length} motions` : `동작 ${rows.length}가지`) :
    (en() ? 'No matches. Clear the search or choose All.' : '찾는 동작이 없어요. 검색어를 지우거나 전체를 선택해 보세요.');
  el('moves').replaceChildren(...rows.map(row => {
    const b = document.createElement('button');
    b.dataset.id = row[0];
    const img = new Image(258,274);
    img.alt = '';
    img.loading = 'lazy';
    img.src = image(row, false);
    const title = document.createElement('span');
    title.textContent = label(row);
    b.append(img, title);
    b.addEventListener('click', () => {
      show(row, true);
      if (matchMedia('(max-width:740px)').matches && el('example').getBoundingClientRect().top < 0)
        el('example').scrollIntoView({behavior:'instant',block:'start'});
    });
    return b;
  }));
  show(rows.includes(current) ? current : rows[0], false);
}
function localize() {
  el('search-label').hidden = false;
  el('search').placeholder = en() ? 'Try “typing” or “nose”' : '예: 타이핑, 코, 잠';
  el('filters').replaceChildren(...groups.map((g, i) => {
    const b = document.createElement('button');
    b.textContent = g[en() ? 1 : 0];
    b.setAttribute('aria-pressed', i === group);
    b.addEventListener('click', () => {
      group = i;
      for (const t of el('filters').children) t.setAttribute('aria-pressed', t === b);
      filter();
    });
    return b;
  }));
  filter();
}
el('search').addEventListener('input', filter);
el('again').addEventListener('click', () => show(current, true));
document.addEventListener('locale', localize);
reduced.addEventListener('change', () => show(current, false));
localize();
