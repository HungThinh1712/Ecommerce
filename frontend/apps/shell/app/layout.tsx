import type { Metadata } from "next";
import { Jost } from "next/font/google";
import "./globals.css";
import { SiteFrame } from "@atelier/ui";

const jost = Jost({ subsets: ["latin"], variable: "--font-jost" });

export const metadata: Metadata = {
  title: "Maison Lumen",
  description: "Jewelry storefront composed from separate Next.js frontends.",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body className={jost.className}>
        <SiteFrame>{children}</SiteFrame>
      </body>
    </html>
  );
}
