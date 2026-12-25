import type { Metadata } from "next";
import "@dawod/thmanyah-font-web/sans.css";
import "@dawod/thmanyah-font-web/serif-display.css";
import "./globals.css";

export const metadata: Metadata = {
  metadataBase: new URL("https://kfmc-intern-dashboard.malikalqhtani94.chatgpt.site"),
  title: "بوابة التدريب | مدينة الملك فهد الطبية",
  description: "بوابة موحدة للحضور والمهام والمشاريع والتقييمات والدعم في برنامج التدريب بمدينة الملك فهد الطبية",
  openGraph: {
    title: "بوابة التدريب | مدينة الملك فهد الطبية",
    description: "تجربة تدريب موحدة مبنية على بيانات البرنامج الفعلية",
    url: "https://kfmc-intern-dashboard.malikalqhtani94.chatgpt.site",
    siteName: "بوابة التدريب",
    locale: "ar_SA",
    type: "website",
    images: [
      {
        url: "/og.png",
        width: 1200,
        height: 630,
        alt: "بوابة التدريب في مدينة الملك فهد الطبية",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "بوابة التدريب | مدينة الملك فهد الطبية",
    description: "تجربة تدريب موحدة مبنية على بيانات البرنامج الفعلية",
    images: ["/og.png"],
  },
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return <html lang="ar" dir="rtl"><body>{children}</body></html>;
}
