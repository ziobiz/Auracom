const API_BASE =
  (typeof process !== "undefined" && process.env.NEXT_PUBLIC_API_URL) ||
  "https://api.auricism.com";

export type ApiUser = {
  id: string;
  loginId: string;
  displayName: string;
  role: string;
  locale: string;
  org: { id: string; name: string; level: string; path: string };
};

export type AuthState = {
  token: string;
  user: ApiUser;
};

const STORAGE_KEY = "auric_ops_auth";

export function getApiBase() {
  return API_BASE.replace(/\/$/, "");
}

export function loadAuth(): AuthState | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as AuthState) : null;
  } catch {
    return null;
  }
}

export function saveAuth(state: AuthState | null) {
  if (!state) localStorage.removeItem(STORAGE_KEY);
  else localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
}

export class ApiError extends Error {
  status: number;
  code?: string;
  constructor(status: number, message: string, code?: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit & { auth?: boolean } = {},
): Promise<T> {
  const headers = new Headers(options.headers || {});
  headers.set("Content-Type", "application/json");
  if (options.auth !== false) {
    const auth = loadAuth();
    if (auth?.token) headers.set("Authorization", `Bearer ${auth.token}`);
  }
  const res = await fetch(`${getApiBase()}${path}`, { ...options, headers });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) {
    throw new ApiError(res.status, data.message || res.statusText, data.error);
  }
  return data as T;
}

export async function loginRequest(loginId: string, password: string) {
  const data = await apiFetch<{ token: string; user: ApiUser }>("/v1/auth/login", {
    method: "POST",
    auth: false,
    body: JSON.stringify({ loginId, password }),
  });
  saveAuth(data);
  return data;
}
