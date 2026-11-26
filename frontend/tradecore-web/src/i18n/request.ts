import { cookies } from "next/headers";
import { getRequestConfig } from "next-intl/server";

export default getRequestConfig(async () => {
  const selected = (await cookies()).get("tradecore-language")?.value;
  const locale = selected === "fa-IR" ? "fa-IR" : "en-US";
  return { locale, messages: (await import(`../../messages/${locale}.json`)).default };
});
