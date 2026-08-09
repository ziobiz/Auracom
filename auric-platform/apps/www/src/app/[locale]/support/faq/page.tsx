import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function FaqPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  const items = [
    { q: t.support.q1, a: t.support.a1 },
    { q: t.support.q2, a: t.support.a2 },
    { q: t.support.q3, a: t.support.a3 },
  ];
  return (
    <PageShell title={t.support.faqTitle}>
      {items.map((item) => (
        <div key={item.q} className="card-soft">
          <h2 className="font-semibold text-[var(--ink)]">{item.q}</h2>
          <p className="mt-2">{item.a}</p>
        </div>
      ))}
    </PageShell>
  );
}
