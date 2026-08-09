"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";
import { locales, type Locale } from "@/lib/i18n";

type NavLabels = {
  home: string;
  company: string;
  product: string;
  partners: string;
  pricing: string;
  support: string;
  login: string;
  menu: string;
};

export function SiteHeader({
  locale,
  labels,
}: {
  locale: Locale;
  labels: NavLabels;
}) {
  const [open, setOpen] = useState(false);
  const pathname = usePathname() || `/${locale}`;

  const links = [
    { href: `/${locale}/`, label: labels.home },
    { href: `/${locale}/company/about/`, label: labels.company },
    { href: `/${locale}/product/`, label: labels.product },
    { href: `/${locale}/partners/`, label: labels.partners },
    { href: `/${locale}/pricing/`, label: labels.pricing },
    { href: `/${locale}/support/faq/`, label: labels.support },
  ];

  function switchLocale(next: Locale) {
    const rest = pathname.replace(/^\/[a-z]{2}(?=\/|$)/, "") || "/";
    return `/${next}${rest.endsWith("/") ? rest : `${rest}/`}`;
  }

  return (
    <header className="sticky top-0 z-40 border-b border-[var(--line)] bg-white/80 backdrop-blur">
      <div className="container-page flex h-16 items-center justify-between gap-4">
        <Link href={`/${locale}/`} className="text-lg font-bold tracking-wide text-brand-800">
          Auricism
        </Link>

        <nav className="hidden items-center gap-5 md:flex">
          {links.map((l) => (
            <Link key={l.href} href={l.href} className="text-sm text-[var(--muted)] hover:text-brand-700">
              {l.label}
            </Link>
          ))}
        </nav>

        <div className="flex items-center gap-2">
          <select
            className="rounded border border-[var(--line)] bg-white px-2 py-1 text-xs"
            value={locale}
            onChange={(e) => {
              window.location.href = switchLocale(e.target.value as Locale);
            }}
            aria-label="Language"
          >
            {locales.map((l) => (
              <option key={l} value={l}>
                {l.toUpperCase()}
              </option>
            ))}
          </select>
          <a
            href="https://ops.auricism.com/"
            className="hidden rounded-md bg-brand-700 px-3 py-1.5 text-xs font-semibold text-white sm:inline-flex"
          >
            {labels.login}
          </a>
          <button
            type="button"
            className="inline-flex rounded border border-[var(--line)] px-2 py-1 text-xs md:hidden"
            onClick={() => setOpen((v) => !v)}
            aria-expanded={open}
          >
            {labels.menu}
          </button>
        </div>
      </div>

      {open && (
        <div className="border-t border-[var(--line)] bg-white md:hidden">
          <div className="container-page flex flex-col gap-3 py-4">
            {links.map((l) => (
              <Link
                key={l.href}
                href={l.href}
                className="text-sm text-[var(--ink)]"
                onClick={() => setOpen(false)}
              >
                {l.label}
              </Link>
            ))}
            <a href="https://ops.auricism.com/" className="text-sm font-semibold text-brand-700">
              {labels.login}
            </a>
          </div>
        </div>
      )}
    </header>
  );
}
