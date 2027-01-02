// HTTP client: tokens, refresh rotation and error messages.
const AUTH_KEY = 'finalq.auth';

const session = {
  read() {
    try { return JSON.parse(localStorage.getItem(AUTH_KEY) || sessionStorage.getItem(AUTH_KEY)); }
    catch { return null; }
  },
  save(auth, remember) {
    const persist = remember ?? localStorage.getItem(AUTH_KEY) !== null;
    this.clear();
    (persist ? localStorage : sessionStorage).setItem(AUTH_KEY, JSON.stringify(auth));
  },
  clear() { localStorage.removeItem(AUTH_KEY); sessionStorage.removeItem(AUTH_KEY); }
};

class ApiError extends Error {
  constructor(status, code, message) { super(message); this.status = status; this.code = code; }
}

let refreshing = null;

// The server revokes every session if a refresh token is used twice, so refresh once across all tabs.
function refreshSession(staleToken) {
  const run = async () => {
    const auth = session.read();
    if (!auth) return false;
    if (auth.accessToken !== staleToken) return true;
    const res = await fetch('/api/auth/refresh', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: auth.refreshToken })
    });
    if (res.ok) { session.save(await res.json()); return true; }
    if (res.status === 401 || res.status === 403) session.clear();
    return false;
  };
  refreshing ??= (navigator.locks ? navigator.locks.request('finalq-refresh', run) : run())
    .finally(() => { refreshing = null; });
  return refreshing;
}

async function toError(res) {
  let p = {};
  try { p = await res.json(); } catch { /* no body */ }
  // Server failures are not explained to the student; the details stay in the server log.
  if (res.status >= 500) return new ApiError(res.status, p.title,
    L('Something went wrong on our side. Try again in a moment.', 'حصلت مشكلة عندنا. حاول تاني بعد شوية.'));
  const message = p.detail || Object.values(p.errors || {}).flat()[0] ||
    (res.status === 429 ? 'Too many requests. Try again shortly.' : `Request failed (${res.status}).`);
  return new ApiError(res.status, p.title, message);
}

async function request(path, { method = 'GET', body } = {}, retried = false) {
  const auth = session.read();
  const headers = {};
  if (auth) headers.Authorization = `Bearer ${auth.accessToken}`;
  const isForm = body instanceof FormData;
  if (body !== undefined && !isForm) headers['Content-Type'] = 'application/json';
  let res;
  try {
    res = await fetch('/api/' + path, {
      method, headers, body: body === undefined || isForm ? body : JSON.stringify(body)
    });
  } catch {
    throw new ApiError(0, 'network', L('Cannot reach the server. Check your connection and try again.', 'مش قادرين نوصل للسيرفر. اتأكد من النت وحاول تاني.'));
  }
  if (res.status === 401 && auth && !retried) {
    if (await refreshSession(auth.accessToken)) return request(path, { method, body }, true);
    if (!session.read()) sessionExpired();
  }
  if (!res.ok) throw await toError(res);
  return res;
}

async function api(path, options) {
  const res = await request(path, options);
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

const apiBlob = async path => (await request(path)).blob();
const post = (path, body = {}) => api(path, { method: 'POST', body });
const put = (path, body) => api(path, { method: 'PUT', body });
const patch = (path, body) => api(path, { method: 'PATCH', body });
const del = (path, body) => api(path, { method: 'DELETE', body });

// Polls a background job until it finishes.
async function waitForJob(jobId, onProgress) {
  for (;;) {
    const job = await api('jobs/' + jobId);
    onProgress?.(job);
    if (job.status === 'Completed') return job;
    if (job.status === 'Failed') throw new ApiError(500, 'job', job.error || 'The task failed.');
    await new Promise(r => setTimeout(r, 2000));
  }
}
