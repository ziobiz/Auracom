import Link from "next/link";
import type { Locale } from "@/lib/i18n";

export function SiteFooter({
  locale,
  rights,
  ops,
  privacy,
  terms,
}: {
  locale: Locale;
  rights: string;
  ops: string;
  privacy: string;
  terms: string;
}) {
  return (
    <footer className="mt-16 border-t border-[var(--line)] bg-white/70">
      <div className="container-page flex flex-col gap-4 py-8 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="font-bold text-brand-800">Auricism</div>
          <p className="mt-1 text-xs text-[var(--muted)]">{rights}</p>
        </div>
        <div className="flex flex-wrap gap-4 text-xs text-[var(--muted)]">
          <Link href={`/${locale}/legal/privacy/`}>{privacy}</Link>
          <Link href={`/${locale}/legal/terms/`}>{terms}</Link>
          <a href="https://ops.auricism.com/">{ops}</a>
        </div>
      </div>
    </footer>
  );
}
