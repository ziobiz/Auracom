"use client";

import { useEffect, useState } from "react";
import { useI18n } from "@/components/LocaleProvider";
import { apiFetch } from "@/lib/api";
import { pg } from "@/lib/nav-config";

type Org = {
  id: string;
  code: string;
  name: string;
  level: string;
  path: string;
  status: string;
};

export default function OrganizationsPage() {
  const { t } = useI18n();
  const [items, setItems] = useState<Org[]>([]);
  const [error, setError] = useState("");

  useEffect(() => {
    void apiFetch<{ items: Org[] }>("/v1/orgs")
      .then((res) => setItems(res.items))
      .catch((e: Error) => setError(e.message));
  }, []);

  return (
    <div className={pg.frame}>
      <div className={pg.frameHead}>
        <h1 className={pg.frameTitle}>{t.pages?.organizationsTitle}</h1>
        <div className={pg.framePath}>Home &gt; Organizations</div>
      </div>
      <div className={pg.frameBody}>
        <p className="text-xs text-gray-600">{t.pages?.organizationsBody}</p>
        {error && <p className="text-[11px] text-red-600">{error}</p>}
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-[12px]">
            <thead>
              <tr className="border-b bg-[#f8f9fa]">
                <th className="px-2 py-2">Code</th>
                <th className="px-2 py-2">Name</th>
                <th className="px-2 py-2">Level</th>
                <th className="px-2 py-2">Path</th>
              </tr>
            </thead>
            <tbody>
              {items.map((o) => (
                <tr key={o.id} className="border-b hover:bg-black/[0.03]">
                  <td className="px-2 py-1.5 font-semibold">{o.code}</td>
                  <td className="px-2 py-1.5">{o.name}</td>
                  <td className="px-2 py-1.5">{o.level}</td>
                  <td className="px-2 py-1.5 text-gray-500">{o.path}</td>
                </tr>
              ))}
              {!items.length && !error && (
                <tr>
                  <td colSpan={4} className="px-2 py-4 text-gray-500">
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
