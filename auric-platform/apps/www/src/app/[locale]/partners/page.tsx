import Link from "next/link";
import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function PartnersPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const locale = raw as Locale;
  const t = await getMessages(locale);
  return (
    <PageShell title={t.partners.title}>
      <p>{t.partners.body}</p>
      <Link href={`/${locale}/partners/join/`} className="btn-primary mt-2 inline-flex">
        {t.partners.joinTitle}
      </Link>
    </PageShell>
  );
}
