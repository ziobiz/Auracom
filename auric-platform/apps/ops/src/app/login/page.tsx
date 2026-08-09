"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState, type FormEvent } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { ApiError, loadAuth, loginRequest } from "@/lib/api";
import { locales, type Locale } from "@/lib/i18n";
import { pg } from "@/lib/nav-config";

export default function LoginPage() {
  const router = useRouter();
  const { t, locale, setLocale, ready } = useI18n();
  const [id, setId] = useState("admin");
  const [password, setPassword] = useState("admin");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (loadAuth()) router.replace("/dashboard/");
  }, [router]);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    setBusy(true);
    try {
      await loginRequest(id.trim(), password);
      router.replace("/dashboard/");
    } catch (err) {
      const msg =
        err instanceof ApiError
          ? err.message
          : "Network error — check API";
      setError(msg);
    } finally {
      setBusy(false);
    }
  }

  if (!ready) return null;

  return (
    <div className="flex min-h-screen items-center justify-center p-4">
      <form onSubmit={onSubmit} className={`${pg.frame} w-full max-w-md`}>
        <div className={pg.frameHead}>
          <h1 className={pg.frameTitle}>{t.login?.title ?? "Login"}</h1>
          <select
            className="rounded border px-2 py-1 text-[11px]"
            value={locale}
            onChange={(e) => setLocale(e.target.value as Locale)}
          >
            {locales.map((l) => (
              <option key={l} value={l}>
                {l.toUpperCase()}
              </option>
            ))}
          </select>
        </div>
        <div className={`${pg.frameBody} space-y-3`}>
          <label className="block text-xs">
            <span className="mb-1 block font-semibold">{t.login?.id}</span>
            <input
              className="w-full rounded border px-2 py-1.5"
              value={id}
              onChange={(e) => setId(e.target.value)}
              autoComplete="username"
            />
          </label>
          <label className="block text-xs">
            <span className="mb-1 block font-semibold">{t.login?.password}</span>
            <input
              type="password"
              className="w-full rounded border px-2 py-1.5"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete="current-password"
            />
          </label>
          {error && <p className="text-[11px] text-red-600">{error}</p>}
          <p className="text-[11px] text-gray-500">{t.login?.hint}</p>
          <button
            type="submit"
            disabled={busy}
            className="rounded bg-[#565e6d] px-4 py-2 text-xs font-semibold text-white disabled:opacity-60"
          >
            {busy ? "..." : t.login?.submit}
          </button>
        </div>
      </form>
    </div>
  );
}
