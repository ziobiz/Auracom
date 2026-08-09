import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Auricism",
  description: "Auricism — web service for Auric",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="ko">
      <body>{children}</body>
    </html>
  );
}
