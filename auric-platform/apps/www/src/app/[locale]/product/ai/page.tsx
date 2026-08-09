import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function ProductAiPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  return (
    <PageShell title={t.product.aiTitle}>
      <p>{t.product.aiBody}</p>
      <p className="rounded-lg border border-[var(--line)] bg-white/70 p-4 text-sm">{t.product.aiNote}</p>
    </PageShell>
  );
}
