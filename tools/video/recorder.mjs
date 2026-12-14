// Films the app: Chrome's screencast (DevTools protocol) gives sharp JPEG frames with their time, at the page's
// device pixels (a 1280 x 720 window at scale 1.5 gives 1920 x 1080). A drawn mouse pointer shows where the
// "person" points and clicks; Playwright's own mouse moves it, so the clicks are real.
import fs from 'node:fs';
import path from 'node:path';

const sleep = ms => new Promise(r => setTimeout(r, ms));

// Added to every page: the pointer, and a ring when it clicks. Its place survives a page change.
export const pointerScript = () => {
  const install = () => {
    if (document.getElementById('__pointer')) return;
    const p = document.createElement('div');
    p.id = '__pointer';
    p.innerHTML = '<svg width="30" height="38" viewBox="0 0 30 38"><path d="M2 2 L2 30 L9.5 23 L14.5 35 L19.5 33 L14.5 21.5 L25 21.5 Z" fill="#1d2330" stroke="#fff" stroke-width="2.2" stroke-linejoin="round"/></svg>';
    Object.assign(p.style, { position: 'fixed', left: '0', top: '0', zIndex: 2147483647, pointerEvents: 'none',
      transform: `translate(${sessionStorage.__px ?? -60}px, ${sessionStorage.__py ?? -60}px)`, filter: 'drop-shadow(0 2px 3px rgba(0,0,0,.3))' });
    document.documentElement.appendChild(p);
    addEventListener('mousemove', e => {
      p.style.transform = `translate(${e.clientX - 2}px, ${e.clientY - 2}px)`;
      sessionStorage.__px = e.clientX - 2; sessionStorage.__py = e.clientY - 2;
    }, true);
    addEventListener('mousedown', e => {
      const r = document.createElement('div');
      Object.assign(r.style, { position: 'fixed', left: `${e.clientX - 22}px`, top: `${e.clientY - 22}px`, width: '44px', height: '44px',
        borderRadius: '50%', border: '4px solid rgba(164,70,31,.85)', zIndex: 2147483646, pointerEvents: 'none',
        transition: 'transform .45s ease-out, opacity .45s ease-out' });
      document.documentElement.appendChild(r);
      requestAnimationFrame(() => { r.style.transform = 'scale(1.8)'; r.style.opacity = '0'; });
      setTimeout(() => r.remove(), 600);
    }, true);
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', install); else install();
};

export class Recorder {
  constructor(page) { this.page = page; this.frames = []; this.cdp = null; }

  async start(dir, size) {
    fs.rmSync(dir, { recursive: true, force: true });
    fs.mkdirSync(dir, { recursive: true });
    this.dir = dir; this.frames = []; this.size = size;
    this.cdp = await this.page.context().newCDPSession(this.page);
    this.cdp.on('Page.screencastFrame', async ({ data, metadata, sessionId }) => {
      const file = path.join(dir, `${String(this.frames.length).padStart(5, '0')}.jpg`);
      fs.writeFileSync(file, Buffer.from(data, 'base64'));
      this.frames.push({ file, time: metadata.timestamp });
      await this.cdp.send('Page.screencastFrameAck', { sessionId }).catch(() => {});
    });
    await this.cdp.send('Page.startScreencast', { format: 'jpeg', quality: 92, maxWidth: size.width, maxHeight: size.height, everyNthFrame: 1 });
    this.started = Date.now() / 1000;
    // Nudge a repaint so the first frame comes at once.
    await this.page.evaluate(() => { document.body.style.outline = '0 solid transparent'; }).catch(() => {});
  }

  async stop() {
    const stopped = Date.now() / 1000;
    await this.cdp.send('Page.stopScreencast').catch(() => {});
    await sleep(150);
    await this.cdp.detach().catch(() => {});
    if (!this.frames.length) throw new Error('The screencast gave no frame.');
    return { frames: this.frames, started: this.started, stopped };
  }
}

// What a recipe uses to act on the page, at a human pace.
export class Actor {
  constructor(page, duration) { this.page = page; this.duration = duration; this.t0 = Date.now(); }
  elapsed() { return (Date.now() - this.t0) / 1000; }
  remaining() { return Math.max(0, this.duration - this.elapsed()); }
  wait(ms) { return sleep(ms); }
  async hold() { await sleep(this.remaining() * 1000); }

  async goto(url) {
    await this.page.goto(url, { waitUntil: 'load' });
    await this.page.waitForLoadState('networkidle').catch(() => {});
  }

  locate(target) { return typeof target === 'string' ? this.page.locator(target).first() : target; }

  // Scrolls (smoothly) so the target sits at `at` (0 top, 1 bottom) of the window.
  async scrollTo(target, { at = 0.3, ms = 900 } = {}) {
    const box = await this.locate(target).boundingBox();
    if (!box) throw new Error(`Nothing to scroll to: ${target}`);
    const viewport = this.page.viewportSize();
    const delta = box.y - viewport.height * at;
    await this.scrollBy(delta, ms);
  }

  async scrollBy(delta, ms = 900) {
    await this.page.evaluate(async ([delta, ms]) => {
      const from = scrollY, max = document.documentElement.scrollHeight - innerHeight;
      const to = Math.max(0, Math.min(max, from + delta));
      const start = performance.now();
      await new Promise(done => {
        const step = now => {
          const t = Math.min(1, (now - start) / ms);
          const ease = t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
          scrollTo(0, from + (to - from) * ease);
          if (t < 1) requestAnimationFrame(step); else done();
        };
        requestAnimationFrame(step);
      });
    }, [delta, ms]);
  }

  // Moves the pointer onto the target (scrolling to it first when it is off screen).
  async point(target, { ms = 700 } = {}) {
    const locator = this.locate(target);
    let box = await locator.boundingBox();
    const viewport = this.page.viewportSize();
    if (!box || box.y < 60 || box.y + box.height > viewport.height - 40) { await this.scrollTo(locator, { at: 0.45 }); box = await locator.boundingBox(); }
    const x = box.x + Math.min(box.width / 2, 60), y = box.y + box.height / 2;
    await this.page.mouse.move(x, y, { steps: Math.max(8, Math.round(ms / 16)) });
    await sleep(150);
    return locator;
  }

  async click(target, { pause = 350, navigates = false } = {}) {
    const locator = await this.point(target);
    await sleep(pause);
    if (navigates) {
      await Promise.all([this.page.waitForNavigation({ waitUntil: 'load' }), locator.click()]);
      await this.page.waitForLoadState('networkidle').catch(() => {});
    }
    else await locator.click();
  }

  async type(target, text, { delay = 65 } = {}) {
    const locator = await this.point(target);
    await locator.click();
    await locator.fill('');
    await locator.pressSequentially(text, { delay });
    await sleep(250);
  }

  async choose(target) { await this.click(target, { pause: 250 }); }
}
