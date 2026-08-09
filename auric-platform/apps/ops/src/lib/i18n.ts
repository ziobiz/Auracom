export const locales = ["ko", "en", "ja", "zh", "th", "vi", "hi", "id"] as const;
export type Locale = (typeof locales)[number];
export const defaultLocale: Locale = "ko";

export type Messages = typeof import("../../messages/ko.json");

const STORAGE_LOCALE = "auric_ops_locale";
const STORAGE_SESSION = "auric_ops_session";

export function getStoredLocale(): Locale {
  if (typeof window === "undefined") return defaultLocale;
  const v = window.localStorage.getItem(STORAGE_LOCALE);
  if (v && (locales as readonly string[]).includes(v)) return v as Locale;
  return defaultLocale;
}

export function setStoredLocale(locale: Locale) {
  window.localStorage.setItem(STORAGE_LOCALE, locale);
}

export type Session = { userId: string; displayName: string };

export function getSession(): Session | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = window.localStorage.getItem(STORAGE_SESSION);
    return raw ? (JSON.parse(raw) as Session) : null;
  } catch {
    return null;
  }
}

export function setSession(session: Session | null) {
  if (!session) window.localStorage.removeItem(STORAGE_SESSION);
  else window.localStorage.setItem(STORAGE_SESSION, JSON.stringify(session));
}

export async function loadMessages(locale: Locale): Promise<Messages> {
  switch (locale) {
    case "ko":
      return (await import("../../messages/ko.json")).default as Messages;
    case "en":
      return (await import("../../messages/en.json")).default as Messages;
    case "ja":
      return (await import("../../messages/ja.json")).default as Messages;
    case "zh":
      return (await import("../../messages/zh.json")).default as Messages;
    case "th":
      return (await import("../../messages/th.json")).default as Messages;
    case "vi":
      return (await import("../../messages/vi.json")).default as Messages;
    case "hi":
      return (await import("../../messages/hi.json")).default as Messages;
    case "id":
      return (await import("../../messages/id.json")).default as Messages;
    default:
      return (await import("../../messages/en.json")).default as Messages;
  }
}
