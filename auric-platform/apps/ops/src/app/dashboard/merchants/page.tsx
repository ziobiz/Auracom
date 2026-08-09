"use client";

import { useEffect, useState } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { apiFetch } from "@/lib/api";
import { pg } from "@/lib/nav-config";

type Merchant = {
  id: string;
  name: string;
  plan_code: string;
  status: string;
  site_token_hint: string | null;
  org_code: string;
  parent_name: string;
  org_path: string;
};

export default function MerchantsPage() {
  const { t } = useI18n();
  const [items, setItems] = useState<Merchant[]>([]);
  const [error, setError] = useState("");

  useEffect(() => {
    void apiFetch<{ items: Merchant[] }>("/v1/merchants")
      .then((res) => setItems(res.items))
      .catch((e: Error) => setError(e.message));
  }, []);

  return (
    <div className={pg.frame}>
      <div className={pg.frameHead}>
        <h1 className={pg.frameTitle}>{t.pages?.merchantsTitle}</h1>
        <div className={pg.framePath}>Home &gt; Merchants</div>
      </div>
      <div className={pg.frameBody}>
        <p className="text-xs text-gray-600">{t.pages?.merchantsBody}</p>
        {error && <p className="text-[11px] text-red-600">{error}</p>}
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-[12px]">
            <thead>
              <tr className="border-b bg-[#f8f9fa]">
                <th className="px-2 py-2">Code</th>
                <th className="px-2 py-2">Name</th>
                <th className="px-2 py-2">Plan</th>
                <th className="px-2 py-2">Parent</th>
                <th className="px-2 py-2">Token</th>
              </tr>
            </thead>
            <tbody>
              {items.map((m) => (
                <tr key={m.id} className="border-b hover:bg-black/[0.03]">
                  <td className="px-2 py-1.5 font-semibold">{m.org_code}</td>
                  <td className="px-2 py-1.5">{m.name}</td>
                  <td className="px-2 py-1.5">{m.plan_code}</td>
                  <td className="px-2 py-1.5">{m.parent_name}</td>
                  <td className="px-2 py-1.5 text-gray-500">{m.site_token_hint ?? "-"}</td>
                </tr>
              ))}
              {!items.length && !error && (
                <tr>
                  <td colSpan={5} className="px-2 py-4 text-gray-500">
                    …
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
