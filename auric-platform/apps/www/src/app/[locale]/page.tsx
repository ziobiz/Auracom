import Link from "next/link";
import { notFound } from "next/navigation";
import { getMessages, isLocale, type Locale } from "@/lib/i18n";

export default async function HomePage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale: raw } = await params;
  if (!isLocale(raw)) notFound();
  const locale = raw as Locale;
  const t = await getMessages(locale);
  const lines = t.home.heroTitle.split("\n");

  return (
    <div className="container-page py-10 sm:py-16">
      <section className="grid items-center gap-10 lg:grid-cols-2">
        <div>
          <p className="mb-3 text-xs font-semibold uppercase tracking-[0.2em] text-brand-600">
            {t.meta.tagline}
          </p>
          <h1 className="text-3xl font-bold leading-tight text-[var(--ink)] sm:text-5xl">
            {lines.map((line) => (
              <span key={line} className="block">
                {line}
              </span>
            ))}
          </h1>
          <p className="mt-5 max-w-xl text-base leading-relaxed text-[var(--muted)] sm:text-lg">
            {t.home.heroSub}
          </p>
          <div className="mt-8 flex flex-wrap gap-3">
            <Link href={`/${locale}/product/`} className="btn-primary">
              {t.home.ctaPrimary}
            </Link>
            <Link href={`/${locale}/partners/join/`} className="btn-ghost">
              {t.home.ctaSecondary}
            </Link>
          </div>
        </div>
        <div className="relative overflow-hidden rounded-2xl border border-[var(--line)] bg-gradient-to-br from-brand-700 to-brand-900 p-8 text-white shadow-lg">
          <div className="absolute -right-10 -top-10 h-40 w-40 rounded-full bg-white/10" />
          <div className="absolute -bottom-16 -left-8 h-48 w-48 rounded-full bg-brand-400/20" />
          <div className="relative space-y-4">
            <div className="text-sm uppercase tracking-widest text-brand-100">Auricism</div>
            <div className="text-2xl font-semibold">Auric Desktop · Ops · AI</div>
            <p className="text-sm leading-relaxed text-brand-50/90">
              www.auricism.com · ops.auricism.com
            </p>
          </div>
        </div>
      </section>

      <section className="mt-14 grid gap-4 sm:grid-cols-3">
        {[
          { title: t.home.feat1Title, body: t.home.feat1Body },
          { title: t.home.feat2Title, body: t.home.feat2Body },
          { title: t.home.feat3Title, body: t.home.feat3Body },
        ].map((f) => (
          <article key={f.title} className="card-soft">
            <h2 className="text-base font-semibold text-brand-800">{f.title}</h2>
            <p className="mt-2 text-sm leading-relaxed text-[var(--muted)]">{f.body}</p>
          </article>
        ))}
      </section>
    </div>
  );
}
