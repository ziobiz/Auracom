import { notFound } from "next/navigation";
import { SiteFooter } from "@/components/SiteFooter";
import { SiteHeader } from "@/components/SiteHeader";
import { getMessages, isLocale, locales, type Locale } from "@/lib/i18n";

export function generateStaticParams() {
  return locales.map((locale) => ({ locale }));
}

export default async function LocaleLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ locale: string }>;
}) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const locale = raw as Locale;
  const t = await getMessages(locale);

  return (
    <div className="flex min-h-screen flex-col">
      <SiteHeader locale={locale} labels={t.nav} />
      <main className="flex-1">{children}</main>
      <SiteFooter
        locale={locale}
        rights={t.footer.rights}
        ops={t.footer.ops}
        privacy={t.nav.privacy}
        terms={t.nav.terms}
      />
    </div>
  );
}
