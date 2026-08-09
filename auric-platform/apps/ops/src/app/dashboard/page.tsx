"use client";

import { useEffect, useState } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { apiFetch } from "@/lib/api";
import { pg } from "@/lib/nav-config";

type Summary = { orgs: number; merchants: number; users: number };

export default function DashboardPage() {
  const { t } = useI18n();
  const [summary, setSummary] = useState<Summary | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    void apiFetch<Summary>("/v1/dashboard/summary")
      .then(setSummary)
      .catch((e: Error) => setError(e.message));
  }, []);

  return (
    <div className={pg.frame}>
      <div className={pg.frameHead}>
        <h1 className={pg.frameTitle}>{t.pages?.dashboardTitle}</h1>
        <div className={pg.framePath}>Home &gt; Dashboard</div>
      </div>
      <div className={pg.frameBody}>
        <p className="text-xs text-gray-600">{t.pages?.dashboardBody}</p>
        {error && <p className="text-[11px] text-red-600">{error}</p>}
        <div className="grid gap-3 sm:grid-cols-3">
          {[
            { label: t.nav?.organizations ?? "Orgs", value: summary?.orgs },
            { label: t.nav?.merchants ?? "Merchants", value: summary?.merchants },
            { label: t.nav?.users ?? "Users", value: summary?.users },
          ].map((card) => (
            <div key={card.label} className={pg.card}>
              <div className={pg.cardHead}>{card.label}</div>
              <div className={`${pg.cardBody} text-2xl font-bold`}>
                {summary ? card.value : "…"}
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
