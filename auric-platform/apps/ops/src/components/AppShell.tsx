"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { SideNav } from "@/components/SideNav";
import { apiFetch, loadAuth, saveAuth, type ApiUser } from "@/lib/api";
import { locales, type Locale } from "@/lib/i18n";

export function AppShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const { t, locale, setLocale, ready } = useI18n();
  const [collapsed, setCollapsed] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [user, setUser] = useState<ApiUser | null>(null);

  useEffect(() => {
    const auth = loadAuth();
    if (!auth) {
      router.replace("/login/");
      return;
    }
    setUser(auth.user);
    void apiFetch<{ user: ApiUser }>("/v1/auth/me")
      .then((res) => {
        const next = { token: auth.token, user: res.user };
        saveAuth(next);
        setUser(res.user);
      })
      .catch(() => {
        saveAuth(null);
        router.replace("/login/");
      });
  }, [router]);

  if (!ready || !user) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-[var(--shell-main-bg)] text-sm text-gray-600">
        Loading…
      </div>
    );
  }

  return (
    <div className="pg-admin flex min-h-screen" data-shell-theme="default">
      <div className="sticky top-0 h-screen shrink-0">
        <SideNav
          collapsed={collapsed}
          onToggle={() => setCollapsed((v) => !v)}
          mobileOpen={mobileOpen}
          onCloseMobile={() => setMobileOpen(false)}
        />
      </div>
      <div className="flex min-w-0 flex-1 flex-col" style={{ background: "var(--shell-main-bg)" }}>
        <div
          className="flex flex-wrap items-center justify-between gap-2 border-b px-3 py-2"
          style={{
            background: "var(--shell-session-bg)",
            borderColor: "var(--shell-session-border)",
            color: "var(--shell-session-text)",
          }}
        >
          <div className="flex items-center gap-2">
            <button
              type="button"
              className="rounded border px-2 py-1 text-[11px] md:hidden"
              onClick={() => setMobileOpen(true)}
            >
              Menu
            </button>
            <span
              className="rounded bg-white px-2 py-0.5 text-[11px] font-semibold"
              style={{ border: "1px solid var(--shell-session-pill-border)" }}
            >
              {user.role}
            </span>
            <span className="text-[11px]">{user.org.name}</span>
            <span className="text-[11px] text-gray-600">{user.displayName}</span>
          </div>
          <div className="flex items-center gap-2">
            <select
              className="rounded border bg-white px-2 py-1 text-[11px]"
              value={locale}
              onChange={(e) => setLocale(e.target.value as Locale)}
            >
              {locales.map((l) => (
                <option key={l} value={l}>
                  {l.toUpperCase()}
                </option>
              ))}
            </select>
            <button
              type="button"
              className="rounded border bg-white px-2 py-1 text-[11px]"
              onClick={() => {
                saveAuth(null);
                router.replace("/login/");
              }}
            >
              {t.nav?.logout ?? "Logout"}
            </button>
          </div>
        </div>
        <div className="flex-1 overflow-auto p-3 sm:p-4">{children}</div>
      </div>
    </div>
  );
}
