import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function PartnersJoinPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  return (
    <PageShell title={t.partners.joinTitle}>
      <p>{t.partners.joinBody}</p>
      <a href="https://ops.auricism.com/" className="btn-primary inline-flex">
        {t.partners.joinCta}
      </a>
    </PageShell>
  );
}
