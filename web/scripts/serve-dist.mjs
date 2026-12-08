// Serves the production build like the deployed app: static files from dist, index.html for SPA routes, and
// /api and /media proxied to the backend with the targets from proxy.conf.json. No dependencies, Node only.
//   node scripts/serve-dist.mjs [port]
import { createReadStream, existsSync, readFileSync, statSync } from 'node:fs';
import { createServer, request } from 'node:http';
import { extname, join, normalize, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const webDir = resolve(fileURLToPath(new URL('..', import.meta.url)));
const distDir = join(webDir, 'dist', 'car-rental-web', 'browser');
const proxyConfig = JSON.parse(readFileSync(join(webDir, 'proxy.conf.json'), 'utf8'));
const proxies = Object.entries(proxyConfig).map(([prefix, { target }]) => ({
  prefix,
  target: new URL(target),
}));

const mimeTypes = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.avif': 'image/avif',
  '.ico': 'image/x-icon',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
  '.txt': 'text/plain; charset=utf-8',
};

function proxy(req, res, target) {
  const upstream = request(
    {
      protocol: target.protocol,
      hostname: target.hostname,
      port: target.port,
      method: req.method,
      path: req.url,
      headers: { ...req.headers, host: target.host },
    },
    (upstreamRes) => {
      res.writeHead(upstreamRes.statusCode ?? 502, upstreamRes.headers);
      upstreamRes.pipe(res);
    },
  );
  upstream.on('error', (error) => {
    res.writeHead(502, { 'content-type': 'text/plain; charset=utf-8' });
    res.end(`Backend unavailable at ${target.origin}: ${error.message}`);
  });
  req.pipe(upstream);
}

function serveFile(res, file, cacheable) {
  res.writeHead(200, {
    'content-type': mimeTypes[extname(file).toLowerCase()] ?? 'application/octet-stream',
    // Hashed bundles are immutable, like on a real host; index.html must not be cached.
    'cache-control': cacheable ? 'public, max-age=31536000, immutable' : 'no-cache',
  });
  createReadStream(file).pipe(res);
}

export function startServer(port = 8080) {
  if (!existsSync(join(distDir, 'index.html'))) {
    throw new Error(`No build in ${distDir}. Run "npm run build" first.`);
  }

  const server = createServer((req, res) => {
    const match = proxies.find(({ prefix }) => req.url?.startsWith(prefix));
    if (match) {
      proxy(req, res, match.target);
      return;
    }

    const pathname = decodeURIComponent(new URL(req.url ?? '/', 'http://localhost').pathname);
    const file = normalize(join(distDir, pathname));
    if (file.startsWith(distDir) && existsSync(file) && statSync(file).isFile()) {
      serveFile(res, file, /-[A-Za-z0-9_-]{8}\.(js|css)$/.test(file));
      return;
    }
    serveFile(res, join(distDir, 'index.html'), false);
  });

  return new Promise((resolvePromise) => {
    server.listen(port, () => resolvePromise(server));
  });
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const port = Number(process.argv[2] ?? 8080);
  await startServer(port);
  console.log(`Serving ${distDir} at http://localhost:${port}`);
  for (const { prefix, target } of proxies) console.log(`  ${prefix} -> ${target.origin}`);
}
