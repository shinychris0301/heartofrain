// Browser-only VK authorization diagnostic. Uses dummy state/PKCE values and
// prints no full URLs, cookies, tokens, or response bodies.
import { spawn } from 'node:child_process';
import { mkdtemp, readFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import path from 'node:path';

const chromePath = process.env.HOTR_VK_DIAGNOSTIC_CHROME;
if (!chromePath) throw new Error('Set HOTR_VK_DIAGNOSTIC_CHROME');
const profile = await mkdtemp(path.join(tmpdir(), 'hotr-vk-cdp-'));
const chrome = spawn(chromePath, [
  '--headless=new', '--no-first-run', '--disable-extensions',
  '--remote-debugging-port=0', `--user-data-dir=${profile}`, 'about:blank',
], { stdio: 'ignore', windowsHide: true });

const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
async function activePort() {
  for (let i = 0; i < 100; i++) {
    if (chrome.exitCode !== null) throw new Error('Chrome exited before DevTools started');
    try {
      const data = await readFile(path.join(profile, 'DevToolsActivePort'), 'utf8');
      return Number(data.split(/\r?\n/)[0]);
    } catch { await wait(100); }
  }
  throw new Error('Chrome DevTools port did not appear');
}

let socket;
try {
  const port = await activePort();
  const target = await (await fetch(`http://127.0.0.1:${port}/json/new?about:blank`, { method: 'PUT' })).json();
  socket = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => {
    socket.addEventListener('open', resolve, { once: true });
    socket.addEventListener('error', reject, { once: true });
  });
  let nextId = 1;
  const pending = new Map();
  const events = [];
  const consoleObjects = [];
  const sanitize = value => String(value ?? '')
    .replace(/https?:\/\/[^\s?]+\?[^\s]+/g, url => url.split('?')[0] + '?<redacted>')
    .replace(/[A-Za-z0-9_-]{45,}/g, '<long-value>')
    .slice(0, 450);
  socket.addEventListener('message', ({ data }) => {
    const event = JSON.parse(data);
    if (event.id) {
      const task = pending.get(event.id);
      if (task) { pending.delete(event.id); event.error ? task.reject(event.error) : task.resolve(event.result); }
      return;
    }
    const p = event.params || {};
    if (event.method === 'Network.responseReceived') {
      const u = new URL(p.response.url);
      if (u.hostname.endsWith('vk.ru') || u.hostname.endsWith('vk.com') || u.hostname.endsWith('vk-portal.net'))
        events.push({ type: 'http', host: u.hostname, path: u.pathname, status: p.response.status, resource: p.type });
    } else if (event.method === 'Network.loadingFailed') {
      events.push({ type: 'network-error', reason: sanitize(p.errorText), resource: p.type });
    } else if (event.method === 'Runtime.exceptionThrown') {
      const d = p.exceptionDetails || {};
      events.push({ type: 'exception', text: sanitize(d.exception?.description || d.text) });
    } else if (event.method === 'Runtime.consoleAPICalled' && ['error', 'warning'].includes(p.type)) {
      events.push({ type: 'console-' + p.type, text: sanitize((p.args || []).map(a => a.value ?? a.description).join(' ')) });
      for (const arg of p.args || []) if (arg.objectId) consoleObjects.push(arg.objectId);
    } else if (event.method === 'Log.entryAdded' && ['error', 'warning'].includes(p.entry?.level)) {
      events.push({ type: 'log-' + p.entry.level, text: sanitize(p.entry.text) });
    }
  });
  function send(method, params = {}) {
    const id = nextId++;
    socket.send(JSON.stringify({ id, method, params }));
    return new Promise((resolve, reject) => pending.set(id, { resolve, reject }));
  }
  for (const domain of ['Page', 'Runtime', 'Network', 'Log']) await send(domain + '.enable');
  const url = new URL('https://id.vk.ru/authorize');
  for (const [key, value] of Object.entries({
    client_id: '54867814', response_type: 'code',
    redirect_uri: 'https://api.novamind-it.ru/v1/identity/vk/callback',
    state: 'A'.repeat(43), code_challenge: 'A'.repeat(43),
    code_challenge_method: 's256', scope: '', prompt: 'login',
  })) url.searchParams.set(key, value);
  const variant = process.env.HOTR_VK_DIAGNOSTIC_VARIANT || 'minimal';
  if (variant === 'sdk-shaped' || variant === 'base-domain') {
    url.searchParams.set('v', '"2.6.1"');
    url.searchParams.set('sdk_type', 'vkid');
    url.searchParams.set('app_id', '54867814');
    url.searchParams.set('stats_info', Buffer.from(JSON.stringify({
      flow_source: 'from_custom_auth', session_id: '00000000-0000-4000-8000-000000000000',
    })).toString('base64'));
    if (variant === 'base-domain') url.searchParams.set('redirect_uri', 'https://api.novamind-it.ru');
  } else if (variant !== 'minimal') {
    throw new Error('Unknown diagnostic variant');
  }
  await send('Page.navigate', { url: url.toString() });
  await wait(12000);
  const body = await send('Runtime.evaluate', { expression: 'document.body?.innerText?.slice(0,300) ?? ""', returnByValue: true });
  const consoleDetails = [];
  const additionalData = [];
  for (const objectId of consoleObjects.slice(0, 8)) {
    try {
      const properties = await send('Runtime.getProperties', { objectId, ownProperties: true });
      const own = [];
      for (const property of properties.result || []) {
        const value = property.value;
        if (!value) continue;
        const item = { name: sanitize(property.name) };
        if (value.type === 'string' || value.type === 'number' || value.type === 'boolean') item.value = sanitize(value.value);
        else item.type = value.subtype || value.type;
        own.push(item);
        if (property.name === 'additional_data' && value.objectId) {
          const nested = await send('Runtime.getProperties', { objectId: value.objectId, ownProperties: true });
          additionalData.push((nested.result || []).filter(p => p.name !== 'length').slice(0, 10).map(p => ({
            name: sanitize(p.name), value: sanitize(p.value?.value ?? p.value?.description),
          })));
        }
      }
      consoleDetails.push(own.slice(0, 30));
    } catch { consoleDetails.push([{ name: 'unavailable' }]); }
  }
  console.log(JSON.stringify({ variant, pageText: sanitize(body.result?.value), events, consoleDetails, additionalData }, null, 2));
} finally {
  socket?.close();
  chrome.kill();
  // The task-specific temporary Chrome profile can be removed manually after
  // review. No recursive deletion is attempted by this diagnostic script.
}
