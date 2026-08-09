"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import {
  defaultLocale,
  getStoredLocale,
  loadMessages,
  setStoredLocale,
  type Locale,
  type Messages,
} from "@/lib/i18n";

type Ctx = {
  locale: Locale;
  setLocale: (l: Locale) => void;
  t: Messages;
  ready: boolean;
};

const LocaleContext = createContext<Ctx | null>(null);

export function LocaleProvider({ children }: { children: React.ReactNode }) {
  const [locale, setLocaleState] = useState<Locale>(defaultLocale);
  const [t, setT] = useState<Messages | null>(null);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    const initial = getStoredLocale();
    setLocaleState(initial);
    void loadMessages(initial).then((m) => {
      setT(m);
      setReady(true);
    });
  }, []);

  const setLocale = useCallback((l: Locale) => {
    setStoredLocale(l);
    setLocaleState(l);
    void loadMessages(l).then(setT);
  }, []);

  const value = useMemo(
    () => ({
      locale,
      setLocale,
      t: t ?? ({} as Messages),
      ready,
    }),
    [locale, setLocale, t, ready],
  );

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function useI18n() {
  const ctx = useContext(LocaleContext);
  if (!ctx) throw new Error("useI18n outside LocaleProvider");
  return ctx;
}
