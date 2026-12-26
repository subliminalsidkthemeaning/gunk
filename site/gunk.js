// The same frames the app uses. The bottom of the window is his floor.
(() => {
  const EYES = {"Walk":[[26,31],[27,32],[27,33],[27,32],[26,31],[25,32],[25,33],[25,32]],"Idle":[[26,33],[26,34],[26,34],[26,34],[26,33],[26,32],[26,32],[26,32]],"Run":[[30,30],[30,31],[30,33],[30,31],[30,30],[30,31],[30,33],[30,31]],"Fall":[[26,34],[26,34],[26,34],[26,34],[26,34],[26,34],[26,34],[26,34]],"Land":[[26,39],[26,41],[26,38],[26,31],[26,35],[26,32],[26,34],[26,33]],"Plant":[0,0,0,0,0,0,0,0],"Sit":[[26,37],[26,37],[26,37],[26,37],[26,37],[26,37],[26,37],[26,37]],"Sleep":[0,0,0,0,0,0,0,0],"Grab":[[26,30],[28,30],[29,30],[28,30],[26,30],[24,30],[23,30],[24,30]],"Dizzy":[0,0,0,0,0,0,0,0],"Push":[[29,35],[30,35],[31,35],[30,35],[29,35],[28,35],[27,35],[28,35]],"Hip":[0,0,0,0,0,0,0,0],"Laugh":[0,0,0,0,0,0,0,0],"Dust":[[26,34],[26,33],[26,32],[26,33],[26,34],[26,33],[26,32],[26,33]],"Carry":[[26,30],[26,31],[26,33],[26,31],[26,30],[26,31],[26,33],[26,31]],"Stomp":[[26,35],[26,33],[26,31],[26,33],[26,35],[26,33],[26,31],[26,33]],"Climb":[[28,32],[28,31],[28,30],[28,31],[28,32],[28,31],[28,30],[28,31]]};
  const ROWS = Object.keys(EYES);
  const TOP = 28; // spare rows above his head for whatever he is carrying
  const CELL = { Walk: 83, Carry: 83, Run: 60, Sleep: 450 };
  const canvas = document.getElementById('gunk'), g = canvas.getContext('2d', { willReadFrequently: true });
  const button = document.getElementById('download');
  const still = matchMedia('(prefers-reduced-motion: reduce)');
  if (!/Windows/.test(navigator.userAgent)) document.getElementById('elsewhere').hidden = false;

  const sheet = new Image(), leg = new Image();
  let k = 2, x = 0, y = 0, vx = 0, vy = 0, flip = false, pose = 'Idle', posed = 0, state = 'fall', since = 0, plan = 0;
  let mouse = { x: 0, y: 0 }, grip = null, trail = [], last = 0, blink = 0, turns = 0, pulled = 0, lost = null, started = false;

  const width = () => document.documentElement.clientWidth;
  const floor = () => innerHeight;
  const edge = () => 26 * k;
  const pick = list => list[Math.floor(Math.random() * list.length)];
  function enter(next, now) { state = next; since = now; }
  function wear(next, now) { if (pose !== next) { pose = next; posed = now; } }

  function draw(now) {
    const f = Math.floor((now - posed) / (CELL[pose] || 110)) & 7;
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.clearRect(0, 0, 72, 100);
    if (turns) { g.translate(36, 40 + TOP); g.rotate(turns * Math.PI / 2); g.translate(-36, -40 - TOP); }
    else if (flip) { g.translate(72, 0); g.scale(-1, 1); }
    g.drawImage(sheet, f * 72, ROWS.indexOf(pose) * 72, 72, 72, 0, TOP, 72, 72);
    const eye = EYES[pose][f];
    if (eye && !turns) {
      const box = canvas.getBoundingClientRect();
      let dx = Math.sign(Math.round((mouse.x - box.left - box.width / 2) / 24)) * (flip ? -1 : 1);
      const dy = Math.max(-1, Math.min(1, Math.round((mouse.y - box.top - box.height * .4) / 90)));
      if (now > blink) blink = now + 2200 + Math.random() * 4000;
      const shut = blink - now < 120;
      for (const at of [4, 16]) for (let j = 0; j < 2; j++) for (let i = -1; i < 1; i++) {
        const px = eye[0] + at + dx + i, py = eye[1] + dy + j + TOP;
        const c = g.getImageData(flip ? 71 - px : px, py, 1, 1).data;
        if (c[0] > 200 && c[1] > 180 && c[2] < 90) { g.fillStyle = '#171321'; g.fillRect(px, py, 1, 1); }
      }
      if (shut) for (const at of [4, 16]) { g.fillStyle = '#a4c444'; g.fillRect(eye[0] + at - 3, eye[1] + TOP, 7, 3); g.fillStyle = '#171321'; g.fillRect(eye[0] + at - 3, eye[1] + TOP + 1, 7, 1); }
    }
    // The missing leg of the K. He is keeping it.
    if (pose === 'Carry') g.drawImage(leg, 14, 7);
    canvas.style.transform = `translate(${Math.round(x - 36 * k)}px, ${Math.round(y - floor() - 0 + 8 * k)}px)`;
  }

  function wander(now) {
    turns = 0;
    const next = pick(['walk', 'walk', 'walk', 'sit', 'hip', 'idle', 'trip']);
    enter(next, now); plan = now + { walk: 3000 + Math.random() * 6000, sit: 5000, hip: 2600, idle: 2200, trip: 2600 }[next];
    if (next === 'walk') flip = x > width() - 140 || x > 140 && Math.random() < .5;
  }
  function heist() {
    if (sessionStorage.getItem('gunk') || document.hidden) return false;
    const b = button.getBoundingClientRect();
    return b.top > 60 && b.bottom < innerHeight - 60;
  }
  function stride(speed, dt) {
    x += (flip ? -1 : 1) * speed * k * dt;
    if (x < edge() || x > width() - edge()) { x = Math.max(edge(), Math.min(width() - edge(), x)); return true; }
    return false;
  }

  function step(now, dt) {
    const t = now - since;
    switch (state) {
      case 'fall':
        wear(vy < 0 ? 'Grab' : 'Fall', now);
        vy += 1950 * dt; y += vy * dt; x += vx * dt;
        if (x < edge() || x > width() - edge()) { x = Math.max(edge(), Math.min(width() - edge(), x)); vx *= -.6; }
        if (y >= floor()) {
          y = floor();
          if (vy > 800 && Math.abs(vx) > 60) { vy *= -.35; vx *= .7; }
          else { vx = vy = 0; enter(started ? 'land' : 'trip', now); plan = now + 1500; started = true; }
        }
        return;
      case 'land': wear(t < 800 ? 'Land' : 'Stomp', now); break;
      case 'walk':
        wear('Carry', now);
        if (stride(5 / .083 * .5, dt)) flip = !flip;
        if (t > 1500 && heist()) { sessionStorage.setItem('gunk', '1'); enter('stalk', now); return; }
        break;
      case 'stalk': {
        const goal = button.getBoundingClientRect().right - 8;
        wear('Carry', now); flip = goal < x;
        if (Math.abs(goal - x) < 6) { enter('leap', now); lost = { x, y }; } else stride(5 / .083 * .5, dt);
        return;
      }
      case 'leap': {
        const b = button.getBoundingClientRect(), u = Math.min(1, t / 420);
        wear('Climb', now); flip = true;
        x = lost.x + (b.right - 8 - lost.x) * u;
        y = lost.y + (b.bottom + 44 * k - lost.y) * u - 60 * Math.sin(u * Math.PI);
        if (u === 1) enter('drag', now);
        return;
      }
      case 'drag': {
        // Three heaves of six pixels. The link stays a link the whole time.
        const want = Math.min(18, (Math.floor(t / 520) + 1) * 6);
        if (want !== pulled) { pulled = want; button.style.transform = `translateX(${pulled}px)`; }
        const b = button.getBoundingClientRect();
        wear('Climb', now); x = b.right - 8; y = b.bottom + 44 * k + (t / 260 % 2 < 1 ? 0 : k);
        if (b.bottom < 0 || b.top > innerHeight || t > 1900) { vx = 0; vy = 0; enter('drop', now); }
        return;
      }
      case 'drop':
        wear('Grab', now); vy += 1950 * dt; y += vy * dt;
        if (y >= floor()) { y = floor(); vy = 0; flip = x > width() / 2; enter('roll', now); }
        return;
      case 'roll':
        wear('Dizzy', now); turns = Math.floor(t / 90) & 3; if (flip) turns = (4 - turns) & 3;
        if (stride(250, dt)) { turns = 0; enter('dust', now); plan = now + 2600; }
        return;
      case 'dust': wear(t < 1100 ? 'Dizzy' : 'Dust', now); break;
      case 'sit': wear('Sit', now); break;
      case 'hip': wear('Hip', now); break;
      case 'idle': wear('Idle', now); break;
      case 'trip': wear(t < 1500 ? 'Plant' : 'Dust', now); break;
      case 'held':
        wear('Grab', now); x = mouse.x + grip.x; y = mouse.y + grip.y;
        return;
    }
    if (y !== floor()) y = floor();
    if (now > plan) wander(now);
  }

  function loop(now) {
    const dt = Math.min(.05, (now - last) / 1000); last = now;
    step(now, dt); draw(now);
    requestAnimationFrame(loop);
  }

  function onHim(e) {
    const b = canvas.getBoundingClientRect(), px = Math.floor((e.clientX - b.left) / k), py = Math.floor((e.clientY - b.top) / k);
    return px >= 0 && py >= 0 && px < 72 && py < 100 && g.getImageData(px, py, 1, 1).data[3] > 0;
  }
  function interactive() {
    addEventListener('pointerdown', e => {
      if (e.button || e.target.closest('a') || !onHim(e)) return;
      e.preventDefault();
      mouse = { x: e.clientX, y: e.clientY }; grip = { x: x - e.clientX, y: y - e.clientY }; trail = [];
      turns = 0; enter('held', performance.now());
    });
    addEventListener('touchstart', e => { const t = e.touches[0]; if (!e.target.closest('a') && onHim(t)) e.preventDefault(); }, { passive: false });
    addEventListener('pointermove', e => {
      mouse = { x: e.clientX, y: e.clientY };
      if (state === 'held') { trail.push([performance.now(), e.clientX, e.clientY]); if (trail.length > 6) trail.shift(); }
      else document.documentElement.style.cursor = onHim(e) && !e.target.closest('a') ? 'grab' : '';
    });
    const release = () => {
      if (state !== 'held') return;
      const now = performance.now(), a = trail[0], b = trail[trail.length - 1];
      const fresh = a && b && now - b[0] < 90 && b[0] > a[0], cap = v => Math.max(-2200, Math.min(2200, v));
      vx = fresh ? cap((b[1] - a[1]) / (b[0] - a[0]) * 1000) : 0;
      vy = fresh ? cap((b[2] - a[2]) / (b[0] - a[0]) * 1000) : 0;
      enter('fall', now);
    };
    addEventListener('pointerup', release); addEventListener('pointercancel', release);
  }
  function size() { k = innerWidth >= 1000 ? 3 : 2; x = Math.max(edge(), Math.min(width() - edge(), x)); if (still.matches) { x = width() - edge() - 20; y = floor(); draw(0); } }

  function clips() {
    for (const v of document.querySelectorAll('video')) {
      if (still.matches) { v.autoplay = false; v.pause(); v.currentTime = 0; }
      else new IntersectionObserver(([e]) => e.isIntersecting ? v.play().catch(() => {}) : v.pause(), { rootMargin: '200px' }).observe(v);
    }
  }
  Promise.all([sheet, leg].map((img, i) => new Promise(r => { img.onload = r; img.src = ['sprite.png', 'leg.png'][i]; }))).then(() => {
    mouse = { x: innerWidth / 3, y: innerHeight / 3 };
    size(); addEventListener('resize', size); clips();
    if (still.matches) { pose = 'Sit'; blink = 1e9; x = width() - edge() - 20; y = floor(); draw(0); return; }
    x = width() * .72; y = -40; last = performance.now(); interactive(); requestAnimationFrame(loop);
  });
})();
