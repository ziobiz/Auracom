export const locales = ["ko", "en", "ja", "zh", "th", "vi", "hi", "id"] as const;
export type Locale = (typeof locales)[number];
export const defaultLocale: Locale = "ko";

export function isLocale(value: string): value is Locale {
  return (locales as readonly string[]).includes(value);
}

export type Messages = typeof import("../../messages/ko.json");

export async function getMessages(locale: Locale): Promise<Messages> {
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
