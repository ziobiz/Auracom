import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function PricingPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const t = await getMessages(raw as Locale);
  return (
    <PageShell title={t.pricing.title}>
      <p>{t.pricing.body}</p>
      <ul className="grid gap-3 sm:grid-cols-3">
        {[t.pricing.prepaid, t.pricing.flat, t.pricing.perUse].map((label) => (
          <li key={label} className="card-soft font-semibold text-brand-800">
            {label}
          </li>
        ))}
      </ul>
      <p className="text-xs">{t.pricing.note}</p>
    </PageShell>
  );
}
