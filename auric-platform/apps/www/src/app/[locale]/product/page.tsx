import Link from "next/link";
import { notFound } from "next/navigation";
import { PageShell } from "@/components/PageShell";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function ProductPage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const locale = raw as Locale;
  const t = await getMessages(locale);
  return (
    <PageShell title={t.product.title}>
      <p>{t.product.body}</p>
      <div className="grid gap-4 pt-2 sm:grid-cols-3">
        <div className="card-soft">
          <h2 className="font-semibold text-brand-800">{t.product.desktopTitle}</h2>
          <p className="mt-2 text-sm">{t.product.desktopBody}</p>
        </div>
        <div className="card-soft">
          <h2 className="font-semibold text-brand-800">{t.product.opsTitle}</h2>
          <p className="mt-2 text-sm">{t.product.opsBody}</p>
        </div>
        <div className="card-soft">
          <h2 className="font-semibold text-brand-800">{t.product.aiTitle}</h2>
          <p className="mt-2 text-sm">{t.product.aiBody}</p>
          <Link href={`/${locale}/product/ai/`} className="mt-3 inline-block text-sm font-semibold text-brand-700">
            →
          </Link>
        </div>
      </div>
    </PageShell>
  );
}
