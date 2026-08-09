import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function PrivacyPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  return (
    <PageShell title={t.legal.privacyTitle}>
      <p>{t.legal.privacyBody}</p>
    </PageShell>
  );
}
