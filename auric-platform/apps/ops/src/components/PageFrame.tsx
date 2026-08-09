"use client";

import { useI18n } from "@/components/LocaleProvider";
import type { Messages } from "@/lib/i18n";
import { pg } from "@/lib/nav-config";

type PageKey = keyof Messages["pages"];

export function PageFrame({
  titleKey,
  bodyKey,
  path,
}: {
  titleKey: PageKey;
  bodyKey: PageKey;
  path: string;
}) {
  const { t } = useI18n();
  return (
    <div className={pg.frame}>
      <div className={pg.frameHead}>
        <h1 className={pg.frameTitle}>{t.pages?.[titleKey] ?? String(titleKey)}</h1>
        <div className={pg.framePath}>{path}</div>
      </div>
      <div className={pg.frameBody}>
        <p className="text-xs leading-relaxed text-gray-600">{t.pages?.[bodyKey]}</p>
        <div className={pg.card}>
          <div className={pg.cardHead}>Status</div>
          <div className={pg.cardBody}>{t.pages?.comingSoon}</div>
        </div>
      </div>
    </div>
  );
}
