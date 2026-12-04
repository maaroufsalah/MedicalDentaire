/**
 * Browser-side API client. Calls are same-origin (/api/* is rewritten to the .NET API), so the
 * httpOnly auth cookies travel automatically. On a 401 it tries one silent refresh, then retries.
 */
export type ProblemDetails = {
  status: number;
  title?: string;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
  /** Per field, the stable code and parameters of each failed rule (translated client-side). */
  errorCodes?: Record<string, FieldErrorCode[]>;
  /** Parameters of a business error (sku, serial, lot…), used by the translated message. */
  params?: ErrorParams;
  traceId?: string;
};

export type ErrorParams = Record<string, string | number | boolean | null>;
export type FieldErrorCode = { code: string; params?: ErrorParams | null };

export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly errors?: Record<string, string[]>;
  readonly errorCodes?: Record<string, FieldErrorCode[]>;
  readonly params?: ErrorParams;

  constructor(problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? 'Request failed');
    this.status = problem.status;
    this.code = problem.code ?? 'UNKNOWN';
    this.errors = problem.errors;
    this.errorCodes = problem.errorCodes;
    this.params = problem.params;
  }
}

let refreshing: Promise<boolean> | null = null;

/** Single in-flight refresh shared by concurrent 401s. */
function refreshSession(): Promise<boolean> {
  refreshing ??= fetch('/api/auth/refresh', { method: 'POST', credentials: 'same-origin' })
    .then((r) => r.ok)
    .catch(() => false)
    .finally(() => {
      refreshing = null;
    });
  return refreshing;
}

export type Query = Record<string, string | number | boolean | null | undefined | string[]>;

export function toSearch(query?: Query): string {
  if (!query) return '';
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') continue;
    if (Array.isArray(value)) value.forEach((v) => params.append(key, v));
    else params.set(key, String(value));
  }
  const s = params.toString();
  return s ? `?${s}` : '';
}

async function request<T>(method: string, path: string, body?: unknown, retry = true): Promise<T> {
  const isForm = typeof FormData !== 'undefined' && body instanceof FormData;
  const response = await fetch(`/api${path}`, {
    method,
    credentials: 'same-origin',
    headers: body !== undefined && !isForm ? { 'Content-Type': 'application/json' } : undefined,
    body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
  });

  // Every call except the session endpoints themselves gets one silent refresh and retry.
  if (response.status === 401 && retry && !/^\/auth\/(login|refresh|logout)/.test(path)) {
    if (await refreshSession()) return request<T>(method, path, body, false);
    if (typeof window !== 'undefined') {
      window.location.assign(`/login?next=${encodeURIComponent(window.location.pathname)}`);
    }
  }

  if (!response.ok) {
    let problem: ProblemDetails = { status: response.status };
    try {
      problem = { status: response.status, ...(await response.json()) };
    } catch {
      /* non-JSON error body */
    }
    throw new ApiError(problem);
  }

  if (response.status === 204) return undefined as T;
  const type = response.headers.get('content-type') ?? '';
  return (type.includes('json') ? await response.json() : await response.blob()) as T;
}

export const api = {
  get: <T>(path: string, query?: Query) => request<T>('GET', path + toSearch(query)),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body ?? {}),
  put: <T>(path: string, body?: unknown) => request<T>('PUT', path, body ?? {}),
  delete: <T>(path: string) => request<T>('DELETE', path),
  /** Downloads a file (PDF, Excel, ZPL) and opens or saves it. */
  async download(path: string, fileName: string, open = false) {
    const blob = await request<Blob>('GET', path);
    const url = URL.createObjectURL(blob);
    if (open) {
      window.open(url, '_blank', 'noopener');
    } else {
      const a = document.createElement('a');
      a.href = url;
      a.download = fileName;
      a.click();
    }
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  },
  /** Posts a body and saves the file the server returns (exports built from rows rendered on screen). */
  async downloadPost(path: string, body: unknown, fileName: string) {
    const blob = await request<Blob>('POST', path, body);
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    a.click();
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  },
};

export type Paged<T> = { items: T[]; total: number; page: number; pageSize: number; totalPages: number };
