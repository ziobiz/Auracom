import type { Metadata } from "next";
import { LocaleProvider } from "@/components/LocaleProvider";
import "./globals.css";

export const metadata: Metadata = {
  title: "Auricism Ops",
  description: "Auricism operations console for Auric",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="ko" data-shell-theme="default">
      <body className="min-h-screen bg-[var(--shell-main-bg)]">
        <LocaleProvider>{children}</LocaleProvider>
      </body>
    </html>
  );
}
