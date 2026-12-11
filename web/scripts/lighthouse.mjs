// Runs Lighthouse against the production build (scripts/serve-dist.mjs, /api proxied to the backend), on mobile and
// desktop, as a guest and as the demo accounts of the backend seeder (customer, staff, admin). Each form is one
// Lighthouse user flow with a step per page: lighthouse-reports/summary.<form>.html is Lighthouse's flow report, which
// opens on a summary of every page and holds each page's full report; the same reports are also written per page, as
// HTML and JSON, to lighthouse-reports/<role>/.
// Needs a fresh "npm run build" and the backend running in Development with demo data (see ../backend/README.md).
// Demo accounts use Seed:DemoPassword from the backend's appsettings.Development.json. The administrator's password
// is a user secret of the AppHost, so the admin pages run only when CRS_ADMIN_PASSWORD is set.
//   npm run lighthouse
//   npm run lighthouse -- --roles=customer,staff --only=desktop
//   npm run lighthouse -- --roles=guest --pages=/,/samochody
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import * as chromeLauncher from 'chrome-launcher';
import { generateReport, startFlow } from 'lighthouse';
import desktopConfig from 'lighthouse/core/config/desktop-config.js';
import puppeteer from 'puppeteer-core';
import { startServer } from './serve-dist.mjs';

const PORT = 4300;
const BASE_URL = `http://localhost:${PORT}`;
const webDir = resolve(fileURLToPath(new URL('..', import.meta.url)));
const reportsDir = join(webDir, 'lighthouse-reports');
const backendSettings = join(
  webDir,
  '..',
  'backend',
  'src',
  'CarRental.Api',
  'appsettings.Development.json',
);

const { values: args } = parseArgs({
  options: {
    only: { type: 'string' },
    roles: { type: 'string' },
    pages: { type: 'string' },
  },
});

const forms = [
  { name: 'mobile', config: undefined },
  { name: 'desktop', config: desktopConfig },
].filter(({ name }) => !args.only || args.only === name);

function demoPassword() {
  return JSON.parse(readFileSync(backendSettings, 'utf8')).Seed?.DemoPassword;
}

/** GETs an API endpoint through the proxy, with the session cookie of the role. */
async function api(path, cookie) {
  const response = await fetch(BASE_URL + path, { headers: cookie ? { cookie } : {} });
  if (!response.ok) {
    throw new Error(`GET ${path} answered ${response.status}. Is the backend running?`);
  }
  return response.json();
}

/** Signs in through the API and returns the session cookies (name and value) the backend set. */
async function signIn(email, password) {
  const response = await fetch(`${BASE_URL}/api/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!response.ok) throw new Error(`Sign-in as ${email} failed (${response.status}).`);
  return response.headers.getSetCookie().map((header) => {
    const [pair] = header.split(';');
    const separator = pair.indexOf('=');
    return { name: pair.slice(0, separator), value: pair.slice(separator + 1) };
  });
}

/** A period a month ahead, as the catalogue writes it in the query string. */
function bookingPeriod() {
  const day = (offset) => {
    const date = new Date(Date.now() + offset * 24 * 60 * 60 * 1000);
    return `${date.toISOString().slice(0, 10)}T10:00`;
  };
  return `od=${day(30)}&do=${day(33)}`;
}

/** Each role: how to sign in (none for the guest) and the pages to audit, with ids taken from the API. */
const roles = [
  {
    name: 'guest',
    async pages() {
      const [car] = await api('/api/catalog/featured');
      return [
        '/',
        '/samochody',
        ...(car ? [`/samochody/${car.id}`] : []),
        '/zarezerwuj',
        '/regulamin',
        '/logowanie',
        '/rejestracja',
        '/brak-dostepu',
        '/nie-ma-takiej-strony',
      ];
    },
  },
  {
    name: 'customer',
    email: 'jan.kowalski@auto.local',
    password: demoPassword,
    async pages(cookie) {
      const [car] = await api('/api/catalog/featured');
      const { items } = await api('/api/reservations/mine?pageSize=1', cookie);
      return [
        '/konto',
        '/konto/rezerwacje',
        ...(items[0] ? [`/konto/rezerwacje/${items[0].id}`] : []),
        ...(car ? [`/rezerwacja/${car.id}?${bookingPeriod()}`] : []),
      ];
    },
  },
  {
    name: 'staff',
    email: 'pracownik1@auto.local',
    password: demoPassword,
    async pages(cookie) {
      const reservations = await api('/api/staff/reservations?pageSize=1', cookie);
      const customers = await api('/api/staff/customers?pageSize=1', cookie);
      const cars = await api('/api/staff/cars?pageSize=1', cookie);
      const reservation = reservations.items[0];
      const customer = customers.items[0];
      const car = cars.items[0];
      return [
        '/panel',
        '/panel/rezerwacje',
        ...(reservation ? [`/panel/rezerwacje/${reservation.id}`] : []),
        '/panel/wydania',
        '/panel/zwroty',
        '/panel/samochody',
        ...(car ? [`/panel/flota/${car.id}`] : []),
        '/panel/flota/nowy',
        '/panel/klienci',
        ...(customer ? [`/panel/klienci/${customer.id}`] : []),
      ];
    },
  },
  {
    name: 'admin',
    email: 'admin@auto.local',
    password: () => process.env.CRS_ADMIN_PASSWORD,
    async pages() {
      return ['/panel/admin/kategorie', '/panel/admin/slowniki', '/panel/admin/uzytkownicy'];
    },
  },
].filter(({ name }) => !args.roles || args.roles.split(',').includes(name));

/**
 * Puts the session cookies into the browser (or removes them for the guest) through the DevTools protocol.
 * Lighthouse resets the page storage before each run but keeps cookies, so the session survives the audit.
 */
async function setSession(chrome, cookies) {
  const { webSocketDebuggerUrl } = await (
    await fetch(`http://127.0.0.1:${chrome.port}/json/version`)
  ).json();
  const socket = new WebSocket(webSocketDebuggerUrl);
  await new Promise((resolvePromise, reject) => {
    socket.addEventListener('open', resolvePromise, { once: true });
    socket.addEventListener('error', reject, { once: true });
  });
  let id = 0;
  const send = (method, params = {}) =>
    new Promise((resolvePromise, reject) => {
      const messageId = ++id;
      const onMessage = ({ data }) => {
        const message = JSON.parse(data);
        if (message.id !== messageId) return;
        socket.removeEventListener('message', onMessage);
        if (message.error) reject(new Error(`${method}: ${message.error.message}`));
        else resolvePromise(message.result);
      };
      socket.addEventListener('message', onMessage);
      socket.send(JSON.stringify({ id: messageId, method, params }));
    });
  try {
    await send('Storage.clearCookies');
    if (cookies.length > 0) {
      await send('Storage.setCookies', {
        cookies: cookies.map(({ name, value }) => ({
          name,
          value,
          url: BASE_URL,
          httpOnly: true,
          sameSite: 'Strict',
        })),
      });
    }
  } finally {
    socket.close();
  }
}

function slug(page) {
  const path = page.split('?')[0];
  return path === '/' ? 'home' : path.replace(/^\//, '').replaceAll('/', '-');
}

const server = await startServer(PORT);
let chrome;
try {
  rmSync(reportsDir, { recursive: true, force: true });
  mkdirSync(reportsDir, { recursive: true });

  // A fresh profile, like an incognito window: no extensions, no stored data, cookie notice visible.
  chrome = await chromeLauncher.launch({ chromeFlags: ['--headless=new'] });

  // Sign in once per role; the session serves both forms.
  const sessions = [];
  for (const role of roles) {
    let cookie;
    let cookies = [];
    if (role.email) {
      const password = role.password();
      if (!password) {
        console.log(
          `${role.name}: no password (see the comment at the top of this script), skipped`,
        );
        continue;
      }
      cookies = await signIn(role.email, password);
      cookie = cookies.map(({ name, value }) => `${name}=${value}`).join('; ');
    }
    const pages = args.pages ? args.pages.split(',') : await role.pages(cookie);
    mkdirSync(join(reportsDir, role.name), { recursive: true });
    sessions.push({ role: role.name, cookies, pages });
  }
  console.log();

  const browser = await puppeteer.connect({
    browserURL: `http://127.0.0.1:${chrome.port}`,
    defaultViewport: null,
  });
  const rows = [];
  for (const form of forms) {
    const page = await browser.newPage();
    const flow = await startFlow(page, {
      name: `Car Rental System (${form.name})`,
      config: form.config,
      flags: { logLevel: 'error' },
    });
    for (const { role, cookies, pages } of sessions) {
      await setSession(chrome, cookies);
      for (const path of pages) {
        process.stdout.write(`${role.padEnd(9)} ${form.name.padEnd(8)} ${path} ... `);
        // A flow keeps storage between navigations unless told otherwise; each page is measured as a cold load.
        await flow.navigate(BASE_URL + path, {
          name: `${role}: ${path}`,
          disableStorageReset: false,
        });
        console.log('done');
      }
    }
    await page.close();

    process.stdout.write(`${form.name}: auditing ... `);
    const flowResult = await flow.createFlowResult();
    writeFileSync(
      join(reportsDir, `summary.${form.name}.html`),
      generateReport(flowResult, 'html'),
    );
    console.log('done\n');

    let step = 0;
    for (const { role, pages } of sessions) {
      for (const path of pages) {
        const { lhr } = flowResult.steps[step++];
        const file = join(reportsDir, role, `${slug(path)}.${form.name}`);
        writeFileSync(`${file}.html`, generateReport(lhr, 'html'));
        writeFileSync(`${file}.json`, JSON.stringify(lhr, null, 2));

        const score = (id) => Math.round((lhr.categories[id]?.score ?? 0) * 100);
        // A guard that sends the page elsewhere (e.g. to the sign-in) means the audit measured the wrong screen.
        const finalPath = new URL(lhr.finalDisplayedUrl).pathname;
        const redirected = finalPath !== new URL(BASE_URL + path).pathname;
        rows.push({
          role,
          page: path,
          form: form.name,
          performance: score('performance'),
          accessibility: score('accessibility'),
          'best-practices': score('best-practices'),
          seo: score('seo'),
          ...(redirected ? { redirectedTo: finalPath } : {}),
          ...(lhr.runtimeError ? { error: lhr.runtimeError.message } : {}),
        });
      }
    }
  }
  await browser.disconnect();

  console.table(rows);
  writeFileSync(join(reportsDir, 'summary.json'), JSON.stringify(rows, null, 2));
  console.log(`Reports: ${reportsDir}`);
} finally {
  await chrome?.kill();
  server.close();
}
