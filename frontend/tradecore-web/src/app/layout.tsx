import { NextIntlClientProvider } from "next-intl";
import { getLocale, getMessages } from "next-intl/server";
import "./globals.css";

export default async function RootLayout({ children }: LayoutProps<"/">) {
  const locale = await getLocale();
  const messages = await getMessages();
  return <html lang={locale} dir={locale === "fa-IR" ? "rtl" : "ltr"}><body className="min-h-screen"><NextIntlClientProvider messages={messages}>{children}</NextIntlClientProvider></body></html>;
}
