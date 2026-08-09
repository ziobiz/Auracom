import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function ContactPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  return (
    <PageShell title={t.company.contactTitle}>
      <p>{t.company.contactBody}</p>
      <p>
        <a className="font-semibold text-brand-700" href={`mailto:${t.company.email}`}>
          {t.company.email}
        </a>
      </p>
      <p>
        <a className="font-semibold text-brand-700" href={t.company.web}>
          {t.company.web}
        </a>
      </p>
    </PageShell>
  );
}
