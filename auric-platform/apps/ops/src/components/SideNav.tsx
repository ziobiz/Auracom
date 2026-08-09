"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { navItems, pg } from "@/lib/nav-config";

export function SideNav({
  collapsed,
  onToggle,
  mobileOpen,
  onCloseMobile,
}: {
  collapsed: boolean;
  onToggle: () => void;
  mobileOpen: boolean;
  onCloseMobile: () => void;
}) {
  const pathname = usePathname() || "/";
  const { t } = useI18n();
  const [openGroups, setOpenGroups] = useState<Record<string, boolean>>({
    "/dashboard/hq-policy/": true,
  });

  function isActive(href: string) {
    if (href === "/dashboard/") return pathname === "/dashboard" || pathname === "/dashboard/";
    return pathname === href || pathname.startsWith(href);
  }

  const aside = (
    <aside
      className={`${pg.sidebar} flex h-full flex-col text-white ${collapsed ? "w-[64px]" : "w-[220px]"}`}
      style={{ background: "var(--shell-sidebar-bg)", borderRight: "1px solid var(--shell-sidebar-border)" }}
    >
      <div className="pg-sidebar-logo flex items-center justify-between px-3">
        {!collapsed && <span className="text-sm font-bold tracking-wide">{t.appName ?? "Auricism Ops"}</span>}
        {collapsed && <span className="mx-auto text-xs font-bold">A</span>}
      </div>

      <nav className="flex-1 space-y-0.5 overflow-y-auto px-2 py-2">
        {navItems.map((item) => {
          const active = isActive(item.href);
          const label = t.nav?.[item.labelKey] ?? item.labelKey;
          if (item.children?.length) {
            const open = openGroups[item.href] ?? false;
            return (
              <div key={item.href}>
                <button
                  type="button"
                  className={`flex w-full items-center justify-between rounded px-2 py-1.5 text-left text-[12px] ${
                    active ? "pg-nav-item-active" : "pg-nav-item-idle"
                  }`}
                  style={{
                    color: active ? "var(--shell-nav-active-text)" : "var(--shell-nav-idle)",
                    background: active ? "var(--shell-nav-active-bg)" : "transparent",
                  }}
                  onClick={() => setOpenGroups((s) => ({ ...s, [item.href]: !open }))}
                >
                  <span className="truncate">{collapsed ? label.slice(0, 1) : label}</span>
                  {!collapsed && <span className="text-[10px] opacity-70">{open ? "▾" : "▸"}</span>}
                </button>
                {open && !collapsed && (
                  <div className="ml-2 mt-0.5 space-y-0.5 border-l border-white/20 pl-2">
                    {item.children.map((child) => {
                      const childActive = isActive(child.href);
                      return (
                        <Link
                          key={child.href}
                          href={child.href}
                          onClick={onCloseMobile}
                          className={`block rounded px-2 py-1 text-[12px] ${
                            childActive ? "pg-nav-item-active" : "pg-nav-item-idle"
                          }`}
                          style={{
                            color: childActive ? "var(--shell-nav-active-text)" : "var(--shell-nav-idle)",
                            background: childActive ? "var(--shell-nav-active-bg)" : "transparent",
                          }}
                        >
                          {t.nav?.[child.labelKey] ?? child.labelKey}
                        </Link>
                      );
                    })}
                  </div>
                )}
              </div>
            );
          }
          return (
            <Link
              key={item.href}
              href={item.href}
              onClick={onCloseMobile}
              className={`block rounded px-2 py-1.5 text-[12px] ${active ? "pg-nav-item-active" : "pg-nav-item-idle"}`}
              style={{
                color: active ? "var(--shell-nav-active-text)" : "var(--shell-nav-idle)",
                background: active ? "var(--shell-nav-active-bg)" : "transparent",
              }}
              title={label}
            >
              {collapsed ? label.slice(0, 1) : label}
            </Link>
          );
        })}
      </nav>

      <div className="pg-sidebar-collapse-wrap px-2 pb-3">
        <button type="button" className="pg-sidebar-collapse w-full text-[11px]" onClick={onToggle}>
          {collapsed ? t.nav?.expand ?? "Expand" : t.nav?.collapse ?? "Collapse"}
        </button>
      </div>
    </aside>
  );

  return (
    <>
      <div className="hidden h-full md:block">{aside}</div>
      {mobileOpen && (
        <div className="fixed inset-0 z-50 flex md:hidden">
          <button type="button" className="absolute inset-0 bg-black/40" aria-label="Close" onClick={onCloseMobile} />
          <div className="relative z-10 h-full shadow-xl">{aside}</div>
        </div>
      )}
    </>
  );
}
